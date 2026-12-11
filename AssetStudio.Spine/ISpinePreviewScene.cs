using System;
using System.Collections.Generic;

namespace AssetStudio.Spine
{
    public interface ISpinePreviewScene : IDisposable
    {
        SpineDocument Document { get; }
        float GetAnimationDuration(string animationName);
        IReadOnlyList<SpineRenderTriangle> GetRenderTriangles(string animationName, float time, bool loop);
        IReadOnlyList<SpineBoneSegment> GetBoneSegments(string animationName, float time, bool loop);
    }
}
