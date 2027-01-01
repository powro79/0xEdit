using EditorIntegration;
using System;
using System.Collections.Generic;

namespace ZeroXEdit
{
    // The display coordinate advances on every cell. Each run records which file
    // positions advance with it, so gaps do not change the addresses shown to the user.
    internal sealed class AlignedComparison : FileComparison
    {
        private const int Block = 65536, Lookahead = 2048, Signature = 8, Small = 128;
        private sealed class Run
        {
            internal long Cell, A, B;
            internal bool TakeA, TakeB;
        }

        private sealed class Window
        {
            internal readonly BinaryDocument File;
            internal readonly byte[] Bytes = new byte[Block];
            internal int Index, Count;
            private long start = -1;
            private int valid;

            internal Window(BinaryDocument file) { File = file; }

            internal void At(long offset)
            {
                int need = (int)Math.Min(Lookahead, File.Length - offset);
                if (start < 0 || offset < start || offset - start > valid - need)
                {
                    start = offset;
                    valid = File.Read(offset, Bytes, 0, (int)Math.Min(Block, File.Length - offset));
                }
                Index = (int)(offset - start);
                Count = valid - Index;
            }

            internal ulong Key(int index)
            {
                return BitConverter.ToUInt64(Bytes, Index + index);
            }
        }

        // Sparse samples let a small matching window locate the other end of a much
        // larger insertion. Build these only when local alignment cannot find a match.
        private sealed class Samples
        {
            internal readonly Dictionary<ulong, long> Positions = new Dictionary<ulong, long>();
            private readonly BinaryDocument file;
            private readonly long stride;
            private long next;
            internal bool Complete { get { return next > file.Length - Signature; } }
            internal Samples(BinaryDocument file)
            {
                this.file = file;
                stride = Math.Max(512, file.Length / 262144 + 1);
            }
            internal void Step()
            {
                if (Complete) return;
                long start = next;
                byte[] bytes = file.ReadBytes(start, Block);
                while (next - start <= bytes.Length - Signature)
                {
                    ulong key = BitConverter.ToUInt64(bytes, (int)(next - start));
                    if (!Positions.ContainsKey(key)) Positions.Add(key, next);
                    next += stride;
                }
            }
        }

        private readonly Window a, b;
        private readonly List<Run> runs = new List<Run>();
        private readonly List<long> rangeNumbers = new List<long>(), rangeCells = new List<long>();
        private long posA, posB, cells, suffix;
        private int anchorX, anchorY;
        private long matchedAhead;
        private bool different, checkingSuffix, suffixKnown;
        private Samples sampleA, sampleB;
        internal override string ScanStatus
        {
            get
            {
                if (checkingSuffix) return Ui.Text["Compare.Suffix"];
                if (matchedAhead > 0) return Ui.Text["Compare.AlignCheck"];
                if (sampleA != null && (!sampleA.Complete || !sampleB.Complete))
                    return Ui.Text["Compare.Blocks"];
                return base.ScanStatus;
            }
        }

        internal override long DisplayLength { get { return cells; } }

        internal AlignedComparison(BinaryDocument left, BinaryDocument right) : base(left, right)
        {
            a = new Window(left);
            b = new Window(right);
            if (left == right) Append(left.Length, true, true, false);
        }

        private void Mark(long cell, long length, bool changed)
        {
            if (changed)
            {
                if (!different)
                {
                    if (rangeCells.Count == 0 || cell - rangeCells[rangeCells.Count - 1] >= Block)
                    {
                        rangeCells.Add(cell);
                        rangeNumbers.Add(Ranges);
                    }
                    Ranges++;
                }
                DifferentBytes += length;
            }
            different = changed;
        }

        private void Append(long length, bool takeA, bool takeB, bool changed)
        {
            if (length == 0) return;
            var last = runs.Count == 0 ? null : runs[runs.Count - 1];
            if (last == null || last.TakeA != takeA || last.TakeB != takeB)
                runs.Add(new Run { Cell = cells, A = posA, B = posB, TakeA = takeA, TakeB = takeB });
            Mark(cells, length, changed);
            cells += length;
            if (takeA) posA += length;
            if (takeB) posB += length;
            Scanned = Math.Max(posA, posB);
            Complete = posA == Left.Length && posB == Right.Length;
        }

        private void Positional(int length)
        {
            int start = 0;
            while (start < length)
            {
                bool changed = a.Bytes[a.Index + start] != b.Bytes[b.Index + start];
                int end = start + 1;
                while (end < length && (a.Bytes[a.Index + end] != b.Bytes[b.Index + end]) == changed) end++;
                Append(end - start, true, true, changed);
                start = end;
            }
        }

