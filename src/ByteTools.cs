using System;
using System.Globalization;
using System.Text;

namespace ZeroXEdit
{
    internal static class ByteTools
    {
        internal static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        internal static byte[] ParseHex(string text)
        {
            var digits = new StringBuilder();
            foreach (char ch in text)
            {
                if (char.IsWhiteSpace(ch))
                    continue;
                if (!Uri.IsHexDigit(ch))
                    throw new FormatException("Use hexadecimal digits 0–9 and A–F.");
                digits.Append(ch);
            }
            if (digits.Length % 2 != 0)
                throw new FormatException("Enter two hexadecimal digits per byte.");
            var result = new byte[digits.Length / 2];
            for (int i = 0; i < result.Length; i++)
                result[i] = byte.Parse(digits.ToString(2 * i, 2), NumberStyles.HexNumber, Invariant);
            return result;
        }

        internal static byte[] ParseHexPattern(string text, out bool[] wildcard)
        {
            wildcard = null;
            if (text.IndexOf('?') < 0) return ParseHex(text);
            var digits = new StringBuilder();
            foreach (char ch in text) if (!char.IsWhiteSpace(ch)) digits.Append(ch);
            if ((digits.Length & 1) != 0) throw new FormatException("Enter two hex digits or ?? per byte.");
            var bytes = new byte[digits.Length / 2];
            wildcard = new bool[bytes.Length];
            for (int i = 0; i < bytes.Length; i++)
            {
                string pair = digits.ToString(i * 2, 2);
                if (pair == "??") wildcard[i] = true;
                else if (!byte.TryParse(pair, NumberStyles.AllowHexSpecifier, Invariant, out bytes[i]))
                    throw new FormatException("Use two hex digits or ?? for a whole byte.");
            }
            return bytes;
        }

        internal static string Hex(byte[] data)
        {
            return BitConverter.ToString(data).Replace('-', ' ');
        }

        // Start anywhere in a repeating pattern, then double the bytes already copied.
        internal static void CopyPattern(byte[] pattern, long offset, byte[] target, int index, int count)
        {
            if (pattern.Length == 0)
                throw new ArgumentException("Enter at least one hex byte.");
            int phase = (int)(offset % pattern.Length);
            int seed = Math.Min(count, pattern.Length);
            int first = Math.Min(seed, pattern.Length - phase);
            Buffer.BlockCopy(pattern, phase, target, index, first);
            if (first < seed)
                Buffer.BlockCopy(pattern, 0, target, index + first, seed - first);
            for (int filled = seed; filled < count;)
            {
                int take = Math.Min(filled, count - filled);
                Buffer.BlockCopy(target, index, target, index + filled, take);
                filled += take;
            }
        }

