using SkiaSharp;
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace AssetStudio
{
    public static class Texture2DExtensions
    {
        public static SKBitmap ConvertToImage(this Texture2D m_Texture2D, bool flip)
        {
            var converter = new Texture2DConverter(m_Texture2D);
            var width = m_Texture2D.m_Width;
            var height = m_Texture2D.m_Height;
            var rowBytes = width * 4;
            var buff = BigArrayPool<byte>.Shared.Rent(rowBytes * height);
            try
            {
                if (converter.DecodeTexture2D(buff))
                {
                    var image = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Unpremul));
                    var pixels = image.GetPixels();
                    for (int y = 0; y < height; y++)
                    {
                        var sourceRow = flip ? height - 1 - y : y;
                        Marshal.Copy(buff, sourceRow * rowBytes, IntPtr.Add(pixels, y * image.RowBytes), rowBytes);
                    }
                    return image;
                }
                return null;
            }
            finally
            {
                BigArrayPool<byte>.Shared.Return(buff);
            }
        }

        public static MemoryStream ConvertToStream(this Texture2D m_Texture2D, ImageFormat imageFormat, bool flip)
        {
            var image = ConvertToImage(m_Texture2D, flip);
            if (image != null)
            {
                using (image)
                {
                    return image.ConvertToStream(imageFormat);
                }
            }
            return null;
        }
    }
}
