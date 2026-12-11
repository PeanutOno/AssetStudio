namespace AssetStudio.Spine
{
    public static class SpineTextureAlpha
    {
        public static void Apply(byte[] colorPixels, byte[] alphaPixels)
        {
            if (colorPixels == null || alphaPixels == null || colorPixels.Length != alphaPixels.Length || (colorPixels.Length & 3) != 0)
                return;

            for (var pixel = 0; pixel < colorPixels.Length; pixel += 4)
                colorPixels[pixel + 3] = alphaPixels[pixel + 2];
        }
    }
}
