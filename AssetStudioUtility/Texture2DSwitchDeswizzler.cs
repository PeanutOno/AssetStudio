using System;

namespace AssetStudio
{
    internal static class Texture2DSwitchDeswizzler
    {
        private static readonly int[] GobX = { 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1, 0, 0, 1, 1, 2, 2, 3, 3, 2, 2, 3, 3, 2, 2, 3, 3, 2, 2, 3, 3 };
        private static readonly int[] GobY = { 0, 1, 0, 1, 2, 3, 2, 3, 4, 5, 4, 5, 6, 7, 6, 7, 0, 1, 0, 1, 2, 3, 2, 3, 4, 5, 4, 5, 6, 7, 6, 7 };

        public static bool TryUnswizzle(byte[] data, int dataSize, int width, int height, TextureFormat format, byte[] platformBlob, out byte[] result)
        {
            result = data;
            if (platformBlob == null || platformBlob.Length < 12 || width <= 0 || height <= 0 || !TryGetBlockSize(format, out var blockWidth, out var blockHeight))
            {
                return false;
            }

            var gobsPerBlockExponent = BitConverter.ToInt32(platformBlob, 8);
            if (gobsPerBlockExponent < 0 || gobsPerBlockExponent > 5)
            {
                return false;
            }
            var gobsPerBlock = 1 << gobsPerBlockExponent;
            var blockCountX = DivideRoundUp(width, blockWidth);
            var blockCountY = DivideRoundUp(height, blockHeight);
            var paddedWidth = DivideRoundUp(blockCountX, 4) * 4;
            var paddedHeight = DivideRoundUp(blockCountY, 8 * gobsPerBlock) * 8 * gobsPerBlock;
            var requiredSize = (long)paddedWidth * paddedHeight * 16;
            if (requiredSize > dataSize || requiredSize > int.MaxValue)
            {
                return false;
            }

            result = new byte[data.Length];
            var gobCountX = paddedWidth / 4;
            var gobCountY = paddedHeight / 8;
            var sourceOffset = 0;
            for (var y = 0; y < gobCountY / gobsPerBlock; y++)
            {
                for (var x = 0; x < gobCountX; x++)
                {
                    for (var gob = 0; gob < gobsPerBlock; gob++)
                    {
                        for (var block = 0; block < GobX.Length; block++)
                        {
                            var destinationOffset = ((y * gobsPerBlock + gob) * 8 + GobY[block]) * paddedWidth * 16 + (x * 4 + GobX[block]) * 16;
                            Buffer.BlockCopy(data, sourceOffset, result, destinationOffset, 16);
                            sourceOffset += 16;
                        }
                    }
                }
            }
            return true;
        }

        private static bool TryGetBlockSize(TextureFormat format, out int width, out int height)
        {
            width = height = 1;
            switch (format)
            {
                case TextureFormat.Alpha8:
                case TextureFormat.R8: width = 16; return true;
                case TextureFormat.ARGB4444:
                case TextureFormat.RGB565:
                case TextureFormat.R16:
                case TextureFormat.RGBA4444:
                case TextureFormat.RG16: width = 8; return true;
                case TextureFormat.RGBA32:
                case TextureFormat.ARGB32:
                case TextureFormat.BGRA32: width = 4; return true;
                case TextureFormat.DXT1:
                case TextureFormat.BC4: width = 8; height = 4; return true;
                case TextureFormat.DXT5:
                case TextureFormat.BC6H:
                case TextureFormat.BC7:
                case TextureFormat.BC5: width = height = 4; return true;
                case TextureFormat.ASTC_RGB_4x4:
                case TextureFormat.ASTC_RGBA_4x4: width = height = 4; return true;
                case TextureFormat.ASTC_RGB_5x5:
                case TextureFormat.ASTC_RGBA_5x5: width = height = 5; return true;
                case TextureFormat.ASTC_RGB_6x6:
                case TextureFormat.ASTC_RGBA_6x6: width = height = 6; return true;
                case TextureFormat.ASTC_RGB_8x8:
                case TextureFormat.ASTC_RGBA_8x8: width = height = 8; return true;
                case TextureFormat.ASTC_RGB_10x10:
                case TextureFormat.ASTC_RGBA_10x10: width = height = 10; return true;
                case TextureFormat.ASTC_RGB_12x12:
                case TextureFormat.ASTC_RGBA_12x12: width = height = 12; return true;
                default: return false;
            }
        }

        private static int DivideRoundUp(int value, int divisor) => (value + divisor - 1) / divisor;
    }
}
