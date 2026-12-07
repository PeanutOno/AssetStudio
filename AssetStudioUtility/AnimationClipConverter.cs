using AssetStudio;
using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AssetStudioUtility
{
    public static class AnimationClipConverter
    {
        public static string Convert(AnimationClip clip)
        {
            if (clip.m_CompressedRotationCurves?.Length > 0 || clip.m_PPtrCurves?.Length > 0)
                throw new NotSupportedException("Compressed rotation curves and object-reference curves are not supported by standalone .anim export.");
            if (clip.m_MuscleClip?.m_Clip?.m_StreamedClip?.curveCount > 0 || clip.m_MuscleClip?.m_Clip?.m_DenseClip?.m_CurveCount > 0)
                throw new NotSupportedException("Streamed and dense muscle curves are not supported by standalone .anim export.");

            var sb = new StringBuilder();
            sb.AppendLine("%YAML 1.1");
            sb.AppendLine("%TAG !u! tag:unity3d.com,2011:");
            sb.AppendLine("--- !u!74 &7400000");
            sb.AppendLine("AnimationClip:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
            sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
            sb.AppendLine("  m_Name: " + Quote(clip.m_Name));
            sb.AppendLine("  serializedVersion: 7");
            sb.AppendLine("  m_Legacy: " + (clip.m_Legacy ? 1 : 0));
            sb.AppendLine("  m_Compressed: 0");
            sb.AppendLine("  m_UseHighQualityCurve: " + (clip.m_UseHighQualityCurve ? 1 : 0));
            WriteCurves(sb, "m_RotationCurves", clip.m_RotationCurves?.Select(x => new CurveData<Quaternion>(x.path, x.curve)));
            WriteCurves<Quaternion>(sb, "m_CompressedRotationCurves", null);
            WriteCurves(sb, "m_EulerCurves", clip.m_EulerCurves?.Select(x => new CurveData<Vector3>(x.path, x.curve)));
            WriteCurves(sb, "m_PositionCurves", clip.m_PositionCurves?.Select(x => new CurveData<Vector3>(x.path, x.curve)));
            WriteCurves(sb, "m_ScaleCurves", clip.m_ScaleCurves?.Select(x => new CurveData<Vector3>(x.path, x.curve)));
            WriteCurves(sb, "m_FloatCurves", clip.m_FloatCurves?.Select(x => new CurveData<float>(x.path, x.attribute, x.classID, x.curve)));
            sb.AppendLine("  m_PPtrCurves: []");
            sb.AppendLine("  m_SampleRate: " + F(clip.m_SampleRate));
            sb.AppendLine("  m_WrapMode: " + clip.m_WrapMode.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("  m_Bounds:");
            sb.AppendLine("    m_Center: {x: 0, y: 0, z: 0}");
            sb.AppendLine("    m_Extent: {x: 0, y: 0, z: 0}");
            sb.AppendLine("  m_ClipBindingConstant:");
            sb.AppendLine("    genericBindings:");
            foreach (var binding in clip.m_ClipBindingConstant?.genericBindings ?? Array.Empty<GenericBinding>())
            {
                sb.AppendLine("    - serializedVersion: 2");
                sb.AppendLine("      path: " + binding.path.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("      attribute: " + binding.attribute.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("      script: {fileID: 0}");
                sb.AppendLine("      typeID: " + (int)binding.typeID);
                sb.AppendLine("      customType: " + binding.customType.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("      isPPtrCurve: 0");
                sb.AppendLine("      isIntCurve: 0");
            }
            sb.AppendLine("    pptrCurveMapping: []");
            sb.AppendLine("  m_AnimationClipSettings:");
            sb.AppendLine("    serializedVersion: 2");
            sb.AppendLine("    m_AdditiveReferencePoseClip: {fileID: 0}");
            sb.AppendLine("    m_AdditiveReferencePoseTime: 0");
            sb.AppendLine("    m_StartTime: 0");
            sb.AppendLine("    m_StopTime: " + F(clip.m_MuscleClip?.m_StopTime ?? 0));
            sb.AppendLine("    m_OrientationOffsetY: " + F(clip.m_MuscleClip?.m_OrientationOffsetY ?? 0));
            sb.AppendLine("    m_Level: " + F(clip.m_MuscleClip?.m_Level ?? 0));
            sb.AppendLine("    m_CycleOffset: " + F(clip.m_MuscleClip?.m_CycleOffset ?? 0));
            sb.AppendLine("    m_HasAdditiveReferencePose: 0");
            sb.AppendLine("    m_LoopTime: " + (clip.m_MuscleClip?.m_LoopTime == true ? 1 : 0));
            sb.AppendLine("    m_LoopBlend: " + (clip.m_MuscleClip?.m_LoopBlend == true ? 1 : 0));
            sb.AppendLine("    m_LoopBlendOrientation: " + (clip.m_MuscleClip?.m_LoopBlendOrientation == true ? 1 : 0));
            sb.AppendLine("    m_LoopBlendPositionY: " + (clip.m_MuscleClip?.m_LoopBlendPositionY == true ? 1 : 0));
            sb.AppendLine("    m_LoopBlendPositionXZ: " + (clip.m_MuscleClip?.m_LoopBlendPositionXZ == true ? 1 : 0));
            sb.AppendLine("    m_KeepOriginalOrientation: " + (clip.m_MuscleClip?.m_KeepOriginalOrientation == true ? 1 : 0));
            sb.AppendLine("    m_KeepOriginalPositionY: " + (clip.m_MuscleClip?.m_KeepOriginalPositionY == true ? 1 : 0));
            sb.AppendLine("    m_KeepOriginalPositionXZ: " + (clip.m_MuscleClip?.m_KeepOriginalPositionXZ == true ? 1 : 0));
            sb.AppendLine("    m_HeightFromFeet: " + (clip.m_MuscleClip?.m_HeightFromFeet == true ? 1 : 0));
            sb.AppendLine("    m_Mirror: " + (clip.m_MuscleClip?.m_Mirror == true ? 1 : 0));
            sb.AppendLine("  m_EditorCurves: []");
            sb.AppendLine("  m_EulerEditorCurves: []");
            sb.AppendLine("  m_HasGenericRootTransform: 0");
            sb.AppendLine("  m_HasMotionFloatCurves: 0");
            sb.AppendLine(clip.m_Events?.Length > 0 ? "  m_Events:" : "  m_Events: []");
            foreach (var ev in clip.m_Events ?? Array.Empty<AnimationEvent>())
            {
                if (ev.objectReferenceParameter?.m_PathID != 0)
                    throw new NotSupportedException("Animation events with object-reference parameters are not supported by standalone .anim export.");
                sb.AppendLine("  - time: " + F(ev.time));
                sb.AppendLine("    functionName: " + Quote(ev.functionName));
                sb.AppendLine("    data: " + Quote(ev.data));
                sb.AppendLine("    objectReferenceParameter: {fileID: 0}");
                sb.AppendLine("    floatParameter: " + F(ev.floatParameter));
                sb.AppendLine("    intParameter: " + ev.intParameter.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("    messageOptions: " + ev.messageOptions.ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        private static void WriteCurves<T>(StringBuilder sb, string name, System.Collections.Generic.IEnumerable<CurveData<T>> curves)
        {
            var curveList = curves?.ToArray();
            if (curveList == null || curveList.Length == 0)
            {
                sb.AppendLine("  " + name + ": []");
                return;
            }
            sb.AppendLine("  " + name + ":");
            foreach (var curve in curveList)
            {
                sb.AppendLine("  - curve:");
                sb.AppendLine("      serializedVersion: 2");
                sb.AppendLine("      m_Curve:");
                foreach (var key in curve.Curve.m_Curve)
                {
                    sb.AppendLine("      - serializedVersion: 3");
                    sb.AppendLine("        time: " + F(key.time));
                    sb.AppendLine("        value: " + Value(key.value));
                    sb.AppendLine("        inSlope: " + Value(key.inSlope));
                    sb.AppendLine("        outSlope: " + Value(key.outSlope));
                    sb.AppendLine("        tangentMode: 0");
                    sb.AppendLine("        weightedMode: " + key.weightedMode.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("        inWeight: " + Value(key.inWeight));
                    sb.AppendLine("        outWeight: " + Value(key.outWeight));
                }
                sb.AppendLine("      m_PreInfinity: " + curve.Curve.m_PreInfinity.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("      m_PostInfinity: " + curve.Curve.m_PostInfinity.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("      m_RotationOrder: " + curve.Curve.m_RotationOrder.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("    path: " + Quote(curve.Path));
                if (curve.Attribute != null)
                {
                    sb.AppendLine("    attribute: " + Quote(curve.Attribute));
                    sb.AppendLine("    classID: " + (int)curve.ClassID);
                    sb.AppendLine("    script: {fileID: 0}");
                }
            }
        }

        private static string Value<T>(T value)
        {
            if (value is float f) return F(f);
            if (value is Vector3 v3) return "{x: " + F(v3.X) + ", y: " + F(v3.Y) + ", z: " + F(v3.Z) + "}";
            if (value is Quaternion q) return "{x: " + F(q.X) + ", y: " + F(q.Y) + ", z: " + F(q.Z) + ", w: " + F(q.W) + "}";
            throw new NotSupportedException("Unsupported animation curve value type.");
        }

        private static string F(float value) => value.ToString("R", CultureInfo.InvariantCulture);
        private static string Quote(string value) => "'" + (value ?? string.Empty).Replace("'", "''").Replace("\n", "\\n").Replace("\r", "\\r") + "'";

        private sealed class CurveData<T>
        {
            public string Path;
            public string Attribute;
            public ClassIDType ClassID;
            public AnimationCurve<T> Curve;

            public CurveData(string path, AnimationCurve<T> curve) { Path = path; Curve = curve; }
            public CurveData(string path, string attribute, ClassIDType classID, AnimationCurve<T> curve) { Path = path; Attribute = attribute; ClassID = classID; Curve = curve; }
        }
    }
}
