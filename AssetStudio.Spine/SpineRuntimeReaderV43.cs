using Spine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace AssetStudio.Spine
{
    public static class SpineRuntimeReaderV43
    {
        public static bool TryRead(byte[] skeletonBytes, string name, string format, IEnumerable<byte[]> atlasBytes,
            out SpineDocument document, out string error)
        {
            document = null;
            if (!TryLoadScene(skeletonBytes, name, format, atlasBytes, out var scene, out error))
                return false;
            document = scene.Document;
            scene.Dispose();
            return true;
        }

        public static bool TryLoadScene(byte[] skeletonBytes, string name, string format, IEnumerable<byte[]> atlasBytes,
            out SpineRuntimeV43Scene scene, out string error)
        {
            scene = null;
            error = null;
            var atlases = new List<Atlas>();
            try
            {
                foreach (var bytes in atlasBytes ?? Array.Empty<byte[]>())
                {
                    using var reader = new StringReader(Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'));
                    atlases.Add(new Atlas(reader, string.Empty, new MetadataTextureLoader()));
                }

                var attachmentLoader = new AtlasAttachmentLoader(true, atlases.ToArray());
                SkeletonData data;
                using (var stream = new MemoryStream(skeletonBytes, false))
                {
                    if (string.Equals(format, "SKEL", StringComparison.OrdinalIgnoreCase))
                    {
                        data = new SkeletonBinary(attachmentLoader).ReadSkeletonData(stream);
                    }
                    else
                    {
                        using var reader = new StreamReader(stream, Encoding.UTF8, true, 1024, true);
                        data = new SkeletonJson(attachmentLoader).ReadSkeletonData(reader);
                    }
                }

                if (data == null)
                    throw new InvalidDataException("The Spine Runtime did not produce skeleton data.");

                var document = SpineDocument.FromRuntime(
                    string.IsNullOrEmpty(data.Name) ? name : data.Name,
                    data.Version,
                    string.Equals(format, "SKEL", StringComparison.OrdinalIgnoreCase) ? "SKEL" : "JSON",
                    data.Bones.Select(bone => bone.Name),
                    data.Slots.Select(slot => slot.Name),
                    data.Skins.Select(skin => skin.Name),
                    data.Animations.Select(animation => animation.Name));
                scene = new SpineRuntimeV43Scene(data, document, atlases.ToArray());
                atlases.Clear();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.InnerException == null ? ex.Message : $"{ex.Message}: {ex.InnerException.Message}";
                return false;
            }
            finally
            {
                foreach (var atlas in atlases)
                    atlas.Dispose();
            }
        }

        private sealed class MetadataTextureLoader : global::Spine.TextureLoader
        {
            public void Load(global::Spine.AtlasPage page, string path)
            {
            }

            public void Unload(object texture)
            {
            }
        }
    }
}