        internal static string Bits(byte value)
        {
            string bits = Convert.ToString(value, 2).PadLeft(8, '0');
            return bits.Substring(0, 4) + " " + bits.Substring(4);
        }
        internal static string Size(long length)
        {
            string[] units = { "B", "KiB", "MiB", "GiB", "TiB", "PiB", "EiB" };
            double size = length;
            int unit = 0;
            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }
            return size.ToString("0.##", Invariant) + " " + units[unit];
        }
        internal static long ParseOffset(string text, bool hex, long length)
        {
            text = text.Trim();
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                hex = true;
                text = text.Substring(2);
            }
            long offset;
            if (!long.TryParse(text, hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, Invariant, out offset) ||
                offset < 0 || offset > length)
                throw new FormatException("Enter an offset from 0 to " +
                                          (hex ? "0x" + length.ToString("X") : length.ToString(Invariant)) + ".");
            return offset;
        }

        internal static string Interpret(byte[] data, int width, bool bigEndian, char type)
        {
            if (data.Length < width)
                return "—";
            var bytes = new byte[width];
            Array.Copy(data, bytes, width);
            if (bigEndian == BitConverter.IsLittleEndian)
                Array.Reverse(bytes);
            if (type == 'f')
                return width == 4 ? BitConverter.ToSingle(bytes, 0).ToString("G9", Invariant)
                                  : BitConverter.ToDouble(bytes, 0).ToString("G17", Invariant);
            if (type == 'u')
            {
                ulong value = width == 1   ? bytes[0]
                              : width == 2 ? BitConverter.ToUInt16(bytes, 0)
                              : width == 4 ? BitConverter.ToUInt32(bytes, 0)
                                           : BitConverter.ToUInt64(bytes, 0);
                return value.ToString(Invariant);
            }
            long signed = width == 1   ? unchecked((sbyte)bytes[0])
                          : width == 2 ? BitConverter.ToInt16(bytes, 0)
                          : width == 4 ? BitConverter.ToInt32(bytes, 0)
                                       : BitConverter.ToInt64(bytes, 0);
            return signed.ToString(Invariant);
        }
    }

    // Shift-And keeps a bit for every pattern prefix that matches the bytes seen so far.
    // Several prefixes can remain viable after a wildcard, including across chunk boundaries.
    internal sealed class MaskedMatcher
    {
        private readonly ulong[] any, state;
        private readonly ulong[][] literal = new ulong[256][];
        private readonly ulong finalBit;
        internal int WordCount { get { return state.Length; } }

        internal MaskedMatcher(byte[] pattern, bool[] mask, bool reverse)
        {
            if (mask.Length != pattern.Length) throw new ArgumentException("Invalid wildcard mask.");
            any = new ulong[(pattern.Length - 1) / 64 + 1];
            state = new ulong[any.Length];
            finalBit = 1UL << ((pattern.Length - 1) % 64);
            for (int i = 0; i < pattern.Length; i++)
            {
                int source = reverse ? pattern.Length - 1 - i : i;
                ulong bit = 1UL << (i % 64);
                if (mask[source]) any[i / 64] |= bit;
                else
                {
                    byte value = pattern[source];
                    if (literal[value] == null) literal[value] = new ulong[any.Length];
                    literal[value][i / 64] |= bit;
                }
            }
        }

        internal bool Advance(byte value)
        {
            ulong carry = 1;
            ulong[] bits = literal[value];
            for (int i = 0; i < state.Length; i++)
            {
                ulong old = state[i];
                state[i] = ((old << 1) | carry) & (any[i] | (bits == null ? 0 : bits[i]));
                carry = old >> 63;
            }
            return (state[state.Length - 1] & finalBit) != 0;
        }

        internal void Reset() { Array.Clear(state, 0, state.Length); }
    }

    // Scan bounded chunks on each UI tick. Exact patterns use KMP.
    internal sealed class PatternSearch
    {
        private readonly BinaryDocument document;
        private readonly byte[] pattern, buffer = new byte[65536];
        private readonly int[] prefix;
        private readonly MaskedMatcher masked;
        private readonly bool backward;
        private readonly long secondLow, secondHigh;
        private long cursor, remaining;
        private int matched;
        private bool second;
        internal long Result { get; private set; }

        internal PatternSearch(BinaryDocument document, byte[] bytes, long start, bool backward, bool[] wildcard = null)
        {
            if (bytes.Length == 0)
                throw new ArgumentException("Enter a search value.");
            this.document = document;
            this.backward = backward;
            pattern = (byte[])bytes.Clone();
            if (wildcard != null)
                masked = new MaskedMatcher(pattern, wildcard, backward);
            else
            {
                if (backward) Array.Reverse(pattern);
                prefix = new int[pattern.Length];
                for (int i = 1, n = 0; i < pattern.Length; i++)
                {
                    while (n > 0 && pattern[i] != pattern[n]) n = prefix[n - 1];
                    if (pattern[i] == pattern[n]) n++;
                    prefix[i] = n;
                }
            }
            Result = -1;
            long last = document.Length - bytes.Length;
            if (backward)
            {
                long split = Math.Max(-1, Math.Min(start, last));
                SetRange(0, split);
                secondLow = split + 1;
                secondHigh = last;
            }
            else
            {
                long split = Math.Max(0, Math.Min(start, last + 1));
                SetRange(split, last);
                secondLow = 0;
                secondHigh = split - 1;
            }
        }
        private void SetRange(long low, long high)
        {
            remaining = high < low ? 0 : high - low + pattern.Length;
            cursor = backward && remaining > 0 ? high + (pattern.Length - 1) : low;
            ResetMatch();
        }

        private void ResetMatch()
        {
            matched = 0;
            if (masked != null) masked.Reset();
        }

        private bool Advance(byte value)
        {
            if (masked != null) return masked.Advance(value);
            while (matched > 0 && pattern[matched] != value) matched = prefix[matched - 1];
            if (pattern[matched] == value) matched++;
            return matched == pattern.Length;
        }
        // With a visitor, continue past each full match and consume its bytes.
        internal bool Step(int budget, Action<long> visitMatch = null)
        {
            while (budget > 0)
            {
                if (remaining == 0)
                {
                    if (second)
                        return true;
                    second = true;
                    SetRange(secondLow, secondHigh);
                    continue;
                }
                int cost = masked == null ? 1 : masked.WordCount;
                int n = (int)Math.Min(Math.Min(buffer.Length, Math.Max(1, budget / cost)), remaining);
                document.Read(backward ? cursor - n + 1 : cursor, buffer, 0, n);
                for (int i = 0; i < n; i++)
                {
                    byte value = buffer[backward ? n - i - 1 : i];
                    if (Advance(value))
                    {
                        Result = backward ? cursor - i : cursor + i - pattern.Length + 1;
                        if (visitMatch == null)
                            return true;
                        visitMatch(Result);
                        ResetMatch();
                    }
                }
                cursor += backward ? -n : n;
                remaining -= n;
                budget -= n * cost;
            }
            return false;
        }
    }
}
