using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace AssetStudio.Spine
{
    public sealed class SpineDocument
    {
        public string Name { get; private set; }
        public string Version { get; private set; }
        public string Format { get; private set; }
        public IReadOnlyList<string> Bones { get; private set; }
        public IReadOnlyList<string> Slots { get; private set; }
        public IReadOnlyList<string> Skins { get; private set; }
        public IReadOnlyList<string> Animations { get; private set; }

        private SpineDocument()
        {
        }

        internal static SpineDocument FromRuntime(string name, string version, string format,
            IEnumerable<string> bones, IEnumerable<string> slots, IEnumerable<string> skins, IEnumerable<string> animations)
        {
            return new SpineDocument
            {
                Name = name ?? string.Empty,
                Version = version ?? "Unknown",
                Format = format,
                Bones = bones.ToArray(),
                Slots = slots.ToArray(),
                Skins = skins.ToArray(),
                Animations = animations.ToArray()
            };
        }

        public static bool IsRuntimeVersionSupported(string version)
        {
            return version != null && version.StartsWith("4.3", StringComparison.Ordinal);
        }

        public static bool TryReadJson(byte[] data, string fallbackName, out SpineDocument document)
        {
            document = null;
            if (data == null || data.Length == 0)
                return false;

            try
            {
                using var json = JsonDocument.Parse(data);
                var root = json.RootElement;
                if (root.ValueKind != JsonValueKind.Object ||
                    !root.TryGetProperty("bones", out var bones) || bones.ValueKind != JsonValueKind.Array)
                    return false;

                var skeleton = root.TryGetProperty("skeleton", out var skeletonElement) && skeletonElement.ValueKind == JsonValueKind.Object
                    ? skeletonElement
                    : default;
                var skins = ReadNames(root, "skins");
                document = new SpineDocument
                {
                    Name = ReadString(skeleton, "name") ?? fallbackName ?? string.Empty,
                    Version = ReadString(skeleton, "spine") ?? "Unknown",
                    Format = "JSON",
                    Bones = ReadNames(bones),
                    Slots = ReadNames(root, "slots"),
                    Skins = skins,
                    Animations = ReadNames(root, "animations")
                };
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        public static bool TryRead(byte[] data, string fallbackName, out SpineDocument document)
        {
            if (TryReadJson(data, fallbackName, out document))
                return true;

            document = null;
            if (data == null || data.Length < 10)
                return false;

            try
            {
                var offset = 8;
                if (!TryReadVersion(data, ref offset, out var version))
                {
                    offset = 0;
                    var hashLength = ReadVarint(data, ref offset);
                    if (hashLength < 1 || hashLength - 1 > data.Length - offset)
                        return false;
                    offset += hashLength - 1;
                    if (!TryReadVersion(data, ref offset, out version))
                        return false;
                }

                if (!IsVersionString(version))
                    return false;

                document = new SpineDocument
                {
                    Name = fallbackName ?? string.Empty,
                    Version = version,
                    Format = "SKEL",
                    Bones = Array.Empty<string>(),
                    Slots = Array.Empty<string>(),
                    Skins = Array.Empty<string>(),
                    Animations = Array.Empty<string>()
                };
                return true;
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }

        private static bool TryReadVersion(byte[] data, ref int offset, out string version)
        {
            version = null;
            var encodedLength = ReadVarint(data, ref offset);
            var versionLength = encodedLength - 1;
            if (versionLength <= 0 || versionLength > 64 || versionLength > data.Length - offset)
                return false;

            version = Encoding.UTF8.GetString(data, offset, versionLength);
            offset += versionLength;
            return IsVersionString(version);
        }

        private static bool IsVersionString(string version)
        {
            return version != null && version.Length >= 3 && char.IsDigit(version[0]) && version.Contains('.');
        }

        private static int ReadVarint(byte[] data, ref int offset)
        {
            var value = 0;
            for (var shift = 0; shift < 35; shift += 7)
            {
                if (offset >= data.Length)
                    throw new InvalidDataException();
                var current = data[offset++];
                value |= (current & 0x7F) << shift;
                if ((current & 0x80) == 0)
                    return value;
            }
            throw new InvalidDataException();
        }

        private static IReadOnlyList<string> ReadNames(JsonElement parent, string propertyName)
        {
            return parent.TryGetProperty(propertyName, out var value) ? ReadNames(value) : Array.Empty<string>();
        }

        private static IReadOnlyList<string> ReadNames(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Array)
                return value.EnumerateArray().Select(item => ReadString(item, "name")).Where(name => name != null).ToArray();
            if (value.ValueKind == JsonValueKind.Object)
                return value.EnumerateObject().Select(property => property.Name).ToArray();
            return Array.Empty<string>();
        }

        private static string ReadString(JsonElement parent, string propertyName)
        {
            return parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(propertyName, out var value)
                ? ReadString(value)
                : null;
        }

        private static string ReadString(JsonElement value)
        {
            return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        }
    }
}
