using EditorIntegration;
using System;
using System.Collections.Generic;
using System.IO;

namespace ZeroXEdit
{
    // Pieces refer to the open source file, immutable buffer ranges or a repeating pattern.
    // History holds slices, so deleting or undoing a large selection does not copy it.
    internal sealed class BinaryDocument : IDisposable
    {
        private sealed class Piece
        {
            internal readonly byte[] Buffer;
            internal readonly long Offset, Count;
            internal readonly bool Repeating;
            internal Piece(byte[] buffer, long offset, long count, bool repeating = false)
            {
                Buffer = buffer;
                Offset = offset;
                Count = count;
                Repeating = repeating;
            }
            internal Piece Slice(long skip, long count)
            {
                // Keep the logical offset so splitting a fill preserves its pattern phase.
                return new Piece(Buffer, Offset + skip, count, Repeating);
            }
        }

        private sealed class Edit
        {
            internal long Offset, RemovedCount, AddedCount, Before, After;
            internal List<Piece> Removed, Added;
        }

        private readonly List<Piece> pieces = new List<Piece>();
        private readonly List<long> starts = new List<long>();
        private readonly Stack<Edit> undo = new Stack<Edit>(), redo = new Stack<Edit>();
        private FileStream source;
        private byte[] appendBuffer;
        private int appendUsed;
        private long revision, savedRevision, serial, savedLength;
        private DateTime savedWriteTime;
        internal long Length { get; private set; }
        internal string FilePath { get; private set; }
        private string name;
        private int untitledNumber;
        internal string Name
        {
            get { return untitledNumber > 0 && FilePath == null ? Ui.Text.Format("File.Untitled", untitledNumber) : name; }
            private set { name = value; }
        }
        internal bool IsExample { get; private set; }
        internal bool Dirty
        {
            get {
                return revision != savedRevision;
            }
        }
        internal bool CanUndo
        {
            get {
                return undo.Count != 0;
            }
        }
        internal bool CanRedo
        {
            get {
                return redo.Count != 0;
            }
        }

        private BinaryDocument(string name)
        {
            Name = name;
        }
        internal static BinaryDocument Create(string name, byte[] data, bool example, int untitled = 0)
        {
            var document = new BinaryDocument(name);
            document.IsExample = example;
            document.untitledNumber = untitled;
            if (data.Length > 0)
                document.pieces.Add(new Piece((byte[])data.Clone(), 0, data.Length));
            document.Index();
            return document;
        }

        internal static BinaryDocument Open(string path)
        {
            path = Path.GetFullPath(path);
            var document = new BinaryDocument(Path.GetFileName(path));
            try
            {
                document.source = new FileStream(path, FileMode.Open, FileAccess.Read,
                                                 FileShare.Read | FileShare.Delete, 65536, FileOptions.RandomAccess);
                if (document.source.Length > 0)
                    document.pieces.Add(new Piece(null, 0, document.source.Length));
                document.Index();
                document.RecordPath(path);
                return document;
            }
            catch
            {
                document.Dispose();
                throw;
            }
        }

        private void Index()
        {
            starts.Clear();
            Length = 0;
            foreach (var piece in pieces)
            {
                starts.Add(Length);
                Length += piece.Count;
            }
        }

        private int Locate(long position)
        {
            if (position == Length)
                return pieces.Count;
            int found = starts.BinarySearch(position);
            return found >= 0 ? found : ~found - 1;
        }

        internal int Read(long offset, byte[] target, int index, int count)
        {
            if (offset < 0 || offset > Length)
                throw new ArgumentOutOfRangeException("offset");
            int wanted = (int)Math.Min(count, Length - offset), copied = 0;
            for (int i = Locate(offset); copied < wanted; i++)
            {
                var piece = pieces[i];
                long within = offset - starts[i], at = piece.Offset + within;
                int take = (int)Math.Min(wanted - copied, piece.Count - within);
                if (piece.Repeating)
                    ByteTools.CopyPattern(piece.Buffer, at, target, index + copied, take);
                else if (piece.Buffer != null)
                    Buffer.BlockCopy(piece.Buffer, (int)at, target, index + copied, take);
                else
                {
                    source.Position = at;
                    for (int read = 0; read < take;)
                    {
                        int n = source.Read(target, index + copied + read, take - read);
                        if (n == 0)
                            throw new EndOfStreamException();
                        read += n;
                    }
                }
                offset += take;
                copied += take;
            }
            return copied;
        }

