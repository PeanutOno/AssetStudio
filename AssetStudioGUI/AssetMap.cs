using AssetStudio;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using AssetObject = AssetStudio.Object;

namespace AssetStudioGUI
{
    internal sealed class AssetMap
    {
        public int Version { get; set; } = 1;
        public string RootPath { get; set; }
        public List<AssetMapEntry> Assets { get; set; } = new List<AssetMapEntry>();
    }

    internal sealed class AssetMapEntry
    {
        public string SourceRelativePath { get; set; }
        public string IndexRelativePath { get; set; }
        public string SourceAbsolutePath { get; set; }
        public string SerializedFile { get; set; }
        public long PathId { get; set; }
        public string Type { get; set; }
        public string Name { get; set; }
        public uint Size { get; set; }
        public string Sha256 { get; set; }
    }

    internal sealed class AssetMapResult
    {
        public string Status { get; set; }
        public AssetMapEntry Before { get; set; }
        public AssetMapEntry Current { get; set; }
    }

    internal static class AssetMapService
    {
        public static AssetMap Create(IEnumerable<SerializedFile> files)
        {
            var allFiles = files.ToList();
            var paths = allFiles.Select(SourcePath).Where(File.Exists).ToList();
            var root = CommonDirectory(paths);
            var map = new AssetMap { RootPath = root };
            foreach (var file in allFiles)
            {
                var source = SourcePath(file);
                string relative;
                try { relative = Path.GetRelativePath(root, source); }
                catch { relative = source; }
                foreach (var asset in file.Objects)
                {
                    map.Assets.Add(new AssetMapEntry
                    {
                        SourceRelativePath = relative,
                        SourceAbsolutePath = source,
                        SerializedFile = file.fileName,
                        PathId = asset.m_PathID,
                        Type = asset.type.ToString(),
                        Name = asset is NamedObject named ? named.m_Name : string.Empty,
                        Size = asset.byteSize,
                        Sha256 = HashObject(asset)
                    });
                }
            }
            return map;
        }

        public static void Save(AssetMap map, string path)
        {
            var indexDirectory = Path.GetDirectoryName(Path.GetFullPath(path));
            foreach (var entry in map.Assets)
                entry.IndexRelativePath = Path.GetRelativePath(indexDirectory, entry.SourceAbsolutePath);
            File.WriteAllText(path, JsonConvert.SerializeObject(map, Formatting.Indented));
        }

        public static AssetMap Load(string path)
        {
            var map = JsonConvert.DeserializeObject<AssetMap>(File.ReadAllText(path));
            if (map == null || map.Version != 1 || map.Assets == null)
                throw new InvalidDataException("不支持或无效的 AssetMap 文件。");
            var mapDirectory = Path.GetDirectoryName(Path.GetFullPath(path));
            foreach (var entry in map.Assets)
            {
                var besideMap = Path.GetFullPath(Path.Combine(mapDirectory, entry.IndexRelativePath ?? string.Empty));
                var relativeToRoot = Path.GetFullPath(Path.Combine(map.RootPath ?? string.Empty, entry.SourceRelativePath ?? string.Empty));
                if (!string.IsNullOrEmpty(entry.IndexRelativePath) && File.Exists(besideMap)) entry.SourceAbsolutePath = besideMap;
                else if (File.Exists(relativeToRoot)) entry.SourceAbsolutePath = relativeToRoot;
                else if (!string.IsNullOrEmpty(entry.SourceAbsolutePath) && File.Exists(entry.SourceAbsolutePath)) { }
                else entry.SourceAbsolutePath = Path.Combine(mapDirectory, entry.SourceRelativePath ?? string.Empty);
            }
            return map;
        }

        public static List<AssetMapResult> Compare(AssetMap previous, AssetMap current)
        {
            var oldEntries = previous.Assets.ToDictionary(Identity);
            var newEntries = current.Assets.ToDictionary(Identity);
            var results = new List<AssetMapResult>();
            foreach (var old in oldEntries)
            {
                if (!newEntries.TryGetValue(old.Key, out var now)) results.Add(new AssetMapResult { Status = "Missing", Before = old.Value });
                else
                {
                    if (!string.Equals(old.Value.Sha256, now.Sha256, StringComparison.OrdinalIgnoreCase))
                        results.Add(new AssetMapResult { Status = "Changed", Before = old.Value, Current = now });
                    newEntries.Remove(old.Key);
                }
            }
            results.AddRange(newEntries.Values.Select(entry => new AssetMapResult { Status = "Added", Current = entry }));
            return results;
        }

        private static string Identity(AssetMapEntry entry) =>
            (entry.SourceRelativePath ?? entry.SourceAbsolutePath ?? string.Empty).Replace('\\', '/') + "\0" +
            (entry.SerializedFile ?? string.Empty) + "\0" + entry.PathId + "\0" + (entry.Type ?? string.Empty);

        private static string SourcePath(SerializedFile file) => Path.GetFullPath(
            string.IsNullOrEmpty(file.originalPath) ? file.fullName : file.originalPath);

        private static string CommonDirectory(List<string> paths)
        {
            if (paths.Count == 0) return string.Empty;
            var directories = paths.Select(Path.GetDirectoryName).ToArray();
            var common = directories[0];
            foreach (var directory in directories.Skip(1))
            {
                while (!string.IsNullOrEmpty(common) && !IsWithin(common, directory))
                    common = Path.GetDirectoryName(common);
            }
            return common ?? Path.GetPathRoot(directories[0]);
        }

        private static bool IsWithin(string parent, string path)
        {
            var relative = Path.GetRelativePath(parent, path);
            return relative == "." || (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal));
        }

        private static string HashObject(AssetObject asset)
        {
            var stream = asset.reader.BaseStream;
            lock (stream)
            {
                var position = stream.Position;
                try
                {
                    stream.Position = asset.reader.byteStart;
                    using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                    {
                        var buffer = new byte[1024 * 1024];
                        var remaining = (long)asset.byteSize;
                        while (remaining > 0)
                        {
                            var read = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                            if (read == 0) throw new EndOfStreamException("Asset 数据不完整，无法生成可信索引。");
                            hash.AppendData(buffer, 0, read);
                            remaining -= read;
                        }
                        return BitConverter.ToString(hash.GetHashAndReset()).Replace("-", "");
                    }
                }
                finally { stream.Position = position; }
            }
        }
    }
}
