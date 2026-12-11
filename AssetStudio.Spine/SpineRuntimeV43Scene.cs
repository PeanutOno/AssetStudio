using Spine;
using System;
using System.Collections.Generic;

namespace AssetStudio.Spine
{
    public sealed class SpineRuntimeV43Scene : ISpinePreviewScene
    {
        private readonly SkeletonData data;
        private readonly Atlas[] atlases;
        private readonly Skeleton skeleton;

        public SpineDocument Document { get; }

        internal SpineRuntimeV43Scene(SkeletonData data, SpineDocument document, Atlas[] atlases)
        {
            this.data = data;
            Document = document;
            this.atlases = atlases;
            skeleton = new Skeleton(data);
            skeleton.Skin = data.DefaultSkin;
            skeleton.SetupPose();
        }

        public IReadOnlyList<SpineBoneSegment> GetBoneSegments(string animationName, float time, bool loop)
        {
            skeleton.SetupPose();
            var animation = string.IsNullOrEmpty(animationName) ? null : data.FindAnimation(animationName);
            animation?.Apply(skeleton, -1, time, loop, null, 1, MixFrom.Setup, false, false, false);
            skeleton.UpdateWorldTransform(Physics.None);

            var segments = new List<SpineBoneSegment>(skeleton.Bones.Count);
            foreach (var bone in skeleton.Bones)
            {
                var pose = bone.AppliedPose;
                var parentPose = bone.Parent?.AppliedPose;
                segments.Add(new SpineBoneSegment(
                    parentPose?.WorldX ?? pose.WorldX,
                    parentPose?.WorldY ?? pose.WorldY,
                    pose.WorldX,
                    pose.WorldY,
                    bone.Parent == null));
            }
            return segments;
        }

        public float GetAnimationDuration(string animationName)
        {
            return data.FindAnimation(animationName)?.Duration ?? 0;
        }

        public IReadOnlyList<SpineRenderTriangle> GetRenderTriangles(string animationName, float time, bool loop)
        {
            skeleton.SetupPose();
            var animation = string.IsNullOrEmpty(animationName) ? null : data.FindAnimation(animationName);
            animation?.Apply(skeleton, -1, time, loop, null, 1, MixFrom.Setup, false, false, false);
            skeleton.UpdateWorldTransform(Physics.None);

            var triangles = new List<SpineRenderTriangle>();
            var drawOrder = skeleton.DrawOrder.AppliedPose;
            for (var slotIndex = 0; slotIndex < drawOrder.Count; slotIndex++)
            {
                var slot = drawOrder.Items[slotIndex];
                var attachment = slot.AppliedPose.Attachment ?? slot.Pose.Attachment;
                if (attachment is RegionAttachment region)
                {
                    var sequence = region.Sequence;
                    var regionIndex = sequence.ResolveIndex(slot.AppliedPose);
                    if (!(sequence.GetRegion(regionIndex) is AtlasRegion atlasRegion))
                        continue;
                    var vertices = new float[8];
                    region.ComputeWorldVertices(slot, sequence.GetOffsets(regionIndex), vertices, 0);
                    AddTriangles(triangles, atlasRegion.page.name, vertices, sequence.GetUVs(regionIndex), new[] { 0, 1, 2, 2, 3, 0 });
                }
                else if (attachment is MeshAttachment mesh)
                {
                    var sequence = mesh.Sequence;
                    var regionIndex = sequence.ResolveIndex(slot.AppliedPose);
                    if (!(sequence.GetRegion(regionIndex) is AtlasRegion atlasRegion))
                        continue;
                    var vertices = new float[mesh.WorldVerticesLength];
                    mesh.ComputeWorldVertices(skeleton, slot, 0, vertices.Length, vertices, 0);
                    AddTriangles(triangles, atlasRegion.page.name, vertices, sequence.GetUVs(regionIndex), mesh.Triangles);
                }
            }
            return triangles;
        }

        private static void AddTriangles(List<SpineRenderTriangle> output, string pageName, float[] vertices, float[] uvs, int[] indices)
        {
            for (var i = 0; i + 2 < indices.Length; i += 3)
            {
                var first = indices[i];
                var second = indices[i + 1];
                var third = indices[i + 2];
                output.Add(new SpineRenderTriangle(pageName,
                    vertices[first * 2], vertices[first * 2 + 1], uvs[first * 2], uvs[first * 2 + 1],
                    vertices[second * 2], vertices[second * 2 + 1], uvs[second * 2], uvs[second * 2 + 1],
                    vertices[third * 2], vertices[third * 2 + 1], uvs[third * 2], uvs[third * 2 + 1]));
            }
        }

        public void Dispose()
        {
            foreach (var atlas in atlases)
                atlas.Dispose();
        }
    }

    public sealed class SpineRenderTriangle
    {
        public string PageName { get; }
        public float X1 { get; }
        public float Y1 { get; }
        public float U1 { get; }
        public float V1 { get; }
        public float X2 { get; }
        public float Y2 { get; }
        public float U2 { get; }
        public float V2 { get; }
        public float X3 { get; }
        public float Y3 { get; }
        public float U3 { get; }
        public float V3 { get; }

        internal SpineRenderTriangle(string pageName,
            float x1, float y1, float u1, float v1,
            float x2, float y2, float u2, float v2,
            float x3, float y3, float u3, float v3)
        {
            PageName = pageName;
            X1 = x1; Y1 = y1; U1 = u1; V1 = v1;
            X2 = x2; Y2 = y2; U2 = u2; V2 = v2;
            X3 = x3; Y3 = y3; U3 = u3; V3 = v3;
        }
    }

    public sealed class SpineBoneSegment
    {
        public float StartX { get; }
        public float StartY { get; }
        public float EndX { get; }
        public float EndY { get; }
        public bool IsRoot { get; }

        internal SpineBoneSegment(float startX, float startY, float endX, float endY, bool isRoot)
        {
            StartX = startX;
            StartY = startY;
            EndX = endX;
            EndY = endY;
            IsRoot = isRoot;
        }
    }
}
