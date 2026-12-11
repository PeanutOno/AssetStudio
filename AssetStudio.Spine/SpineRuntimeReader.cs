using System.Collections.Generic;

namespace AssetStudio.Spine
{
    public static class SpineRuntimeReader
    {
        public static bool TryLoadScene(byte[] skeletonBytes, string name, string version, string format,
            IEnumerable<byte[]> atlasBytes, out ISpinePreviewScene scene, out string error)
        {
            scene = null;
            if (version != null && version.StartsWith("4.3", System.StringComparison.Ordinal))
            {
                var loaded = SpineRuntimeReaderV43.TryLoadScene(skeletonBytes, name, format, atlasBytes, out var sceneV43, out error);
                scene = sceneV43;
                return loaded;
            }

            error = $"Spine Runtime {version?.Substring(0, System.Math.Min(3, version.Length))} is not available.";
            return false;
        }
    }
}