        internal byte[] ReadBytes(long offset, int count)
        {
            var bytes = new byte[(int)Math.Min(count, Length - offset)];
            Read(offset, bytes, 0, bytes.Length);
            return bytes;
        }

        private Piece Append(byte[] bytes)
        {
            if (appendBuffer == null || bytes.Length > appendBuffer.Length - appendUsed)
            {
                appendBuffer = new byte[Math.Max(65536, bytes.Length)];
                appendUsed = 0;
            }
            Buffer.BlockCopy(bytes, 0, appendBuffer, appendUsed, bytes.Length);
            var piece = new Piece(appendBuffer, appendUsed, bytes.Length);
            appendUsed += bytes.Length;
            return piece;
        }

        private void CopyPieces(long start, long count, List<Piece> range)
        {
            for (int i = Locate(start); count > 0; i++)
            {
                var piece = pieces[i];
                long skip = start - starts[i], take = Math.Min(count, piece.Count - skip);
                range.Add(skip == 0 && take == piece.Count ? piece : piece.Slice(skip, take));
                count -= take;
                start += take;
            }
        }

        private void Splice(long offset, long remove, List<Piece> insert)
        {
            int first = Locate(offset), last = Locate(offset + remove);
            var middle = new List<Piece>();
            if (first < pieces.Count && offset > starts[first])
                middle.Add(pieces[first].Slice(0, offset - starts[first]));
            middle.AddRange(insert);
            if (last < pieces.Count && offset + remove > starts[last])
            {
                long skip = offset + remove - starts[last];
                middle.Add(pieces[last].Slice(skip, pieces[last].Count - skip));
                last++;
            }
            // Grow storage before touching the old layout, especially for a fragmented bulk edit.
            int capacity = checked(pieces.Count - (last - first) + middle.Count);
            if (capacity > pieces.Capacity)
                pieces.Capacity = Math.Max(capacity, (int)Math.Min(int.MaxValue, pieces.Capacity * 2L));
            if (capacity > starts.Capacity)
                starts.Capacity = pieces.Capacity;
            pieces.RemoveRange(first, last - first);
            pieces.InsertRange(first, middle);
            // Coalesce adjacent ranges, including both boundaries of the splice.
            for (int i = Math.Min(first + middle.Count, pieces.Count - 1); i >= Math.Max(1, first); i--)
            {
                var left = pieces[i - 1];
                var right = pieces[i];
                if (left.Buffer == right.Buffer && left.Repeating == right.Repeating &&
                    left.Offset + left.Count == right.Offset)
                {
                    pieces[i - 1] = new Piece(left.Buffer, left.Offset, left.Count + right.Count, left.Repeating);
                    pieces.RemoveAt(i);
                }
            }
            Index();
        }

        // Bound memory for large overwrites and reuse a window across nearby Replace All matches.
        private sealed class RangeComparer
        {
            private readonly BinaryDocument document;
            private readonly byte[] expected, buffer;
            private readonly int length;
            private long start;
            private int valid;

            internal RangeComparer(BinaryDocument document, byte[] expected, int? length = null)
            {
                this.document = document;
                this.expected = expected;
                this.length = length ?? expected.Length;
                buffer = new byte[Math.Min(expected.Length, 65536)];
            }

            internal bool Matches(long offset)
            {
                for (int i = 0; i < length; i++, offset++)
                {
                    if (offset < start || offset - start >= valid)
                    {
                        start = offset;
                        valid = document.Read(start, buffer, 0, Math.Min(buffer.Length, expected.Length - i));
                    }
                    if (buffer[offset - start] != expected[i])
                        return false;
                }
                return true;
            }
        }

        internal bool Replace(long offset, long remove, byte[] bytes, bool finishHexByte = false)
        {
            if (offset < 0 || remove < 0 || offset > Length || remove > Length - offset)
                throw new ArgumentOutOfRangeException("offset");
            if (remove == bytes.Length && new RangeComparer(this, bytes).Matches(offset))
                return false;
            var added = new List<Piece>();
            if (bytes.Length != 0)
                added.Add(Append(bytes));
            bool amend = finishHexByte && remove == 1 && bytes.Length == 1 && CanUndo && revision != savedRevision &&
                         undo.Peek().Offset == offset && undo.Peek().AddedCount == 1;
            ApplyEdit(offset, remove, added, bytes.Length, amend);
            return true;
        }

