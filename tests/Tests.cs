using System;
using EditorIntegration;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using ComTypes = System.Runtime.InteropServices.ComTypes;
using Microsoft.Win32.SafeHandles;

namespace ZeroXEdit
{
    internal static partial class Tests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok)
                throw new Exception(message);
        }
        private static void Equal(byte[] expected, BinaryDocument doc)
        {
            Check(doc.Length == expected.Length && doc.ReadBytes(0, expected.Length).SequenceEqual(expected),
                  "Document differs from expected bytes");
        }
        private static void Case(string name, Action test)
        {
            test();
            Console.WriteLine("PASS  " + name);
        }
        [STAThread]
        private static int Main(string[] args)
        {
            string profile = Path.Combine(Path.GetTempPath(), "0xedit-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(profile);
            try
            {
                Check(Preferences.Store.FileName == Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "0xEdit", "settings.xml"), "Default per-user settings location");
                Preferences.Store = new UserSettingsFile("0xEdit", () => Preferences.ReadLegacy(
                    Path.Combine(profile, "current.config"), Path.Combine(profile, "ZeroXEdit")), profile);
                if (args.Length > 0 && (args[0] == "--ui" || args[0] == "--gallery" || args[0] == "--visual"))
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Theme.Initialize();
                    if (args[0] == "--visual") return VisualRun(args.Skip(1).ToArray(), profile);
                    if (args[0] == "--gallery")
                    {
                        CaptureGallery(args.Skip(1).ToArray());
                        return 0;
                    }
                    Case("Desktop startup, keyboard editing, search, tab switching, and inspector",
                         () => Desktop(args));
                    return 0;
                }
                Case("Locale registry, script matching, embedded catalogs and fallback", () => LocalizationTests.Run(Check));
                Case("Portable catalogs, integer forms and fallback for all 53 locales", EmbeddedCatalogs);
                if (args.Length == 1 && args[0] == "--localization") return 0;
                Case("Randomized edit, undo, redo, and branching history", () => RandomEdits(false));
                Case("Randomized fills mixed with insertions, deletions, undo and redo", () => RandomEdits(true));
                Case("Identical overwrites preserve the saved revision and redo history", IdenticalOverwrites);
                Case("Selection fills, partial patterns, slicing, and grouped undo", SelectionFills);
                Case("Interrupted and identical fills, late differences, and saving across blocks", FillFile);
                Case("Unchanged and mixed wildcard replacements across a read boundary", WildcardReplacements);
                Case("File-backed edits, saves, saved revisions, and failed writes", SaveAndReopen);
                Case("64-bit offsets in a sparse file larger than 4 GiB", LargeFile);
                Case("Byte comparisons, differing ranges, block boundaries, and unequal lengths", Comparisons);
                Case("Aligned overwrites and genuine shifts in repeated padding", AlignedPadding);
                Case("Forward, reverse, overlapping, chunk-boundary, and wrapped searches", Searches);
                Case("Replace All across read boundaries, grouped undo, and interrupted scans", BulkReplacements);
                Case("Aligned insertions, deletions, physical offsets and wildcard searches", NewBinaryFeatures);
                Case("Hex parsing, offsets, and endian-sensitive data interpretation", Conversions);
                Case("Native clipboard payload, alignment padding, and binary round trips", ClipboardPayload);
                Case("Per-user settings, legacy profile migration and reset", () => ProfileSettings(profile));
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
            finally { Directory.Delete(profile, true); }
        }

        private static void ProfileSettings(string profile)
        {
            string moved = Path.Combine(profile, "ZeroXEdit", "0xEdit.exe_Url_old", "1.0.0.0");
            Directory.CreateDirectory(moved);
            string legacy = "<configuration><userSettings><ZeroXEdit.AppearanceSettings>" +
                "<setting name='Dark'><value>True</value></setting>" +
                "<setting name='Recent'><value><ArrayOfString><string>old.bin</string></ArrayOfString></value></setting>" +
                "</ZeroXEdit.AppearanceSettings></userSettings></configuration>";
            File.WriteAllText(Path.Combine(moved, "user.config"), legacy);
            string current = Path.Combine(profile, "current.config");
            string named = legacy.Replace("<setting name='Dark'>", "<setting name='PaletteName'><value>Sepia</value></setting><setting name='Dark'>");
            File.WriteAllText(current, named);
            Check((string)Preferences.ReadLegacy(current, Path.Combine(profile, "ZeroXEdit")).Element("theme") == "Sepia",
                "Current installation's profile and named palette take precedence");
            File.Delete(current);
            Check(Preferences.LoadTheme() == "Dark" && Preferences.RecentFiles().SequenceEqual(new[] { "old.bin" }) &&
                  File.Exists(Preferences.Store.FileName), "Moved installation imports legacy Dark and recent paths");
            Check(Preferences.LoadLanguage() == null, "Old profiles default to automatic language");
            Preferences.SaveLanguage(UiLocale.Resolve("pa-Arab"));
            Preferences.SaveTheme("Sepia");
            Preferences.UpdateRecent("next.bin");
            Ui.Start(Preferences.LoadLanguage());
            Check(Ui.Preference == Ui.Language && Ui.Language.Tag == "pa-Arab" && Ui.Language.RightToLeft,
                  "Reloading the profile applies the selected language after theme and history updates");
            Check(Preferences.LoadTheme() == "Sepia" && Preferences.RecentFiles().SequenceEqual(new[] { "next.bin", "old.bin" }),
                "Updating theme and history preserves both settings");
            var packaged = new UserSettingsFile("0xEdit", null, profile, "TestFamily");
            Check(packaged.FileName == Path.Combine(profile, "Packages", "TestFamily", "LocalState", "settings.xml") &&
                  (string)packaged.Load().Element("theme") == "Sepia", "Package imports the portable profile");
            packaged.Update(s => { s.SetElementValue("theme", "Dark"); return s; });
            Check(Preferences.LoadTheme() == "Sepia" && (string)packaged.Load().Element("theme") == "Dark",
                "Package settings stay independent");
            Preferences.SaveLanguage(null);
            Ui.Initialize(Preferences.LoadLanguage(), "fr-BE");
            Check(Ui.Preference == null && Ui.Language.Tag == "fr" && (string)packaged.Load().Element("uiLanguage") == "pa-Arab" &&
                  Preferences.LoadTheme() == "Sepia" && Preferences.RecentFiles().First() == "next.bin",
                  "Reset language independently of package, theme and history");
            Ui.Initialize(null, UiLocale.Reference.Tag);
            File.Delete(packaged.FileName);
            Check(packaged.Load() == null, "Resetting the packaged copy does not reimport portable settings");
            File.Delete(Preferences.Store.FileName);
            Check(Preferences.LoadTheme() == "Light" && !Preferences.RecentFiles().Any(), "Reset does not restore old history");
        }
        private static void RandomEdits(bool includeFills)
        {
            var random = new Random(3719);
            var history = new List<byte[]> { new byte[50] };
            int rev = 0;
            using (var doc = BinaryDocument.Create("test", history[0], false))
            {
                for (int step = 0; step < 4500; step++)
                {
                    int op = random.Next(5);
                    if (op == 0 && doc.CanUndo)
                    {
                        doc.Undo();
                        rev--;
                    }
                    else if (op == 1 && doc.CanRedo)
                    {
                        doc.Redo();
                        rev++;
                    }
                    else
                    {
                        var expected = history[rev].ToList();
                        int at = random.Next(expected.Count + 1);
                        int remove = random.Next(Math.Min(10, expected.Count - at) + 1);
                        byte[] add;
                        bool changed;
                        if (includeFills && op == 4 && remove > 0)
                        {
                            var pattern = new byte[random.Next(1, 5)];
                            random.NextBytes(pattern);
                            var fill = new BinaryDocument.FillOperation(doc, at, remove, pattern);
                            while (!fill.Step(3)) { }
                            add = new byte[remove];
                            for (int i = 0; i < remove; i++) add[i] = pattern[i % pattern.Length];
                            changed = fill.HasChanges;
                        }
                        else
                        {
                            add = new byte[random.Next(13)];
                            random.NextBytes(add);
                            changed = doc.Replace(at, remove, add);
                        }
                        expected.RemoveRange(at, remove);
                        expected.InsertRange(at, add);
                        if (changed)
                        {
                            history.RemoveRange(rev + 1, history.Count - rev - 1);
                            history.Add(expected.ToArray());
                            rev++;
                        }
                    }
                    Equal(history[rev], doc);
                    Check(doc.CanUndo == (rev != 0) && doc.CanRedo == (rev + 1 < history.Count), "History flags");
                }
            }
        }
        private static void IdenticalOverwrites()
        {
            var original = new byte[65540];
            new Random(42).NextBytes(original);
            using (var doc = BinaryDocument.Create("overwrite", original, false))
            {
                var bytes = doc.ReadBytes(2, 65537);
                bytes[bytes.Length - 1] ^= 0xFF;
                Check(doc.Replace(2, bytes.Length, bytes) && doc.Dirty, "Change in the last chunk");
                doc.Undo();
                foreach (int length in new[] { 256, 257, 65536, 65537 })
                {
                    Check(!doc.Replace(2, length, doc.ReadBytes(2, length)), "Identical overwrite of " + length + " bytes");
                    Check(!doc.Dirty && !doc.CanUndo && doc.CanRedo, "Identical overwrite changed history");
                }
                doc.Redo();
                Check(doc.ReadBytes(2, bytes.Length).SequenceEqual(bytes), "Redo restores the last chunk");
                Check(!doc.Replace(0, doc.Length, doc.ReadBytes(0, original.Length)) && doc.Dirty,
                      "Identical overwrite across edited pieces preserves the modified revision");
                doc.Undo();
                Equal(original, doc);
            }
        }
        private static void SelectionFills()
        {
            using (var doc = BinaryDocument.Create("fill", ByteTools.ParseHex("FE 00 01 02 03 04 05 06 07 FF"), false))
            {
                doc.Replace(4, 2, new byte[] { 0x88, 0x99 });
                var before = doc.ReadBytes(0, 10);
                var pattern = ByteTools.ParseHex("AB CD EF");
                var fill = new BinaryDocument.FillOperation(doc, 1, 8, pattern);
                pattern[0] = 0;
                Check(fill.Step(1) && fill.HasChanges && fill.Step(1), "First mismatch completes a fill once");
                var expected = ByteTools.ParseHex("FE AB CD EF AB CD EF AB CD FF");
                Equal(expected, doc);
                Check(doc.Undo() == 1 && doc.Dirty, "One undo keeps the preceding edit");
                Equal(before, doc);
                Check(doc.Redo() == 9, "Redo returns the end of the fill");
                Equal(expected, doc);

                doc.Replace(2, 1, new byte[] { 0x42, 0x43 });
                Equal(ByteTools.ParseHex("FE AB 42 43 EF AB CD EF AB CD FF"), doc);
                doc.Undo();
                Equal(expected, doc);
                var shortFill = new BinaryDocument.FillOperation(doc, 3, 2, ByteTools.ParseHex("10 20 30"));
                Check(shortFill.Step(8) && !doc.CanRedo, "Shorter selection branches history");
                Equal(ByteTools.ParseHex("FE AB CD 10 20 CD EF AB CD FF"), doc);
                doc.Undo();
                Equal(expected, doc);
                doc.Undo();
                Equal(before, doc);
            }
        }

        private static void FillFile()
        {
            string path = Path.GetTempFileName();
            try
            {
                const int count = 1048583;
                var pattern = ByteTools.ParseHex("A1 B2 C3");
                var expected = new byte[count + 2];
                for (int i = 0; i < count; i++)
                    expected[i + 1] = pattern[i % pattern.Length];
                File.WriteAllBytes(path, expected);
                using (var doc = BinaryDocument.Open(path))
                {
                    var pending = new BinaryDocument.FillOperation(doc, 1, count, pattern);
                    Check(!pending.Step(65537) && !doc.Dirty && !doc.CanUndo, "Partial scan leaves no changes");
                    doc.Replace(count, 1, new byte[] { 0 });
                    bool rejected = false;
                    try { pending.Step(1); }
                    catch (InvalidOperationException) { rejected = true; }
                    Check(rejected, "A stale fill cannot overwrite later edits");
                    doc.Undo();
                    var same = new BinaryDocument.FillOperation(doc, 1, count, pattern);
                    while (!same.Step(70001)) { }
                    Check(!same.HasChanges && !doc.Dirty && !doc.CanUndo && doc.CanRedo,
                          "Identical fill preserves saved revision and redo");
                    doc.Redo();
                    var fill = new BinaryDocument.FillOperation(doc, 1, count, pattern);
                    Check(!fill.Step(count - 1) && fill.Step(1) && fill.HasChanges, "Difference in last byte");
                    Equal(expected, doc);
                    doc.Save(path);
                    Check(!doc.Dirty && File.ReadAllBytes(path).SequenceEqual(expected), "Fill survives chunked save");
                    doc.Undo();
                    Check(doc.Dirty && doc.ReadBytes(count, 1)[0] == 0, "Undo across saved fill");
                    doc.Redo();
                    Check(!doc.Dirty, "Redo restores saved fill");
                }
            }
            finally { File.Delete(path); }
        }

        private static void WildcardReplacements()
        {
            bool[] mask;
            byte[] pattern = ByteTools.ParseHexPattern("AB ??", out mask);
            byte[] replacement = { 0xAB, 0xCD };
            var original = new byte[65542];
            foreach (int offset in new[] { 0, 65535, 65537, 65540 })
                Array.Copy(replacement, 0, original, offset, replacement.Length);
            using (var doc = BinaryDocument.Create("wildcards", original, false))
            {
                byte[] edit = { 0xEF, 0xAB, 0x55 };
                doc.Replace(65536, edit.Length, edit);
                doc.Undo();
                var same = new BinaryDocument.ReplaceAllOperation(doc, pattern, replacement, mask);
                while (!same.Step(1024)) { }
                Check(same.Count == 4 && !same.HasChanges && !doc.Dirty && !doc.CanUndo && doc.CanRedo,
                      "Unchanged matches preserve the saved revision and redo");

                doc.Redo();
                var mixed = new BinaryDocument.ReplaceAllOperation(doc, pattern, replacement, mask);
                Check(!mixed.Step(65536) && mixed.Count == 1, "First match is unchanged");
                while (!mixed.Step(1)) { }
                Check(mixed.HasChanges && mixed.Count == 4 && mixed.FirstOffset == 0,
                      "Count all matches including unchanged bytes");
                Equal(original, doc);
                doc.Undo();
                Check(doc.ReadBytes(65536, edit.Length).SequenceEqual(edit), "One undo restores both wildcard bytes");
                doc.Redo();
                Equal(original, doc);
            }
        }
        private static void SaveAndReopen()
        {
            string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "original.bin"), copy = Path.Combine(dir, "copy.bin");
            var original = new byte[1048601];
            new Random(33).NextBytes(original);
            try
            {
                File.WriteAllBytes(path, original);
                using (var doc = BinaryDocument.Open(path))
                {
                    doc.Replace(500, 900000, new byte[] { 0x55, 0xFF });
                    Check(doc.Dirty && File.ReadAllBytes(path).SequenceEqual(original), "Edit touched original");
                    doc.WriteRange(copy, 499, 4);
                    Check(File.ReadAllBytes(copy).SequenceEqual(
                              new byte[] { original[499], 0x55, 0xFF, original[900500] }) &&
                              doc.FilePath == path && doc.Dirty,
                          "Selection export changed document or wrote the wrong range");
                    var changed =
                        original.Take(500).Concat(new byte[] { 0x55, 0xFF }).Concat(original.Skip(900500)).ToArray();
                    doc.Save(path);
                    Check(!doc.Dirty && !doc.ChangedOnDisk(), "Saved revision");
                    using (var disk = BinaryDocument.Open(path)) Equal(changed, disk);
                    doc.Undo();
                    Equal(original, doc);
                    Check(doc.Dirty, "Undo across save");
                    doc.Redo();
                    Check(!doc.Dirty, "Redo to saved revision");
                    doc.Replace(0, 0, new byte[] { 1 });
                    doc.Undo();
                    doc.Undo();
                    doc.Replace(0, 1, new byte[] { 19 });
                    Check(doc.Dirty && !doc.CanRedo, "Branch after undo");
                    doc.Save(copy);
                    Check(!doc.Dirty && File.ReadAllBytes(copy)[0] == 19, "Save as");
                    doc.Replace(doc.Length, 0, new byte[] { 42 });
                    var before = File.ReadAllBytes(copy);
                    bool failed = false;
                    using (var locked = new FileStream(copy, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        try
                        {
                            doc.Save(copy);
                        }
                        catch (IOException)
                        {
                            failed = true;
                        }
                        catch (UnauthorizedAccessException)
                        {
                            failed = true;
                        }
                    }
                    Check(failed && doc.Dirty && before.SequenceEqual(File.ReadAllBytes(copy)),
                          "Failed save damaged original");
                    Check(Directory.GetFiles(dir, "*.tmp").Length == 0, "Leaked temporary file");
                    File.AppendAllText(copy, "test");
                    Check(doc.ChangedOnDisk(), "External change");
                }
            }
            finally
            {
                File.Delete(path);
                File.Delete(copy);
                Directory.Delete(dir);
            }
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(SafeFileHandle file, uint code, IntPtr input, int inputSize,
                                                   IntPtr output, int outputSize, out int bytes, IntPtr overlapped);
        private static void LargeFile()
        {
            string path = Path.GetTempFileName();
            long at = (1L << 32) + 2;
            try
            {
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Write))
                {
                    int count;
                    if (!DeviceIoControl(file.SafeFileHandle, 0x900C4, IntPtr.Zero, 0, IntPtr.Zero, 0, out count,
                                         IntPtr.Zero))
                        throw new IOException("Large-file test requires a sparse-file capable temporary directory.");
                    file.Position = at;
                    file.WriteByte(222);
                    file.WriteByte(173);
                }
                using (var doc = BinaryDocument.Open(path))
                {
                    Check(doc.Length == at + 2 && doc.ReadBytes(at, 2).SequenceEqual(new byte[] { 222, 173 }),
                          "64-bit read");
                    doc.Replace(at, 2, new byte[] { 15 });
                    Check(doc.ReadBytes(at, 1)[0] == 15, "64-bit edit");
                    doc.Undo();
                    Check(doc.ReadBytes(at, 1)[0] == 222, "64-bit undo");
                    Check(!doc.Replace(at - 255, 257, doc.ReadBytes(at - 255, 257)) && doc.CanRedo && !doc.Dirty,
                          "Identical overwrite spanning 4 GiB preserves redo");
                    var search = new PatternSearch(doc, new byte[] { 222, 173 }, at - 4, false);
                    Check(search.Step(16) && search.Result == at, "64-bit search");
                    doc.Replace(3, at - 3, new byte[0]);
                    Equal(new byte[] { 0, 0, 0, 222, 173 }, doc);
                    doc.Undo();
                    Check(doc.Length == at + 2, "Large deletion could not be undone");
                    var fill = new BinaryDocument.FillOperation(doc, 1, at, ByteTools.ParseHex("11 22 33"));
                    Check(fill.Step(1) && doc.Length == at + 2 &&
                          doc.ReadBytes(at - 4, 6).SequenceEqual(ByteTools.ParseHex("22 33 11 22 33 AD")),
                          "Fill spans 4 GiB and preserves the byte after the selection");
                    var same = new BinaryDocument.FillOperation(doc, 2, at - 1, ByteTools.ParseHex("22 33 11"));
                    Check(same.Step(3) && !same.HasChanges, "Unaligned repeat checks only one cycle");
                    doc.Replace(2, at - 5, new byte[] { 0xEE });
                    Equal(ByteTools.ParseHex("00 11 EE 33 11 22 33 AD"), doc);
                    doc.Undo();
                    doc.Undo();
                    Check(!doc.Dirty && doc.ReadBytes(at, 2).SequenceEqual(ByteTools.ParseHex("DE AD")),
                          "Undo large fill restores file-backed bytes");
                    using (var empty = BinaryDocument.Create("empty", new byte[0], false))
                    {
                        var aligned = new AlignedComparison(empty, doc);
                        aligned.ScanBlock();
                        Check(aligned.DisplayLength == at + 2 && aligned.FileOffset(at, true) < 0 &&
                              aligned.FileOffset(at, false) == at && aligned.ReadCells(at, 2, false)[0] == 222,
                              "64-bit aligned gap, addresses and viewport");
                        var comparison = new FileComparison(empty, doc);
                        comparison.ScanBlock();
                        Check(comparison.Complete && comparison.DifferentBytes == at + 2 && comparison.Ranges == 1 &&
                              comparison.RangeStart(0) == 0, "64-bit comparison tail");
                    }
                }
            }
            finally
            {
                File.Delete(path);
            }
        }
        private static long Search(BinaryDocument doc, byte[] value, long pos, bool reverse, int budget)
        {
            var search = new PatternSearch(doc, value, pos, reverse);
            while (!search.Step(budget))
            {
            }
            return search.Result;
        }
        private static void Searches()
        {
            byte[] data = Encoding.ASCII.GetBytes("aaabaaaaab");
            using (var doc = BinaryDocument.Create("test", data, false))
            {
                foreach (var term in new[] { "a", "aa", "aaa", "aaab", "aaaa", "ba", "x", "aaabaaaaab", "aaabaaaaaba" })
                {
                    byte[] bytes = Encoding.ASCII.GetBytes(term);
                    var hits = Enumerable.Range(0, data.Length)
                                   .Where(i => i + bytes.Length <= data.Length &&
                                               data.Skip(i).Take(bytes.Length).SequenceEqual(bytes))
                                   .ToList();
                    for (int pos = -1; pos <= data.Length + 1; pos++)
                    {
                        int next = hits.FindIndex(x => x >= pos), prev = hits.FindLastIndex(x => x <= pos);
                        long f = hits.Count == 0 ? -1 : hits[next < 0 ? 0 : next];
                        long b = hits.Count == 0 ? -1 : hits[prev < 0 ? hits.Count - 1 : prev];
                        Check(Search(doc, bytes, pos, false, 2) == f, "Forward " + term + " " + pos);
                        Check(Search(doc, bytes, pos, true, 2) == b, "Backward " + term + " " + pos);
                    }
                }
            }
            var block = new byte[140000];
            byte[] marker = { 3, 7, 11, 13 };
            Array.Copy(marker, 0, block, 65534, marker.Length);
            using (var doc = BinaryDocument.Create("test", block, false))
            {
                Check(Search(doc, marker, 0, false, 90000) == 65534, "Crossed buffer boundary");
                Check(Search(doc, marker, doc.Length, true, 7) == 65534, "Crossed reverse budget");
            }
        }
        private static void CheckComparison(byte[] a, byte[] b, long count, params long[] starts)
        {
            using (var left = BinaryDocument.Create("left", a, false))
            using (var right = BinaryDocument.Create("right", b, false))
            {
                var diff = new FileComparison(left, right);
                while (!diff.Complete)
                {
                    diff.ScanBlock();
                    if (diff.Ranges > 0)
                        Check(diff.RangeStart(diff.Ranges - 1) == starts[diff.Ranges - 1], "Navigation while scanning");
                }
                Check(diff.Scanned == Math.Max(a.Length, b.Length) && diff.DifferentBytes == count &&
                      diff.Ranges == starts.Length, "Comparison totals");
                for (int i = starts.Length - 1; i >= 0; i--)
                    Check(diff.RangeStart(i) == starts[i], "Difference offset " + i);
            }
        }
        private static void Comparisons()
        {
            CheckComparison(new byte[0], new byte[0], 0);
            CheckComparison(new byte[] { 1, 2 }, new byte[] { 1, 2 }, 0);
            CheckComparison(new byte[] { 1, 2, 3 }, new byte[] { 1 }, 2, 1);
            CheckComparison(new byte[] { 1 }, new byte[] { 2, 3 }, 2, 0);
            CheckComparison(new byte[] { 1, 2, 3 }, new byte[] { 1, 4, 2, 3 }, 3, 1);
            var a = new byte[131075];
            var b = new byte[a.Length + 2];
            foreach (int i in new[] { 0, 17, 65535, 65536, 65537, 65540, 131072 }) b[i] = 1;
            CheckComparison(a, b, 9, 0, 17, 65535, 65540, 131072, a.Length);
            CheckComparison(b, a, 9, 0, 17, 65535, 65540, 131072, a.Length);
            for (int i = 0; i < a.Length; i++) a[i] = (byte)(i % 2);
            using (var left = BinaryDocument.Create("dense", a, false))
            using (var right = BinaryDocument.Create("zeros", new byte[a.Length], false))
            {
                var diff = new FileComparison(left, right);
                while (!diff.Complete) diff.ScanBlock();
                Check(diff.Ranges == a.Length / 2 && diff.DifferentBytes == diff.Ranges, "Alternating differences");
                foreach (long index in new[] { 0L, 1L, 32767L, 32768L, diff.Ranges - 1 })
                    Check(diff.RangeStart(index) == 2 * index + 1, "Dense difference navigation");
            }
        }
        private static void CheckAligned(byte[] left, byte[] right, long changed, params long[] starts)
        {
            using (var a = BinaryDocument.Create("left", left, false))
            using (var b = BinaryDocument.Create("right", right, false))
            {
                var cmp = new AlignedComparison(a, b);
                while (!cmp.Complete) cmp.ScanBlock();
                var l = cmp.ReadCells(0, (int)cmp.DisplayLength, true);
                var r = cmp.ReadCells(0, (int)cmp.DisplayLength, false);
                Check(l.Where(v => v >= 0).Select(v => (byte)v).SequenceEqual(left) &&
                      r.Where(v => v >= 0).Select(v => (byte)v).SequenceEqual(right), "Every file byte is present once");
                Check(cmp.DifferentBytes == changed && cmp.Ranges == starts.Length,
                      "Aligned differences: " + cmp.DifferentBytes + " bytes in " + cmp.Ranges + " ranges");
                for (int i = 0; i < starts.Length; i++)
                    Check(cmp.RangeStart(i) == starts[i], "Aligned range " + i);
                int la = 0, rb = 0;
                for (int i = 0; i < l.Length; i++)
                {
                    Check(cmp.FileOffset(i, true) == (l[i] < 0 ? -1 : la++), "Left file offset");
                    Check(cmp.FileOffset(i, false) == (r[i] < 0 ? -1 : rb++), "Right file offset");
                }
            }
        }

        private static void AlignedPadding()
        {
            foreach (int length in new[] { 4096, 131072 })
            {
                var zeros = new byte[length];
                var edited = (byte[])zeros.Clone();
                for (int i = 64; i < 80; i++) edited[i] = 0xFF;
                CheckAligned(zeros, edited, 16, 64);
                CheckAligned(edited, zeros, 16, 64);

                var inserted = edited.Concat(new byte[16]).ToArray();
                CheckAligned(zeros, inserted, 16, 64);
                CheckAligned(inserted, zeros, 16, 64);
            }

            // A real shift can start in padding and be cancelled by a deletion at the end.
            foreach (int padding in new[] { 16, 65536 })
            {
                var original = new byte[padding].Concat(Enumerable.Range(1, 255).Select(i => (byte)i)).ToArray();
                var shifted = new byte[] { 0xFF, 0xFF }.Concat(original.Take(original.Length - 2)).ToArray();
                CheckAligned(original, shifted, 4, 0, original.Length);
                CheckAligned(shifted, original, 4, 0, original.Length);
            }
        }

        private static void NewBinaryFeatures()
        {
            CheckAligned(new byte[] { 1, 2, 3 }, new byte[] { 1, 4, 2, 3 }, 1, 1);
            CheckAligned(new byte[] { 1, 4, 2, 3 }, new byte[] { 1, 2, 3 }, 1, 1);
            CheckAligned(new byte[0], new byte[] { 1, 2 }, 2, 0);
            var original = new byte[150000];
            new Random(1234).NextBytes(original);
            var extra = Enumerable.Repeat((byte)0xFF, 12000).ToArray();
            var edited = original.Take(65535).Concat(extra).Concat(original.Skip(65535)).ToArray();
            edited[100000] ^= 0x7F;
            CheckAligned(original, edited, extra.Length + 1, 65535, 100000);
            CheckAligned(edited, original, extra.Length + 1, 65535, 100000);
            // Equal final lengths can still have a deletion and insertion at different addresses.
            var shifted = original.Take(20).Concat(extra).Concat(original.Skip(20).Take(80000))
                .Concat(original.Skip(80020 + extra.Length)).ToArray();
            CheckAligned(original, shifted, 2 * extra.Length, 20, 80020 + extra.Length);

            bool[] mask;
            byte[] pattern = ByteTools.ParseHexPattern("49 44 ?? 00", out mask);
            var bytes = new byte[140000];
            byte[] marker = { 0x49, 0x44, 0xFF, 0 };
            Array.Copy(marker, 0, bytes, 65534, 4);
            marker[2] = 0;
            Array.Copy(marker, 0, bytes, 80002, 4);
            using (var doc = BinaryDocument.Create("wildcards", bytes, false))
            {
                foreach (bool reverse in new[] { false, true })
                {
                    var search = new PatternSearch(doc, pattern, reverse ? 66000 : 90000, reverse, mask);
                    while (!search.Step(127)) { }
                    Check(search.Result == 65534, "Wildcard reverse or wrapped search");
                }
                var bulk = new BinaryDocument.ReplaceAllOperation(doc, pattern, new byte[] { 7 }, mask);
                while (!bulk.Step(651)) { }
                Check(bulk.Count == 2 && doc.Length == bytes.Length - 6, "Bulk masked replacement");
                doc.Undo();
                Equal(bytes, doc);
            }
            var longPattern = Enumerable.Range(0, 153).Select(i => (byte)(i * 3)).ToArray();
            var wild = longPattern.Select((v, i) => i % 5 == 0).ToArray();
            var longData = new byte[66000];
            Array.Copy(longPattern, 0, longData, 65513, longPattern.Length);
            for (int i = 0; i < longPattern.Length; i++) if (wild[i]) longData[65513 + i] ^= 0xFF;
            using (var doc = BinaryDocument.Create("multiword", longData, false))
                foreach (bool backward in new[] { false, true })
                {
                    var search = new PatternSearch(doc, longPattern, 0, backward, wild);
                    while (!search.Step(103)) { }
                    Check(search.Result == 65513, "Masked pattern across multiple words and read boundaries");
                }
            using (var doc = BinaryDocument.Create("all", new byte[] { 1, 2, 3, 4, 5 }, false))
            {
                pattern = ByteTools.ParseHexPattern("????", out mask);
                var bulk = new BinaryDocument.ReplaceAllOperation(doc, pattern, new byte[] { 0 }, mask);
                while (!bulk.Step(1)) { }
                Equal(new byte[] { 0, 0, 5 }, doc);
            }
        }

        private static void BulkReplacements()
        {
            var source = new byte[150000];
            byte[] pattern = { 0xAB, 0xCD, 0xEF };
            Array.Copy(pattern, 0, source, 65535, pattern.Length);
            Array.Copy(pattern, 0, source, 149997, pattern.Length);
            using (var doc = BinaryDocument.Create("test", source, false))
            {
                doc.Replace(65536, 1, new byte[] { 0xCC });
                pattern[1] = 0xCC;
                doc.Replace(149998, 1, new byte[] { 0xCC });
                var before = doc.ReadBytes(0, source.Length);
                var deletion = new BinaryDocument.ReplaceAllOperation(doc, pattern, new byte[0]);
                Check(!deletion.Step(65536) && !deletion.Step(4) && deletion.Count == 1, "Staged boundary match");
                Equal(before, doc);
                while (!deletion.Step(16384)) { }
                Check(deletion.Count == 2 && deletion.FirstOffset == 65535, "Both edited patterns found");
                Equal(new byte[source.Length - 6], doc);
                doc.Undo();
                Equal(before, doc);
                var miss = new BinaryDocument.ReplaceAllOperation(doc, new byte[] { 0x77 }, new byte[] { 1 });
                Check(miss.Step(source.Length + 1) && miss.Count == 0 && doc.CanRedo, "No matches preserve redo");
                doc.Redo();
                Equal(new byte[source.Length - 6], doc);

                var stale = new BinaryDocument.ReplaceAllOperation(doc, new byte[] { 0 }, new byte[] { 1 });
                Check(!stale.Step(2048), "Scan still running");
                doc.Replace(0, 1, new byte[] { 2 });
                bool rejected = false;
                try { stale.Step(2048); } catch (InvalidOperationException) { rejected = true; }
                Check(rejected && doc.ReadBytes(0, 2).SequenceEqual(new byte[] { 2, 0 }), "Stale scan discarded");
            }
            using (var dense = BinaryDocument.Create("zeros", new byte[150001], false))
            {
                byte[] patternPair = { 0, 0 }, longer = { 0, 0, 0xA5 };
                var growth = new BinaryDocument.ReplaceAllOperation(dense, patternPair, longer);
                while (!growth.Step(32767)) { }
                var expected = new byte[225001];
                for (int i = 2; i < expected.Length; i += 3) expected[i] = 0xA5;
                Equal(expected, dense);
                Check(growth.Count == 75000 && dense.Dirty, "Non-overlapping matches in original input");
                dense.Undo();
                Check(!dense.Dirty && !dense.CanUndo, "One edit restores the saved revision");
                Equal(new byte[150001], dense);
                dense.Redo();
                Equal(expected, dense);
            }
            string path = Path.GetTempFileName();
            try
            {
                byte[] original = Encoding.ASCII.GetBytes("before foo / foo after");
                File.WriteAllBytes(path, original);
                using (var document = BinaryDocument.Open(path))
                {
                    var operation = new BinaryDocument.ReplaceAllOperation(document, Encoding.ASCII.GetBytes("foo"),
                                                                           Encoding.ASCII.GetBytes("bar!"));
                    while (!operation.Step(3)) { }
                    Check(File.ReadAllBytes(path).SequenceEqual(original), "Replacement remains in memory until save");
                    document.Save(path);
                    Check(File.ReadAllText(path) == "before bar! / bar! after", "Saved replaced file");
                    document.Undo();
                    Equal(original, document);
                    Check(document.Dirty, "Undo across a save marks the document modified");
                    document.Redo();
                    Check(!document.Dirty, "Redo restores the saved revision");
                }
            }
            finally { File.Delete(path); }
        }

        private static void Conversions()
        {
            var region = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("fr-FR", false);
                Check(ByteTools.Size(1536) == "1,5 KiB", "File sizes use regional decimals with IEC units");
            }
            finally { CultureInfo.CurrentCulture = region; }
            byte[] bytes = ByteTools.ParseHex("fF 00\r\n7a");
            Check(ByteTools.Hex(bytes) == "FF 00 7A", "Hex conversion");
            Check(ByteTools.Interpret(bytes, 2, true, 's') == "-256", "Big signed");
            Check(ByteTools.Interpret(bytes, 2, false, 'u') == "255", "Little unsigned");
            Check(ByteTools.Interpret(bytes, 1, false, 's') == "-1", "Signed byte");
            Check(ByteTools.Interpret(new byte[] { 0x3F, 0x80, 0, 0 }, 4, true, 'f') == "1", "Float32");
            Check(ByteTools.Interpret(bytes, 8, true, 'u') == "—", "Incomplete value");
            Check(ByteTools.ParseOffset("0x100000001", false, 1L << 40) == 4294967297L, "Wide offset");
            foreach (var invalid in new[] { "0", "0a gh" })
            {
                bool failed = false;
                try
                {
                    ByteTools.ParseHex(invalid);
                }
                catch (FormatException)
                {
                    failed = true;
                }
                Check(failed, "Invalid hex");
            }
        }
        [DllImport("ole32.dll")]
        private static extern void ReleaseStgMedium(ref ComTypes.STGMEDIUM medium);
        private static void ClipboardPayload()
        {
            byte[] binary = { 0, 0x80, 0xFF };
            var data = BinaryClipboard.CreateData(binary, false);
            Check(data.GetText() == "00 80 FF", "Plain text clipboard output");
            var format = new ComTypes.FORMATETC { cfFormat = (short)DataFormats.GetFormat("0xEdit.Bytes.v1").Id,
                                                  dwAspect = ComTypes.DVASPECT.DVASPECT_CONTENT, lindex = -1,
                                                  tymed = ComTypes.TYMED.TYMED_HGLOBAL };
            ComTypes.STGMEDIUM medium;
            ((ComTypes.IDataObject)data).GetData(ref format, out medium);
            try
            {
                Check(binary.SequenceEqual(BinaryClipboard.ReadHandle(medium.unionmember)),
                      "Native byte clipboard round trip");
            }
            finally
            {
                ReleaseStgMedium(ref medium);
            }
            var ptr = Marshal.AllocHGlobal(8);
            try
            {
                Marshal.WriteInt32(ptr, 1);
                Marshal.WriteByte(ptr, 4, 0xEF);
                Check(BinaryClipboard.ReadPayload(ptr, 8).SequenceEqual(new byte[] { 0xEF }), "Clipboard padding");
                Marshal.WriteInt32(ptr, 5);
                bool invalid = false;
                try
                {
                    BinaryClipboard.ReadPayload(ptr, 8);
                }
                catch (FormatException)
                {
                    invalid = true;
                }
                Check(invalid, "Malformed clipboard length");
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        // Drive the real controls without sending keystrokes to the user's desktop.
        private static object Invoke(object owner, string name, params object[] args)
        {
            return owner.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(owner, args);
        }
        private static T Field<T>(object owner, string name)
        {
            return (T)owner.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(owner);
        }
        private static void Key(MainForm form, Keys keys)
        {
            Invoke(form, "ProcessCmdKey", new Message(), keys);
        }
        private static void EncodedTextSearches(MainForm form)
        {
            Key(form, Keys.Control | Keys.N);
            Key(form, Keys.Control | Keys.F);
            var tab = Field<List<EditorTab>>(form, "tabs").Last();
            var grid = Field<HexView>(form, "grid");
            var format = Field<ComboBox>(form, "findType");
            var query = Field<TextBox>(form, "query");
            var message = Field<Label>(form, "findMessage");

            const string unicode = "é\U0001F600";
            var cases = new[] {
                new { Name = "ASCII", Text = "Ax", Bytes = "41 78" },
                new { Name = "Windows-1252", Text = "€é", Bytes = "80 E9" },
                new { Name = "UTF-8", Text = unicode, Bytes = "C3 A9 F0 9F 98 80" },
                new { Name = "UTF-16 LE", Text = unicode, Bytes = "E9 00 3D D8 00 DE" },
                new { Name = "UTF-16 BE", Text = unicode, Bytes = "00 E9 D8 3D DE 00" },
                new { Name = "UTF-32 LE", Text = unicode, Bytes = "E9 00 00 00 00 F6 01 00" },
                new { Name = "UTF-32 BE", Text = unicode, Bytes = "00 00 00 E9 00 01 F6 00" }
            };
            foreach (var sample in cases)
            {
                // Prefix and separate the two matches so they can start at unaligned offsets.
                byte[] bytes = ByteTools.ParseHex(sample.Bytes);
                grid.SelectRange(0, tab.Document.Length);
                grid.Put(ByteTools.ParseHex("FF " + sample.Bytes + " FF " + sample.Bytes));
                grid.Navigate(0, false);
                format.SelectedIndex = format.FindStringExact(sample.Name);
                Check(format.Text == sample.Name, sample.Name + " is selectable");
                query.Text = sample.Text;
                Key(form, Keys.F3);
                Check(tab.Start == 1 && tab.Selected == bytes.Length, sample.Name + " forward match");
                Key(form, Keys.Shift | Keys.F3);
                Check(tab.Start == bytes.Length + 2 && tab.Selected == bytes.Length, sample.Name + " reverse wrap");
                Key(form, Keys.F3);
                Check(tab.Start == 1 && tab.Selected == bytes.Length, sample.Name + " forward wrap");
                Key(form, Keys.Control | Keys.H);
                var replacement = Field<TextBox>(form, "replacement");
                replacement.Text = sample.Text + sample.Text;
                replacement.Parent.Controls.OfType<Button>().Single(b => b.Text == "Replace all").PerformClick();
                string doubled = sample.Bytes + " " + sample.Bytes;
                Equal(ByteTools.ParseHex("FF " + doubled + " FF " + doubled), tab.Document);
            }

            grid.SelectRange(0, tab.Document.Length);
            grid.Put(new byte[] { 0x3F, 0x3F });
            grid.Navigate(0, false);
            foreach (string name in new[] { "ASCII", "Windows-1252" })
            {
                format.SelectedIndex = format.FindStringExact(name);
                query.Text = name == "ASCII" ? "é" : "\U0001F600";
                Key(form, Keys.F3);
                Check(tab.Selected == 0 && message.Text.Contains(name + " cannot encode"),
                      name + " reports unrepresentable characters");
            }
        }
        private static void TabOverflow(MainForm form, TabStrip strip)
        {
            var tabs = Field<List<EditorTab>>(form, "tabs");
            int height = strip.Height;
            for (int i = 0; i < 12; i++) Key(form, Keys.Control | Keys.N);
            int end = Field<int>(strip, "first");
            Check(end > 0 && strip.Height == height, "Many tabs stay on one row");
            // Button centers from the right edge, before the file list and New buttons.
            int left = 102, right = 74;
            Action<int> click = x => Invoke(strip, "OnMouseDown",
                new MouseEventArgs(MouseButtons.Left, 1, strip.Width - Theme.D(x), strip.Height / 2, 0));
            click(left);
            Check(Field<int>(strip, "first") == end - 1 && Field<int>(form, "active") == tabs.Count - 1,
                  "Left arrow scrolls one tab without changing documents");
            click(right);
            click(right);
            Check(Field<int>(strip, "first") == end, "Right arrow stops at the last tab");
            var grid = Field<HexView>(form, "grid");
            Action<int> wheel = delta => Invoke(strip, "OnMouseWheel",
                new MouseEventArgs(MouseButtons.None, 0, Theme.D(35), strip.Height / 2, delta));
            wheel(60);
            Check(Field<int>(strip, "first") == end, "Partial wheel movement waits for a full notch");
            wheel(60);
            wheel(240);
            Check(Field<int>(strip, "first") == end - 3 && Field<int>(form, "active") == tabs.Count - 1,
                  "Wheel up scrolls earlier tabs without switching files");
            wheel(-120);
            Check(Field<int>(strip, "first") == end - 2, "Wheel down scrolls one tab to the right");
            Func<Control, bool> focusedWheel = underPointer =>
            {
                var point = underPointer.PointToScreen(new Point(10, 10));
                var message = Message.Create(grid.Handle, 0x020A, new IntPtr(-120 << 16),
                                             new IntPtr((point.Y << 16) | (point.X & 0xFFFF)));
                return ((IMessageFilter)form).PreFilterMessage(ref message);
            };
            Check(!focusedWheel(grid) && Field<int>(strip, "first") == end - 2, "Editor wheel stays with the editor");
            Check(focusedWheel(strip) && Field<int>(strip, "first") == end - 1, "Tabs scroll even when the editor receives the wheel");
            wheel(2400);
            Check(Field<int>(strip, "first") == 0, "Wheel stops at the first tab");
            wheel(-2400);
            Check(Field<int>(strip, "first") == end, "Wheel stops at the last tab");
            var size = form.Size;
            form.Width = form.MinimumSize.Width;
            Application.DoEvents();
            Check(Field<int>(strip, "first") > end && strip.Height == height, "Narrowing the window keeps the last tab visible");
            form.Size = size;
            Application.DoEvents();
            Key(form, Keys.Control | Keys.Tab);
            Check(Field<int>(strip, "first") == 0, "Switching documents reveals the first tab");
            click(left);
            Check(Field<int>(strip, "first") == 0, "Left arrow stops at the first tab");
            click(right);
            grid.Navigate(0, false);
            var tabClick = new MouseEventArgs(MouseButtons.Left, 1, Theme.D(35), strip.Height / 2, 0);
            Invoke(strip, "OnMouseDown", tabClick);
            Invoke(strip, "OnMouseUp", tabClick);
            Check(Field<int>(form, "active") == 1, "Clicking a scrolled tab activates the displayed document");
            Case("Drag tabs, keep the current edit, cancel and scroll past the edge",
                () => DragTabs(form, strip, tabs, tabs.Count - end));
            string directory = Path.GetDirectoryName(Preferences.Store.FileName);
            string other = Directory.CreateDirectory(Path.Combine(directory, "other")).FullName;
            string a = Path.Combine(directory, "A&B.bin"), b = Path.Combine(other, "A&B.bin");
            foreach (string file in new[] { a, b })
            {
                File.WriteAllBytes(file, new byte[0]);
                Invoke(form, "Add", BinaryDocument.Open(file));
            }
            using (var menu = (ContextMenuStrip)Invoke(strip, "CreateOpenFilesMenu"))
            {
                var entries = menu.Items.OfType<ToolStripMenuItem>().ToArray();
                Check(menu.ShowItemToolTips && entries.Length == tabs.Count && string.IsNullOrEmpty(entries[0].ToolTipText),
                      "File list enables tooltips and leaves untitled tabs without a path");
                var duplicates = entries.Where(item => item.Text == "A&&B.bin").ToArray();
                Check(duplicates.Length == 2 && duplicates.All(item => !item.AutoToolTip) &&
                      duplicates[0].ToolTipText == a && duplicates[1].ToolTipText == b && duplicates[1].Checked,
                      "Identical filenames have distinct full path tooltips");
                duplicates[0].PerformClick();
                Check(tabs[Field<int>(form, "active")].Document.FilePath == a, "File list selects the intended path");
            }
            while (tabs.Count > 1) Invoke(form, "CloseTab", tabs.Count - 1);
            wheel(-120);
            Check(Field<int>(strip, "first") == 0, "Closing files resets tab scroll when all fit");
        }

        private static void DragTabs(MainForm form, TabStrip strip, List<EditorTab> tabs, int visible)
        {
            Invoke(form, "Activate", 0);
            var grid = Field<HexView>(form, "grid");
            var selected = tabs[0];
            grid.Put(new byte[] { 1, 2, 3 });
            grid.SelectRange(1, 2);
            int y = strip.Height / 2;
            Func<int, int> x = i => Theme.D(4) + i * Theme.D(152);
            Action<string, int, int> mouse = (name, px, py) => Invoke(strip, name,
                new MouseEventArgs(MouseButtons.Left, 1, px, py, 0));
            Action<int, int> drag = (from, gap) =>
            {
                mouse("OnMouseDown", x(from) + Theme.D(36), y);
                mouse("OnMouseMove", x(gap), y);
                mouse("OnMouseUp", x(gap), y);
            };
            drag(0, 3);
            Check(tabs[2] == selected && Field<int>(form, "active") == 2 && selected.Selected == 1 &&
                  selected.Document.Dirty, "Moving the active tab retains its document and selection");
            var other = tabs[0];
            drag(0, 3);
            Check(tabs[2] == other && tabs[1] == selected && Field<int>(form, "active") == 1,
                  "Dragging a background tab preserves the active document");
            drag(1, 0);
            Check(tabs[0] == selected && Field<int>(form, "active") == 0, "Drag back to the first position");
            Key(form, Keys.Control | Keys.Z);
            Check(!selected.Document.Dirty && selected.Document.Length == 0, "Undo still edits the moved document");
            var order = tabs.ToArray();
            mouse("OnMouseDown", x(0) + Theme.D(36), y);
            mouse("OnMouseMove", x(3), y);
            Key(form, Keys.Escape);
            mouse("OnMouseUp", x(3), y);
            mouse("OnMouseDown", x(0) + Theme.D(36), y);
            mouse("OnMouseMove", x(3), y);
            mouse("OnMouseUp", x(3), y + strip.Height);
            Check(order.SequenceEqual(tabs) && !strip.Capture, "Escape and dropping outside cancel a drag");
            mouse("OnMouseDown", x(0) + Theme.D(36), y);
            mouse("OnMouseMove", x(2), y);
            strip.Capture = false;
            mouse("OnMouseUp", x(2), y);
            Check(order.SequenceEqual(tabs), "Losing capture cancels the reorder");
            mouse("OnMouseDown", x(0) + Theme.D(36), y);
            mouse("OnMouseMove", x(visible) - 4, y);
            var limit = System.Diagnostics.Stopwatch.StartNew();
            while (Field<int>(strip, "first") == 0 && limit.ElapsedMilliseconds < 2000)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(5);
            }
            mouse("OnMouseUp", x(visible) - 4, y);
            Check(tabs.IndexOf(selected) >= visible, "Holding at the edge scrolls to previously hidden tabs");
            using (var menu = (ContextMenuStrip)Invoke(strip, "CreateOpenFilesMenu"))
                Check(menu.Items.Cast<ToolStripMenuItem>().Select(item => item.Text).SequenceEqual(tabs.Select(t => t.Document.Name)),
                      "File list follows the new order");
            int position = Field<int>(strip, "first");
            var closing = tabs[position];
            mouse("OnMouseDown", x(1) - Theme.D(15), y);
            mouse("OnMouseUp", x(1) - Theme.D(15), y);
            Check(!tabs.Contains(closing) && tabs[Field<int>(form, "active")] == selected,
                  "Close button still closes only the displayed tab");
        }

        private static void Desktop(string[] args)
        {
            string path = Assembly.GetExecutingAssembly().Location;
            using (var fromPath = new MainForm(new[] { path }))
                Check(Field<List<EditorTab>>(fromPath, "tabs").Single().Document.FilePath == path, "Startup file path");

            using (var form = new MainForm(new string[0]))
            {
                form.ShowInTaskbar = false;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-10000, -10000);
                form.Size = new Size(Theme.D(1240), Theme.D(832));
                form.Show();
                Application.DoEvents();
                var grid = Field<HexView>(form, "grid");
                var tabs = Field<List<EditorTab>>(form, "tabs");
                var commands = Field<Dictionary<string, ToolStripMenuItem>>(form, "commands");
                var strip = Field<TabStrip>(form, "strip");
                var status = Field<Panel>(form, "status");
                Check(tabs.Count == 0 && form.Text == "0xEdit" && !grid.Visible, "Empty startup workspace");
                Check(strip.Top == form.MainMenuStrip.Parent.Bottom, "Document tabs directly below menu");
                Check(commands["new"].Enabled && commands["open"].Enabled && commands["compare"].Enabled &&
                      !commands["save"].Enabled && !commands["find"].Enabled && !commands["fill"].Enabled,
                      "Empty workspace commands");
                commands["DOS Blue"].PerformClick();
                Check(Theme.Paper.ToArgb() == Color.FromArgb(0, 0, 170).ToArgb() &&
                      Theme.Selection.ToArgb() == Color.FromArgb(255, 255, 85).ToArgb(), "DOS Blue palette");
                commands["Sepia"].PerformClick();
                Check(Preferences.LoadTheme() == "Sepia", "Named theme persistence");
                commands["light"].PerformClick();
                string[] destinations = null;
                bool showsVersion = false;
                form.BeginInvoke((MethodInvoker)delegate {
                    var about = Application.OpenForms.OfType<AboutDialog>().Single();
                    var version = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(AboutDialog).Assembly.Location).ProductVersion;
                    showsVersion = about.Controls.OfType<Label>().Any(label => label.Text == "0xEdit " + version);
                    destinations = about.Controls.OfType<LinkLabel>().Select(link => (string)link.Links[0].LinkData).ToArray();
                    about.Close();
                });
                commands["about"].PerformClick();
                Check(showsVersion, "About shows the executable's product version");
                Check(destinations != null && destinations.SequenceEqual(new[] { "https://www.0xedit.com", "mailto:info@0xedit.com" }),
                      "About website and email destinations");
                Key(form, Keys.Control | Keys.N);
                Check(tabs.Count == 1 && tabs[0].Document.Length == 0 && grid.Visible && commands["save"].Enabled,
                      "New file from empty workspace");
                var recent = ((ToolStripMenuItem)form.MainMenuStrip.Items[0]).DropDownItems
                    .OfType<ToolStripMenuItem>().Single(m => m.Text == "Recent files");
                Invoke(form, "PopulateRecent", recent);
                Check(recent.DropDownItems.OfType<ToolStripMenuItem>().Any(item => item.Text == path), "Successful opens enter history");
                recent.DropDownItems[0].PerformClick();
                Invoke(form, "PopulateRecent", recent);
                recent.DropDownItems[0].PerformClick();
                Check(tabs.Count == 2 && tabs[1].Document.FilePath == path, "Recent file reuses its open tab");
                recent.DropDownItems[recent.DropDownItems.Count - 1].PerformClick();
                Check(!Preferences.RecentFiles().Any(), "Clear recent history");
                Invoke(form, "CloseTab", 1);
                var addTab = new MouseEventArgs(MouseButtons.Left, 1, strip.Width - Theme.D(17), strip.Height / 2, 0);
                Invoke(strip, "OnMouseDown", addTab);
                Check(tabs.Count == 2, "New tab at the right edge");
                Key(form, Keys.Control | Keys.W);
                Case("Single-row tabs, arrow and wheel scrolling, and open file paths", () => TabOverflow(form, strip));
                commands["example"].PerformClick();
                Invoke(form, "CloseTab", 0);
                var tab = tabs[0];
                Check(tab.Document.IsExample &&
                          tab.Document.ReadBytes(0, 4).SequenceEqual(new byte[] { 137, 80, 78, 71 }),
                      "Explicitly opened example");
                var inspector = Field<Inspector>(form, "inspector");
                inspector.Controls.OfType<PaneCloseButton>().Single().PerformClick();
                Check(!inspector.Visible && !commands["inspector"].Checked, "Close inspector from its header");
                commands["inspector"].PerformClick();
                Check(inspector.Visible && commands["inspector"].Checked, "Reopen inspector from View");
                commands["mode"].PerformClick();
                Check(commands["mode"].Checked && status.AccessibleDescription.EndsWith("HEX · Insert"), "Insert mode from Edit menu");
                commands["mode"].PerformClick();
                Check(!commands["mode"].Checked && status.AccessibleDescription.EndsWith("HEX · Overwrite"), "Overwrite mode from Edit menu");
                if (args.Length > 1) CaptureWindow(form, args[1]);
                if (args.Length > 3) CaptureComparison(form, tab, args[3]);
                commands["dark"].PerformClick();
                Check(commands["dark"].Checked && Preferences.LoadTheme() == "Dark" && grid.BackColor == Theme.Paper &&
                      ReferenceEquals(tab, tabs[0]), "Switch theme with a document open");
                if (args.Length > 2) CaptureWindow(form, args[2]);
                commands["light"].PerformClick();
                Key(form, Keys.Control | Keys.F);
                Field<TextBox>(form, "query").Text = "50 4E 47";
                Key(form, Keys.F3);
                Check(tab.Start == 1 && tab.Selected == 3, "Search from UI");
                foreach (var locale in UiLocale.All.OrderBy(l => l == UiLocale.Reference))
                {
                    string tag = locale.Tag;
                    form.ChangeLanguage(locale);
                    Application.DoEvents();
                    Check(Ui.Language.Tag == tag && Preferences.LoadLanguage() == tag &&
                          commands["save"].Text.Replace("&", "").StartsWith(Ui.Text["File.Save"]) &&
                          commands["guide"].Text == new UserGuide(locale).Title &&
                          form.MainMenuStrip.RightToLeft == (locale.RightToLeft ? RightToLeft.Yes : RightToLeft.No),
                          "Language applies to the open window " + tag);
                    Check(tabs.Single() == tab && tab.Start == 1 && tab.Selected == 3 &&
                          Field<TextBox>(form, "query").Text == "50 4E 47", "Language preserves the selection and search");
                    using (var about = new AboutDialog(form.Icon))
                    using (var offset = new OffsetDialog(tab.Start, tab.Document.Length, tab.Selected))
                    using (var fill = new FillDialog(tab))
                    {
                        foreach (Form dialog in new Form[] { about, offset, fill })
                        {
                            int edge = 0;
                            foreach (var action in dialog.Controls.OfType<Button>().OrderBy(button => button.Left))
                            {
                                Check(action.Left >= edge && action.Right <= dialog.ClientSize.Width &&
                                      action.Width >= Theme.CaptionWidth(action.Text, action.Font) + Theme.D(12),
                                      "Dialog buttons fit " + tag + " " + dialog.Text);
                                edge = action.Right;
                            }
                        }
                    }
                }
                using (var dialog = new HashDialog(tab))
                {
                    dialog.ShowInTaskbar = false;
                    dialog.StartPosition = FormStartPosition.Manual;
                    dialog.Location = form.Location;
                    dialog.Show(form);
                    var digest = dialog.Controls.OfType<TextBox>().Single();
                    var limit = System.Diagnostics.Stopwatch.StartNew();
                    while (digest.Text.Length != 64 && limit.ElapsedMilliseconds < 2000)
                    {
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(5);
                    }
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                        Check(digest.Text == BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes("PNG")))
                                                 .Replace("-", "")
                                                 .ToLowerInvariant(),
                              "Selection SHA-256");
                }
                using (var dialog = new OffsetDialog(1, tab.Document.Length, 3))
                {
                    ((Button)dialog.AcceptButton).CreateControl();
                    dialog.ShowInTaskbar = false;
                    dialog.StartPosition = FormStartPosition.Manual;
                    dialog.Location = form.Location;
                    dialog.Show(form);
                    ((Button)dialog.AcceptButton).PerformClick();
                    Check(dialog.Offset == 1 && dialog.Count == 3 && dialog.DialogResult == DialogResult.OK,
                          "Block dialog");
                }
                Key(form, Keys.Escape);
                Key(form, Keys.Control | Keys.N);
                var fresh = tabs[1];
                Invoke(grid, "OnKeyPress", new KeyPressEventArgs('A'));
                Invoke(grid, "OnKeyPress", new KeyPressEventArgs('B'));
                Equal(new byte[] { 0xAB }, fresh.Document);
                Check(status.AccessibleName == "Modified" && status.AccessibleDescription.EndsWith("HEX · Overwrite"), "Edited file status");
                Key(form, Keys.Control | Keys.Z);
                Equal(new byte[0], fresh.Document);
                Check(status.AccessibleName == "New file", "Undo restores new file status");
                Key(form, Keys.Control | Keys.Y);
                Equal(new byte[] { 0xAB }, fresh.Document);
                Invoke(grid, "OnKeyDown", new KeyEventArgs(Keys.Back));
                Equal(new byte[0], fresh.Document);
                Invoke(grid, "OnKeyDown", new KeyEventArgs(Keys.Tab));
                Check(status.AccessibleDescription.EndsWith("ASCII · Overwrite"), "Status follows input pane");
                Invoke(grid, "OnKeyPress", new KeyPressEventArgs('a'));
                Invoke(grid, "OnKeyPress", new KeyPressEventArgs('b'));
                Invoke(grid, "OnKeyDown", new KeyEventArgs(Keys.Home));
                Invoke(grid, "OnKeyDown", new KeyEventArgs(Keys.Insert));
                Check(commands["mode"].Checked && status.AccessibleDescription.EndsWith("ASCII · Insert"), "Status follows Insert key");
                Invoke(grid, "OnKeyPress", new KeyPressEventArgs('c'));
                Equal(Encoding.ASCII.GetBytes("cab"), fresh.Document);
                Key(form, Keys.Control | Keys.Tab);
                Check(form.Text.Contains("aurora.png") && status.AccessibleDescription.EndsWith("HEX · Overwrite"), "Status follows active tab");
                var columns = Field<ComboBox>(form, "columns");
                Check(columns.Parent == Field<Panel>(form, "viewHeader"), "Row width selector in Hex view header");
                columns.SelectedIndex = 2;
                Check(tab.Columns == 32, "Row width");
                form.Size = new Size(Theme.D(790), Theme.D(540));
                Application.DoEvents();
                Check(!Field<Inspector>(form, "inspector").Visible && grid.Width > 0, "Compact layout");
                var horizontal = grid.Controls.OfType<HScrollBar>().Single();
                grid.Navigate(31, false);
                Invoke(grid, "OnKeyDown", new KeyEventArgs(Keys.Tab));
                int asciiScroll = horizontal.Value;
                Check(tab.Ascii && asciiScroll > 0, "Far-right ASCII byte scrolls into view");
                Key(form, Keys.Control | Keys.Tab);
                Check(horizontal.Value == 0, "Other tab keeps its own horizontal position");
                Key(form, Keys.Control | Keys.Shift | Keys.Tab);
                Check(tab.Caret == 31 && horizontal.Value == asciiScroll, "Returning to a wide tab keeps the active byte in view");
                horizontal.Value = asciiScroll / 2;
                Key(form, Keys.Control | Keys.Tab);
                Key(form, Keys.Control | Keys.Tab);
                Check(horizontal.Value == asciiScroll / 2, "Tab switches preserve manual horizontal scrolling");
                Case("All seven search encodings, byte order, wraparound, and unrepresentable text",
                     () => EncodedTextSearches(form));
                Case("Replace controls, selection, encodings, deletion, validation, and cancellation",
                     () => ReplaceFromBar(form));
                Case("Compare dialog, pink highlights in both panes, navigation, and file lifetime",
                     () => CompareFromEditor(form));
                Case("Fill shortcut, preview, validation, selection, cancellation, and undo",
                     () => FillFromEditor(form));
            }
        }

        private static void FillFromEditor(MainForm form)
        {
            var bytes = new byte[2 * 1024 * 1024 + 1];
            bytes[bytes.Length - 1] = 0xFF;
            var doc = BinaryDocument.Create("fill.bin", bytes, false);
            Invoke(form, "Add", doc);
            var tab = Field<List<EditorTab>>(form, "tabs").Last();
            var grid = Field<HexView>(form, "grid");
            var commands = Field<Dictionary<string, ToolStripMenuItem>>(form, "commands");
            Check(!commands["fill"].Enabled, "Fill needs a selection");
            grid.SelectRange(6, 1);
            grid.ToggleInsert();
            Check(commands["fill"].Enabled, "Fill available for reversed selection");
            bool valid = false;
            form.BeginInvoke((MethodInvoker)delegate {
                var dialog = Application.OpenForms.OfType<FillDialog>().Single();
                var field = dialog.Controls.OfType<TextBox>().Single();
                var fill = (Button)dialog.AcceptButton;
                valid = field.Text == "00" && fill.Enabled;
                foreach (string invalid in new[] { " ", "F", "??", "GG" })
                {
                    field.Text = invalid;
                    valid &= !fill.Enabled;
                }
                field.Text = "ab cd";
                valid &= fill.Enabled && dialog.Controls.OfType<Label>().Any(l => l.Text.Contains("AB CD AB CD AB"));
                if (valid) fill.PerformClick();
                else dialog.Close();
            });
            Key(form, Keys.Control | Keys.Shift | Keys.F);
            Check(valid && doc.Dirty && tab.Insert && tab.Anchor == 6 && tab.Caret == 1 &&
                  doc.ReadBytes(0, 7).SequenceEqual(ByteTools.ParseHex("00 AB CD AB CD AB 00")) &&
                  doc.Length == bytes.Length, "Fill preview and fixed-length edit in insert mode");
            Check(commands["undo"].Enabled && Field<byte[]>(Field<Inspector>(form, "inspector"), "current")[0] == 0xAB,
                  "Fill updates undo and the inspector");
            Key(form, Keys.Control | Keys.Z);
            Check(!doc.Dirty && doc.CanRedo && !commands["fill"].Enabled, "Undo fill");
            Equal(bytes, doc);

            grid.SelectRange(0, doc.Length);
            bool pending = false;
            form.BeginInvoke((MethodInvoker)delegate {
                var dialog = Application.OpenForms.OfType<FillDialog>().Single();
                ((Button)dialog.AcceptButton).PerformClick();
                pending = Field<Timer>(dialog, "timer").Enabled;
                ((Button)dialog.CancelButton).PerformClick();
            });
            commands["fill"].PerformClick();
            Check(pending && !doc.Dirty && doc.CanRedo && tab.Selected == doc.Length, "Cancel pending fill");
            Equal(bytes, doc);
            form.BeginInvoke((MethodInvoker)delegate {
                var dialog = Application.OpenForms.OfType<FillDialog>().Single();
                ((Button)dialog.AcceptButton).PerformClick();
            });
            grid.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Fill selection…").PerformClick();
            Check(doc.Dirty && !doc.CanRedo && doc.ReadBytes(doc.Length - 1, 1)[0] == 0,
                  "Context menu fill completes on a later tick");
        }

        private static void CaptureWindow(Form form, string path)
        {
            using (var shot = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
            using (var g = Graphics.FromImage(shot))
            {
                g.Clear(form.BackColor);
                foreach (Control control in form.Controls.Cast<Control>().Where(c => c.Visible))
                    using (var bitmap = new Bitmap(control.Width, control.Height))
                    {
                        control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                        g.DrawImageUnscaled(bitmap, control.Location);
                    }
                shot.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        private static void CaptureComparison(Form owner, EditorTab original, string path, Size? size = null)
        {
            var bytes = original.Document.ReadBytes(0, (int)original.Document.Length);
            // Same-length edits to the bundled PNG's title and description, including their CRCs.
            ByteTools.ParseHex("74 75 6D 6E 80 9D F0 74").CopyTo(bytes, 0x31);
            Encoding.ASCII.GetBytes("glacial valley.").CopyTo(bytes, 0x7d);
            ByteTools.ParseHex("1D 66 D5 70").CopyTo(bytes, 0x8c);
            using (var revised = BinaryDocument.Create("aurora-revised.png", bytes, false))
            using (var dialog = new CompareDialog(new[] { original, new EditorTab(revised) }, 0))
            {
                dialog.StartPosition = FormStartPosition.Manual;
                dialog.Location = owner.Location;
                dialog.ClientSize = size ?? new Size(Theme.D(1200), Theme.D(490));
                dialog.Show(owner);
                Invoke(dialog, "Scan");
                if (size.HasValue)
                {
                    var comparison = Field<FileComparison>(dialog, "comparison");
                    while (!comparison.Complete) Invoke(dialog, "Scan");
                    Check(comparison.DifferentBytes > 0, "Example must have differences");
                    Application.DoEvents();
                }
                CaptureWindow(dialog, path);
            }
        }
        private static int PinkBands(ComparisonGrid view)
        {
            using (var image = new Bitmap(view.Width, view.Height))
            {
                view.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                int runs = 0;
                bool pink = false;
                for (int x = 0; x < image.Width; x++)
                {
                    bool next = image.GetPixel(x, Theme.D(33) + 2).ToArgb() == ComparisonGrid.Pink.ToArgb();
                    if (next && !pink) runs++;
                    pink = next;
                }
                return runs;
            }
        }
        private static void CompareFromEditor(MainForm form)
        {
            byte[] bytes = Enumerable.Range(0, 3072).Select(i => (byte)i).ToArray();
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllBytes(path, bytes);
                using (var empty = new CompareDialog(new List<EditorTab>(), -1))
                {
                    empty.StartPosition = FormStartPosition.Manual;
                    empty.Location = form.Location;
                    empty.Show(form);
                    var left = Field<ComboBox>(empty, "left");
                    var right = Field<ComboBox>(empty, "right");
                    Invoke(empty, "OpenPath", left, path);
                    Check(right.SelectedIndex == -1 && Field<FileComparison>(empty, "comparison") == null,
                          "A single input waits for the other file");
                    Invoke(empty, "OpenPath", right, path);
                    Check(Field<Label>(empty, "summary").Text.Contains("identical"), "Browse from an empty workspace");
                }
                var doc = BinaryDocument.Create("edited.bin", bytes, false);
                Invoke(form, "Add", doc);
                var editor = Field<HexView>(form, "grid");
                editor.SelectRange(1, 3);
                editor.Put(new byte[] { 0x58, 0x59 });
                editor.SelectRange(66, 67);
                editor.Put(new byte[] { 0xAA });
                editor.SelectRange(3071, 3072);
                editor.Delete(false);
                long originalCaret = Field<List<EditorTab>>(form, "tabs").Last().Caret;

                Exception failure = null;
                bool opened = false;
                form.BeginInvoke((MethodInvoker)delegate {
                    var dialog = Application.OpenForms.OfType<CompareDialog>().Single();
                    opened = true;
                    try
                    {
                        dialog.Location = form.Location;
                        var right = Field<ComboBox>(dialog, "right");
                        Invoke(dialog, "OpenPath", right, path);
                        var diff = Field<FileComparison>(dialog, "comparison");
                        while (!diff.Complete) Invoke(dialog, "Scan");
                        var view = Field<ComparisonGrid>(dialog, "grid");
                        Check(diff.Left == doc && diff.Complete && diff.DifferentBytes == 4 && diff.Ranges == 3,
                              "Compared unsaved edits to a disk file");
                        Check(view.HighlightOffset == 1 && PinkBands(view) == 4, "Pink marks hex and ASCII on both sides");
                        Field<Button>(dialog, "next").PerformClick();
                        Check(view.HighlightOffset == 66, "Next difference button");
                        Invoke(dialog, "ProcessCmdKey", new Message(), Keys.F7);
                        Check(view.HighlightOffset == 3071 && Field<Label>(dialog, "detail").Text.Contains("--"),
                              "Navigate to a byte present on only one side");
                        Invoke(dialog, "ProcessCmdKey", new Message(), Keys.F7);
                        Check(view.HighlightOffset == 1, "Forward wrap");
                        Invoke(dialog, "ProcessCmdKey", new Message(), Keys.Shift | Keys.F7);
                        Check(view.HighlightOffset == 3071, "Backward wrap");
                        right.SelectedIndex = Field<ComboBox>(dialog, "left").SelectedIndex;
                        Check(Field<Label>(dialog, "summary").Text.Contains("identical") && PinkBands(view) == 0,
                              "Changing the input clears the previous highlights");
                    }
                    catch (Exception ex) { failure = ex; }
                    finally { dialog.Close(); }
                });
                Key(form, Keys.Control | Keys.Shift | Keys.C);
                Check(opened, "Comparison shortcut opens the dialog");
                if (failure != null) throw new Exception("Comparison dialog", failure);
                Check(doc.Dirty && Field<List<EditorTab>>(form, "tabs").Last().Caret == originalCaret &&
                      doc.ReadBytes(1, 2).SequenceEqual(new byte[] { 0x58, 0x59 }), "Editor state preserved");
                using (var reopened = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                    Check(reopened.Length == bytes.Length, "Comparison file handle released");
            }
            finally { File.Delete(path); }
        }
        private static void ReplaceFromBar(MainForm form)
        {
            Key(form, Keys.Control | Keys.N);
            var tab = Field<List<EditorTab>>(form, "tabs").Last();
            var grid = Field<HexView>(form, "grid");
            grid.Put(ByteTools.ParseHex("80 3F 80"));
            grid.Navigate(2, false);
            Key(form, Keys.Control | Keys.H);
            var query = Field<TextBox>(form, "query");
            var replacement = Field<TextBox>(form, "replacement");
            var format = Field<ComboBox>(form, "findType");
            var message = Field<Label>(form, "findMessage");
            var buttons = replacement.Parent.Controls.OfType<Button>();
            var one = buttons.Single(b => b.Text == "Replace");
            var all = buttons.Single(b => b.Text == "Replace all");
            Check(replacement.Visible && one.Visible && all.Visible, "Ctrl+H opens replace controls");

            format.SelectedIndex = format.FindStringExact("Windows-1252");
            query.Text = "€";
            replacement.Text = "éé";
            Key(form, Keys.F3);
            Check(tab.Start == 2 && tab.Selected == 1, "Selected match before Replace");
            one.PerformClick();
            Equal(ByteTools.ParseHex("80 3F E9 E9"), tab.Document);
            Check(tab.Caret == 4 && tab.Selected == 0, "Caret follows replacement");
            one.PerformClick();
            Equal(ByteTools.ParseHex("E9 E9 3F E9 E9"), tab.Document);
            grid.Focus();
            Key(form, Keys.Control | Keys.Z);
            Equal(ByteTools.ParseHex("80 3F E9 E9"), tab.Document);
            replacement.Text = "\U0001F600";
            all.PerformClick();
            Check(message.Text.Contains("replacement") && message.Text.Contains("cannot encode") && tab.Document.CanRedo,
                  "Invalid encoded replacement preserves history");

            format.SelectedIndex = format.FindStringExact("Hex bytes");
            query.Text = "E9";
            replacement.Text = "F";
            all.PerformClick();
            Check(message.Text.Contains("Invalid replacement") && tab.Document.CanRedo, "Invalid hex replacement");
            replacement.Text = "e9";
            all.PerformClick();
            Check(tab.Document.CanRedo && message.Text.Contains("identical"), "Identical bytes preserve history");
            query.Text = "3F ??";
            replacement.Text = "3F E9";
            all.PerformClick();
            Check(tab.Document.CanRedo && message.Text.Contains("already"), "Identical wildcard replacements preserve redo");
            one.PerformClick();
            Check(tab.Document.CanRedo && tab.Caret == 3 && message.Text.Contains("already"),
                  "Replace advances past an unchanged wildcard match without editing");
            query.Text = "E9";
            replacement.Clear();
            all.PerformClick();
            Equal(ByteTools.ParseHex("80 3F"), tab.Document);
            Check(message.Text.Contains("2 matches"), "Replacement count");
            Key(form, Keys.Control | Keys.Z);
            Equal(ByteTools.ParseHex("80 3F E9 E9"), tab.Document);
            query.Clear();
            all.PerformClick();
            Check(tab.Document.CanRedo && message.Text == "Enter a search value.", "Empty search preserves history");

            grid.SelectRange(0, tab.Document.Length);
            grid.Put(new byte[300000]);
            query.Text = "00"; replacement.Text = "FF";
            all.PerformClick();
            Check(message.Text.Contains("Esc"), "Long scan pending");
            var timer = Field<Timer>(form, "searchTimer");
            using (var modal = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = form.Location })
            {
                bool paused = false;
                modal.Shown += delegate { paused = !timer.Enabled; modal.Close(); };
                modal.ShowDialog(form);
                Check(paused && timer.Enabled, "Pending replacement pauses while a modal dialog is open");
            }
            Key(form, Keys.Escape);
            Invoke(form, "SearchTick");
            Equal(new byte[300000], tab.Document);
            Check(!replacement.Visible, "Escape cancels the scan");

            Key(form, Keys.Control | Keys.H);
            all.PerformClick();
            var timeout = System.Diagnostics.Stopwatch.StartNew();
            while (timer.Enabled && timeout.ElapsedMilliseconds < 3000)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(5);
            }
            Check(!timer.Enabled && tab.Document.ReadBytes(0, 300000).All(b => b == 0xFF),
                  "Replace All finishes on a later timer tick");
            grid.Focus();
            Key(form, Keys.Control | Keys.Z);
            Equal(new byte[300000], tab.Document);
        }
    }
}