        // Resolve short regions exactly using edit distance, with substitutions as a
        // single changed cell. Trace forward so ties have a stable representation.
        private void SmallRegion(int n, int m)
        {
            var cost = new int[n + 1, m + 1];
            for (int i = n; i >= 0; i--)
                for (int j = m; j >= 0; j--)
                {
                    if (i == n) cost[i, j] = m - j;
                    else if (j == m) cost[i, j] = n - i;
                    else
                    {
                        int replace = a.Bytes[a.Index + i] == b.Bytes[b.Index + j] ? 0 : 1;
                        cost[i, j] = Math.Min(cost[i + 1, j + 1] + replace,
                                             1 + Math.Min(cost[i + 1, j], cost[i, j + 1]));
                    }
                }
            int x = 0, y = 0;
            while (x < n || y < m)
            {
                bool equal = x < n && y < m && a.Bytes[a.Index + x] == b.Bytes[b.Index + y];
                if (x < n && y < m && cost[x, y] == cost[x + 1, y + 1] + (equal ? 0 : 1))
                {
                    Append(1, true, true, !equal);
                    x++; y++;
                }
                else if (x < n && cost[x, y] == cost[x + 1, y] + 1) { Append(1, true, false, true); x++; }
                else { Append(1, false, true, true); y++; }
            }
        }

        private void Region(long n, long m)
        {
            if (n > 0 && m > 0 && n <= Small && m <= Small) { SmallRegion((int)n, (int)m); return; }
            int paired = (int)Math.Min(n, m);
            Positional(paired);
            Append(n - paired, true, false, true);
            Append(m - paired, false, true, true);
        }

        private int CommonPrefix(int x, int y, int limit)
        {
            int equal = 0;
            while (equal < limit && a.Bytes[a.Index + x + equal] == b.Bytes[b.Index + y + equal]) equal++;
            return equal;
        }

        // In repeated padding, a shifted signature can also match at the same offset.
        // Compare both runs one block at a time, preferring no gap on a tie.
        private void ResolveAnchor()
        {
            int start = Math.Max(anchorX, anchorY);
            long remaining = Left.Length - posA - suffix - start - matchedAhead;
            a.At(posA + matchedAhead);
            b.At(posB + matchedAhead);
            int limit = (int)Math.Min(remaining, Math.Min(a.Count, b.Count) - start);
            int aligned = CommonPrefix(start, start, limit);
            int shifted = CommonPrefix(anchorX, anchorY, limit);
            if (aligned == limit && shifted == limit && limit < remaining)
            {
                matchedAhead += limit;
                return;
            }

            // Region needs the bytes before the chosen anchor for exact alignment.
            if (matchedAhead > 0) { a.At(posA); b.At(posB); }
            if (aligned >= shifted) Region(start, start);
            else Region(anchorX, anchorY);
            Append(matchedAhead + Math.Max(aligned, shifted), true, true, false);
            matchedAhead = 0;
        }

        private bool LocalAnchor(int n, int m, out int x, out int y)
        {
            x = y = 0;
            if (Math.Min(n, m) < Signature) return false;
            var first = new Dictionary<ulong, int>();
            for (int i = 0; i <= n - Signature; i++)
            {
                ulong key = a.Key(i);
                if (!first.ContainsKey(key)) first.Add(key, i);
            }
            int best = int.MaxValue;
            for (int j = 0; j <= m - Signature && j < best; j++)
            {
                int i;
                if (first.TryGetValue(b.Key(j), out i) && i + j < best)
                {
                    best = i + j;
                    x = i; y = j;
                }
            }
            return best != int.MaxValue;
        }

        private static void Probe(Window near, int count, Samples other, long otherPosition,
                                  long otherRemaining, ref long x, ref long y)
        {
            for (int i = 0; i <= count - Signature; i++)
            {
                long absolute;
                if (!other.Positions.TryGetValue(near.Key(i), out absolute)) continue;
                long skip = absolute - otherPosition;
                if (skip < 0 || skip > otherRemaining - Signature) continue;
                if (x >= 0 && (decimal)i + skip >= (decimal)x + y) continue;
                x = i; y = skip;
            }
        }

        private bool DistantAnchor(int n, int m, long left, long right, out long x, out long y)
        {
            x = y = -1;
            Probe(a, n, sampleB, posB, right, ref x, ref y);
            Probe(b, m, sampleA, posA, left, ref y, ref x);
            if (x < 0) return false;
            // A sampled signature can be inside the matching run. Back up to its beginning.
            int back = (int)Math.Min(x, y);
            if (back > 0)
            {
                byte[] aa = Left.ReadBytes(posA + x - back, back), bb = Right.ReadBytes(posB + y - back, back);
                for (int i = back - 1; i >= 0 && aa[i] == bb[i]; i--) { x--; y--; }
            }
            return true;
        }