        private void ApplyEdit(long offset, long remove, List<Piece> added, long addedCount, bool amend = false)
        {
            if (addedCount > long.MaxValue - (Length - remove))
                throw new OverflowException(Ui.Text["Document.Max"]);
            var edit = amend ? undo.Peek() : new Edit {
                Offset = offset, Removed = new List<Piece>(), RemovedCount = remove, Before = revision
            };
            if (!amend)
                CopyPieces(offset, remove, edit.Removed);
            Splice(offset, remove, added);
            edit.Added = added;
            edit.AddedCount = addedCount;
            edit.After = ++serial;
            revision = edit.After;
            if (!amend)
                undo.Push(edit);
            redo.Clear();
        }

        // Check for a no-op in bounded steps. At the first difference, a single piece
        // can replace the entire selection without materializing the repeated bytes.
        internal sealed class FillOperation
        {
            private readonly BinaryDocument document;
            private readonly long revision, offset, count, toCheck;
            private readonly byte[] pattern, buffer;
            internal long Processed { get; private set; }
            internal bool HasChanges { get; private set; }

            internal FillOperation(BinaryDocument document, long offset, long count, byte[] pattern)
            {
                if (offset < 0 || offset > document.Length)
                    throw new ArgumentOutOfRangeException("offset");
                if (count <= 0 || count > document.Length - offset)
                    throw new ArgumentOutOfRangeException("count");
                if (pattern.Length == 0)
                    throw new ArgumentException(Ui.Text["Hex.Required"]);
                this.document = document;
                revision = document.revision;
                this.offset = offset;
                this.count = count;
                this.pattern = (byte[])pattern.Clone();

                // Inside a previous fill of the same period, one cycle proves equality.
                int index = document.Locate(offset);
                var piece = document.pieces[index];
                toCheck = piece.Repeating && piece.Buffer.Length == pattern.Length &&
                          offset + count <= document.starts[index] + piece.Count
                          ? Math.Min(count, pattern.Length) : count;
                buffer = new byte[Math.Min(toCheck, 65536)];
            }

            internal bool Step(int budget)
            {
                if (HasChanges || Processed == toCheck)
                    return true;
                if (revision != document.revision)
                    throw new InvalidOperationException(Ui.Text["Document.FillChanged"]);
                int phase = (int)(Processed % pattern.Length);
                while (budget > 0 && Processed < toCheck)
                {
                    int n = (int)Math.Min(Math.Min(budget, buffer.Length), toCheck - Processed);
                    document.Read(offset + Processed, buffer, 0, n);
                    for (int i = 0; i < n; i++)
                    {
                        if (buffer[i] != pattern[phase])
                        {
                            var added = new List<Piece> { new Piece(pattern, 0, count, repeating: true) };
                            document.ApplyEdit(offset, count, added, count);
                            HasChanges = true;
                            return true;
                        }
                        if (++phase == pattern.Length)
                            phase = 0;
                    }
                    Processed += n;
                    budget -= n;
                }
                return Processed == toCheck;
            }
        }

        // Prepare a single splice against the original revision. Dropping an unfinished
        // operation cancels it without changing the document or its undo history.
        internal sealed class ReplaceAllOperation
        {
            private readonly BinaryDocument document;
            private readonly long revision;
            private readonly PatternSearch search;
            private readonly int patternLength;
            private readonly Piece single, block;
            private readonly RangeComparer comparer;
            private readonly List<Piece> added = new List<Piece>();
            private long lastEnd;
            private int pendingBytes;
            private bool complete;
            internal long Count { get; private set; }
            internal long FirstOffset { get; private set; }
            internal int ReplacementLength { get; private set; }
            internal bool HasChanges { get; private set; }

