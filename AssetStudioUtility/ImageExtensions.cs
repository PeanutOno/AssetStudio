using SkiaSharp;
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace AssetStudio
{
    public static class ImageExtensions
    {
        public static void WriteToStream(this SKBitmap image, Stream stream, ImageFormat imageFormat)
        {
            switch (imageFormat)
            {
                case ImageFormat.Jpeg:
                    Encode(image, stream, SKEncodedImageFormat.Jpeg, 75);
                    break;
                case ImageFormat.Png:
                    Encode(image, stream, SKEncodedImageFormat.Png, 100);
                    break;
                case ImageFormat.Bmp:
                    WriteBmp(image, stream);
                    break;
                case ImageFormat.Tga:
                    WriteTga(image, stream);
                    break;
            }
        }

        public static MemoryStream ConvertToStream(this SKBitmap image, ImageFormat imageFormat)
        {
            var stream = new MemoryStream();
            image.WriteToStream(stream, imageFormat);
            return stream;
        }

        public static byte[] ConvertToBytes(this SKBitmap image)
        {
            if (image == null)
            {
                return null;
            }
            var width = image.Width;
            var height = image.Height;
            var rowBytes = width * 4;
            var result = new byte[rowBytes * height];
            var pixels = image.GetPixels();
            if (pixels == IntPtr.Zero)
            {
                return null;
            }
            if (image.RowBytes == rowBytes)
            {
                Marshal.Copy(pixels, result, 0, result.Length);
            }
            else
            {
                for (int y = 0; y < height; y++)
                {
                    Marshal.Copy(pixels + y * image.RowBytes, result, y * rowBytes, rowBytes);
                }
            }
            return result;
        }

        private static void Encode(SKBitmap image, Stream stream, SKEncodedImageFormat format, int quality)
        {
            using (var skImage = SKImage.FromBitmap(image))
            using (var data = skImage.Encode(format, quality))
            {
                data.SaveTo(stream);
            }
        }

        // BMP 没有对应的 Skia 编码器，按 32bpp BGRA（BI_BITFIELDS）手写
        private static void WriteBmp(SKBitmap image, Stream stream)
        {
            var width = image.Width;
            var height = image.Height;
            var pixels = image.ConvertToBytes();
            var imageSize = pixels.Length;
            const int headerSize = 14 + 40 + 16;
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            {
                writer.Write((ushort)0x4D42); // "BM"
                writer.Write(headerSize + imageSize);
                writer.Write(0);
                writer.Write(headerSize);
                writer.Write(40); // BITMAPINFOHEADER
                writer.Write(width);
                writer.Write(-height); // 负高度表示自上而下存储
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write(3); // BI_BITFIELDS
                writer.Write(imageSize);
                writer.Write(2835);
                writer.Write(2835);
                writer.Write(0);
                writer.Write(0);
                writer.Write(0x00FF0000);
                writer.Write(0x0000FF00);
                writer.Write(0x000000FF);
                writer.Write(unchecked((int)0xFF000000));
                writer.Write(pixels);
            }
        }

        // TGA 同样没有 Skia 编码器，按 32bpp 未压缩手写
        private static void WriteTga(SKBitmap image, Stream stream)
        {
            var width = image.Width;
            var height = image.Height;
            var pixels = image.ConvertToBytes();
            var header = new byte[18];
            header[2] = 2; // 未压缩真彩色
            header[12] = (byte)width;
            header[13] = (byte)(width >> 8);
            header[14] = (byte)height;
            header[15] = (byte)(height >> 8);
            header[16] = 32;
            header[17] = 0x28; // 原点在左上角，8 位 alpha
            stream.Write(header, 0, header.Length);
            stream.Write(pixels, 0, pixels.Length);
        }
    }
}
