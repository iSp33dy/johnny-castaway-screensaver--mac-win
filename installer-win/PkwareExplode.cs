using System;

namespace JohnnyCastawaySetup
{
    public static class PkwareExplode
    {
        private static readonly byte[] LengthCodes = GenerateDecodeTable(PkwareTables.LEN_CODE, PkwareTables.LEN_BITS);
        private static readonly byte[] DistPosCodes = GenerateDecodeTable(PkwareTables.DIST_CODE, PkwareTables.DIST_BITS);
        private static readonly byte[] ChBitsAsc = new byte[0x100];
        private static readonly byte[] Table2C34 = new byte[0x100];
        private static readonly byte[] Table2D34 = new byte[0x100];
        private static readonly byte[] Table2E34 = new byte[0x80];
        private static readonly byte[] Table2EB4 = new byte[0x100];

        static PkwareExplode() { BuildAsciiTables(); }

        private static byte[] GenerateDecodeTable(byte[] startIndexes, byte[] lengthBits)
        {
            var codes = new byte[0x100];
            for (int i = 0; i < lengthBits.Length; i++)
            {
                int step = 1 << lengthBits[i];
                for (int index = startIndexes[i]; index < 0x100; index += step)
                    codes[index] = (byte)i;
            }
            return codes;
        }

        private static void PopulateAsciiTable(byte[] target, int bitLength, int charValue, int bits, int limit)
        {
            int step = 1 << (bitLength - bits);
            for (int idx = PkwareTables.CH_CODE_ASC[charValue] >> bits; idx < limit; idx += step)
                target[idx] = (byte)charValue;
        }

        private static void BuildAsciiTables()
        {
            for (int ch = 0; ch < 0x100; ch++)
            {
                int bitLength = PkwareTables.CH_BITS_ASC[ch];
                if (bitLength <= 8) { PopulateAsciiTable(Table2C34, bitLength, ch, 0, 0x100); ChBitsAsc[ch] = (byte)bitLength; continue; }
                int prefix = PkwareTables.CH_CODE_ASC[ch] & 0xff;
                if (prefix == 0) { PopulateAsciiTable(Table2EB4, bitLength, ch, 8, 0x100); ChBitsAsc[ch] = (byte)(bitLength - 8); continue; }
                Table2C34[prefix] = 0xff;
                if ((prefix & 0x3f) == 0) { PopulateAsciiTable(Table2E34, bitLength, ch, 6, 0x80); ChBitsAsc[ch] = (byte)(bitLength - 6); continue; }
                PopulateAsciiTable(Table2D34, bitLength, ch, 4, 0x100);
                ChBitsAsc[ch] = (byte)(bitLength - 4);
            }
        }

        public static byte[] Explode(byte[] input, int maxOut = 64 * 1024 * 1024)
        {
            if (input.Length < 4) throw new Exception("Truncated PKWARE stream header");
            int compressionType = input[0];
            if (compressionType != 0 && compressionType != 1) throw new Exception("Unsupported PKWARE compression type " + compressionType);
            int dictBits = input[1];
            if (dictBits != 4 && dictBits != 5 && dictBits != 6) throw new Exception("Unsupported PKWARE dictionary size " + dictBits);
            int dictMask = (1 << dictBits) - 1;

            int bitBuffer = input[2];
            int inputPos = 3;
            int extraBits = 0;

            void WasteBits(int numBits)
            {
                if (numBits <= extraBits) { bitBuffer >>= numBits; extraBits -= numBits; return; }
                if (inputPos >= input.Length) throw new Exception("Truncated PKWARE stream");
                int nextByte = input[inputPos++];
                bitBuffer = ((bitBuffer >> extraBits) | (nextByte << 8)) >> (numBits - extraBits);
                extraBits = extraBits + 8 - numBits;
            }

            int DecodeNextSymbol()
            {
                bool isRepetition = (bitBuffer & 1) != 0;
                WasteBits(1);
                if (isRepetition)
                {
                    int lengthCode = LengthCodes[bitBuffer & 0xff];
                    WasteBits(PkwareTables.LEN_BITS[lengthCode]);
                    int extraLenBits = PkwareTables.EX_LEN_BITS[lengthCode];
                    if (extraLenBits != 0)
                    {
                        int extraLen = bitBuffer & ((1 << extraLenBits) - 1);
                        try { WasteBits(extraLenBits); }
                        catch { if (lengthCode + extraLen != 0x10e) throw; }
                        lengthCode = PkwareTables.LEN_BASE[lengthCode] + extraLen;
                    }
                    return lengthCode + 0x100;
                }
                int lowByte = bitBuffer & 0xff;
                if (compressionType == 0) { WasteBits(8); return lowByte; }
                int value;
                if (lowByte > 0)
                {
                    value = Table2C34[lowByte];
                    if (value == 0xff)
                    {
                        if ((bitBuffer & 0x3f) == 0) { WasteBits(6); value = Table2E34[bitBuffer & 0x7f]; }
                        else { WasteBits(4); value = Table2D34[bitBuffer & 0xff]; }
                    }
                }
                else { WasteBits(8); value = Table2EB4[bitBuffer & 0xff]; }
                WasteBits(ChBitsAsc[value]);
                return value;
            }

            int DecodeDistance(int repeatLength)
            {
                int distPosCode = DistPosCodes[bitBuffer & 0xff];
                WasteBits(PkwareTables.DIST_BITS[distPosCode]);
                int distance, bitsToWaste;
                if (repeatLength == 2) { distance = (distPosCode << 2) | (bitBuffer & 0x03); bitsToWaste = 2; }
                else { distance = (distPosCode << dictBits) | (bitBuffer & dictMask); bitsToWaste = dictBits; }
                WasteBits(bitsToWaste);
                return distance + 1;
            }

            var output = new byte[Math.Min(maxOut, Math.Max(256, input.Length * 2))];
            int outLen = 0;
            void Ensure(int required)
            {
                if (required > maxOut) throw new Exception("PKWARE output exceeds limit");
                if (required <= output.Length) return;
                int nextCap = Math.Max(256, output.Length);
                while (nextCap < required) nextCap = Math.Min(maxOut, Math.Max(nextCap * 2, required));
                var next = new byte[nextCap];
                Array.Copy(output, next, outLen);
                output = next;
            }

            for (;;)
            {
                int symbol = DecodeNextSymbol();
                if (symbol == 0x305) break;
                if (symbol < 0x100) { Ensure(outLen + 1); output[outLen++] = (byte)symbol; continue; }
                int repeatLength = symbol - 0xfe;
                int distance = DecodeDistance(repeatLength);
                int start = outLen - distance;
                if (distance <= 0 || start < 0) throw new Exception("Invalid PKWARE back-reference");
                Ensure(outLen + repeatLength);
                for (int i = 0; i < repeatLength; i++) output[outLen + i] = output[start + i];
                outLen += repeatLength;
            }
            var result = new byte[outLen];
            Array.Copy(output, result, outLen);
            return result;
        }
    }
}