        private void ScanSuffix()
        {
            int n = (int)Math.Min(Block, Math.Min(Left.Length - posA, Right.Length - posB) - suffix);
            byte[] aa = Left.ReadBytes(Left.Length - suffix - n, n), bb = Right.ReadBytes(Right.Length - suffix - n, n);
            int i = n - 1;
            while (i >= 0 && aa[i] == bb[i]) { suffix++; i--; }
            checkingSuffix = i < 0 && n == Block;
            suffixKnown = !checkingSuffix;
        }

        internal override void ScanBlock()
        {
            if (Complete) return;
            if (checkingSuffix) { ScanSuffix(); return; }
            if (matchedAhead > 0) { ResolveAnchor(); return; }
            if (sampleA != null && (!sampleA.Complete || !sampleB.Complete))
            {
                sampleA.Step(); sampleB.Step(); return;
            }
            long left = Left.Length - posA - suffix, right = Right.Length - posB - suffix;
            if (left == 0 || right == 0)
            {
                Append(left, true, false, true);
                Append(right, false, true, true);
                Append(suffix, true, true, false);
                Complete = true;
                return;
            }
            a.At(posA); b.At(posB);
            int common = (int)Math.Min(Math.Min(left, right), Math.Min(a.Count, b.Count));
            int equal = CommonPrefix(0, 0, common);
            if (equal > 0) { Append(equal, true, true, false); return; }

            int n = (int)Math.Min(Lookahead, left), m = (int)Math.Min(Lookahead, right);
            if (left <= Small && right <= Small) { Region(left, right); return; }
            if (n > Signature && m > Signature)
            {
                if (right > left && a.Key(0) == b.Key(1)) { Append(1, false, true, true); return; }
                if (left > right && a.Key(1) == b.Key(0)) { Append(1, true, false, true); return; }
            }
            if (n > Signature && m > Signature && a.Key(1) == b.Key(1))
            {
                Append(1, true, true, true); return;
            }
            if (LocalAnchor(n, m, out anchorX, out anchorY))
            {
                int start = Math.Max(anchorX, anchorY);
                if (left == right && anchorX != anchorY && a.Key(start) == b.Key(start))
                    ResolveAnchor();
                else
                    Region(anchorX, anchorY);
                return;
            }
            if (!suffixKnown) { checkingSuffix = true; ScanSuffix(); return; }
            if (left > Lookahead || right > Lookahead)
            {
                if (sampleA == null) { sampleA = new Samples(Left); sampleB = new Samples(Right); return; }
                long x, y;
                if (DistantAnchor(n, m, left, right, out x, out y)) { Region(x, y); return; }
            }
            // No common signature in this region. Preserve the overlapping search window
            // until the next scan, and use exact alignment for short islands at the end.
            int step = Math.Min(Math.Min(n, m), Lookahead / 2);
            Positional(step);
        }

        private int RunAt(long cell)
        {
            int low = 0, high = runs.Count;
            while (low < high)
            {
                int mid = low + (high - low) / 2;
                if (runs[mid].Cell <= cell) low = mid + 1;
                else high = mid;
            }
            return low - 1;
        }

        internal override long FileOffset(long cell, bool leftSide)
        {
            if (cell < 0 || cell >= cells) return -1;
            var run = runs[RunAt(cell)];
            if (!(leftSide ? run.TakeA : run.TakeB)) return -1;
            return (leftSide ? run.A : run.B) + (cell - run.Cell);
        }

        internal override short[] ReadCells(long first, int count, bool leftSide)
        {
            int n = (int)Math.Min(count, Math.Max(0, cells - first));
            var result = new short[n];
            if (n == 0) return result;
            int k = RunAt(first), i = 0;
            var file = leftSide ? Left : Right;
            while (i < n)
            {
                var run = runs[k++];
                long end = k == runs.Count ? cells : runs[k].Cell;
                int take = (int)Math.Min(n - i, end - (first + i));
                if (leftSide ? run.TakeA : run.TakeB)
                {
                    long pos = (leftSide ? run.A : run.B) + (first + i - run.Cell);
                    byte[] bytes = file.ReadBytes(pos, take);
                    for (int j = 0; j < take; j++) result[i + j] = bytes[j];
                }
                else for (int j = 0; j < take; j++) result[i + j] = -1;
                i += take;
            }
            return result;
        }

        internal override long RangeStart(long number)
        {
            if (number < 0 || number >= Ranges) throw new ArgumentOutOfRangeException("number");
            int k = rangeNumbers.BinarySearch(number);
            if (k >= 0) return rangeCells[k];
            k = ~k - 1;
            long ordinal = rangeNumbers[k], start = rangeCells[k];
            var aa = ReadCells(start, Block, true);
            var bb = ReadCells(start, Block, false);
            bool previous = true;
            for (int i = 1; i < aa.Length; i++)
            {
                bool changed = aa[i] != bb[i];
                if (changed && !previous && ++ordinal == number) return start + i;
                previous = changed;
            }
            throw new InvalidOperationException(Ui.Text["Compare.Missing"]);
        }
    }
}
