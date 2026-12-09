using AssetStudio;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static AssetStudioGUI.Exporter;
using Object = AssetStudio.Object;

namespace AssetStudioGUI
{
    internal enum ExportType
    {
        Convert,
        AnimationClip,
        Raw,
        Dump
    }

    internal enum ExportFilter
    {
        All,
        Selected,
        Filtered
    }

    internal enum ExportListType
    {
        XML
    }

    internal static class Studio
    {
        public static AssetsManager assetsManager = new AssetsManager();
        public static AssemblyLoader assemblyLoader = new AssemblyLoader();
        public static List<AssetItem> exportableAssets = new List<AssetItem>();
        public static List<AssetItem> visibleAssets = new List<AssetItem>();
        internal static Action<string> StatusStripUpdate = x => { };
        internal static Action<bool> ExportStateChanged = x => { };
        private static readonly object exportTaskLock = new object();
        private static CancellationTokenSource exportCancellation;

        private static void StartExport(Action<CancellationToken> export)
        {
            CancellationTokenSource cancellation;
            lock (exportTaskLock)
            {
                if (exportCancellation != null)
                {
                    StatusStripUpdate("An export is already running.");
                    return;
                }
                cancellation = new CancellationTokenSource();
                exportCancellation = cancellation;
            }
            ExportStateChanged(true);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");
                    ResetExportPathReservations();
                    export(cancellation.Token);
                }
                catch (Exception ex)
                {
                    StatusStripUpdate(Localization.Format("Export error: {0}", ex.Message));
                }
                finally
                {
                    lock (exportTaskLock)
                    {
                        exportCancellation = null;
                    }
                    cancellation.Dispose();
                    ExportStateChanged(false);
                }
            });
        }

        public static void CancelExport()
        {
            lock (exportTaskLock)
            {
                exportCancellation?.Cancel();
            }
        }

        public static int ExtractFolder(string path, string savePath)
        {
            int extractedCount = 0;
            Progress.Reset();
            var files = Directory.GetFiles(path, "*.*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                var file = files[i];
                var fileOriPath = Path.GetDirectoryName(file);
                var fileSavePath = fileOriPath.Replace(path, savePath);
                extractedCount += ExtractFile(file, fileSavePath);
                Progress.Report(i + 1, files.Length);
            }
            return extractedCount;
        }

        public static int ExtractFile(string[] fileNames, string savePath)
        {
            int extractedCount = 0;
            Progress.Reset();
            for (var i = 0; i < fileNames.Length; i++)
            {
                var fileName = fileNames[i];
                extractedCount += ExtractFile(fileName, savePath);
                Progress.Report(i + 1, fileNames.Length);
            }
            return extractedCount;
        }

        public static int ExtractFile(string fileName, string savePath)
        {
            int extractedCount = 0;
            var reader = new FileReader(fileName);
            if (reader.FileType == FileType.BundleFile)
                extractedCount += ExtractBundleFile(reader, savePath);
            else if (reader.FileType == FileType.WebFile)
                extractedCount += ExtractWebDataFile(reader, savePath);
            else
                reader.Dispose();
            return extractedCount;
        }

        private static int ExtractBundleFile(FileReader reader, string savePath)
        {
            StatusStripUpdate(Localization.Format("Decompressing {0} ...", reader.FileName));
            var bundleFile = new BundleFile(reader);
            reader.Dispose();
            if (bundleFile.fileList.Length > 0)
            {
                var extractPath = Path.Combine(savePath, reader.FileName + "_unpacked");
                return ExtractStreamFile(extractPath, bundleFile.fileList);
            }
            return 0;
        }

        private static int ExtractWebDataFile(FileReader reader, string savePath)
        {
            StatusStripUpdate(Localization.Format("Decompressing {0} ...", reader.FileName));
            var webFile = new WebFile(reader);
            reader.Dispose();
            if (webFile.fileList.Length > 0)
            {
                var extractPath = Path.Combine(savePath, reader.FileName + "_unpacked");
                return ExtractStreamFile(extractPath, webFile.fileList);
            }
            return 0;
        }

        private static int ExtractStreamFile(string extractPath, StreamFile[] fileList)
        {
            int extractedCount = 0;
            foreach (var file in fileList)
            {
                var filePath = Path.Combine(extractPath, file.path);
                var fileDirectory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(fileDirectory))
                {
                    Directory.CreateDirectory(fileDirectory);
                }
                if (!File.Exists(filePath))
                {
                    using (var fileStream = File.Create(filePath))
                    {
                        file.stream.CopyTo(fileStream);
                    }
                    extractedCount += 1;
                }
                file.stream.Dispose();
            }
            return extractedCount;
        }

        public static (string, List<TreeNode>) BuildAssetData()
        {
            StatusStripUpdate(Localization.Text("Building asset list..."));

            string productName = null;
            var objectCount = assetsManager.assetsFileList.Sum(x => x.Objects.Count);
            var objectAssetItemDic = new Dictionary<Object, AssetItem>(objectCount);
            var containers = new List<(PPtr<Object>, string)>();
            var textureArrays = new List<AssetItem>();
            var sourceFiles = assetsManager.assetsFileList
                .Select(file => (File: file, Path: string.IsNullOrEmpty(file.originalPath) ? file.fullName : file.originalPath))
                .ToList();
            var duplicateSourceNames = sourceFiles
                .GroupBy(source => Path.GetFileName(source.Path), StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Select(source => Path.GetFullPath(source.Path)).Distinct(StringComparer.OrdinalIgnoreCase).Skip(1).Any())
                .Select(group => group.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var sourceGroupLabels = sourceFiles.ToDictionary(
                source => source.File,
                source => duplicateSourceNames.Contains(Path.GetFileName(source.Path))
                    ? $"{Path.GetFileName(source.Path)} ({Path.GetDirectoryName(source.Path)})"
                    : Path.GetFileName(source.Path));
            int i = 0;
            Progress.Reset();
            foreach (var assetsFile in assetsManager.assetsFileList)
            {
                foreach (var asset in assetsFile.Objects)
                {
                    var assetItem = new AssetItem(asset);
                    assetItem.SourceGroup = sourceGroupLabels[assetsFile];
                    objectAssetItemDic.Add(asset, assetItem);
                    assetItem.UniqueID = " #" + i;
                    var exportable = false;
                    switch (asset)
                    {
                        case GameObject m_GameObject:
                            assetItem.Text = m_GameObject.m_Name;
                            break;
                        case Texture2D m_Texture2D:
                            if (!string.IsNullOrEmpty(m_Texture2D.m_StreamData?.path))
                                assetItem.FullSize = asset.byteSize + m_Texture2D.m_StreamData.size;
                            assetItem.Text = m_Texture2D.m_Name;
                            exportable = true;
                            break;
                        case Texture2DArray m_Texture2DArray:
                            if (!string.IsNullOrEmpty(m_Texture2DArray.m_StreamData?.path))
                                assetItem.FullSize = asset.byteSize + m_Texture2DArray.m_StreamData.size;
                            assetItem.Text = m_Texture2DArray.m_Name;
                            textureArrays.Add(assetItem);
                            exportable = true;
                            break;
                        case AudioClip m_AudioClip:
                            if (!string.IsNullOrEmpty(m_AudioClip.m_Source))
                                assetItem.FullSize = asset.byteSize + m_AudioClip.m_Size;
                            assetItem.Text = m_AudioClip.m_Name;
                            exportable = true;
                            break;
                        case VideoClip m_VideoClip:
                            if (!string.IsNullOrEmpty(m_VideoClip.m_OriginalPath))
                                assetItem.FullSize = asset.byteSize + (long)m_VideoClip.m_ExternalResources.m_Size;
                            assetItem.Text = m_VideoClip.m_Name;
                            exportable = true;
                            break;
                        case Shader m_Shader:
                            assetItem.Text = m_Shader.m_ParsedForm?.m_Name ?? m_Shader.m_Name;
                            exportable = true;
                            break;
                        case Mesh _:
                        case TextAsset _:
                        case AnimationClip _:
                        case Font _:
                        case MovieTexture _:
                        case Sprite _:
                            assetItem.Text = ((NamedObject)asset).m_Name;
                            exportable = true;
                            break;
                        case Animator m_Animator:
                            if (m_Animator.m_GameObject.TryGet(out var gameObject))
                            {
                                assetItem.Text = gameObject.m_Name;
                            }
                            exportable = true;
                            break;
                        case MonoBehaviour m_MonoBehaviour:
                            if (m_MonoBehaviour.m_Name == "" && m_MonoBehaviour.m_Script.TryGet(out var m_Script))
                            {
                                assetItem.Text = m_Script.m_ClassName;
                            }
                            else
                            {
                                assetItem.Text = m_MonoBehaviour.m_Name;
                            }
                            exportable = true;
                            break;
                        case PlayerSettings m_PlayerSettings:
                            productName = m_PlayerSettings.productName;
                            break;
                        case AssetBundle m_AssetBundle:
                            foreach (var m_Container in m_AssetBundle.m_Container)
                            {
                                var preloadIndex = m_Container.Value.preloadIndex;
                                var preloadSize = m_Container.Value.preloadSize;
                                var preloadEnd = preloadIndex + preloadSize;
                                for (int k = preloadIndex; k < preloadEnd; k++)
                                {
                                    containers.Add((m_AssetBundle.m_PreloadTable[k], m_Container.Key));
                                }
                            }
                            assetItem.Text = m_AssetBundle.m_Name;
                            break;
                        case ResourceManager m_ResourceManager:
                            foreach (var m_Container in m_ResourceManager.m_Container)
                            {
                                containers.Add((m_Container.Value, m_Container.Key));
                            }
                            break;
                        case NamedObject m_NamedObject:
                            assetItem.Text = m_NamedObject.m_Name;
                            break;
                    }
                    if (assetItem.Text == "")
                    {
                        assetItem.Text = assetItem.TypeString + assetItem.UniqueID;
                    }
                    if (Properties.Settings.Default.displayAll || exportable)
                    {
                        exportableAssets.Add(assetItem);
                    }
                    Progress.Report(++i, objectCount);
                }
            }
            foreach ((var pptr, var container) in containers)
            {
                if (pptr.TryGet(out var obj))
                {
                    objectAssetItemDic[obj].Container = container;
                }
            }
            foreach (var arrayItem in textureArrays)
            {
                var textureArray = (Texture2DArray)arrayItem.Asset;
                for (var layer = 0; layer < textureArray.m_Depth; layer++)
                {
                    var texture = new Texture2D(textureArray, layer);
                    exportableAssets.Add(new AssetItem(texture)
                    {
                        Text = texture.m_Name,
                        Container = arrayItem.Container,
                        SourceGroup = arrayItem.SourceGroup
                    });
                }
            }
            foreach (var tmp in exportableAssets)
            {
                tmp.SetSubItems();
            }
            containers.Clear();

            visibleAssets = exportableAssets;

            StatusStripUpdate(Localization.Text("Building tree structure..."));

            var treeNodeCollection = new List<TreeNode>();
            var treeNodeDictionary = new Dictionary<GameObject, GameObjectTreeNode>();
            var assetsFileCount = assetsManager.assetsFileList.Count;
            int j = 0;
            Progress.Reset();
            foreach (var assetsFile in assetsManager.assetsFileList)
            {
                var fileNode = new TreeNode(assetsFile.fileName);
                TreeNode sourceNode = fileNode;
                if (!string.IsNullOrEmpty(assetsFile.originalPath))
                {
                    sourceNode = new TreeNode(sourceGroupLabels[assetsFile]);
                    sourceNode.Tag = fileNode;
                    sourceNode.Nodes.Add(fileNode);
                }

                foreach (var obj in assetsFile.Objects)
                {
                    if (obj is GameObject m_GameObject)
                    {
                        if (!treeNodeDictionary.TryGetValue(m_GameObject, out var currentNode))
                        {
                            currentNode = new GameObjectTreeNode(m_GameObject);
                            treeNodeDictionary.Add(m_GameObject, currentNode);
                        }

                        foreach (var pptr in m_GameObject.m_Components)
                        {
                            if (pptr.TryGet(out var m_Component))
                            {
                                objectAssetItemDic[m_Component].TreeNode = currentNode;
                                if (m_Component is MeshFilter m_MeshFilter)
                                {
                                    if (m_MeshFilter.m_Mesh.TryGet(out var m_Mesh))
                                    {
                                        objectAssetItemDic[m_Mesh].TreeNode = currentNode;
                                    }
                                }
                                else if (m_Component is SkinnedMeshRenderer m_SkinnedMeshRenderer)
                                {
                                    if (m_SkinnedMeshRenderer.m_Mesh.TryGet(out var m_Mesh))
                                    {
                                        objectAssetItemDic[m_Mesh].TreeNode = currentNode;
                                    }
                                }
                            }
                        }

                        var parentNode = fileNode;

                        if (m_GameObject.m_Transform != null)
                        {
                            if (m_GameObject.m_Transform.m_Father.TryGet(out var m_Father))
                            {
                                if (m_Father.m_GameObject.TryGet(out var parentGameObject))
                                {
                                    if (!treeNodeDictionary.TryGetValue(parentGameObject, out var parentGameObjectNode))
                                    {
                                        parentGameObjectNode = new GameObjectTreeNode(parentGameObject);
                                        treeNodeDictionary.Add(parentGameObject, parentGameObjectNode);
                                    }
                                    parentNode = parentGameObjectNode;
                                }
                            }
                        }

                        parentNode.Nodes.Add(currentNode);
                    }
                }

                if (fileNode.Nodes.Count > 0)
                {
                    treeNodeCollection.Add(sourceNode);
                }

                Progress.Report(++j, assetsFileCount);
            }
            foreach (var node in treeNodeDictionary.Values)
            {
                node.IsModelRoot = node.HasMesh
                    && (node.Parent is not GameObjectTreeNode parentNode || !parentNode.HasMesh);
                if (node.HasMesh || node.gameObject.m_Components.Any(component =>
                    component.TryGet(out var value) && value.type == ClassIDType.Light))
                {
                    MarkModelRelated(node);
                }
                if (node.gameObject.m_SkinnedMeshRenderer != null)
                {
                    foreach (var bone in node.gameObject.m_SkinnedMeshRenderer.m_Bones)
                    {
                        if (bone.TryGet(out var transform)
                            && transform.m_GameObject.TryGet(out var boneGameObject)
                            && treeNodeDictionary.TryGetValue(boneGameObject, out var boneNode))
                        {
                            MarkModelRelated(boneNode);
                        }
                    }
                }
            }
            foreach (var node in treeNodeDictionary.Values)
            {
                if (node.IsModelRelated)
                {
                    node.BackColor = node.IsModelRoot
                        ? System.Drawing.Color.FromArgb(255, 224, 130)
                        : System.Drawing.Color.FromArgb(204, 232, 255);
                }
            }
            treeNodeDictionary.Clear();

            objectAssetItemDic.Clear();

            return (productName, treeNodeCollection);
        }

        public static Dictionary<string, SortedDictionary<int, TypeTreeItem>> BuildClassStructure()
        {
            var typeMap = new Dictionary<string, SortedDictionary<int, TypeTreeItem>>();
            foreach (var assetsFile in assetsManager.assetsFileList)
            {
                if (typeMap.TryGetValue(assetsFile.unityVersion, out var curVer))
                {
                    foreach (var type in assetsFile.m_Types.Where(x => x.m_Type != null))
                    {
                        var key = type.classID;
                        if (type.m_ScriptTypeIndex >= 0)
                        {
                            key = -1 - type.m_ScriptTypeIndex;
                        }
                        curVer[key] = new TypeTreeItem(key, type.m_Type);
                    }
                }
                else
                {
                    var items = new SortedDictionary<int, TypeTreeItem>();
                    foreach (var type in assetsFile.m_Types.Where(x => x.m_Type != null))
                    {
                        var key = type.classID;
                        if (type.m_ScriptTypeIndex >= 0)
                        {
                            key = -1 - type.m_ScriptTypeIndex;
                        }
                        items[key] = new TypeTreeItem(key, type.m_Type);
                    }
                    typeMap.Add(assetsFile.unityVersion, items);
                }
            }

            return typeMap;
        }

        public static void ExportAssets(string savePath, List<AssetItem> toExportAssets, ExportType exportType)
        {
            StartExport(token =>
            {
                int toExportCount = toExportAssets.Count;
                int exportedCount = 0;
                int completedCount = 0;
                Progress.Reset();
                var progressLock = new object();
                Parallel.ForEach(toExportAssets, new ParallelOptions
                {
                    MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount)
                }, asset =>
                {
                    if (token.IsCancellationRequested)
                        return;
                    string assetExportPath;
                    switch (Properties.Settings.Default.assetGroupOption)
                    {
                        case 0: //type name
                            assetExportPath = Path.Combine(savePath, asset.TypeString);
                            break;
                        case 1: //container path
                            if (!string.IsNullOrEmpty(asset.Container))
                            {
                                assetExportPath = Path.Combine(savePath, Path.GetDirectoryName(asset.Container));
                            }
                            else
                            {
                                assetExportPath = savePath;
                            }
                            break;
                        case 2: //source file
                            if (string.IsNullOrEmpty(asset.SourceFile.originalPath))
                            {
                                assetExportPath = Path.Combine(savePath, asset.SourceFile.fileName + "_export");
                            }
                            else
                            {
                                assetExportPath = Path.Combine(savePath, Path.GetFileName(asset.SourceFile.originalPath) + "_export", asset.SourceFile.fileName);
                            }
                            break;
                        default:
                            assetExportPath = savePath;
                            break;
                    }
                    assetExportPath += Path.DirectorySeparatorChar;
                    try
                    {
                        bool exported;
                        switch (exportType)
                        {
                            case ExportType.Raw:
                                exported = ExportRawFile(asset, assetExportPath);
                                break;
                            case ExportType.Dump:
                                exported = ExportDumpFile(asset, assetExportPath);
                                break;
                            case ExportType.AnimationClip:
                                exported = ExportAnimationClip(asset, assetExportPath);
                                break;
                            case ExportType.Convert:
                                exported = ExportConvertFile(asset, assetExportPath);
                                break;
                            default:
                                exported = false;
                                break;
                        }
                        if (exported)
                            Interlocked.Increment(ref exportedCount);
                    }
                    catch (Exception ex)
                    {
                        StatusStripUpdate(Localization.Format("Export {0}:{1} error: {2}", asset.Type, asset.Text, ex.Message));
                    }

                    var completed = Interlocked.Increment(ref completedCount);
                    lock (progressLock)
                    {
                        Progress.Report(completed, toExportCount);
                    }
                });

                var statusText = exportedCount == 0 ? Localization.Text("Nothing exported.") : Localization.Format("Finished exporting {0} assets.", exportedCount);

                if (completedCount > exportedCount)
                {
                    statusText += " " + Localization.Format("{0} assets skipped (not extractable or files already exist)", completedCount - exportedCount);
                }

                if (token.IsCancellationRequested)
                    statusText = Localization.Format("Export cancelled after {0} assets.", completedCount);
                StatusStripUpdate(statusText);

                if (!token.IsCancellationRequested && Properties.Settings.Default.openAfterExport && exportedCount > 0)
                {
                    OpenFolderInExplorer(savePath);
                }
            });
        }

        public static void ExportAssetsList(string savePath, List<AssetItem> toExportAssets, ExportListType exportListType)
        {
            StartExport(token =>
            {
                Progress.Reset();

                switch (exportListType)
                {
                    case ExportListType.XML:
                        var filename = Path.Combine(savePath, "assets.xml");
                        var doc = new XDocument(
                            new XElement("Assets",
                                new XAttribute("filename", filename),
                                new XAttribute("createdAt", DateTime.UtcNow.ToString("s")),
                                toExportAssets.Select(
                                    asset => new XElement("Asset",
                                        new XElement("Name", asset.Text),
                                        new XElement("Container", asset.Container),
                                        new XElement("Type", new XAttribute("id", (int)asset.Type), asset.TypeString),
                                        new XElement("PathID", asset.m_PathID),
                                        new XElement("Source", asset.SourceFile.fullName),
                                        new XElement("Size", asset.FullSize)
                                    )
                                )
                            )
                        );

                        if (!token.IsCancellationRequested)
                            doc.Save(filename);

                        break;
                }

                var statusText = token.IsCancellationRequested
                    ? "Export cancelled."
                    : $"Finished exporting asset list with {toExportAssets.Count()} items.";

                StatusStripUpdate(statusText);

                if (!token.IsCancellationRequested && Properties.Settings.Default.openAfterExport && toExportAssets.Count() > 0)
                {
                    OpenFolderInExplorer(savePath);
                }
            });
        }

        public static void ExportSplitObjects(string savePath, TreeNodeCollection nodes, bool checkedOnly = false, bool filterEmptyNodes = false)
        {
            StartExport(token =>
            {
                var rootObjects = checkedOnly
                    ? CollectCheckedObjects(nodes)
                    : CollectSceneRoots(nodes);
                if (filterEmptyNodes)
                {
                    ExportSplitModels(savePath, rootObjects, checkedOnly, token);
                    return;
                }

                var count = rootObjects.Count;
                int k = 0;
                Progress.Reset();
                foreach (var j in rootObjects)
                {
                    if (token.IsCancellationRequested)
                        break;
                    if (!ContainsMeshComponents(j))
                    {
                        Progress.Report(++k, count);
                        continue;
                    }

                    var filename = FixFileName(j.gameObject.m_Name);
                    var targetPath = Path.Combine(savePath, filename);
                    for (int i = 1; ; i++)
                    {
                        if (Directory.Exists(targetPath))
                        {
                            targetPath = Path.Combine(savePath, $"{filename} ({i})");
                        }
                        else
                        {
                            break;
                        }
                    }
                    Directory.CreateDirectory(targetPath);
                    StatusStripUpdate(Localization.Format("Exporting {0}.fbx", filename));
                    try
                    {
                        ExportGameObject(j.gameObject, targetPath, filterEmptyNodes: false);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(Localization.Format("Export GameObject:{0} error\r\n{1}\r\n{2}", j.Text, ex.Message, ex.StackTrace));
                    }

                    Progress.Report(++k, count);
                    StatusStripUpdate(Localization.Format("Finished exporting {0}.fbx", filename));
                }
                if (!token.IsCancellationRequested && Properties.Settings.Default.openAfterExport)
                {
                    OpenFolderInExplorer(savePath);
                }
                StatusStripUpdate(token.IsCancellationRequested ? "Export cancelled." : "Finished");
            });
        }

        private static List<GameObjectTreeNode> CollectSceneRoots(TreeNodeCollection nodes)
        {
            var roots = new List<GameObjectTreeNode>();
            foreach (TreeNode node in nodes)
            {
                CollectSceneRoots(node, roots);
            }
            return roots;
        }

        private static void ExportSplitModels(string savePath, List<GameObjectTreeNode> rootObjects, bool checkedOnly, CancellationToken token)
        {
            var directories = new Dictionary<GameObjectTreeNode, string>();
            var checkedExportDirectory = checkedOnly ? Path.Combine(savePath, "GameObject") : null;
            var checkedUsedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (checkedExportDirectory != null)
            {
                Directory.CreateDirectory(checkedExportDirectory);
            }
            Progress.Reset();
            for (int i = 0; i < rootObjects.Count; i++)
            {
                if (token.IsCancellationRequested)
                {
                    break;
                }

                var gameObjectNode = rootObjects[i];
                if (!ContainsMeshComponents(gameObjectNode))
                {
                    Progress.Report(i + 1, rootObjects.Count);
                    continue;
                }

                string targetPath;
                if (checkedOnly)
                {
                    targetPath = checkedExportDirectory;
                }
                else if (!directories.TryGetValue(gameObjectNode, out targetPath))
                {
                    var groupName = FixFileName(gameObjectNode.gameObject.m_Name);
                    targetPath = Path.Combine(savePath, groupName);
                    for (int suffix = 1; Directory.Exists(targetPath); suffix++)
                    {
                        targetPath = Path.Combine(savePath, $"{groupName} ({suffix})");
                    }
                    Directory.CreateDirectory(targetPath);
                    directories.Add(gameObjectNode, targetPath);
                }

                var exportName = FixFileName(gameObjectNode.gameObject.m_Name);
                for (int suffix = 1; (checkedOnly && checkedUsedNames.Contains(exportName)) || File.Exists(Path.Combine(targetPath, exportName + ".fbx")); suffix++)
                {
                    exportName = $"{FixFileName(gameObjectNode.gameObject.m_Name)} ({suffix})";
                }
                if (checkedOnly)
                {
                    checkedUsedNames.Add(exportName);
                }

                StatusStripUpdate(Localization.Format("Exporting {0}.fbx", exportName));
                try
                {
                    ExportGameObject(gameObjectNode.gameObject, targetPath, filterEmptyNodes: true,
                        includeParentHierarchy: !Properties.Settings.Default.exportSelectedNodeAsRoot, exportName: exportName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(Localization.Format("Export GameObject:{0} error\r\n{1}\r\n{2}", gameObjectNode.Text, ex.Message, ex.StackTrace));
                }

                Progress.Report(i + 1, rootObjects.Count);
                StatusStripUpdate(Localization.Format("Finished exporting {0}.fbx", exportName));
            }

            if (!token.IsCancellationRequested && Properties.Settings.Default.openAfterExport)
            {
                OpenFolderInExplorer(savePath);
            }
            StatusStripUpdate(token.IsCancellationRequested ? "Export cancelled." : "Finished");
        }

        private static void CollectSceneRoots(TreeNode node, List<GameObjectTreeNode> roots)
        {
            if (node is GameObjectTreeNode gameObjectNode)
            {
                roots.Add(gameObjectNode);
                return;
            }
            foreach (TreeNode child in node.Nodes)
            {
                CollectSceneRoots(child, roots);
            }
        }

        private static List<GameObjectTreeNode> CollectCheckedObjects(TreeNodeCollection nodes)
        {
            var gameObjects = new List<GameObjectTreeNode>();
            foreach (TreeNode node in nodes)
            {
                CollectCheckedObjects(node, gameObjects);
            }
            return gameObjects;
        }

        private static void CollectCheckedObjects(TreeNode node, List<GameObjectTreeNode> gameObjects)
        {
            if (node is GameObjectTreeNode gameObjectNode && gameObjectNode.Checked)
            {
                gameObjects.Add(gameObjectNode);
                return;
            }
            foreach (TreeNode child in node.Nodes)
            {
                CollectCheckedObjects(child, gameObjects);
            }
        }

        private static bool ContainsMeshComponents(GameObjectTreeNode node)
        {
            if (node.gameObject.m_SkinnedMeshRenderer != null || node.gameObject.m_MeshFilter != null)
                return true;
            foreach (GameObjectTreeNode child in node.Nodes)
            {
                if (ContainsMeshComponents(child))
                    return true;
            }
            return false;
        }

        private static void MarkModelRelated(GameObjectTreeNode node)
        {
            for (TreeNode current = node; current is GameObjectTreeNode gameObjectNode; current = current.Parent)
            {
                gameObjectNode.IsModelRelated = true;
            }
        }

        public static void ExportAnimatorWithAnimationClip(AssetItem animator, List<AssetItem> animationList, string exportPath)
        {
            StartExport(token =>
            {
                Progress.Reset();
                StatusStripUpdate(Localization.Format("Exporting {0}", animator.Text));
                try
                {
                    if (token.IsCancellationRequested)
                        return;
                    ExportAnimator(animator, exportPath, animationList);
                    if (!token.IsCancellationRequested && Properties.Settings.Default.openAfterExport)
                    {
                        OpenFolderInExplorer(exportPath);
                    }
                    Progress.Report(1, 1);
                    StatusStripUpdate(token.IsCancellationRequested ? "Export cancelled." : Localization.Format("Finished exporting {0}", animator.Text));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(Localization.Format("Export Animator:{0} error\r\n{1}\r\n{2}", animator.Text, ex.Message, ex.StackTrace));
                    StatusStripUpdate("Error in export");
                }
            });
        }

        public static void ExportObjectsWithAnimationClip(string exportPath, TreeNodeCollection nodes, List<AssetItem> animationList = null)
        {
            StartExport(token =>
            {
                var gameObjects = new List<GameObject>();
                GetSelectedParentNode(nodes, gameObjects);
                if (gameObjects.Count > 0)
                {
                    var count = gameObjects.Count;
                    int i = 0;
                    Progress.Reset();
                    foreach (var gameObject in gameObjects)
                    {
                        if (token.IsCancellationRequested)
                            break;
                        StatusStripUpdate(Localization.Format("Exporting {0}", gameObject.m_Name));
                        try
                        {
                            ExportGameObject(gameObject, exportPath, animationList);
                            StatusStripUpdate(Localization.Format("Finished exporting {0}", gameObject.m_Name));
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(Localization.Format("Export GameObject:{0} error\r\n{1}\r\n{2}", gameObject.m_Name, ex.Message, ex.StackTrace));
                            StatusStripUpdate("Error in export");
                        }

                        Progress.Report(++i, count);
                    }
                    if (!token.IsCancellationRequested && Properties.Settings.Default.openAfterExport)
                    {
                        OpenFolderInExplorer(exportPath);
                    }
                }
                else
                {
                    StatusStripUpdate("No Object selected for export.");
                }
            });
        }

        public static void ExportObjectsMergeWithAnimationClip(string exportPath, List<GameObject> gameObjects, List<AssetItem> animationList = null, bool filterEmptyNodes = false)
        {
            StartExport(token =>
            {
                var name = Path.GetFileName(exportPath);
                Progress.Reset();
                StatusStripUpdate(Localization.Format("Exporting {0}", name));
                try
                {
                    if (token.IsCancellationRequested)
                        return;
                    if (!ExportGameObjectMerge(gameObjects, exportPath, animationList, filterEmptyNodes))
                    {
                        StatusStripUpdate("No models available for export.");
                        return;
                    }
                    Progress.Report(1, 1);
                    StatusStripUpdate(token.IsCancellationRequested ? "Export cancelled." : Localization.Format("Finished exporting {0}", name));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(Localization.Format("Export Model:{0} error\r\n{1}\r\n{2}", name, ex.Message, ex.StackTrace));
                    StatusStripUpdate("Error in export");
                }
                if (!token.IsCancellationRequested && Properties.Settings.Default.openAfterExport)
                {
                    OpenFolderInExplorer(Path.GetDirectoryName(exportPath));
                }
            });
        }

        public static void GetSelectedParentNode(TreeNodeCollection nodes, List<GameObject> gameObjects)
        {
            foreach (TreeNode i in nodes)
            {
                if (i is GameObjectTreeNode gameObjectTreeNode && i.Checked)
                {
                    gameObjects.Add(gameObjectTreeNode.gameObject);
                }
                else
                {
                    GetSelectedParentNode(i.Nodes, gameObjects);
                }
            }
        }

        public static TypeTree MonoBehaviourToTypeTree(MonoBehaviour m_MonoBehaviour)
        {
            if (!assemblyLoader.Loaded)
            {
                var openFolderDialog = new OpenFolderDialog();
                openFolderDialog.Title = Localization.Text("Select Assembly Folder");
                if (openFolderDialog.ShowDialog() == DialogResult.OK)
                {
                    assemblyLoader.Load(openFolderDialog.Folder);
                }
                else
                {
                    assemblyLoader.Loaded = true;
                }
            }
            return m_MonoBehaviour.ConvertToTypeTree(assemblyLoader);
        }

        public static string DumpAsset(Object obj)
        {
            var str = obj.Dump();
            if (str == null && obj is MonoBehaviour m_MonoBehaviour)
            {
                var type = MonoBehaviourToTypeTree(m_MonoBehaviour);
                str = m_MonoBehaviour.Dump(type);
            }
            return str;
        }

        public static void OpenFolderInExplorer(string path)
        {
            var info = new ProcessStartInfo(path);
            info.UseShellExecute = true;
            Process.Start(info);
        }
    }
}
