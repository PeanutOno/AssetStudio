namespace AssetStudio
{
    public static class ModelExporter
    {
        public static void ExportFbx(string path, IImported imported, bool eulerFilter, float filterPrecision,
            bool allNodes, bool skins, bool animation, bool blendShape, bool castToBone, float boneSize, bool exportAllUvsAsDiffuseMaps, float scaleFactor, int versionIndex, bool isAscii,
            bool exportLights, bool exportAreaLights, bool exportLightShadows, bool correctLightAxis, bool exportNormals, bool exportTangents, bool exportVertexColors)
        {
            Fbx.Exporter.Export(path, imported, eulerFilter, filterPrecision, allNodes, skins, animation, blendShape, castToBone, boneSize, exportAllUvsAsDiffuseMaps, scaleFactor, versionIndex, isAscii, exportLights, exportAreaLights, exportLightShadows, correctLightAxis, exportNormals, exportTangents, exportVertexColors);
        }
    }
}
