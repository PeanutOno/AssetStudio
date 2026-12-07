using System;

namespace AssetStudio
{
    public class LZ4
    {
        public virtual int Decompress(ReadOnlySpan<byte> compressed, Span<byte> decompressed)
        {
            int compressedPosition = 0;
            int decompressedPosition = 0;

            do
            {
                var (matchLength, literalLength) = GetLiteralToken(compressed, ref compressedPosition);
                literalLength = GetLength(literalLength, compressed, ref compressedPosition);
                compressed.Slice(compressedPosition, literalLength).CopyTo(decompressed.Slice(decompressedPosition));
                compressedPosition += literalLength;
                decompressedPosition += literalLength;

                if (compressedPosition >= compressed.Length)
                {
                    break;
                }

                int backReference = GetChunkEnd(compressed, ref compressedPosition);
                matchLength = GetLength(matchLength, compressed, ref compressedPosition) + 4;
                int matchPosition = decompressedPosition - backReference;

                if (matchLength <= backReference)
                {
                    decompressed.Slice(matchPosition, matchLength).CopyTo(decompressed.Slice(decompressedPosition));
                    decompressedPosition += matchLength;
                }
                else
                {
                    while (matchLength-- > 0)
                    {
                        decompressed[decompressedPosition++] = decompressed[matchPosition++];
                    }
                }
            } while (compressedPosition < compressed.Length && decompressedPosition < decompressed.Length);

            return decompressedPosition;
        }

        protected virtual (int matchLength, int literalLength) GetLiteralToken(ReadOnlySpan<byte> compressed, ref int position) =>
            ((compressed[position] >> 0) & 0xf, (compressed[position++] >> 4) & 0xf);

        protected virtual int GetChunkEnd(ReadOnlySpan<byte> compressed, ref int position) =>
            compressed[position++] << 0 | compressed[position++] << 8;

        protected virtual int GetLength(int length, ReadOnlySpan<byte> compressed, ref int position)
        {
            byte sum;
            if (length == 0xf)
            {
                do
                {
                    length += sum = compressed[position++];
                } while (sum == 0xff);
            }

            return length;
        }
    }
}
