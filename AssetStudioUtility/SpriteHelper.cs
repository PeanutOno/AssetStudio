using SkiaSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace AssetStudio
{
    public static class SpriteHelper
    {
        public static SKBitmap GetImage(this Sprite m_Sprite, bool keepSpriteSize = true)
        {
            if (m_Sprite.m_SpriteAtlas != null && m_Sprite.m_SpriteAtlas.TryGet(out var m_SpriteAtlas))
            {
                if (m_SpriteAtlas.m_RenderDataMap.TryGetValue(m_Sprite.m_RenderDataKey, out var spriteAtlasData) && spriteAtlasData.texture.TryGet(out var m_Texture2D))
                {
                    return CutImage(m_Sprite, m_Texture2D, spriteAtlasData.alphaTexture, spriteAtlasData.textureRect, spriteAtlasData.textureRectOffset, spriteAtlasData.downscaleMultiplier, spriteAtlasData.settingsRaw, keepSpriteSize);
                }
            }
            else
            {
                if (m_Sprite.m_RD.texture.TryGet(out var m_Texture2D))
                {
                    return CutImage(m_Sprite, m_Texture2D, m_Sprite.m_RD.alphaTexture, m_Sprite.m_RD.textureRect, m_Sprite.m_RD.textureRectOffset, m_Sprite.m_RD.downscaleMultiplier, m_Sprite.m_RD.settingsRaw, keepSpriteSize);
                }
            }
            return null;
        }

        private static SKBitmap CutImage(Sprite m_Sprite, Texture2D m_Texture2D, PPtr<Texture2D> alphaTexturePtr, Rectf textureRect, Vector2 textureRectOffset, float downscaleMultiplier, SpriteSettings settingsRaw, bool keepSpriteSize)
        {
            using (var originalImage = m_Texture2D.ConvertToImage(false))
            {
                if (originalImage == null)
                {
                    return null;
                }
                SKBitmap source = originalImage;
                SKBitmap resizedImage = null;
                try
                {
                    if (downscaleMultiplier > 0f && downscaleMultiplier != 1f)
                    {
                        var width = (int)(m_Texture2D.m_Width / downscaleMultiplier);
                        var height = (int)(m_Texture2D.m_Height / downscaleMultiplier);
                        resizedImage = Resize(originalImage, width, height);
                        source = resizedImage;
                    }
                    var rectX = Math.Max(0, (int)Math.Floor(textureRect.x));
                    var rectY = Math.Max(0, (int)Math.Floor(textureRect.y));
                    var rectRight = Math.Min((int)Math.Ceiling(textureRect.x + textureRect.width), source.Width);
                    var rectBottom = Math.Min((int)Math.Ceiling(textureRect.y + textureRect.height), source.Height);
                    var rect = new SKRectI(rectX, rectY, rectRight, rectBottom);
                    var spriteImage = Crop(source, rect);
                    if (spriteImage == null)
                    {
                        return null;
                    }
                    if (settingsRaw.packed == 1)
                    {
                        //RotateAndFlip
                        var rotated = ApplyRotation(spriteImage, settingsRaw.packingRotation);
                        if (!ReferenceEquals(rotated, spriteImage))
                        {
                            spriteImage.Dispose();
                            spriteImage = rotated;
                        }
                    }

                    if (alphaTexturePtr != null && alphaTexturePtr.TryGet(out var alphaTexture))
                    {
                        using (var alphaImage = alphaTexture.ConvertToImage(false))
                        {
                            using (var alphaCrop = alphaImage == null ? null : Crop(alphaImage, rect))
                            {
                                if (alphaCrop != null && alphaCrop.Width == spriteImage.Width && alphaCrop.Height == spriteImage.Height)
                                {
                                    ApplyAlpha(spriteImage, alphaCrop);
                                }
                            }
                        }
                    }

                    //Tight
                    if (settingsRaw.packingMode == SpritePackingMode.Tight)
                    {
                        try
                        {
                            var triangles = GetTriangles(m_Sprite.m_RD);
                            using (var path = new SKPath())
                            {
                                foreach (var triangle in triangles)
                                {
                                    path.MoveTo(triangle[0].X, triangle[0].Y);
                                    path.LineTo(triangle[1].X, triangle[1].Y);
                                    path.LineTo(triangle[2].X, triangle[2].Y);
                                    path.Close();
                                }
                                var matrix = Matrix3x2.CreateScale(m_Sprite.m_PixelsToUnits);
                                matrix *= Matrix3x2.CreateTranslation(m_Sprite.m_Rect.width * m_Sprite.m_Pivot.X - textureRectOffset.X, m_Sprite.m_Rect.height * m_Sprite.m_Pivot.Y - textureRectOffset.Y);
                                path.Transform(new SKMatrix(matrix.M11, matrix.M21, matrix.M31, matrix.M12, matrix.M22, matrix.M32, 0, 0, 1));
                                using (var canvas = new SKCanvas(spriteImage))
                                using (var paint = new SKPaint { Color = SKColors.White, IsAntialias = false, BlendMode = SKBlendMode.DstIn })
                                {
                                    canvas.DrawPath(path, paint);
                                }
                            }
                            var tightImage = FlipVertical(spriteImage);
                            return keepSpriteSize ? RestoreSpriteSize(m_Sprite, tightImage, textureRectOffset) : tightImage;
                        }
                        catch
                        {
                            // ignored
                        }
                    }

                    //Rectangle
                    var croppedImage = FlipVertical(spriteImage);
                    return keepSpriteSize ? RestoreSpriteSize(m_Sprite, croppedImage, textureRectOffset) : croppedImage;
                }
                finally
                {
                    resizedImage?.Dispose();
                }
            }
        }

        private static void ApplyAlpha(SKBitmap image, SKBitmap alphaImage)
        {
            var imagePixels = image.Pixels;
            var alphaPixels = alphaImage.Pixels;
            for (var i = 0; i < imagePixels.Length; i++)
            {
                var color = imagePixels[i];
                imagePixels[i] = new SKColor(color.Red, color.Green, color.Blue, alphaPixels[i].Red);
            }
            image.Pixels = imagePixels;
        }

        private static SKBitmap RestoreSpriteSize(Sprite sprite, SKBitmap image, Vector2 textureRectOffset)
        {
            var width = (int)Math.Round(sprite.m_Rect.width);
            var height = (int)Math.Round(sprite.m_Rect.height);
            var result = CreateBitmap(width, height);
            if (result == null)
            {
                image.Dispose();
                return null;
            }
            using (var canvas = new SKCanvas(result))
            {
                var x = (int)Math.Round(textureRectOffset.X);
                var y = height - (int)Math.Round(textureRectOffset.Y) - image.Height;
                canvas.DrawBitmap(image, x, y);
            }
            image.Dispose();
            return result;
        }

        private static SKBitmap CreateBitmap(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return null;
            }
            return new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        }

        private static SKBitmap Crop(SKBitmap source, SKRectI rect)
        {
            if (rect.Width <= 0 || rect.Height <= 0 || rect.Right > source.Width || rect.Bottom > source.Height)
            {
                return null;
            }
            using (var subset = new SKBitmap())
            {
                if (!source.ExtractSubset(subset, rect))
                {
                    return null;
                }
                return subset.Copy(SKColorType.Bgra8888);
            }
        }

        private static SKBitmap Resize(SKBitmap source, int width, int height)
        {
            var result = CreateBitmap(width, height);
            if (result == null)
            {
                return null;
            }
            using (var canvas = new SKCanvas(result))
            {
                canvas.DrawBitmap(source, new SKRect(0, 0, width, height));
            }
            return result;
        }

        private static SKBitmap ApplyRotation(SKBitmap image, SpritePackingRotation rotation)
        {
            var width = image.Width;
            var height = image.Height;
            switch (rotation)
            {
                case SpritePackingRotation.FlipHorizontal:
                    return Transform(image, new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1), width, height);
                case SpritePackingRotation.FlipVertical:
                    return Transform(image, new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1), width, height);
                case SpritePackingRotation.Rotate180:
                    return Transform(image, new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1), width, height);
                case SpritePackingRotation.Rotate90:
                    // 与旧实现一致：旋转 270°，宽高互换
                    return Transform(image, new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1), height, width);
            }
            return image;
        }

        private static SKBitmap Transform(SKBitmap source, SKMatrix matrix, int width, int height)
        {
            var result = CreateBitmap(width, height);
            if (result == null)
            {
                return source;
            }
            using (var canvas = new SKCanvas(result))
            {
                canvas.SetMatrix(matrix);
                canvas.DrawBitmap(source, 0, 0);
            }
            return result;
        }

        private static SKBitmap FlipVertical(SKBitmap image)
        {
            var flipped = Transform(image, new SKMatrix(1, 0, 0, 0, -1, image.Height, 0, 0, 1), image.Width, image.Height);
            if (!ReferenceEquals(flipped, image))
            {
                image.Dispose();
            }
            return flipped;
        }

        private static Vector2[][] GetTriangles(SpriteRenderData m_RD)
        {
            if (m_RD.vertices != null) //5.6 down
            {
                var vertices = m_RD.vertices.Select(x => (Vector2)x.pos).ToArray();
                var triangleCount = m_RD.indices.Length / 3;
                var triangles = new Vector2[triangleCount][];
                for (int i = 0; i < triangleCount; i++)
                {
                    var first = m_RD.indices[i * 3];
                    var second = m_RD.indices[i * 3 + 1];
                    var third = m_RD.indices[i * 3 + 2];
                    var triangle = new[] { vertices[first], vertices[second], vertices[third] };
                    triangles[i] = triangle;
                }
                return triangles;
            }
            else //5.6 and up
            {
                var triangles = new List<Vector2[]>();
                var m_VertexData = m_RD.m_VertexData;
                var m_Channel = m_VertexData.m_Channels[0]; //kShaderChannelVertex
                var m_Stream = m_VertexData.m_Streams[m_Channel.stream];
                using (var vertexReader = new BinaryReader(new MemoryStream(m_VertexData.m_DataSize)))
                {
                    using (var indexReader = new BinaryReader(new MemoryStream(m_RD.m_IndexBuffer)))
                    {
                        foreach (var subMesh in m_RD.m_SubMeshes)
                        {
                            vertexReader.BaseStream.Position = m_Stream.offset + subMesh.firstVertex * m_Stream.stride + m_Channel.offset;

                            var vertices = new Vector2[subMesh.vertexCount];
                            for (int v = 0; v < subMesh.vertexCount; v++)
                            {
                                vertices[v] = vertexReader.ReadVector3();
                                vertexReader.BaseStream.Position += m_Stream.stride - 12;
                            }

                            indexReader.BaseStream.Position = subMesh.firstByte;

                            var triangleCount = subMesh.indexCount / 3u;
                            for (int i = 0; i < triangleCount; i++)
                            {
                                var first = indexReader.ReadUInt16() - subMesh.firstVertex;
                                var second = indexReader.ReadUInt16() - subMesh.firstVertex;
                                var third = indexReader.ReadUInt16() - subMesh.firstVertex;
                                var triangle = new[] { vertices[first], vertices[second], vertices[third] };
                                triangles.Add(triangle);
                            }
                        }
                    }
                }
                return triangles.ToArray();
            }
        }
    }
}
