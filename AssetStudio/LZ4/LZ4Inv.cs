using System;

namespace AssetStudio
{
    public class LZ4Inv : LZ4
    {
        public static LZ4Inv Instance => new LZ4Inv();

        protected override (int matchLength, int literalLength) GetLiteralToken(ReadOnlySpan<byte> compressed, ref int position) =>
            ((compressed[position] >> 4) & 0xf, (compressed[position++] >> 0) & 0xf);

        protected override int GetChunkEnd(ReadOnlySpan<byte> compressed, ref int position) =>
            compressed[position++] << 8 | compressed[position++] << 0;
    }
}
