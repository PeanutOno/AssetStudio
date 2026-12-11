using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AssetStudio.Spine
{
    public sealed class SpineAtlas
    {
        public IReadOnlyList<SpineAtlasPage> Pages { get; private set; }

        private SpineAtlas()
        {
        }

        public static bool TryParse(byte[] data, out SpineAtlas atlas)
        {
            atlas = null;
            if (data == null || data.Length == 0)
                return false;

            var lines = Encoding.UTF8.GetString(data).TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var pages = new List<SpineAtlasPage>();
            SpineAtlasPage page = null;
            var previousWasBlank = true;
            var hasPageMetadata = false;
            foreach (var rawLine in lines)
            {
                if (string.IsNullOrWhiteSpace(rawLine))
                {
                    previousWasBlank = true;
                    continue;
                }

                var isIndented = char.IsWhiteSpace(rawLine[0]);
                var line = rawLine.Trim();
                if (IsPageMetadata(line))
                {
                    hasPageMetadata = true;
                    if (page != null && !isIndented && line.StartsWith("size:", StringComparison.OrdinalIgnoreCase))
                    {
                        var dimensions = line.Substring(line.IndexOf(':') + 1).Split(',');
                        if (dimensions.Length == 2 &&
                            int.TryParse(dimensions[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var width) &&
                            int.TryParse(dimensions[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var height))
                            page.SetSize(width, height);
                    }
                }
                else if (!isIndented && (page == null || previousWasBlank))
                {
                    page = new SpineAtlasPage(line);
                    pages.Add(page);
                }
                else if (!isIndented && page != null)
                {
                    page.AddRegion(line);
                }
                previousWasBlank = false;
            }

            if (pages.Count == 0 || !hasPageMetadata || pages.Any(page => string.IsNullOrWhiteSpace(page.Name)))
                return false;

            atlas = new SpineAtlas { Pages = pages };
            return true;
        }

        private static bool IsPageMetadata(string line)
        {
            return line.StartsWith("size:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("format:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("filter:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("repeat:", StringComparison.OrdinalIgnoreCase) ||
                line.StartsWith("pma:", StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class SpineAtlasPage
    {
        private readonly List<string> regions = new List<string>();

        public string Name { get; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public IReadOnlyList<string> Regions => regions;

        internal SpineAtlasPage(string name)
        {
            Name = name;
        }

        internal void AddRegion(string name)
        {
            regions.Add(name);
        }

        internal void SetSize(int width, int height)
        {
            Width = width;
            Height = height;
        }
    }
}