            internal ReplaceAllOperation(BinaryDocument document, byte[] pattern, byte[] replacement, bool[] wildcard = null)
            {
                this.document = document;
                revision = document.revision;
                search = new PatternSearch(document, pattern, 0, false, wildcard);
                patternLength = pattern.Length;
                ReplacementLength = replacement.Length;
                if (ReplacementLength == 0)
                    return;

                // Adjacent matches share a repeated block, including when replacing every byte of a large file.
                int copies = Math.Max(1, 65536 / ReplacementLength);
                var buffer = new byte[copies * ReplacementLength];
                ByteTools.CopyPattern(replacement, 0, buffer, 0, buffer.Length);
                block = new Piece(buffer, 0, buffer.Length);
                single = block.Slice(0, ReplacementLength);
                if (ReplacementLength == patternLength)
                    comparer = new RangeComparer(document, buffer, ReplacementLength);
            }

            private void FlushRun()
            {
                if (pendingBytes > 0)
                    added.Add(pendingBytes == ReplacementLength ? single : block.Slice(0, pendingBytes));
                pendingBytes = 0;
            }
            private void Match(long offset)
            {
                if (Count == 0)
                    FirstOffset = lastEnd = offset;
                Count++;
                // Until a match differs, leave the original pieces in place. Once it does,
                // keep grouping adjacent replacements into blocks as usual.
                if (!HasChanges && comparer != null && comparer.Matches(offset))
                    return;
                HasChanges = true;
                if (offset > lastEnd)
                {
                    FlushRun();
                    document.CopyPieces(lastEnd, offset - lastEnd, added);
                }
                lastEnd = offset + patternLength;
                pendingBytes += ReplacementLength;
                if (block != null && pendingBytes == block.Count)
                {
                    added.Add(block);
                    pendingBytes = 0;
                }
            }
            internal bool Step(int budget)
            {
                if (complete)
                    return true;
                if (revision != document.revision)
                    throw new InvalidOperationException(Ui.Text["Document.ReplaceChanged"]);
                if (!search.Step(budget, Match))
                    return false;
                if (HasChanges)
                {
                    FlushRun();
                    long span = lastEnd - FirstOffset;
                    long newSpan = checked(span - Count * patternLength + Count * ReplacementLength);
                    document.ApplyEdit(FirstOffset, span, added, newSpan);
                }
                complete = true;
                return true;
            }
        }

        internal long Undo()
        {
            var edit = undo.Pop();
            Splice(edit.Offset, edit.AddedCount, edit.Removed);
            revision = edit.Before;
            redo.Push(edit);
            return edit.Offset;
        }
        internal long Redo()
        {
            var edit = redo.Pop();
            Splice(edit.Offset, edit.RemovedCount, edit.Added);
            revision = edit.After;
            undo.Push(edit);
            return edit.Offset + edit.AddedCount;
        }

        private void RecordPath(string path)
        {
            var info = new FileInfo(path);
            savedLength = info.Length;
            savedWriteTime = info.LastWriteTimeUtc;
            FilePath = path;
            Name = info.Name;
            IsExample = false;
        }
        internal bool ChangedOnDisk()
        {
            if (FilePath == null)
                return false;
            var info = new FileInfo(FilePath);
            return !info.Exists || info.Length != savedLength || info.LastWriteTimeUtc != savedWriteTime;
        }

        internal void Save(string path)
        {
            path = Path.GetFullPath(path);
            WriteRange(path, 0, Length);
            RecordPath(path);
            savedRevision = revision;
        }

        internal void WriteRange(string path, long offset, long count)
        {
            if (offset < 0 || count < 0 || offset > Length || count > Length - offset)
                throw new ArgumentOutOfRangeException("offset");
            path = Path.GetFullPath(path);
            var temp = Path.Combine(Path.GetDirectoryName(path), ".0xedit-" + Guid.NewGuid().ToString("N") + ".tmp");
            var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (var output = stream)
                {
                    var buffer = new byte[1024 * 1024];
                    for (long written = 0; written < count;)
                    {
                        int n = Read(offset + written, buffer, 0, (int)Math.Min(buffer.Length, count - written));
                        output.Write(buffer, 0, n);
                        written += n;
                    }
                    output.Flush(true);
                }
                if (File.Exists(path))
                    File.Replace(temp, path, null);
                else
                    File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp))
                    File.Delete(temp);
            }
        }

        public void Dispose()
        {
            if (source != null)
                source.Dispose();
        }
    }
}
