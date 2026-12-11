using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using SpineConverter;

namespace AssetStudio.Spine
{
    public static class SpineDataConverter
    {
        public static SpineDataConversion ConvertToV43(byte[] skeletonData, IEnumerable<byte[]> atlasData)
        {
            return ConvertToVersion(skeletonData, atlasData, "4.3", Format.Json, true);
        }

        public static SpineDataConversion ConvertToVersion(byte[] skeletonData, IEnumerable<byte[]> atlasData,
            string targetVersion, Format targetFormat, bool namespaceAtlasPages = false)
        {
            var skeleton = Converter.Convert(skeletonData, targetVersion, targetFormat);
            var atlases = new List<byte[]>();
            var lossCount = skeleton.LossCount;
            var maxImpact = skeleton.MaxImpact;

            var atlasIndex = 0;
            foreach (var sourceAtlas in atlasData ?? Array.Empty<byte[]>())
            {
                var atlasBytes = namespaceAtlasPages ? NamespaceAtlasPages(sourceAtlas, atlasIndex) : sourceAtlas;
                atlasIndex++;
                var atlas = Converter.Convert(atlasBytes, targetVersion, Format.Atlas);
                atlases.Add(atlas.Data);
                lossCount += atlas.LossCount;
                if (atlas.MaxImpact > maxImpact)
                    maxImpact = atlas.MaxImpact;
            }

            return new SpineDataConversion(skeleton.Data, atlases, lossCount, maxImpact);
        }

        public static byte[] NamespaceAtlasPages(byte[] atlasData, int atlasIndex)
        {
            if (!SpineAtlas.TryParse(atlasData, out var atlas))
                return atlasData;

            var pageNames = atlas.Pages.GroupBy(page => page.Name, StringComparer.Ordinal)
                .ToDictionary(group => group.Key,
                group => $"{group.Key}@AssetStudioAtlas{atlasIndex}", StringComparer.Ordinal);
            var text = Encoding.UTF8.GetString(atlasData).TrimStart('\uFEFF');
            var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (var index = 0; index < lines.Length; index++)
            {
                if (pageNames.TryGetValue(lines[index].Trim(), out var namespaced) && !char.IsWhiteSpace(lines[index][0]))
                    lines[index] = namespaced;
            }
            return Encoding.UTF8.GetBytes(string.Join("\n", lines));
        }

        public static IReadOnlyList<int> SelectMatchingAtlasIndexes(byte[] skeletonData, string targetVersion,
            IReadOnlyList<(string Name, byte[] Data)> atlasData)
        {
            var skeletonJson = Converter.Convert(skeletonData, targetVersion, Format.Json).Data;
            using var document = JsonDocument.Parse(skeletonJson);
            var attachmentNames = new HashSet<string>(StringComparer.Ordinal);
            if (document.RootElement.TryGetProperty("skins", out var skins) && skins.ValueKind == JsonValueKind.Array)
            {
                foreach (var skin in skins.EnumerateArray())
                {
                    if (!skin.TryGetProperty("attachments", out var slots) || slots.ValueKind != JsonValueKind.Object)
                        continue;
                    foreach (var slot in slots.EnumerateObject())
                    {
                        if (slot.Value.ValueKind != JsonValueKind.Object)
                            continue;
                        foreach (var attachment in slot.Value.EnumerateObject())
                        {
                            var name = attachment.Value.ValueKind == JsonValueKind.Object &&
                                attachment.Value.TryGetProperty("path", out var path) && path.ValueKind == JsonValueKind.String
                                ? path.GetString()
                                : attachment.Name;
                            if (!string.IsNullOrEmpty(name))
                                attachmentNames.Add(name);
                        }
                    }
                }
            }

            return atlasData.Select((item, index) =>
                {
                    if (!SpineAtlas.TryParse(item.Data, out var atlas))
                        return (Index: index, Overlap: 0);
                    return (Index: index, Overlap: atlas.Pages.SelectMany(page => page.Regions).Distinct(StringComparer.Ordinal)
                        .Count(attachmentNames.Contains));
                })
                .GroupBy(item => GetAtlasFileName(atlasData[item.Index].Name), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.OrderByDescending(item => item.Overlap).First())
                .Where(item => item.Overlap > 0)
                .Select(item => item.Index)
                .ToArray();
        }

        private static string GetAtlasFileName(string name)
        {
            return System.IO.Path.GetFileName(name);
        }
    }

    public sealed class SpineDataConversion
    {
        public byte[] SkeletonData { get; }
        public IReadOnlyList<byte[]> AtlasData { get; }
        public int LossCount { get; }
        public string MaxImpact { get; }

        internal SpineDataConversion(byte[] skeletonData, IReadOnlyList<byte[]> atlasData, int lossCount, Impact maxImpact)
        {
            SkeletonData = skeletonData;
            AtlasData = atlasData;
            LossCount = lossCount;
            MaxImpact = maxImpact.ToString();
        }
    }
}
