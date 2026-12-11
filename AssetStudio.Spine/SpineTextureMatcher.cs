using System;
using System.Collections.Generic;
using System.Linq;

namespace AssetStudio.Spine
{
    public static class SpineTextureMatcher
    {
        public static int FindBestMatch(int pageWidth, int pageHeight, IReadOnlyList<(int Width, int Height)> candidates)
        {
            if (candidates == null || candidates.Count == 0)
                return -1;

            var exactMatch = Enumerable.Range(0, candidates.Count)
                .FirstOrDefault(index => candidates[index].Width == pageWidth && candidates[index].Height == pageHeight, -1);
            if (exactMatch >= 0)
                return exactMatch;
            if (pageWidth <= 0 || pageHeight <= 0)
                return 0;

            return Enumerable.Range(0, candidates.Count)
                .Where(index => candidates[index].Width > 0 && candidates[index].Height > 0)
                .OrderBy(index => Math.Abs(Math.Log((double)candidates[index].Width / candidates[index].Height /
                    ((double)pageWidth / pageHeight))))
                .ThenBy(index => Math.Abs(Math.Log((double)candidates[index].Width / pageWidth)) +
                    Math.Abs(Math.Log((double)candidates[index].Height / pageHeight)))
                .DefaultIfEmpty(-1)
                .First();
        }
    }
}
