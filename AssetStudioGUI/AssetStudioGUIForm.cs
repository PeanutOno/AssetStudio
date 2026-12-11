using AssetStudio;
using AssetStudio.Spine;
using Newtonsoft.Json;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Forms;
using static AssetStudioGUI.Studio;
using DrawingColor = System.Drawing.Color;
using Font = AssetStudio.Font;
using Vector3 = OpenTK.Mathematics.Vector3;
using Vector2 = OpenTK.Mathematics.Vector2;
using Vector4 = OpenTK.Mathematics.Vector4;
using Matrix4 = OpenTK.Mathematics.Matrix4;

namespace AssetStudioGUI
{
    partial class AssetStudioGUIForm : Form
    {
        private static readonly object previewResourceReadLock = new object();
        private AssetItem lastSelectedItem;
        private int meshPreviewGeneration;
        private readonly List<TreeNode> sceneTreeModel = new List<TreeNode>();
        private DirectBitmap imageTexture;
        private string tempClipboard;
        private ToolStripMenuItem cancelExportMenuItem;
        private ListView spineListView;
        private Panel spinePreviewPanel;
        private Panel spineCanvasPanel;
        private FlowLayoutPanel spinePreviewToolbar;
        private TextBox spinePreviewTextBox;
        private ComboBox spineAnimationSelector;
        private Button spinePlayButton;
        private CheckBox spineBonesVisible;
        private System.Windows.Forms.Timer spineAnimationTimer;
        private ISpinePreviewScene spineScene;
        private readonly Dictionary<string, DirectBitmap> spinePageTextures = new Dictionary<string, DirectBitmap>(StringComparer.OrdinalIgnoreCase);
        private float spineAnimationTime;
        private int spinePreviewGeneration;

        private FMOD.System system;
        private FMOD.Sound sound;
        private FMOD.Channel channel;
        private FMOD.SoundGroup masterSoundGroup;
        private FMOD.MODE loopMode = FMOD.MODE.LOOP_OFF;
        private uint FMODlenms;
        private float FMODVolume = 0.8f;

        #region TexControl
        private static char[] textureChannelNames = new[] { 'B', 'G', 'R', 'A' };
        private bool[] textureChannels = new[] { true, true, true, true };
        #endregion

        #region GLControl
        private bool glControlLoaded;
        private int mdx, mdy;
        private bool lmdown, rmdown;
        private int pgmID, pgmColorID, pgmBlackID, pgmSolidID;
        private int pgmTextureID;
        private int attributeVertexPosition;
        private int attributeNormalDirection;
        private int attributeVertexColor;
        private int attributeTextureVertexColor;
        private int attributeVertexUV;
        private int textureAttributeVertexPosition;
        private int textureAttributeNormalDirection;
        private int attributeVertexTangent;
        private int attributeVertexLightmapUV;
        private int uniformModelMatrix;
        private int uniformViewMatrix;
        private int uniformProjMatrix;
        private int uniformBaseColorTexture;
        private int uniformBaseColorFactor;
        private int uniformBaseColorScale;
        private int uniformBaseColorOffset;
        private int uniformHasBaseColorTexture;
        private int uniformPreviewMode;
        private int uniformSpecularColor;
        private int uniformEmissionColor;
        private int uniformShininess;
        private int uniformMetallicTexture;
        private int uniformSpecularTexture;
        private int uniformNormalTexture;
        private int uniformEmissionTexture;
        private int uniformAmbientOcclusionTexture;
        private int uniformHasAlphaTest;
        private int uniformAlphaCutoff;
        private int uniformLightmapTexture;
        private int uniformHasLightmap;
        private int uniformLightmapScale;
        private int uniformLightmapOffset;
        private int uniformHasMetallicTexture;
        private int uniformHasSpecularTexture;
        private int uniformHasNormalTexture;
        private int uniformHasEmissionTexture;
        private int uniformHasAmbientOcclusionTexture;
        private int uniformMetallic;
        private int uniformSmoothness;
        private int uniformMetallicScale, uniformSpecularScale, uniformNormalScale, uniformEmissionScale, uniformAmbientOcclusionScale;
        private int uniformMetallicOffset, uniformSpecularOffset, uniformNormalOffset, uniformEmissionOffset, uniformAmbientOcclusionOffset;
        private int uniformNormalStrength;
        private int uniformOcclusionStrength;
        private int uniformSolidColor;
        private int vao;
        private Vector3[] vertexData;
        private Vector3 modelCenter;
        private float modelBaseScale;
        private Vector3[] normalData;
        private Vector3[] normal2Data;
        private Vector4[] colorData;
        private Vector2[] uvData;
        private Vector2[] lightmapUVData;
        private Vector4[] tangentData;
        private Matrix4 modelMatrixData;
        private Matrix4 viewMatrixData;
        private Matrix4 projMatrixData;
        private int[] indiceData;
        private readonly List<PreviewSubmesh> previewSubmeshes = new List<PreviewSubmesh>();
        private readonly List<int> previewTextures = new List<int>();
        private readonly Dictionary<Texture2D, int> previewTextureCache = new Dictionary<Texture2D, int>();
        private ToolStrip previewToolStrip;
        private ToolStripLabel previewHint;
        private ToolStripButton[] previewModeButtons;
        private CheckBox previewTextureReferencesButton;
        private Panel previewContainer;
        private SplitContainer previewMeshSplit;
        private ListView previewTextureReferences;
        private PreviewMode previewMode = PreviewMode.Solid;
        private int normalMode;

        private enum PreviewMode
        {
            Wireframe,
            Solid,
            Material,
        }
        #endregion

        //asset list sorting
        private int sortColumn = -1;
        private bool reverseSort;

        //asset list filter
        private System.Timers.Timer delayTimer;
        private bool enableFiltering;

        //tree search
        private int nextGObject;
        private List<TreeNode> treeSrcResults = new List<TreeNode>();

        private string openDirectoryBackup = string.Empty;
        private string saveDirectoryBackup = string.Empty;

        private GUILogger logger;
        private DebugLogControl debugLogControl;
        private ToolStripMenuItem languageMenu;
        private ToolStripMenuItem showSourceParentsMenuItem;
        private ToolStripMenuItem showAssetSourceColumnMenuItem;
        private ToolStripMenuItem viewMenu;
        private ToolStripMenuItem toolsMenu;
        private ToolStripMenuItem themeMenu;
        private ThemePalette palette;
        private ToolStripControlHost progressBarHost;
        private ToolStripMenuItem filterTypeButton;
        private bool updatingTypeFilter;
        private ToolStripMenuItem allTypesFilterItem;
        private CancellationTokenSource loadCancellation;
        private readonly Queue<(Action<CancellationToken> Load, string UnityVersion)> pendingAssetLoads = new Queue<(Action<CancellationToken>, string)>();
        private bool isLoadingAssets;
        private Task loadTask;

        [DllImport("gdi32.dll")]
        private static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, [In] ref uint pcFonts);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        private static void SetDwmAttribute(IntPtr hwnd, int attribute, int value)
        {
            DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int));
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Win11 系统窗口装饰：圆角与深色标题栏跟随系统主题，Win10 上调用无效
            SetDwmAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND);
            SetDwmAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, Application.IsDarkModeEnabled ? 1 : 0);
        }

        public AssetStudioGUIForm()
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");
            Localization.SetLanguage(Properties.Settings.Default.language);
            InitializeComponent();
            InitializeSpineUI();
            progressbarPanel.Controls.Remove(progressBar1);
            progressbarPanel.Visible = false;
            progressBar1.Dock = DockStyle.None;
            progressBar1.AutoSize = false;
            progressBar1.Height = 10;
            progressBarHost = new ToolStripControlHost(progressBar1)
            {
                AutoSize = false,
                Height = 10,
                Margin = new Padding(0, 3, 0, 3)
            };
            statusStrip1.Items.Insert(0, progressBarHost);
            cancelExportMenuItem = new ToolStripMenuItem(Localization.Text("Cancel export"))
            {
                Enabled = false
            };
            cancelExportMenuItem.Click += (sender, args) => Studio.CancelExport();
            exportToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
            exportToolStripMenuItem.DropDownItems.Add(cancelExportMenuItem);
            Studio.ExportStateChanged = SetExportRunning;
            progressBarHost.Height = 10;
            splitContainer1.SplitterMoved += (sender, args) => UpdateProgressBarHostWidth();
            splitContainer1.SizeChanged += (sender, args) => UpdateProgressBarHostWidth();
            UpdateProgressBarHostWidth();
            debugLogControl = new DebugLogControl();
            splitContainerPreviewLog.Panel2.Controls.Add(debugLogControl);
            Localization.Apply(this);
            InitializePreviewToolStrip();
            Localization.Apply(contextMenuStrip1.Items);
            viewMenu = new ToolStripMenuItem("View");
            toolsMenu = new ToolStripMenuItem("Tools");
            viewMenu.DropDownItems.AddRange(new ToolStripItem[] { enablePreview, displayInfo, showDebugLogMenuItem });
            filterTypeButton = new ToolStripMenuItem("Asset list filter");
            filterTypeButton.DropDown.AutoClose = false;
            filterTypeButton.DropDown.MouseLeave += filterTypeDropDown_MouseLeave;
            filterTypeButton.DropDown.KeyDown += filterTypeDropDown_KeyDown;
            Deactivate += (sender, args) => filterTypeButton.DropDown.Close();
            PopulateTypeFilterMenu(Array.Empty<ClassIDType>(), new HashSet<ClassIDType>());
            showSourceParentsMenuItem = new ToolStripMenuItem("Show source file parents")
            {
                CheckOnClick = true,
                Checked = Properties.Settings.Default.showSourceParents
            };
            showSourceParentsMenuItem.CheckedChanged += showSourceParentsMenuItem_CheckedChanged;
            viewMenu.DropDownItems.Add(showSourceParentsMenuItem);
            showAssetSourceColumnMenuItem = new ToolStripMenuItem("Show asset source column")
            {
                CheckOnClick = true,
                Checked = Properties.Settings.Default.showAssetSourceColumn
            };
            showAssetSourceColumnMenuItem.CheckedChanged += showAssetSourceColumnMenuItem_CheckedChanged;
            viewMenu.DropDownItems.Add(showAssetSourceColumnMenuItem);
            UpdateAssetSourceColumn();
            var assetMapMenu = new ToolStripMenuItem("AssetMap");
            var saveAssetMapItem = new ToolStripMenuItem("Save current index...");
            saveAssetMapItem.Click += saveAssetMap_Click;
            var compareAssetMapItem = new ToolStripMenuItem("Compare with index...");
            compareAssetMapItem.Click += compareAssetMap_Click;
            assetMapMenu.DropDownItems.Add(saveAssetMapItem);
            assetMapMenu.DropDownItems.Add(compareAssetMapItem);
            toolsMenu.DropDownItems.AddRange(new ToolStripItem[] { extractFileToolStripMenuItem, extractFolderToolStripMenuItem });
            toolsMenu.DropDownItems.Add(new ToolStripSeparator());
            toolsMenu.DropDownItems.Add(assetMapMenu);
            languageMenu = new ToolStripMenuItem("Language");
            foreach (var language in Localization.AvailableLanguages())
            {
                languageMenu.DropDownItems.Add(CreateLanguageItem(language.Name, language.Code));
            }
            themeMenu = new ToolStripMenuItem("Theme");
            foreach (var option in new[] { ("System", "Follow system"), ("Light", "Light"), ("Dark", "Dark") })
            {
                var themeItem = new ToolStripMenuItem(option.Item2) { Tag = option.Item1 };
                themeItem.Checked = option.Item1 == Properties.Settings.Default.colorMode;
                themeItem.Click += themeMenuItem_Click;
                themeMenu.DropDownItems.Add(themeItem);
            }
            optionsToolStripMenuItem.DropDownItems.Add(themeMenu);
            optionsToolStripMenuItem.DropDownItems.Add(languageMenu);
            optionsToolStripMenuItem.Text = "Settings";
            fileToolStripMenuItem.DropDownItems.Remove(extractFileToolStripMenuItem);
            fileToolStripMenuItem.DropDownItems.Remove(extractFolderToolStripMenuItem);
            fileToolStripMenuItem.DropDownItems.Remove(toolStripMenuItem1);
            fileToolStripMenuItem.DropDownItems.Remove(cancelLoadToolStripMenuItem);
            fileToolStripMenuItem.DropDownItems.Insert(2, cancelLoadToolStripMenuItem);
            menuStrip1.Items.Clear();
            menuStrip1.Items.AddRange(new ToolStripItem[] { fileToolStripMenuItem, viewMenu, filterTypeButton, exportToolStripMenuItem, toolsMenu, optionsToolStripMenuItem });
            foreach (ToolStripItem menuItem in menuStrip1.Items)
            {
                if (menuItem == filterTypeButton) continue;
                // 切换到其他菜单时关闭资源列表筛选的下拉
                menuItem.MouseEnter += (sender, args) => filterTypeButton.DropDown.Close();
                if (menuItem is ToolStripMenuItem dropDownItem)
                {
                    dropDownItem.DropDownOpening += (sender, args) => filterTypeButton.DropDown.Close();
                }
            }
            Localization.Apply(menuStrip1.Items);
            foreach (ToolStripMenuItem item in languageMenu.DropDownItems)
            {
                item.Checked = (string)item.Tag == Localization.Language;
            }
            UpdateTypeFilterButton();
            ApplyTheme();
            Text = $"AssetStudioGUI v{Application.ProductVersion}";
            delayTimer = new System.Timers.Timer(800);
            delayTimer.Elapsed += new ElapsedEventHandler(delayTimer_Elapsed);
            displayAll.Checked = Properties.Settings.Default.displayAll;
            displayInfo.Checked = Properties.Settings.Default.displayInfo;
            enablePreview.Checked = Properties.Settings.Default.enablePreview;
            incrementalLoadingMenuItem.Checked = Properties.Settings.Default.incrementalLoading;
            preprocessMeshMenuItem.Checked = Properties.Settings.Default.preprocessMesh;
            assetsManager.PreprocessMesh = preprocessMeshMenuItem.Checked;
            FMODinit();

            logger = new GUILogger(StatusStripUpdate, LogToDebugWindow);
            Logger.Default = logger;
            Progress.Default = new Progress<int>(SetProgressBarValue);
            Studio.StatusStripUpdate = StatusStripUpdate;
        }

        private void InitializeSpineUI()
        {
            var spineTab = new TabPage("Spine");
            spineListView = new ListView
            {
                Dock = DockStyle.Fill,
                FullRowSelect = true,
                HideSelection = false,
                View = View.Details
            };
            spineListView.Columns.Add("Name", 180);
            spineListView.Columns.Add("Version", 80);
            spineListView.Columns.Add("Format", 65);
            spineListView.Columns.Add("Bones", 70);
            spineListView.Columns.Add("Animations", 90);
            spineListView.Columns.Add("Atlas pages", 85);
            spineListView.Columns.Add("Textures", 75);
            spineListView.Columns.Add("Resources", 100);
            spineListView.ItemSelectionChanged += spineListView_ItemSelectionChanged;
            var spineContextMenu = new ContextMenuStrip();
            spineContextMenu.Items.Add(new ToolStripMenuItem(Localization.Text("Export selected Spine"), null,
                spineExportSelected_Click));
            spineContextMenu.Items.Add(new ToolStripMenuItem(Localization.Text("Show original file"), null,
                spineShowOriginalFile_Click));
            spineListView.ContextMenuStrip = spineContextMenu;
            var spineMenuIndex = exportToolStripMenuItem.DropDownItems.IndexOf(toolStripSeparator2);
            exportToolStripMenuItem.DropDownItems.Insert(spineMenuIndex, new ToolStripMenuItem(Localization.Text("Spine"))
            {
                Enabled = false
            });
            exportToolStripMenuItem.DropDownItems.Insert(spineMenuIndex + 1,
                CreateSpineExportScopeMenu(Localization.Text("Export all Spine"), true));
            exportToolStripMenuItem.DropDownItems.Insert(spineMenuIndex + 2,
                CreateSpineExportScopeMenu(Localization.Text("Export selected Spine"), false));
            spineListView.MouseDown += (sender, args) =>
            {
                if (args.Button == MouseButtons.Right && spineListView.GetItemAt(args.X, args.Y) is { } item)
                    item.Selected = true;
            };
            spineTab.Controls.Add(spineListView);
            tabControl1.TabPages.Add(spineTab);

            spinePreviewPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Visible = false
            };
            spineCanvasPanel = new DoubleBufferedPanel
            {
                Dock = DockStyle.Fill
            };
            spinePreviewTextBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Bottom,
                Height = 112,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical
            };
            spinePreviewToolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                Padding = new Padding(8, 5, 8, 5),
                WrapContents = false
            };
            spineAnimationSelector = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 220,
                Height = 28,
                IntegralHeight = false,
                Margin = new Padding(0, 1, 8, 0)
            };
            spineAnimationSelector.SelectedIndexChanged += spineAnimationSelector_SelectedIndexChanged;
            spinePlayButton = new Button
            {
                Enabled = false,
                Text = "Play",
                Width = 76,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 1, 8, 0)
            };
            spinePlayButton.Click += spinePlayButton_Click;
            spineBonesVisible = new CheckBox
            {
                Checked = Properties.Settings.Default.showSpineBones,
                Text = "Bones",
                AutoSize = true,
                AccessibleName = "Show skeleton bones",
                Margin = new Padding(4, 6, 3, 3)
            };
            spineBonesVisible.CheckedChanged += (sender, args) =>
            {
                Properties.Settings.Default.showSpineBones = spineBonesVisible.Checked;
                Properties.Settings.Default.Save();
                spineCanvasPanel.Invalidate();
            };
            spinePreviewToolbar.Controls.Add(spineAnimationSelector);
            spinePreviewToolbar.Controls.Add(spinePlayButton);
            spinePreviewToolbar.Controls.Add(spineBonesVisible);
            spineCanvasPanel.Paint += spineCanvasPanel_Paint;
            spineAnimationTimer = new System.Windows.Forms.Timer { Interval = 33 };
            spineAnimationTimer.Tick += (sender, args) =>
            {
                spineAnimationTime += spineAnimationTimer.Interval / 1000f;
                var duration = spineScene?.GetAnimationDuration(spineAnimationSelector.SelectedItem as string) ?? 0;
                if (duration > 0 && spineAnimationTime >= duration)
                    spineAnimationTime %= duration;
                spineCanvasPanel.Invalidate();
            };
            FormClosed += (sender, args) =>
            {
                ReleaseSpineScene();
                spineAnimationTimer.Dispose();
            };
            spinePreviewPanel.Controls.Add(spineCanvasPanel);
            spinePreviewPanel.Controls.Add(spinePreviewTextBox);
            spinePreviewPanel.Controls.Add(spinePreviewToolbar);
            previewPanel.Controls.Add(spinePreviewPanel);
        }

        private sealed class DoubleBufferedPanel : Panel
        {
            public DoubleBufferedPanel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                UpdateStyles();
            }
        }

        private async void spineListView_ItemSelectionChanged(object sender, ListViewItemSelectionChangedEventArgs e)
        {
            if (!e.IsSelected || !(e.Item.Tag is ValueTuple<AssetItem, SpineDocument, List<string>, List<string>, string,
                List<(string Name, byte[] Data)>, List<(string Page, Texture2D Texture, Texture2D AlphaTexture)>> spineAsset))
                return;

            var document = spineAsset.Item2;
            var runtimeStatus = "Runtime 4.3 not used for this source version.";
            SpineDocument runtimeDocument = null;
            string runtimeError = null;
            var sourceVersion = document.Version;
            var wasConverted = false;
            var conversionSummary = string.Empty;
            var generation = ++spinePreviewGeneration;
            ReleaseSpineScene();
            var runtimeLoaded = false;
            ISpinePreviewScene loadedScene = null;
            if (spineAsset.Item1.Asset is TextAsset skeletonAsset &&
                (SpineDocument.IsRuntimeVersionSupported(document.Version) || IsSpineConversionVersionSupported(document.Version)))
            {
                var sourceFormat = document.Format;
                var requiresConversion = !SpineDocument.IsRuntimeVersionSupported(sourceVersion);
                runtimeStatus = requiresConversion ? $"Converting Spine {sourceVersion} to 4.3..." : $"Loading Spine Runtime {sourceVersion[..3]}...";
                spinePreviewTextBox.Text = runtimeStatus;
                var result = await Task.Run(() =>
                {
                    var bytes = skeletonAsset.m_Script;
                    var atlasData = spineAsset.Item6.Select(atlas => atlas.Data).ToList();
                    var conversionLossCount = 0;
                    var conversionImpact = "None";
                    var runtimeVersion = sourceVersion;
                    var runtimeFormat = sourceFormat;
                    var error = (string)null;
                    var scene = (ISpinePreviewScene)null;
                    var loaded = false;
                    try
                    {
                        if (requiresConversion)
                        {
                            var conversion = SpineDataConverter.ConvertToV43(bytes, atlasData);
                            bytes = conversion.SkeletonData;
                            atlasData = conversion.AtlasData.ToList();
                            conversionLossCount = conversion.LossCount;
                            conversionImpact = conversion.MaxImpact;
                            runtimeVersion = "4.3";
                            runtimeFormat = "JSON";
                        }
                        else
                        {
                            atlasData = atlasData.Select((atlas, index) => SpineDataConverter.NamespaceAtlasPages(atlas, index)).ToList();
                        }
                        loaded = SpineRuntimeReader.TryLoadScene(bytes, document.Name, runtimeVersion, runtimeFormat,
                            atlasData, out scene, out error);
                    }
                    catch (Exception ex)
                    {
                        error = ex.Message;
                    }
                    var pageTextures = new Dictionary<string, DirectBitmap>(StringComparer.OrdinalIgnoreCase);
                    if (loaded)
                    {
                        foreach (var entry in spineAsset.Item7)
                        {
                            if (pageTextures.ContainsKey(entry.Page) || entry.Texture == null)
                                continue;
                            try
                            {
                                var image = entry.Texture.ConvertToImage(true);
                                if (image == null)
                                    continue;
                                try
                                {
                                    var pixels = image.ConvertToBytes();
                                    if (Properties.Settings.Default.spineAlphaMask && entry.AlphaTexture != null && entry.AlphaTexture.ConvertToImage(true) is { } alphaImage)
                                    {
                                        using (alphaImage)
                                        {
                                            if (alphaImage.Width == image.Width && alphaImage.Height == image.Height)
                                            {
                                                var alphaPixels = alphaImage.ConvertToBytes();
                                                SpineTextureAlpha.Apply(pixels, alphaPixels);
                                            }
                                        }
                                    }
                                    pageTextures.Add(entry.Page, new DirectBitmap(pixels, entry.Texture.m_Width, entry.Texture.m_Height));
                                }
                                finally
                                {
                                    image.Dispose();
                                }
                            }
                            catch
                            {
                            }
                        }
                    }
                    return (Loaded: loaded, Scene: scene, Error: error, PageTextures: pageTextures,
                        Converted: requiresConversion, LossCount: conversionLossCount, Impact: conversionImpact);
                });
                if (generation != spinePreviewGeneration || !e.Item.Selected)
                {
                    result.Scene?.Dispose();
                    foreach (var texture in result.PageTextures.Values)
                        texture.Dispose();
                    return;
                }
                runtimeLoaded = result.Loaded;
                wasConverted = result.Converted;
                loadedScene = result.Scene;
                foreach (var texture in result.PageTextures)
                    spinePageTextures[texture.Key] = texture.Value;
                runtimeDocument = loadedScene?.Document;
                runtimeError = result.Error;
                if (result.Converted && result.LossCount > 0)
                    conversionSummary = $" Changes: {result.LossCount}, max impact: {result.Impact}.";
            }
            if (runtimeLoaded)
            {
                document = runtimeDocument;
                spineScene = loadedScene;
                spineAnimationSelector.Items.AddRange(document.Animations.Cast<object>().ToArray());
                if (spineAnimationSelector.Items.Count > 0)
                    spineAnimationSelector.SelectedIndex = 0;
                spinePlayButton.Enabled = spineAnimationSelector.Items.Count > 0;
                spineCanvasPanel.Invalidate();
                runtimeStatus = wasConverted
                    ? $"Converted from Spine {sourceVersion} and loaded by Runtime 4.3.{conversionSummary}"
                    : $"Loaded by Spine Runtime {document.Version[..3]}.";
            }
            else if (!string.IsNullOrEmpty(runtimeError))
            {
                runtimeStatus = $"Runtime load failed: {runtimeError}";
            }

            var hasMetadata = runtimeLoaded || document.Format == "JSON";
            spinePreviewTextBox.Text = $"{document.Name}\r\nSpine {document.Version}\r\n\r\n" +
                $"Format: {document.Format}\r\n{runtimeStatus}\r\n" +
                (hasMetadata
                    ? $"Bones: {document.Bones.Count}\r\nSlots: {document.Slots.Count}\r\nSkins: {document.Skins.Count}\r\nAnimations: {document.Animations.Count}"
                    : "Skeleton details require the versioned Spine Runtime.") + "\r\n\r\n" +
                $"Resources: {spineAsset.Item5}\r\n\r\n" +
                $"Atlas pages:\r\n{string.Join("\r\n", spineAsset.Item3)}\r\n\r\n" +
                $"Matched textures:\r\n{string.Join("\r\n", spineAsset.Item4)}\r\n\r\n" +
                (hasMetadata ? $"Animations:\r\n{string.Join("\r\n", document.Animations)}" : string.Empty);
            spinePreviewPanel.Visible = true;
            spinePreviewPanel.BringToFront();
        }

        private static bool IsSpineConversionVersionSupported(string version)
        {
            return version != null && (version.StartsWith("3.8", StringComparison.Ordinal) ||
                version.StartsWith("4.0", StringComparison.Ordinal) || version.StartsWith("4.1", StringComparison.Ordinal) ||
                version.StartsWith("4.2", StringComparison.Ordinal));
        }

        private void spineAnimationSelector_SelectedIndexChanged(object sender, EventArgs e)
        {
            spineAnimationTime = 0;
            spineCanvasPanel?.Invalidate();
        }

        private void spinePlayButton_Click(object sender, EventArgs e)
        {
            if (spineScene == null || spineAnimationSelector.SelectedItem == null)
                return;

            if (spineAnimationTimer.Enabled)
            {
                spineAnimationTimer.Stop();
                spinePlayButton.Text = "Play";
            }
            else
            {
                spineAnimationTimer.Start();
                spinePlayButton.Text = "Pause";
            }
        }

        private void spineCanvasPanel_Paint(object sender, PaintEventArgs e)
        {
            if (spineScene == null || spineCanvasPanel.ClientSize.Width <= 0 || spineCanvasPanel.ClientSize.Height <= 0)
                return;

            var animationName = spineAnimationSelector.SelectedItem as string;
            var triangles = spineScene.GetRenderTriangles(animationName, spineAnimationTime, true);
            var segments = spineBonesVisible.Checked ? spineScene.GetBoneSegments(animationName, spineAnimationTime, true) : Array.Empty<SpineBoneSegment>();
            if (segments.Count == 0 && triangles.Count == 0)
                return;

            var xs = segments.SelectMany(segment => new[] { segment.StartX, segment.EndX })
                .Concat(triangles.SelectMany(triangle => new[] { triangle.X1, triangle.X2, triangle.X3 })).ToArray();
            var ys = segments.SelectMany(segment => new[] { segment.StartY, segment.EndY })
                .Concat(triangles.SelectMany(triangle => new[] { triangle.Y1, triangle.Y2, triangle.Y3 })).ToArray();
            var minX = xs.Min();
            var maxX = xs.Max();
            var minY = ys.Min();
            var maxY = ys.Max();
            var worldWidth = Math.Max(maxX - minX, 1);
            var worldHeight = Math.Max(maxY - minY, 1);
            var scale = Math.Min((spineCanvasPanel.ClientSize.Width - 40f) / worldWidth,
                (spineCanvasPanel.ClientSize.Height - 40f) / worldHeight);
            if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0)
                return;

            var offsetX = (spineCanvasPanel.ClientSize.Width - worldWidth * scale) / 2f;
            var offsetY = (spineCanvasPanel.ClientSize.Height - worldHeight * scale) / 2f;
            PointF Map(float x, float y) => new PointF(offsetX + (x - minX) * scale,
                spineCanvasPanel.ClientSize.Height - offsetY - (y - minY) * scale);

            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            foreach (var triangle in triangles)
            {
                if (!spinePageTextures.TryGetValue(triangle.PageName, out var texture))
                    continue;
                DrawSpineTexturedTriangle(e.Graphics, texture.Bitmap,
                    Map(triangle.X1, triangle.Y1), Map(triangle.X2, triangle.Y2), Map(triangle.X3, triangle.Y3),
                    new PointF(triangle.U1 * texture.Width, triangle.V1 * texture.Height),
                    new PointF(triangle.U2 * texture.Width, triangle.V2 * texture.Height),
                    new PointF(triangle.U3 * texture.Width, triangle.V3 * texture.Height));
            }

            using var bonePen = new Pen(DrawingColor.FromArgb(88, 190, 235), 3);
            using var rootBrush = new SolidBrush(DrawingColor.FromArgb(255, 190, 88));
            using var jointBrush = new SolidBrush(DrawingColor.Gainsboro);
            foreach (var segment in segments)
            {
                var start = Map(segment.StartX, segment.StartY);
                var end = Map(segment.EndX, segment.EndY);
                if (segment.IsRoot)
                {
                    e.Graphics.FillEllipse(rootBrush, end.X - 5, end.Y - 5, 10, 10);
                    continue;
                }
                e.Graphics.DrawLine(bonePen, start, end);
                e.Graphics.FillEllipse(jointBrush, end.X - 3, end.Y - 3, 6, 6);
            }
        }

        private static void DrawSpineTexturedTriangle(Graphics graphics, Bitmap texture,
            PointF destination1, PointF destination2, PointF destination3,
            PointF source1, PointF source2, PointF source3)
        {
            var determinant = (source2.X - source1.X) * (source3.Y - source1.Y) -
                (source3.X - source1.X) * (source2.Y - source1.Y);
            if (Math.Abs(determinant) < 0.001f)
                return;

            var m11 = ((destination2.X - destination1.X) * (source3.Y - source1.Y) -
                (destination3.X - destination1.X) * (source2.Y - source1.Y)) / determinant;
            var m21 = ((source2.X - source1.X) * (destination3.X - destination1.X) -
                (source3.X - source1.X) * (destination2.X - destination1.X)) / determinant;
            var m12 = ((destination2.Y - destination1.Y) * (source3.Y - source1.Y) -
                (destination3.Y - destination1.Y) * (source2.Y - source1.Y)) / determinant;
            var m22 = ((source2.X - source1.X) * (destination3.Y - destination1.Y) -
                (source3.X - source1.X) * (destination2.Y - destination1.Y)) / determinant;
            var dx = destination1.X - m11 * source1.X - m21 * source1.Y;
            var dy = destination1.Y - m12 * source1.X - m22 * source1.Y;

            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddPolygon(new[] { destination1, destination2, destination3 });
            var state = graphics.Save();
            graphics.SetClip(path);
            using var transform = new System.Drawing.Drawing2D.Matrix(m11, m12, m21, m22, dx, dy);
            graphics.Transform = transform;
            graphics.DrawImage(texture, 0, 0, texture.Width, texture.Height);
            graphics.Restore(state);
        }

        private void ReleaseSpineScene()
        {
            spineAnimationTimer?.Stop();
            spineScene?.Dispose();
            spineScene = null;
            foreach (var texture in spinePageTextures.Values)
                texture.Dispose();
            spinePageTextures.Clear();
            spineAnimationSelector?.Items.Clear();
            if (spinePlayButton != null)
            {
                spinePlayButton.Enabled = false;
                spinePlayButton.Text = "Play";
            }
            spineAnimationTime = 0;
        }

        private void PopulateSpineList()
        {
            spineListView.BeginUpdate();
            spineListView.Items.Clear();
            var textAssets = exportableAssets.Where(item => item.Asset is TextAsset).ToArray();
            var atlases = textAssets
                .Select(item => (Item: item, TextAsset: (TextAsset)item.Asset,
                    Parsed: SpineAtlas.TryParse(((TextAsset)item.Asset).m_Script, out var atlas), Atlas: atlas))
                .Where(candidate => candidate.Parsed)
                .ToArray();
            var textures = exportableAssets.Where(item => item.Asset is Texture2D).ToArray();

            foreach (var assetItem in textAssets)
            {
                var textAsset = (TextAsset)assetItem.Asset;
                if (!SpineDocument.TryRead(textAsset.m_Script, assetItem.Text, out var document))
                    continue;

                var unityReferences = FindSpineUnityReferences(textAsset);
                var referencedAtlases = atlases
                    .Where(candidate => unityReferences.AtlasPages.ContainsKey(candidate.TextAsset))
                    .ToArray();
                var matchedAtlasAssets = (referencedAtlases.Length > 0 ? referencedAtlases : atlases
                    .Where(candidate => candidate.Item.SourceGroup == assetItem.SourceGroup &&
                        SameResourceStem(assetItem, candidate.Item))
                    .ToArray());
                var atlasPageInfo = matchedAtlasAssets.SelectMany((candidate, atlasIndex) => candidate.Atlas.Pages
                    .Select((page, pageIndex) => (Page: page, AtlasIndex: atlasIndex, PageIndex: pageIndex, AtlasAsset: candidate.TextAsset))).ToArray();
                var atlasPages = atlasPageInfo.Select(entry => entry.Page.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var pageTextureAssets = atlasPageInfo
                    .Select(entry =>
                    {
                        var page = entry.Page;
                        unityReferences.AtlasPages.TryGetValue(entry.AtlasAsset, out var referencedPages);
                        var referencedPage = referencedPages != null && entry.PageIndex < referencedPages.Count
                            ? referencedPages[entry.PageIndex]
                            : default;
                        var candidates = textures.Where(texture =>
                            referencedPage.Texture != null
                                ? ReferenceEquals(texture.Asset, referencedPage.Texture)
                                : texture.SourceGroup == assetItem.SourceGroup && SameResourceStem(page.Name, texture)).ToArray();
                        if (candidates.Length == 0 && referencedPage.Texture == null)
                            candidates = textures.Where(texture => SameResourceStem(page.Name, texture)).ToArray();
                        var textureIndex = referencedPage.Texture != null && candidates.Length > 0
                            ? 0
                            : SpineTextureMatcher.FindBestMatch(page.Width, page.Height,
                                candidates.Select(candidate => (((Texture2D)candidate.Asset).m_Width, ((Texture2D)candidate.Asset).m_Height)).ToArray());
                        var texture = textureIndex >= 0 ? candidates[textureIndex] : null;
                        var alphaName = Path.GetFileNameWithoutExtension(page.Name) + "[alpha]";
                        var alphaTexture = referencedPage.AlphaTexture != null
                            ? textures.FirstOrDefault(candidate => ReferenceEquals(candidate.Asset, referencedPage.AlphaTexture))
                            : textures.FirstOrDefault(candidate => candidate.SourceGroup == assetItem.SourceGroup &&
                            string.Equals(Path.GetFileNameWithoutExtension(candidate.Text), alphaName, StringComparison.OrdinalIgnoreCase) &&
                            (texture == null || ((Texture2D)candidate.Asset).m_Width == ((Texture2D)texture.Asset).m_Width &&
                                ((Texture2D)candidate.Asset).m_Height == ((Texture2D)texture.Asset).m_Height));
                        var pageKey = $"{page.Name}@AssetStudioAtlas{entry.AtlasIndex}";
                        return (Page: pageKey, Texture: texture?.Asset as Texture2D, AlphaTexture: alphaTexture?.Asset as Texture2D);
                    })
                    .Where(entry => entry.Texture != null)
                    .ToList();
                var matchedTextures = pageTextureAssets.Select(entry => entry.Texture.m_Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var resourceStatus = matchedAtlasAssets.Length == 0
                    ? "Atlas missing"
                    : pageTextureAssets.Count < atlasPageInfo.Length ? "Texture missing" : "Ready";

                var item = new ListViewItem(document.Name)
                {
                    Tag = (assetItem, document, atlasPages, matchedTextures, resourceStatus,
                        matchedAtlasAssets.Select(candidate => (Name: candidate.TextAsset.m_Name, Data: candidate.TextAsset.m_Script)).ToList(), pageTextureAssets)
                };
                item.SubItems.Add(document.Version);
                item.SubItems.Add(document.Format);
                item.SubItems.Add(document.Format == "JSON" ? document.Bones.Count.ToString() : "—");
                item.SubItems.Add(document.Format == "JSON" ? document.Animations.Count.ToString() : "—");
                item.SubItems.Add(atlasPages.Count.ToString());
                item.SubItems.Add(matchedTextures.Count.ToString());
                item.SubItems.Add(resourceStatus);
                spineListView.Items.Add(item);
            }
            spineListView.EndUpdate();
        }

        private sealed class SpineUnityReferences
        {
            public HashSet<TextAsset> Atlases { get; } = new HashSet<TextAsset>();
            public Dictionary<TextAsset, List<(Texture2D Texture, Texture2D AlphaTexture)>> AtlasPages { get; } =
                new Dictionary<TextAsset, List<(Texture2D Texture, Texture2D AlphaTexture)>>();
        }

        private static SpineUnityReferences FindSpineUnityReferences(TextAsset skeleton)
        {
            var result = new SpineUnityReferences();
            var monoBehaviours = skeleton.assetsFile.assetsManager.assetsFileList
                .SelectMany(file => file.Objects).OfType<MonoBehaviour>().ToArray();
            foreach (var skeletonData in monoBehaviours)
            {
                var data = skeletonData.ToType();
                var skeletonPointer = FindSerializedField(data, "skeletonJSON");
                if (!EnumerateSerializedPointers(skeletonPointer).Any(pointer => ReferenceEquals(ResolveSerializedPointer(skeletonData, pointer), skeleton)))
                    continue;

                foreach (var atlasPointer in EnumerateSerializedPointers(FindSerializedField(data, "atlasAssets")))
                {
                    if (ResolveSerializedPointer(skeletonData, atlasPointer) is not MonoBehaviour atlasAsset)
                        continue;
                    var atlasData = atlasAsset.ToType();
                    var atlasFile = EnumerateSerializedPointers(FindSerializedField(atlasData, "atlasFile"))
                        .Select(pointer => ResolveSerializedPointer(atlasAsset, pointer)).OfType<TextAsset>().FirstOrDefault();
                    if (atlasFile == null)
                        continue;

                    result.Atlases.Add(atlasFile);
                    var pageTextures = new List<(Texture2D Texture, Texture2D AlphaTexture)>();
                    foreach (var materialPointer in EnumerateSerializedPointers(FindSerializedField(atlasData, "materials")))
                    {
                        if (ResolveSerializedPointer(atlasAsset, materialPointer) is not Material material)
                            continue;
                        Texture2D mainTexture = null;
                        Texture2D alphaTexture = null;
                        foreach (var property in material.m_SavedProperties?.m_TexEnvs ?? Array.Empty<KeyValuePair<string, UnityTexEnv>>())
                        {
                            if (!property.Value.m_Texture.TryGet<Texture2D>(out var texture))
                                continue;
                            if (property.Key == "_MainTex")
                                mainTexture = texture;
                            else if (property.Key == "_AlphaTex")
                                alphaTexture = texture;
                        }
                        pageTextures.Add((mainTexture, alphaTexture));
                    }
                    result.AtlasPages[atlasFile] = pageTextures;
                }
            }
            return result;
        }

        private static object FindSerializedField(object value, string fieldName)
        {
            if (value is IDictionary dictionary)
            {
                if (dictionary.Contains(fieldName))
                    return dictionary[fieldName];
                foreach (DictionaryEntry entry in dictionary)
                {
                    var result = FindSerializedField(entry.Value, fieldName);
                    if (result != null)
                        return result;
                }
            }
            else if (value is IEnumerable sequence && value is not string)
            {
                foreach (var item in sequence)
                {
                    var result = FindSerializedField(item, fieldName);
                    if (result != null)
                        return result;
                }
            }
            return null;
        }

        private static IEnumerable<(int FileID, long PathID)> EnumerateSerializedPointers(object value)
        {
            if (value is IDictionary dictionary)
            {
                if (dictionary.Contains("m_FileID") && dictionary.Contains("m_PathID"))
                {
                    yield return (Convert.ToInt32(dictionary["m_FileID"], CultureInfo.InvariantCulture),
                        Convert.ToInt64(dictionary["m_PathID"], CultureInfo.InvariantCulture));
                    yield break;
                }
                foreach (DictionaryEntry entry in dictionary)
                    foreach (var pointer in EnumerateSerializedPointers(entry.Value))
                        yield return pointer;
            }
            else if (value is IEnumerable sequence && value is not string)
            {
                foreach (var item in sequence)
                    foreach (var pointer in EnumerateSerializedPointers(item))
                        yield return pointer;
            }
        }

        private static AssetStudio.Object ResolveSerializedPointer(AssetStudio.Object source,
            (int FileID, long PathID) pointer)
        {
            if (pointer.PathID == 0)
                return null;
            var file = source.assetsFile;
            if (pointer.FileID > 0)
            {
                if (pointer.FileID > file.m_Externals.Count)
                    return null;
                var fileName = file.m_Externals[pointer.FileID - 1].fileName;
                file = file.assetsManager.assetsFileList.FirstOrDefault(candidate =>
                    string.Equals(candidate.fileName, fileName, StringComparison.OrdinalIgnoreCase));
            }
            return file != null && file.ObjectsDic.TryGetValue(pointer.PathID, out var asset) ? asset : null;
        }

        private void spineExportSelected_Click(object sender, EventArgs e)
        {
            ExportSpineAssets(spineListView.SelectedItems.Cast<ListViewItem>(),
                Properties.Settings.Default.spineExportVersion, false);
        }

        private ToolStripMenuItem CreateSpineExportScopeMenu(string text, bool exportAll)
        {
            IEnumerable<ListViewItem> GetItems() => exportAll
                ? spineListView.Items.Cast<ListViewItem>()
                : spineListView.SelectedItems.Cast<ListViewItem>();

            var menu = new ToolStripMenuItem(text);
            menu.DropDownItems.Add(new ToolStripMenuItem(Localization.Text("Spine format"), null,
                (sender, args) => ExportSpineAssets(GetItems(), Properties.Settings.Default.spineExportVersion, false)));
            menu.DropDownItems.Add(new ToolStripMenuItem(Localization.Text("Unity-supported format"), null,
                (sender, args) => ExportSpineAssets(GetItems(), Properties.Settings.Default.spineExportVersion, true)));
            return menu;
        }

        private void spineShowOriginalFile_Click(object sender, EventArgs e)
        {
            if (spineListView.SelectedItems.Count == 0 ||
                spineListView.SelectedItems[0].Tag is not ValueTuple<AssetItem, SpineDocument, List<string>, List<string>, string,
                    List<(string Name, byte[] Data)>, List<(string Page, Texture2D Texture, Texture2D AlphaTexture)>> spineAsset)
                return;

            var sourcePath = spineAsset.Item1.SourceFile.originalPath ?? spineAsset.Item1.SourceFile.fullName;
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select, \"{sourcePath}\""));
        }

        private void ExportSpineAssets(IEnumerable<ListViewItem> items, string targetVersion, bool unityExtensions)
        {
            var spineAssets = items
                .Select(item => item.Tag)
                .OfType<ValueTuple<AssetItem, SpineDocument, List<string>, List<string>, string,
                    List<(string Name, byte[] Data)>, List<(string Page, Texture2D Texture, Texture2D AlphaTexture)>>>()
                .ToArray();
            if (spineAssets.Length == 0)
                return;

            var dialog = new OpenFolderDialog { Title = Localization.Text("Select the save folder") };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                foreach (var spineAsset in spineAssets)
                    ExportSpineAsset(spineAsset, dialog.Folder, targetVersion, unityExtensions);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Localization.Text("Spine export failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportSpineAsset(ValueTuple<AssetItem, SpineDocument, List<string>, List<string>, string,
            List<(string Name, byte[] Data)>, List<(string Page, Texture2D Texture, Texture2D AlphaTexture)>> spineAsset,
            string rootFolder, string targetVersion, bool unityExtensions)
        {
            var folder = Path.Combine(rootFolder, Path.GetFileNameWithoutExtension(spineAsset.Item1.Text));
            Directory.CreateDirectory(folder);
            var skeletonName = Path.GetFileName(spineAsset.Item1.Text);
            var sourceFormat = spineAsset.Item2.Format == "JSON" ? SpineConverter.Format.Json : SpineConverter.Format.Binary;
            if (unityExtensions)
            {
                if (skeletonName.EndsWith(".skel.bytes", StringComparison.OrdinalIgnoreCase))
                    skeletonName = skeletonName[..^".skel.bytes".Length];
                else if (skeletonName.EndsWith(".skel", StringComparison.OrdinalIgnoreCase) ||
                    skeletonName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    skeletonName = Path.GetFileNameWithoutExtension(skeletonName);
                skeletonName += sourceFormat == SpineConverter.Format.Json ? ".json" : ".skel.bytes";
            }
            else if (Path.GetExtension(skeletonName).Length == 0)
            {
                skeletonName += sourceFormat == SpineConverter.Format.Json ? ".json" : ".skel";
            }
            var sourceData = ((TextAsset)spineAsset.Item1.Asset).m_Script;
            var selectedAtlasIndexes = SpineDataConverter.SelectMatchingAtlasIndexes(sourceData,
                targetVersion, spineAsset.Item6);
            if (selectedAtlasIndexes.Count == 0)
                selectedAtlasIndexes = Enumerable.Range(0, spineAsset.Item6.Count).ToArray();
            var selectedAtlases = selectedAtlasIndexes.Select(index => (Index: index, Atlas: spineAsset.Item6[index])).ToArray();
            var conversion = SpineDataConverter.ConvertToVersion(sourceData,
                selectedAtlases.Select(item => item.Atlas.Data), targetVersion, sourceFormat);
            if (!unityExtensions)
                skeletonName = Path.ChangeExtension(skeletonName, sourceFormat == SpineConverter.Format.Json ? ".json" : ".skel");
            File.WriteAllBytes(Path.Combine(folder, skeletonName), conversion.SkeletonData);

            foreach (var atlas in conversion.AtlasData.Select((data, index) => (Data: data, Name: selectedAtlases[index].Atlas.Name)))
            {
                var atlasName = Path.GetFileName(atlas.Name);
                if (unityExtensions)
                {
                    if (atlasName.EndsWith(".atlas.txt", StringComparison.OrdinalIgnoreCase))
                        atlasName = atlasName[..^".atlas.txt".Length];
                    else if (atlasName.EndsWith(".atlas", StringComparison.OrdinalIgnoreCase))
                        atlasName = atlasName[..^".atlas".Length];
                    atlasName += ".atlas.txt";
                }
                File.WriteAllBytes(Path.Combine(folder, atlasName), atlas.Data);
            }

            foreach (var entry in spineAsset.Item7.Where(item => IsSelectedSpineAtlasPage(item.Page, selectedAtlasIndexes))
                .GroupBy(item => Path.GetFileName(item.Page.Split('@')[0]), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First()))
            {
                using var image = entry.Texture.ConvertToImage(true);
                if (image == null)
                    continue;
                var outputPath = Path.Combine(folder, Path.GetFileName(entry.Page.Split('@')[0]));
                if (!Properties.Settings.Default.spineAlphaMask || entry.AlphaTexture == null)
                {
                    using var output = File.Create(outputPath);
                    image.WriteToStream(output, ImageFormat.Png);
                    continue;
                }

                using var alphaImage = entry.AlphaTexture.ConvertToImage(true);
                if (alphaImage == null || alphaImage.Width != image.Width || alphaImage.Height != image.Height)
                {
                    using var output = File.Create(outputPath);
                    image.WriteToStream(output, ImageFormat.Png);
                    continue;
                }
                var pixels = image.ConvertToBytes();
                SpineTextureAlpha.Apply(pixels, alphaImage.ConvertToBytes());
                using var mergedImage = new SkiaSharp.SKBitmap(new SkiaSharp.SKImageInfo(image.Width, image.Height,
                    SkiaSharp.SKColorType.Bgra8888, SkiaSharp.SKAlphaType.Unpremul));
                Marshal.Copy(pixels, 0, mergedImage.GetPixels(), pixels.Length);
                using var mergedOutput = File.Create(outputPath);
                mergedImage.WriteToStream(mergedOutput, ImageFormat.Png);
            }

            StatusStripUpdate(Localization.Format("Finished exporting Spine: {0}", folder));
        }

        private static bool IsSelectedSpineAtlasPage(string pageName, IReadOnlyCollection<int> selectedAtlasIndexes)
        {
            const string marker = "@AssetStudioAtlas";
            var markerIndex = pageName.LastIndexOf(marker, StringComparison.Ordinal);
            return markerIndex >= 0 && int.TryParse(pageName[(markerIndex + marker.Length)..], out var index) && selectedAtlasIndexes.Contains(index);
        }

        private static bool SameResourceStem(AssetItem first, AssetItem second)
        {
            return SameResourceStem(first.Text, second.Text) ||
                !string.IsNullOrEmpty(first.Container) && SameResourceStem(first.Container, second.Text) ||
                !string.IsNullOrEmpty(second.Container) && SameResourceStem(first.Text, second.Container) ||
                !string.IsNullOrEmpty(first.Container) && !string.IsNullOrEmpty(second.Container) && SameResourceStem(first.Container, second.Container);
        }

        private static bool SameResourceStem(string pageName, AssetItem texture)
        {
            return SameResourceStem(pageName, texture.Text) ||
                !string.IsNullOrEmpty(texture.Container) && SameResourceStem(pageName, texture.Container);
        }

        private static bool SameResourceStem(string first, string second)
        {
            return !string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(second) &&
                string.Equals(Path.GetFileNameWithoutExtension(first), Path.GetFileNameWithoutExtension(second), StringComparison.OrdinalIgnoreCase);
        }

        private void ApplyTheme()
        {
            palette = Application.IsDarkModeEnabled ? ThemePalette.Dark : ThemePalette.Light;
            if (spineListView != null)
            {
                spineListView.BackColor = palette.Surface;
                spineListView.ForeColor = palette.Text;
                spinePreviewPanel.BackColor = palette.Surface;
                spinePreviewToolbar.BackColor = palette.Surface;
                spineCanvasPanel.BackColor = palette.Canvas;
                spinePreviewTextBox.BackColor = palette.Surface;
                spinePreviewTextBox.ForeColor = palette.Text;
                spineAnimationSelector.BackColor = palette.SearchField;
                spineAnimationSelector.ForeColor = palette.Text;
                spinePlayButton.BackColor = palette.Surface;
                spinePlayButton.ForeColor = palette.Text;
                spinePlayButton.FlatAppearance.BorderColor = palette.Border;
                spinePlayButton.FlatAppearance.MouseOverBackColor = palette.Hover;
                spineBonesVisible.BackColor = palette.Surface;
                spineBonesVisible.ForeColor = palette.Text;
            }
            // 高对比度模式下保留系统配色，不用自定义色板覆盖
            if (SystemInformation.HighContrast)
            {
                return;
            }

            BackColor = palette.Canvas;
            ForeColor = palette.Text;

            var renderer = new ToolStripProfessionalRenderer(new ThemeColorTable(palette)) { RoundedEdges = false };
            menuStrip1.Renderer = renderer;
            contextMenuStrip1.Renderer = renderer;
            statusStrip1.Renderer = renderer;
            menuStrip1.BackColor = palette.Surface;
            menuStrip1.ForeColor = palette.Text;
            contextMenuStrip1.BackColor = palette.Surface;
            contextMenuStrip1.ForeColor = palette.Text;

            splitContainer1.BackColor = palette.Canvas;
            splitContainer1.SplitterWidth = 6;
            splitContainerPreviewLog.BackColor = palette.Canvas;
            splitContainerPreviewLog.SplitterWidth = 6;

            foreach (var page in new[] { tabPage1, tabPage2, tabPage3, tabPage4, tabPage5 })
            {
                page.BackColor = palette.Surface;
                page.ForeColor = palette.Text;
            }
            tabControl1.ForeColor = palette.Text;
            tabControl2.ForeColor = palette.Text;

            sceneTreeView.BackColor = palette.Surface;
            sceneTreeView.ForeColor = palette.Text;
            assetListView.BackColor = palette.Surface;
            assetListView.ForeColor = palette.Text;
            classesListView.BackColor = palette.Surface;
            classesListView.ForeColor = palette.Text;

            foreach (var searchBox in new[] { treeSearch, listSearch })
            {
                searchBox.BackColor = palette.SearchField;
                searchBox.ForeColor = palette.Muted;
                searchBox.BorderStyle = BorderStyle.None;
            }

            // 深色下预览画布用近黑底色，避免浅灰块与深色外壳冲突
            if (palette.IsDark)
            {
                previewPanel.BackColor = DrawingColor.FromArgb(30, 30, 30);
                FMODpanel.BackColor = previewPanel.BackColor;
            }
            if (previewToolStrip != null)
            {
                previewToolStrip.Renderer = renderer;
                previewToolStrip.BackColor = palette.Surface;
                previewToolStrip.ForeColor = palette.Text;
                previewHint.ForeColor = palette.Muted;
            }
            fontPreviewBox.BackColor = palette.Surface;
            fontPreviewBox.ForeColor = palette.Text;

            progressbarPanel.BackColor = palette.Canvas;
            statusStrip1.BackColor = palette.Canvas;
            statusStrip1.ForeColor = palette.Muted;
            toolStripStatusLabel1.ForeColor = palette.Muted;
            debugLogControl.ApplyTheme(palette.Surface, tabControl2.BackColor, palette.Border, palette.Text);
        }

        private void InitializePreviewToolStrip()
        {
            previewContainer = new Panel { Dock = DockStyle.Fill, Visible = false };
            previewToolStrip = new ToolStrip
            {
                Dock = DockStyle.Bottom,
                GripStyle = ToolStripGripStyle.Hidden,
            };
            previewModeButtons = new[] { "Wireframe", "Solid", "Material Preview" }
                .Select((text, index) =>
                {
                    var button = new ToolStripButton(Localization.Text(text))
                    {
                        CheckOnClick = false,
                        Checked = index == (int)previewMode,
                        DisplayStyle = ToolStripItemDisplayStyle.Text
                    };
                    button.Click += (sender, args) => SetPreviewMode((PreviewMode)index);
                    return button;
                })
                .ToArray();
            previewToolStrip.Items.AddRange(previewModeButtons);
            previewTextureReferencesButton = new CheckBox
            {
                Appearance = Appearance.Button,
                AutoSize = true,
                Checked = false,
                Text = Localization.Text("References"),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Visible = false
            };
            previewTextureReferencesButton.CheckedChanged += (sender, args) =>
                previewMeshSplit.Panel2Collapsed = !previewTextureReferencesButton.Checked;
            var previewTabHeader = (Control)tabControl2.Parent;
            previewTabHeader.Controls.Add(previewTextureReferencesButton);
            previewTextureReferencesButton.BringToFront();
            previewTabHeader.Resize += (sender, args) => PositionTextureReferencesButton();
            PositionTextureReferencesButton();
            previewHint = new ToolStripLabel();
            previewToolStrip.Items.Add(previewHint);
            previewPanel.Controls.Remove(glControl1);
            previewMeshSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                Panel2Collapsed = true,
                Visible = false
            };
            glControl1.Dock = DockStyle.Fill;
            previewMeshSplit.Panel1.Controls.Add(glControl1);
            previewTextureReferences = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                HideSelection = false,
                MultiSelect = false,
                GridLines = true,
                ShowItemToolTips = true
            };
            previewTextureReferences.Columns.Add(Localization.Text("Mesh Part"), 75);
            previewTextureReferences.Columns.Add(Localization.Text("Material Slot"), 105);
            previewTextureReferences.Columns.Add(Localization.Text("Shader"), 130);
            previewTextureReferences.Columns.Add(Localization.Text("Shader Property"), 115);
            previewTextureReferences.Columns.Add(Localization.Text("Texture"), 140);
            previewTextureReferences.Columns.Add(Localization.Text("Material Channel"), 110);
            previewTextureReferences.Columns.Add(Localization.Text("Resolution"), 75);
            previewTextureReferences.Columns.Add(Localization.Text("Status"), 75);
            previewTextureReferences.DoubleClick += PreviewTextureReference_DoubleClick;
            previewMeshSplit.Panel2.Controls.Add(previewTextureReferences);
            previewContainer.Controls.Add(previewMeshSplit);
            previewContainer.Controls.Add(previewToolStrip);
            previewPanel.Controls.Add(previewContainer);
        }

        private void PositionTextureReferencesButton()
        {
            if (previewTextureReferencesButton == null || tabControl2?.Parent == null)
                return;

            previewTextureReferencesButton.Location = new Point(
                tabControl2.Parent.ClientSize.Width - previewTextureReferencesButton.Width - 6,
                tabControl2.Top + 2);
        }

        private void SetPreviewMode(PreviewMode mode)
        {
            previewMode = mode;
            if (previewModeButtons != null)
            {
                for (int i = 0; i < previewModeButtons.Length; i++)
                    previewModeButtons[i].Checked = i == (int)mode;
            }
            if (mode == PreviewMode.Material && glControlLoaded && glControl1.Visible)
            {
                glControl1.MakeCurrent();
                _ = LoadPreviewTexturesAsync(meshPreviewGeneration);
            }
            UpdatePreviewHint();
            if (glControl1.Visible)
                glControl1.Invalidate();
        }

        private void UpdatePreviewHint()
        {
            if (previewHint != null && glControlLoaded)
                previewHint.Text = Localization.Text("Left: rotate | Right: move | Wheel: zoom | Ctrl+W: wireframe | Ctrl+S: shading mode | Ctrl+N: normals");
        }

        private DrawingColor SearchTextColor => SystemInformation.HighContrast ? SystemColors.WindowText : palette.Text;

        private DrawingColor SearchMutedColor => SystemInformation.HighContrast ? SystemColors.GrayText : palette.Muted;

        private void themeMenuItem_Click(object sender, EventArgs e)
        {
            var colorMode = (string)((ToolStripMenuItem)sender).Tag;
            if (colorMode == Properties.Settings.Default.colorMode)
            {
                return;
            }
            Properties.Settings.Default.colorMode = colorMode;
            Properties.Settings.Default.Save();
            foreach (ToolStripMenuItem item in themeMenu.DropDownItems)
            {
                item.Checked = (string)item.Tag == colorMode;
            }
            // SetColorMode 只在启动时生效，询问是否立即重启
            var answer = MessageBox.Show(this, Localization.Text("Restart to apply the new theme. Restart now?"), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer == DialogResult.Yes)
            {
                Application.Restart();
                Environment.Exit(0);
            }
        }

        private sealed class ThemePalette
        {
            public static readonly ThemePalette Light = new ThemePalette(false, DrawingColor.FromArgb(255, 255, 255),
                DrawingColor.FromArgb(243, 243, 243), DrawingColor.FromArgb(27, 27, 27), DrawingColor.FromArgb(97, 97, 97),
                DrawingColor.FromArgb(230, 230, 230), DrawingColor.FromArgb(246, 246, 246),
                DrawingColor.FromArgb(250, 250, 250));
            public static readonly ThemePalette Dark = new ThemePalette(true, DrawingColor.FromArgb(32, 32, 32),
                DrawingColor.FromArgb(28, 28, 28), DrawingColor.FromArgb(245, 245, 245), DrawingColor.FromArgb(168, 168, 168),
                DrawingColor.FromArgb(58, 58, 58), DrawingColor.FromArgb(45, 45, 45),
                DrawingColor.FromArgb(43, 43, 43));

            private ThemePalette(bool isDark, DrawingColor surface, DrawingColor canvas, DrawingColor text, DrawingColor muted,
                DrawingColor border, DrawingColor hover, DrawingColor searchField)
            {
                IsDark = isDark;
                Surface = surface;
                Canvas = canvas;
                Text = text;
                Muted = muted;
                Border = border;
                Hover = hover;
                SearchField = searchField;
            }

            public bool IsDark { get; }
            public DrawingColor Surface { get; }
            public DrawingColor Canvas { get; }
            public DrawingColor Text { get; }
            public DrawingColor Muted { get; }
            public DrawingColor Border { get; }
            public DrawingColor Hover { get; }
            public DrawingColor SearchField { get; }
        }

        private sealed class ThemeColorTable : ProfessionalColorTable
        {
            private readonly ThemePalette palette;

            public ThemeColorTable(ThemePalette themePalette)
            {
                palette = themePalette;
            }

            public override DrawingColor MenuStripGradientBegin => palette.Surface;
            public override DrawingColor MenuStripGradientEnd => palette.Surface;
            public override DrawingColor StatusStripGradientBegin => palette.Canvas;
            public override DrawingColor StatusStripGradientEnd => palette.Canvas;
            public override DrawingColor ToolStripDropDownBackground => palette.Surface;
            public override DrawingColor ImageMarginGradientBegin => palette.Surface;
            public override DrawingColor ImageMarginGradientMiddle => palette.Surface;
            public override DrawingColor ImageMarginGradientEnd => palette.Surface;
            public override DrawingColor MenuBorder => palette.Border;
            public override DrawingColor MenuItemBorder => palette.Border;
            public override DrawingColor MenuItemSelected => palette.Hover;
            public override DrawingColor MenuItemSelectedGradientBegin => palette.Hover;
            public override DrawingColor MenuItemSelectedGradientEnd => palette.Hover;
            public override DrawingColor MenuItemPressedGradientBegin => palette.Hover;
            public override DrawingColor MenuItemPressedGradientMiddle => palette.Hover;
            public override DrawingColor MenuItemPressedGradientEnd => palette.Hover;
            public override DrawingColor SeparatorDark => palette.Border;
            public override DrawingColor SeparatorLight => palette.Surface;
        }

        private ToolStripMenuItem CreateLanguageItem(string text, string language)
        {
            var item = new ToolStripMenuItem(text) { Tag = language, CheckOnClick = true };
            item.Click += (sender, args) => ChangeLanguage((string)((ToolStripMenuItem)sender).Tag);
            return item;
        }

        private void ChangeLanguage(string language)
        {
            Localization.SetLanguage(language);
            Properties.Settings.Default.language = Localization.Language;
            Properties.Settings.Default.Save();
            Localization.Apply(this);
            Localization.Apply(menuStrip1.Items);
            Localization.Apply(contextMenuStrip1.Items);
            var types = filterTypeButton.DropDownItems
                .OfType<ToolStripMenuItem>()
                .Where(item => item.Tag is ClassIDType)
                .Select(item => (ClassIDType)item.Tag)
                .ToArray();
            if (allTypesFilterItem != null)
            {
                var selectedTypes = GetSelectedTypes();
                PopulateTypeFilterMenu(types, selectedTypes);
                Localization.Apply(filterTypeButton.DropDownItems);
            }
            UpdateTypeFilterButton();
            languageMenu.Text = Localization.Text("Language");
            foreach (ToolStripMenuItem item in languageMenu.DropDownItems)
            {
                item.Text = Localization.AvailableLanguages().FirstOrDefault(language => language.Code == (string)item.Tag).Name ?? (string)item.Tag;
            }
            foreach (ToolStripMenuItem item in languageMenu.DropDownItems)
            {
                item.Checked = (string)item.Tag == Localization.Language;
            }
            toolStripStatusLabel1.Text = Localization.Text("Ready to go");
        }

        private async void saveAssetMap_Click(object sender, EventArgs e)
        {
            if (assetsManager.assetsFileList.Count == 0)
            {
                MessageBox.Show(this, Localization.Text("Load Unity assets before creating an index."), "AssetMap", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dialog = new SaveFileDialog { Filter = Localization.Text("AssetMap files (*.assetmap.json)|*.assetmap.json"), DefaultExt = "assetmap.json", AddExtension = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    StatusStripUpdate(Localization.Text("Creating AssetMap: calculating SHA-256 for all objects..."));
                    var map = await Task.Run(() => AssetMapService.Create(assetsManager.assetsFileList));
                    AssetMapService.Save(map, dialog.FileName);
                    StatusStripUpdate(Localization.Format("AssetMap saved: {0} objects", map.Assets.Count));
                }
                catch (Exception exception)
                {
                    MessageBox.Show(this, exception.Message, Localization.Text("Unable to create AssetMap"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void compareAssetMap_Click(object sender, EventArgs e)
        {
            if (assetsManager.assetsFileList.Count == 0)
            {
                MessageBox.Show(this, Localization.Text("Load Unity assets before comparing an index."), "AssetMap", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dialog = new OpenFileDialog { Filter = Localization.Text("AssetMap files (*.assetmap.json)|*.assetmap.json"), CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    StatusStripUpdate(Localization.Text("Comparing AssetMap..."));
                    var previous = await Task.Run(() => AssetMapService.Load(dialog.FileName));
                    var current = await Task.Run(() => AssetMapService.Create(assetsManager.assetsFileList));
                    var results = AssetMapService.Compare(previous, current);
                    using (var resultsForm = new AssetMapResultsForm(results)) resultsForm.ShowDialog(this);
                    StatusStripUpdate(Localization.Format("AssetMap comparison complete: {0} differences", results.Count));
                }
                catch (Exception exception)
                {
                    MessageBox.Show(this, exception.Message, Localization.Text("Unable to compare AssetMap"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void AssetStudioGUIForm_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Move;
            }
        }

        private async void AssetStudioGUIForm_DragDrop(object sender, DragEventArgs e)
        {
            var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (paths.Length > 0)
            {
                if (paths.Any(Directory.Exists))
                {
                    await LoadAssetsAsync(token =>
                    {
                        foreach (var path in paths)
                        {
                            if (Directory.Exists(path))
                            {
                                assetsManager.LoadFolder(path, token);
                            }
                            else
                            {
                                assetsManager.LoadFiles(token, path);
                            }
                        }
                    });
                }
                else
                {
                    await LoadAssetsAsync(token => assetsManager.LoadFiles(token, paths));
                }
            }
        }

        private async void loadFile_Click(object sender, EventArgs e)
        {
            openFileDialog1.InitialDirectory = openDirectoryBackup;
            if (openFileDialog1.ShowDialog(this) == DialogResult.OK)
            {
                openDirectoryBackup = Path.GetDirectoryName(openFileDialog1.FileNames[0]);
                var files = openFileDialog1.FileNames;
                await LoadAssetsAsync(token => assetsManager.LoadFiles(token, files));
            }
        }

        private async void loadFolder_Click(object sender, EventArgs e)
        {
            var openFolderDialog = new OpenFolderDialog();
            openFolderDialog.InitialFolder = openDirectoryBackup;
            if (openFolderDialog.ShowDialog(this) == DialogResult.OK)
            {
                openDirectoryBackup = openFolderDialog.Folder;
                var folder = openFolderDialog.Folder;
                await LoadAssetsAsync(token => assetsManager.LoadFolder(folder, token));
            }
        }

        private async Task LoadAssetsAsync(Action<CancellationToken> load)
        {
            if (isLoadingAssets && loadCancellation.IsCancellationRequested)
            {
                await loadTask;
            }

            pendingAssetLoads.Enqueue((load, specifyUnityVersion.Text));
            if (isLoadingAssets)
            {
                await loadTask;
                return;
            }

            ResetForm(!incrementalLoadingMenuItem.Checked);
            isLoadingAssets = true;
            loadTask = ProcessPendingAssetLoadsAsync();
            await loadTask;
        }

        private async Task ProcessPendingAssetLoadsAsync()
        {
            loadCancellation = new CancellationTokenSource();
            clearCacheToolStripMenuItem.Enabled = false;
            cancelLoadToolStripMenuItem.Enabled = true;
            try
            {
                var cancellationToken = loadCancellation.Token;
                while (true)
                {
                    while (pendingAssetLoads.Count > 0)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var pendingLoad = pendingAssetLoads.Dequeue();
                        assetsManager.SpecifyUnityVersion = pendingLoad.UnityVersion;
                        await Task.Run(() => pendingLoad.Load(cancellationToken));
                    }

                    cancelLoadToolStripMenuItem.Enabled = false;
                    await BuildAssetStructures();
                    if (pendingAssetLoads.Count == 0)
                    {
                        break;
                    }
                    cancelLoadToolStripMenuItem.Enabled = true;
                }
            }
            catch (OperationCanceledException)
            {
                pendingAssetLoads.Clear();
                await BuildAssetStructures();
                StatusStripUpdate("Loading cancelled.");
            }
            finally
            {
                pendingAssetLoads.Clear();
                loadCancellation.Dispose();
                loadCancellation = null;
                isLoadingAssets = false;
                clearCacheToolStripMenuItem.Enabled = true;
                cancelLoadToolStripMenuItem.Enabled = false;
            }
        }

        private void clearCacheToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ResetForm();
            StatusStripUpdate("Cache cleared.");
        }

        private void cancelLoadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            pendingAssetLoads.Clear();
            loadCancellation?.Cancel();
        }

        private async void extractFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog(this) == DialogResult.OK)
            {
                var saveFolderDialog = new OpenFolderDialog();
                saveFolderDialog.Title = Localization.Text("Select the save folder");
                if (saveFolderDialog.ShowDialog(this) == DialogResult.OK)
                {
                    var fileNames = openFileDialog1.FileNames;
                    var savePath = saveFolderDialog.Folder;
                    var extractedCount = await Task.Run(() => ExtractFile(fileNames, savePath));
                    StatusStripUpdate(Localization.Format("Finished extracting {0} files.", extractedCount));
                }
            }
        }

        private async void extractFolderToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var openFolderDialog = new OpenFolderDialog();
            if (openFolderDialog.ShowDialog(this) == DialogResult.OK)
            {
                var saveFolderDialog = new OpenFolderDialog();
                saveFolderDialog.Title = Localization.Text("Select the save folder");
                if (saveFolderDialog.ShowDialog(this) == DialogResult.OK)
                {
                    var path = openFolderDialog.Folder;
                    var savePath = saveFolderDialog.Folder;
                    var extractedCount = await Task.Run(() => ExtractFolder(path, savePath));
                    StatusStripUpdate(Localization.Format("Finished extracting {0} files.", extractedCount));
                }
            }
        }

        private async Task BuildAssetStructures()
        {
            if (assetsManager.assetsFileList.Count == 0)
            {
                StatusStripUpdate("No Unity file can be loaded.");
                return;
            }

            (var productName, var treeNodeCollection) = await Task.Run(() => BuildAssetData());
            var typeMap = await Task.Run(() => BuildClassStructure());

            if (!string.IsNullOrEmpty(productName))
            {
                Text = $"AssetStudioGUI v{Application.ProductVersion} - {productName} - {assetsManager.assetsFileList[0].unityVersion} - {assetsManager.assetsFileList[0].m_TargetPlatform}";
            }
            else
            {
                Text = $"AssetStudioGUI v{Application.ProductVersion} - no productName - {assetsManager.assetsFileList[0].unityVersion} - {assetsManager.assetsFileList[0].m_TargetPlatform}";
            }

            assetListView.VirtualListSize = visibleAssets.Count;
            PopulateSpineList();

            sceneTreeModel.AddRange(treeNodeCollection);
            UpdateSceneTree();
            treeNodeCollection.Clear();

            classesListView.BeginUpdate();
            foreach (var version in typeMap)
            {
                var versionGroup = new ListViewGroup(version.Key);
                classesListView.Groups.Add(versionGroup);

                foreach (var uclass in version.Value)
                {
                    uclass.Value.Group = versionGroup;
                    classesListView.Items.Add(uclass.Value);
                }
            }
            typeMap.Clear();
            classesListView.EndUpdate();

            var types = exportableAssets.Select(x => x.Type).Distinct().OrderBy(x => x.ToString()).ToArray();
            PopulateTypeFilterMenu(types, new HashSet<ClassIDType>());
            UpdateTypeFilterButton();
            var log = $"Finished loading {assetsManager.assetsFileList.Count} files with {visibleAssets.Count} exportable assets";
            var m_ObjectsCount = assetsManager.assetsFileList.Sum(x => x.m_Objects.Count);
            var objectsCount = assetsManager.assetsFileList.Sum(x => x.Objects.Count);
            if (m_ObjectsCount != objectsCount)
            {
                log += $" and {m_ObjectsCount - objectsCount} assets failed to read";
            }
            StatusStripUpdate(log);
        }

        private void PopulateTypeFilterMenu(IEnumerable<ClassIDType> types, HashSet<ClassIDType> selectedTypes)
        {
            filterTypeButton.DropDownItems.Clear();
            allTypesFilterItem = new ToolStripMenuItem(Localization.Text("All"))
            {
                CheckOnClick = true,
                Checked = selectedTypes.Count == 0
            };
            allTypesFilterItem.Click += typeFilterMenuItem_Click;
            filterTypeButton.DropDownItems.Add(allTypesFilterItem);
            var typeItems = types.ToArray();
            if (typeItems.Length == 0)
            {
                return;
            }
            filterTypeButton.DropDownItems.Add(new ToolStripSeparator());
            foreach (var type in typeItems)
            {
                var item = new ToolStripMenuItem(type.ToString())
                {
                    CheckOnClick = true,
                    Checked = selectedTypes.Contains(type),
                    Tag = type
                };
                item.Click += typeFilterMenuItem_Click;
                filterTypeButton.DropDownItems.Add(item);
            }
        }

        private HashSet<ClassIDType> GetSelectedTypes()
        {
            return filterTypeButton.DropDownItems
                .OfType<ToolStripMenuItem>()
                .Where(item => item.Tag is ClassIDType && item.Checked)
                .Select(item => (ClassIDType)item.Tag)
                .ToHashSet();
        }

        private void typeFilterMenuItem_Click(object sender, EventArgs e)
        {
            if (updatingTypeFilter)
            {
                return;
            }
            updatingTypeFilter = true;
            try
            {
                var selectedTypes = GetSelectedTypes();
                if (sender == allTypesFilterItem || selectedTypes.Count == 0)
                {
                    allTypesFilterItem.Checked = true;
                    foreach (ToolStripMenuItem item in filterTypeButton.DropDownItems.OfType<ToolStripMenuItem>())
                    {
                        if (item.Tag is ClassIDType) item.Checked = false;
                    }
                }
                else
                {
                    allTypesFilterItem.Checked = false;
                }
            }
            finally
            {
                updatingTypeFilter = false;
            }
            UpdateTypeFilterButton();
            FilterAssetList();
        }

        private void UpdateTypeFilterButton()
        {
            var selectedTypes = GetSelectedTypes().OrderBy(type => type.ToString()).ToArray();
            filterTypeButton.ToolTipText = selectedTypes.Length == 0
                ? Localization.Text("All")
                : string.Join(", ", selectedTypes);
        }

        private void filterTypeDropDown_MouseLeave(object sender, EventArgs e)
        {
            BeginInvoke(new Action(() =>
            {
                var cursor = Cursor.Position;
                var ownItemBounds = menuStrip1.RectangleToScreen(filterTypeButton.Bounds);
                // 移回筛选菜单自身时保持打开，只有移出下拉和自身范围才关闭
                if (filterTypeButton.DropDown.Visible
                    && !filterTypeButton.DropDown.Bounds.Contains(cursor)
                    && !ownItemBounds.Contains(cursor))
                {
                    filterTypeButton.DropDown.Close();
                }
            }));
        }

        private void filterTypeDropDown_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                filterTypeButton.DropDown.Close();
                e.Handled = true;
            }
        }

        private void AssetStudioForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (glControl1.Visible)
            {
                if (e.Control)
                {
                    switch (e.KeyCode)
                    {
                        case Keys.W:
                            SetPreviewMode(PreviewMode.Wireframe);
                            glControl1.Invalidate();
                            break;
                        case Keys.S:
                            SetPreviewMode((PreviewMode)(((int)previewMode + 1) % previewModeButtons.Length));
                            glControl1.Invalidate();
                            break;
                        case Keys.N:
                            normalMode = (normalMode + 1) % 2;
                            _ = ToggleNormalModeAsync(meshPreviewGeneration);
                            break;
                    }
                }
            }
            else if (previewPanel.Visible)
            {
                if (e.Control)
                {
                    var need = false;
                    switch (e.KeyCode)
                    {
                        case Keys.B:
                            textureChannels[0] = !textureChannels[0];
                            need = true;
                            break;
                        case Keys.G:
                            textureChannels[1] = !textureChannels[1];
                            need = true;
                            break;
                        case Keys.R:
                            textureChannels[2] = !textureChannels[2];
                            need = true;
                            break;
                        case Keys.A:
                            textureChannels[3] = !textureChannels[3];
                            need = true;
                            break;
                    }
                    if (need)
                    {
                        if (lastSelectedItem != null)
                        {
                            PreviewAsset(lastSelectedItem);
                            assetInfoLabel.Text = lastSelectedItem.InfoText;
                        }
                    }
                }
            }
        }

        private void exportClassStructuresMenuItem_Click(object sender, EventArgs e)
        {
            if (classesListView.Items.Count > 0)
            {
                var saveFolderDialog = new OpenFolderDialog();
                if (saveFolderDialog.ShowDialog(this) == DialogResult.OK)
                {
                    var savePath = saveFolderDialog.Folder;
                    var count = classesListView.Items.Count;
                    int i = 0;
                    Progress.Reset();
                    foreach (TypeTreeItem item in classesListView.Items)
                    {
                        var versionPath = Path.Combine(savePath, item.Group.Header);
                        Directory.CreateDirectory(versionPath);

                        var saveFile = $"{versionPath}{Path.DirectorySeparatorChar}{item.SubItems[1].Text} {item.Text}.txt";
                        File.WriteAllText(saveFile, item.ToString());

                        Progress.Report(++i, count);
                    }

                    StatusStripUpdate("Finished exporting class structures");
                }
            }
        }

        private void displayAll_CheckedChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.displayAll = displayAll.Checked;
            Properties.Settings.Default.Save();
        }

        private void enablePreview_Check(object sender, EventArgs e)
        {
            if (lastSelectedItem != null)
            {
                switch (lastSelectedItem.Type)
                {
                    case ClassIDType.Texture2D:
                    case ClassIDType.Texture2DArrayImage:
                    case ClassIDType.Sprite:
                        {
                            if (enablePreview.Checked && imageTexture != null)
                            {
                                previewPanel.BackgroundImage = imageTexture.Bitmap;
                            }
                            else
                            {
                                previewPanel.BackgroundImage = Properties.Resources.preview;
                                previewPanel.BackgroundImageLayout = ImageLayout.Center;
                            }
                        }
                        break;
                    case ClassIDType.Shader:
                    case ClassIDType.TextAsset:
                    case ClassIDType.MonoBehaviour:
                        textPreviewBox.Visible = !textPreviewBox.Visible;
                        break;
                    case ClassIDType.Font:
                        fontPreviewBox.Visible = !fontPreviewBox.Visible;
                        break;
                    case ClassIDType.AudioClip:
                        {
                            FMODpanel.Visible = !FMODpanel.Visible;

                            if (sound != null && channel != null)
                            {
                                var result = channel.isPlaying(out var playing);
                                if (result == FMOD.RESULT.OK && playing)
                                {
                                    channel.stop();
                                    FMODreset();
                                }
                            }
                            else if (FMODpanel.Visible)
                            {
                                PreviewAsset(lastSelectedItem);
                            }

                            break;
                        }

                }

            }
            else if (lastSelectedItem != null && enablePreview.Checked)
            {
                PreviewAsset(lastSelectedItem);
            }

            Properties.Settings.Default.enablePreview = enablePreview.Checked;
            Properties.Settings.Default.Save();
        }

        private void displayAssetInfo_Check(object sender, EventArgs e)
        {
            if (displayInfo.Checked && assetInfoLabel.Text != null)
            {
                assetInfoLabel.Visible = true;
            }
            else
            {
                assetInfoLabel.Visible = false;
            }

            Properties.Settings.Default.displayInfo = displayInfo.Checked;
            Properties.Settings.Default.Save();
        }

        private void showExpOpt_Click(object sender, EventArgs e)
        {
            var exportOpt = new ExportOptions();
            exportOpt.ShowDialog(this);
        }

        private void assetListView_RetrieveVirtualItem(object sender, RetrieveVirtualItemEventArgs e)
        {
            e.Item = visibleAssets[e.ItemIndex];
        }

        private void tabPageSelected(object sender, TabControlEventArgs e)
        {
            switch (e.TabPageIndex)
            {
                case 0:
                    treeSearch.Select();
                    break;
                case 1:
                    listSearch.Select();
                    break;
            }
        }

        private void treeSearch_Enter(object sender, EventArgs e)
        {
            if (treeSearch.Text == Localization.Text(" Search "))
            {
                treeSearch.Text = "";
                treeSearch.ForeColor = SearchTextColor;
            }
        }

        private void treeSearch_Leave(object sender, EventArgs e)
        {
            if (treeSearch.Text == "")
            {
                treeSearch.Text = Localization.Text(" Search ");
                treeSearch.ForeColor = SearchMutedColor;
            }
        }

        private void treeSearch_TextChanged(object sender, EventArgs e)
        {
            treeSrcResults.Clear();
            nextGObject = 0;
        }

        private void treeSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if (treeSrcResults.Count == 0)
                {
                    foreach (TreeNode node in sceneTreeView.Nodes)
                    {
                        TreeNodeSearch(node);
                    }
                }
                if (treeSrcResults.Count > 0)
                {
                    if (nextGObject >= treeSrcResults.Count)
                    {
                        nextGObject = 0;
                    }
                    treeSrcResults[nextGObject].EnsureVisible();
                    sceneTreeView.SelectedNode = treeSrcResults[nextGObject];
                    nextGObject++;
                }
            }
        }

        private void TreeNodeSearch(TreeNode treeNode)
        {
            if (treeNode.Text.IndexOf(treeSearch.Text, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                treeSrcResults.Add(treeNode);
            }

            foreach (TreeNode node in treeNode.Nodes)
            {
                TreeNodeSearch(node);
            }
        }

        private void sceneTreeView_AfterCheck(object sender, TreeViewEventArgs e)
        {
            foreach (TreeNode childNode in e.Node.Nodes)
            {
                childNode.Checked = e.Node.Checked;
            }
        }

        private void listSearch_Enter(object sender, EventArgs e)
        {
            if (listSearch.Text == Localization.Text(" Filter "))
            {
                listSearch.Text = "";
                listSearch.ForeColor = SearchTextColor;
                enableFiltering = true;
            }
        }

        private void listSearch_Leave(object sender, EventArgs e)
        {
            if (listSearch.Text == "")
            {
                enableFiltering = false;
                listSearch.Text = Localization.Text(" Filter ");
                listSearch.ForeColor = SearchMutedColor;
            }
        }

        private void ListSearchTextChanged(object sender, EventArgs e)
        {
            if (enableFiltering)
            {
                if (delayTimer.Enabled)
                {
                    delayTimer.Stop();
                    delayTimer.Start();
                }
                else
                {
                    delayTimer.Start();
                }
            }
        }

        private void delayTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            delayTimer.Stop();
            Invoke(new Action(FilterAssetList));
        }

        private void assetListView_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (sortColumn != e.Column)
            {
                reverseSort = false;
            }
            else
            {
                reverseSort = !reverseSort;
            }
            sortColumn = e.Column;
            assetListView.BeginUpdate();
            assetListView.SelectedIndices.Clear();
            if (sortColumn == 5) //FullSize
            {
                visibleAssets.Sort((a, b) =>
                {
                    var asf = a.FullSize;
                    var bsf = b.FullSize;
                    return reverseSort ? bsf.CompareTo(asf) : asf.CompareTo(bsf);
                });
            }
            else if (sortColumn == 4) // PathID
            {
                visibleAssets.Sort((x, y) =>
                {
                    long pathID_X = x.m_PathID;
                    long pathID_Y = y.m_PathID;
                    return reverseSort ? pathID_Y.CompareTo(pathID_X) : pathID_X.CompareTo(pathID_Y);
                });
            }
            else
            {
                visibleAssets.Sort((a, b) =>
                {
                    var at = a.SubItems[sortColumn].Text;
                    var bt = b.SubItems[sortColumn].Text;
                    return reverseSort ? bt.CompareTo(at) : at.CompareTo(bt);
                });
            }
            assetListView.EndUpdate();
        }

        private void selectAsset(object sender, ListViewItemSelectionChangedEventArgs e)
        {
            spinePreviewGeneration++;
            ReleaseSpineScene();
            spinePreviewPanel.Visible = false;
            meshPreviewGeneration++;
            previewContainer.Visible = false;
            previewMeshSplit.Visible = false;
            previewTextureReferencesButton.Checked = false;
            previewTextureReferencesButton.Visible = false;
            previewPanel.BackgroundImage = Properties.Resources.preview;
            previewPanel.BackgroundImageLayout = ImageLayout.Center;
            classTextBox.Visible = false;
            assetInfoLabel.Visible = false;
            assetInfoLabel.Text = null;
            textPreviewBox.Visible = false;
            fontPreviewBox.Visible = false;
            FMODpanel.Visible = false;
            glControl1.Visible = false;
            StatusStripUpdate("");

            FMODreset();

            lastSelectedItem = e.Item as AssetItem;
            if (lastSelectedItem == null)
            {
                return;
            }

            if (e.IsSelected)
            {
                if (tabControl2.SelectedIndex == 1)
                {
                    dumpTextBox.Text = DumpAsset(lastSelectedItem.Asset);
                }
                if (enablePreview.Checked)
                {
                    PreviewAsset(lastSelectedItem);
                    if (displayInfo.Checked && lastSelectedItem.InfoText != null)
                    {
                        assetInfoLabel.Text = lastSelectedItem.InfoText;
                        assetInfoLabel.Visible = true;
                    }
                }
            }
        }

        private void classesListView_ItemSelectionChanged(object sender, ListViewItemSelectionChangedEventArgs e)
        {
            spinePreviewGeneration++;
            ReleaseSpineScene();
            spinePreviewPanel.Visible = false;
            classTextBox.Visible = true;
            assetInfoLabel.Visible = false;
            assetInfoLabel.Text = null;
            textPreviewBox.Visible = false;
            fontPreviewBox.Visible = false;
            FMODpanel.Visible = false;
            glControl1.Visible = false;
            StatusStripUpdate("");
            if (e.IsSelected)
            {
                classTextBox.Text = ((TypeTreeItem)classesListView.SelectedItems[0]).ToString();
            }
        }

        private void preview_Resize(object sender, EventArgs e)
        {
            if (glControlLoaded && glControl1.Visible)
            {
                ChangeGLSize(glControl1.Size);
                glControl1.Invalidate();
            }
        }

        private void PreviewAsset(AssetItem assetItem)
        {
            if (assetItem == null)
                return;
            int previewGeneration = ++meshPreviewGeneration;
            try
            {
                switch (assetItem.Asset)
                {
                    case Texture2D m_Texture2D:
                        PreviewTexture2D(assetItem, m_Texture2D);
                        break;
                    case AudioClip m_AudioClip:
                        PreviewAudioClip(assetItem, m_AudioClip);
                        break;
                    case Shader m_Shader:
                        PreviewShader(m_Shader);
                        break;
                    case TextAsset m_TextAsset:
                        PreviewTextAsset(m_TextAsset);
                        break;
                    case MonoBehaviour m_MonoBehaviour:
                        PreviewMonoBehaviour(m_MonoBehaviour);
                        break;
                    case Font m_Font:
                        PreviewFont(m_Font);
                        break;
                    case Mesh m_Mesh:
                        PreviewMesh(assetItem, m_Mesh, previewGeneration);
                        break;
                    case VideoClip _:
                    case MovieTexture _:
                        StatusStripUpdate("Only supported export.");
                        break;
                    case Sprite m_Sprite:
                        PreviewSprite(assetItem, m_Sprite);
                        break;
                    case Animator _:
                        StatusStripUpdate("Can be exported to FBX file.");
                        break;
                    case AnimationClip _:
                        StatusStripUpdate("Can be exported with Animator or Objects");
                        break;
                    default:
                        var str = assetItem.Asset.Dump();
                        if (str != null)
                        {
                            textPreviewBox.Text = str;
                            textPreviewBox.Visible = true;
                        }
                        break;
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(Localization.Format("Preview {0}:{1} error\r\n{2}\r\n{3}", assetItem.Type, assetItem.Text, e.Message, e.StackTrace));
            }
        }

        private void PreviewTexture2D(AssetItem assetItem, Texture2D m_Texture2D)
        {
            var image = m_Texture2D.ConvertToImage(true);
            if (image != null)
            {
                var bitmap = new DirectBitmap(image.ConvertToBytes(), m_Texture2D.m_Width, m_Texture2D.m_Height);
                image.Dispose();
                assetItem.InfoText = $"Width: {m_Texture2D.m_Width}\nHeight: {m_Texture2D.m_Height}\nFormat: {m_Texture2D.m_TextureFormat}";
                switch (m_Texture2D.m_TextureSettings.m_FilterMode)
                {
                    case 0: assetItem.InfoText += "\nFilter Mode: Point "; break;
                    case 1: assetItem.InfoText += "\nFilter Mode: Bilinear "; break;
                    case 2: assetItem.InfoText += "\nFilter Mode: Trilinear "; break;
                }
                assetItem.InfoText += $"\nAnisotropic level: {m_Texture2D.m_TextureSettings.m_Aniso}\nMip map bias: {m_Texture2D.m_TextureSettings.m_MipBias}";
                switch (m_Texture2D.m_TextureSettings.m_WrapMode)
                {
                    case 0: assetItem.InfoText += "\nWrap mode: Repeat"; break;
                    case 1: assetItem.InfoText += "\nWrap mode: Clamp"; break;
                }
                assetItem.InfoText += "\nChannels: ";
                int validChannel = 0;
                for (int i = 0; i < 4; i++)
                {
                    if (textureChannels[i])
                    {
                        assetItem.InfoText += textureChannelNames[i];
                        validChannel++;
                    }
                }
                if (validChannel == 0)
                    assetItem.InfoText += "None";
                if (validChannel != 4)
                {
                    var bytes = bitmap.Bits;
                    for (int i = 0; i < bitmap.Height; i++)
                    {
                        int offset = Math.Abs(bitmap.Stride) * i;
                        for (int j = 0; j < bitmap.Width; j++)
                        {
                            bytes[offset] = textureChannels[0] ? bytes[offset] : validChannel == 1 && textureChannels[3] ? byte.MaxValue : byte.MinValue;
                            bytes[offset + 1] = textureChannels[1] ? bytes[offset + 1] : validChannel == 1 && textureChannels[3] ? byte.MaxValue : byte.MinValue;
                            bytes[offset + 2] = textureChannels[2] ? bytes[offset + 2] : validChannel == 1 && textureChannels[3] ? byte.MaxValue : byte.MinValue;
                            bytes[offset + 3] = textureChannels[3] ? bytes[offset + 3] : byte.MaxValue;
                            offset += 4;
                        }
                    }
                }
                PreviewTexture(bitmap);

                StatusStripUpdate("'Ctrl'+'R'/'G'/'B'/'A' for Channel Toggle");
            }
            else
            {
                StatusStripUpdate("Unsupported image for preview");
            }
        }

        private void PreviewAudioClip(AssetItem assetItem, AudioClip m_AudioClip)
        {
            //Info
            assetItem.InfoText = "Compression format: ";
            if (m_AudioClip.version[0] < 5)
            {
                switch (m_AudioClip.m_Type)
                {
                    case FMODSoundType.ACC:
                        assetItem.InfoText += "Acc";
                        break;
                    case FMODSoundType.AIFF:
                        assetItem.InfoText += "AIFF";
                        break;
                    case FMODSoundType.IT:
                        assetItem.InfoText += "Impulse tracker";
                        break;
                    case FMODSoundType.MOD:
                        assetItem.InfoText += "Protracker / Fasttracker MOD";
                        break;
                    case FMODSoundType.MPEG:
                        assetItem.InfoText += "MP2/MP3 MPEG";
                        break;
                    case FMODSoundType.OGGVORBIS:
                        assetItem.InfoText += "Ogg vorbis";
                        break;
                    case FMODSoundType.S3M:
                        assetItem.InfoText += "ScreamTracker 3";
                        break;
                    case FMODSoundType.WAV:
                        assetItem.InfoText += "Microsoft WAV";
                        break;
                    case FMODSoundType.XM:
                        assetItem.InfoText += "FastTracker 2 XM";
                        break;
                    case FMODSoundType.XMA:
                        assetItem.InfoText += "Xbox360 XMA";
                        break;
                    case FMODSoundType.VAG:
                        assetItem.InfoText += "PlayStation Portable ADPCM";
                        break;
                    case FMODSoundType.AUDIOQUEUE:
                        assetItem.InfoText += "iPhone";
                        break;
                    default:
                        assetItem.InfoText += "Unknown";
                        break;
                }
            }
            else
            {
                switch (m_AudioClip.m_CompressionFormat)
                {
                    case AudioCompressionFormat.PCM:
                        assetItem.InfoText += "PCM";
                        break;
                    case AudioCompressionFormat.Vorbis:
                        assetItem.InfoText += "Vorbis";
                        break;
                    case AudioCompressionFormat.ADPCM:
                        assetItem.InfoText += "ADPCM";
                        break;
                    case AudioCompressionFormat.MP3:
                        assetItem.InfoText += "MP3";
                        break;
                    case AudioCompressionFormat.PSMVAG:
                        assetItem.InfoText += "PlayStation Portable ADPCM";
                        break;
                    case AudioCompressionFormat.HEVAG:
                        assetItem.InfoText += "PSVita ADPCM";
                        break;
                    case AudioCompressionFormat.XMA:
                        assetItem.InfoText += "Xbox360 XMA";
                        break;
                    case AudioCompressionFormat.AAC:
                        assetItem.InfoText += "AAC";
                        break;
                    case AudioCompressionFormat.GCADPCM:
                        assetItem.InfoText += "Nintendo 3DS/Wii DSP";
                        break;
                    case AudioCompressionFormat.ATRAC9:
                        assetItem.InfoText += "PSVita ATRAC9";
                        break;
                    default:
                        assetItem.InfoText += "Unknown";
                        break;
                }
            }

            var m_AudioData = m_AudioClip.m_AudioData.GetData();
            if (m_AudioData == null || m_AudioData.Length == 0)
                return;
            var exinfo = new FMOD.CREATESOUNDEXINFO();

            exinfo.cbsize = Marshal.SizeOf(exinfo);
            exinfo.length = (uint)m_AudioClip.m_Size;

            var result = system.createSound(m_AudioData, FMOD.MODE.OPENMEMORY | loopMode, ref exinfo, out sound);
            if (ERRCHECK(result)) return;

            sound.getNumSubSounds(out var numsubsounds);

            if (numsubsounds > 0)
            {
                result = sound.getSubSound(0, out var subsound);
                if (result == FMOD.RESULT.OK)
                {
                    sound = subsound;
                }
            }

            result = sound.getLength(out FMODlenms, FMOD.TIMEUNIT.MS);
            if (ERRCHECK(result)) return;

            result = system.playSound(sound, null, true, out channel);
            if (ERRCHECK(result)) return;

            FMODpanel.Visible = true;

            result = channel.getFrequency(out var frequency);
            if (ERRCHECK(result)) return;

            FMODinfoLabel.Text = frequency + " Hz";
            FMODtimerLabel.Text = $"0:0.0 / {FMODlenms / 1000 / 60}:{FMODlenms / 1000 % 60}.{FMODlenms / 10 % 100}";
        }

        private void PreviewShader(Shader m_Shader)
        {
            var str = ShaderConverter.Convert(m_Shader);
            PreviewText(str == null ? "Serialized Shader can't be read" : str.Replace("\n", "\r\n"));
        }

        private void PreviewTextAsset(TextAsset m_TextAsset)
        {
            var text = Encoding.UTF8.GetString(m_TextAsset.m_Script);
            text = text.Replace("\n", "\r\n").Replace("\0", "");
            PreviewText(text);
        }

        private void PreviewMonoBehaviour(MonoBehaviour m_MonoBehaviour)
        {
            var obj = m_MonoBehaviour.ToType();
            if (obj == null)
            {
                var type = MonoBehaviourToTypeTree(m_MonoBehaviour);
                obj = m_MonoBehaviour.ToType(type);
            }
            var str = JsonConvert.SerializeObject(obj, Formatting.Indented);
            PreviewText(str);
        }

        private void PreviewFont(Font m_Font)
        {
            if (m_Font.m_FontData != null)
            {
                var data = Marshal.AllocCoTaskMem(m_Font.m_FontData.Length);
                Marshal.Copy(m_Font.m_FontData, 0, data, m_Font.m_FontData.Length);

                uint cFonts = 0;
                var re = AddFontMemResourceEx(data, (uint)m_Font.m_FontData.Length, IntPtr.Zero, ref cFonts);
                if (re != IntPtr.Zero)
                {
                    using (var pfc = new PrivateFontCollection())
                    {
                        pfc.AddMemoryFont(data, m_Font.m_FontData.Length);
                        Marshal.FreeCoTaskMem(data);
                        if (pfc.Families.Length > 0)
                        {
                            fontPreviewBox.SelectionStart = 0;
                            fontPreviewBox.SelectionLength = 80;
                            fontPreviewBox.SelectionFont = new System.Drawing.Font(pfc.Families[0], 16, FontStyle.Regular);
                            fontPreviewBox.SelectionStart = 81;
                            fontPreviewBox.SelectionLength = 56;
                            fontPreviewBox.SelectionFont = new System.Drawing.Font(pfc.Families[0], 12, FontStyle.Regular);
                            fontPreviewBox.SelectionStart = 138;
                            fontPreviewBox.SelectionLength = 56;
                            fontPreviewBox.SelectionFont = new System.Drawing.Font(pfc.Families[0], 18, FontStyle.Regular);
                            fontPreviewBox.SelectionStart = 195;
                            fontPreviewBox.SelectionLength = 56;
                            fontPreviewBox.SelectionFont = new System.Drawing.Font(pfc.Families[0], 24, FontStyle.Regular);
                            fontPreviewBox.SelectionStart = 252;
                            fontPreviewBox.SelectionLength = 56;
                            fontPreviewBox.SelectionFont = new System.Drawing.Font(pfc.Families[0], 36, FontStyle.Regular);
                            fontPreviewBox.SelectionStart = 309;
                            fontPreviewBox.SelectionLength = 56;
                            fontPreviewBox.SelectionFont = new System.Drawing.Font(pfc.Families[0], 48, FontStyle.Regular);
                            fontPreviewBox.SelectionStart = 366;
                            fontPreviewBox.SelectionLength = 56;
                            fontPreviewBox.SelectionFont = new System.Drawing.Font(pfc.Families[0], 60, FontStyle.Regular);
                            fontPreviewBox.SelectionStart = 423;
                            fontPreviewBox.SelectionLength = 55;
                            fontPreviewBox.SelectionFont = new System.Drawing.Font(pfc.Families[0], 72, FontStyle.Regular);
                            fontPreviewBox.Visible = true;
                        }
                    }
                    return;
                }
            }
            StatusStripUpdate("Unsupported font for preview. Try to export.");
        }

        private async void PreviewMesh(AssetItem assetItem, Mesh m_Mesh, int previewGeneration)
        {
            normal2Data = null;
            StatusStripUpdate("Preparing mesh preview...");
            try
            {
                await Task.Run(() =>
                {
                    lock (previewResourceReadLock)
                        m_Mesh.ProcessData();
                });
            }
            catch (Exception ex)
            {
                if (previewGeneration == meshPreviewGeneration)
                    StatusStripUpdate($"Unable to preview this mesh: {ex.Message}");
                return;
            }
            if (previewGeneration != meshPreviewGeneration || IsDisposed)
                return;
            if (m_Mesh.m_VertexCount > 0)
            {
                MeshPreviewData meshData;
                try
                {
                    bool calculateNormals = normalMode != 0;
                    meshData = await Task.Run(() => BuildMeshPreviewData(m_Mesh, calculateNormals));
                }
                catch (Exception ex)
                {
                    if (previewGeneration == meshPreviewGeneration)
                        StatusStripUpdate($"Unable to prepare mesh preview: {ex.Message}");
                    return;
                }
                if (previewGeneration != meshPreviewGeneration || IsDisposed)
                    return;
                if (meshData == null)
                {
                    StatusStripUpdate("Mesh can't be previewed.");
                    return;
                }
                vertexData = meshData.Vertices;
                indiceData = meshData.Indices;
                normalData = meshData.Normals;
                colorData = meshData.Colors;
                uvData = meshData.Uvs;
                lightmapUVData = meshData.LightmapUvs;
                tangentData = meshData.Tangents;
                normal2Data = meshData.CalculatedNormals;
                modelCenter = meshData.Center;
                modelBaseScale = meshData.BaseScale;
                modelMatrixData = Matrix4.CreateTranslation(-modelCenter) * Matrix4.CreateScale(modelBaseScale);
                viewMatrixData = Matrix4.CreateRotationY(-(float)Math.PI / 4) * Matrix4.CreateRotationX(-(float)Math.PI / 6);
                PreviewSubmeshBuildResult previewData;
                try
                {
                    previewData = await Task.Run(() => BuildPreviewSubmeshes(
                        assetItem, m_Mesh, indiceData, uvData, lightmapUVData, tangentData));
                }
                catch (Exception ex)
                {
                    if (previewGeneration == meshPreviewGeneration)
                        StatusStripUpdate($"Unable to prepare mesh materials: {ex.Message}");
                    return;
                }
                if (previewGeneration != meshPreviewGeneration || IsDisposed)
                    return;
                previewSubmeshes.Clear();
                previewSubmeshes.AddRange(previewData.Submeshes);
                previewTextureReferences.BeginUpdate();
                previewTextureReferences.Items.Clear();
                foreach (var rowData in previewData.TextureReferences)
                {
                    var row = new ListViewItem(rowData.Index);
                    row.SubItems.Add(rowData.MaterialName);
                    row.SubItems.Add(rowData.ShaderName);
                    row.SubItems.Add(rowData.PropertyName);
                    row.SubItems.Add(rowData.TextureName);
                    row.SubItems.Add(rowData.KindName);
                    row.SubItems.Add(rowData.Resolution);
                    row.SubItems.Add(rowData.Status);
                    row.Tag = rowData.Reference;
                    previewTextureReferences.Items.Add(row);
                }
                previewTextureReferences.EndUpdate();
                previewMeshSplit.Visible = true;
                previewTextureReferencesButton.Checked = false;
                previewTextureReferencesButton.Visible = tabControl2.SelectedIndex == 0;
                previewContainer.Visible = true;
                glControl1.Visible = true;
                if (previewMode == PreviewMode.Material)
                {
                    glControl1.MakeCurrent();
                    await LoadPreviewTexturesAsync(previewGeneration);
                    if (previewGeneration != meshPreviewGeneration || IsDisposed)
                        return;
                }
                previewContainer.Visible = true;
                glControl1.Visible = true;
                ChangeGLSize(glControl1.Size);
                UpdatePreviewHint();
                CreateVAO();
            }
            else
            {
                StatusStripUpdate("Unable to preview this mesh");
            }
        }

        private static MeshPreviewData BuildMeshPreviewData(Mesh mesh, bool calculateNormals)
        {
            if (mesh.m_Vertices == null || mesh.m_Vertices.Length == 0)
                return null;

            int vertexCount = mesh.m_VertexCount;
            int vertexStride = mesh.m_Vertices.Length == vertexCount * 4 ? 4 : 3;
            var vertices = new Vector3[vertexCount];
            float[] min = new float[3];
            float[] max = new float[3];
            for (int i = 0; i < 3; i++)
                min[i] = max[i] = mesh.m_Vertices[i];
            for (int v = 0; v < vertexCount; v++)
            {
                for (int i = 0; i < 3; i++)
                {
                    min[i] = Math.Min(min[i], mesh.m_Vertices[v * vertexStride + i]);
                    max[i] = Math.Max(max[i], mesh.m_Vertices[v * vertexStride + i]);
                }
                vertices[v] = new Vector3(mesh.m_Vertices[v * vertexStride], mesh.m_Vertices[v * vertexStride + 1], mesh.m_Vertices[v * vertexStride + 2]);
            }

            Vector3 dist = Vector3.One, center = Vector3.Zero;
            for (int i = 0; i < 3; i++)
            {
                dist[i] = max[i] - min[i];
                center[i] = (max[i] + min[i]) / 2;
            }

            var indices = new int[mesh.m_Indices.Count];
            int indexOffset = 0;
            foreach (var submesh in mesh.m_SubMeshes)
            {
                int submeshIndexCount = Math.Min((int)submesh.indexCount, indices.Length - indexOffset);
                for (int i = 0; i < submeshIndexCount; i++)
                    indices[indexOffset + i] = (int)(mesh.m_Indices[indexOffset + i] + submesh.baseVertex);
                indexOffset += submeshIndexCount;
            }
            for (int i = indexOffset; i < indices.Length; i++)
                indices[i] = (int)mesh.m_Indices[i];

            int normalStride = vertexStride;
            Vector3[] normals = null;
            if (mesh.m_Normals != null && mesh.m_Normals.Length > 0)
            {
                if (mesh.m_Normals.Length == vertexCount * 3)
                    normalStride = 3;
                else if (mesh.m_Normals.Length == vertexCount * 4)
                    normalStride = 4;
                normals = new Vector3[vertexCount];
                for (int i = 0; i < vertexCount; i++)
                    normals[i] = new Vector3(mesh.m_Normals[i * normalStride], mesh.m_Normals[i * normalStride + 1], mesh.m_Normals[i * normalStride + 2]);
            }

            Vector3[] calculatedNormals = calculateNormals || normals == null
                ? CalculatePreviewNormals(vertices, indices)
                : null;

            Vector4[] colors;
            if (mesh.m_Colors != null && mesh.m_Colors.Length == vertexCount * 3)
            {
                colors = new Vector4[vertexCount];
                for (int i = 0; i < vertexCount; i++)
                    colors[i] = new Vector4(mesh.m_Colors[i * 3], mesh.m_Colors[i * 3 + 1], mesh.m_Colors[i * 3 + 2], 1f);
            }
            else if (mesh.m_Colors != null && mesh.m_Colors.Length == vertexCount * 4)
            {
                colors = new Vector4[vertexCount];
                for (int i = 0; i < vertexCount; i++)
                    colors[i] = new Vector4(mesh.m_Colors[i * 4], mesh.m_Colors[i * 4 + 1], mesh.m_Colors[i * 4 + 2], mesh.m_Colors[i * 4 + 3]);
            }
            else
            {
                colors = Enumerable.Repeat(Vector4.One, vertexCount).ToArray();
            }

            var uvs = BuildMeshPreviewUvs(mesh.GetUV(0), vertexCount);
            var lightmapUvs = BuildMeshPreviewUvs(mesh.GetUV(1), vertexCount);
            Vector4[] tangents = null;
            if (mesh.m_Tangents != null && mesh.m_Tangents.Length == vertexCount * 4)
            {
                tangents = new Vector4[vertexCount];
                for (int i = 0; i < vertexCount; i++)
                    tangents[i] = new Vector4(mesh.m_Tangents[i * 4], mesh.m_Tangents[i * 4 + 1], mesh.m_Tangents[i * 4 + 2], mesh.m_Tangents[i * 4 + 3]);
            }

            return new MeshPreviewData(vertices, indices, normals, calculatedNormals, colors, uvs, lightmapUvs, tangents, center, 2f / Math.Max(1e-5f, dist.Length));
        }

        private static Vector3[] CalculatePreviewNormals(Vector3[] vertices, int[] indices)
        {
            var normals = new Vector3[vertices.Length];
            var calculatedCount = new int[vertices.Length];
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 dir1 = vertices[indices[i + 1]] - vertices[indices[i]];
                Vector3 dir2 = vertices[indices[i + 2]] - vertices[indices[i]];
                Vector3 normal = Vector3.Cross(dir1, dir2);
                normal.Normalize();
                for (int j = 0; j < 3; j++)
                {
                    int vertexIndex = indices[i + j];
                    normals[vertexIndex] += normal;
                    calculatedCount[vertexIndex]++;
                }
            }
            for (int i = 0; i < normals.Length; i++)
            {
                if (calculatedCount[i] == 0)
                    normals[i] = new Vector3(0, 1, 0);
                else
                    normals[i] /= calculatedCount[i];
            }
            return normals;
        }

        private async Task ToggleNormalModeAsync(int previewGeneration)
        {
            if (normalMode != 0 && normal2Data == null)
            {
                var vertices = vertexData;
                var indices = indiceData;
                var calculatedNormals = await Task.Run(() => CalculatePreviewNormals(vertices, indices));
                if (previewGeneration != meshPreviewGeneration || IsDisposed || !glControl1.Visible)
                    return;
                normal2Data = calculatedNormals;
            }
            if (previewGeneration != meshPreviewGeneration || IsDisposed || !glControl1.Visible)
                return;
            CreateVAO();
            glControl1.Invalidate();
        }

        private static Vector2[] BuildMeshPreviewUvs(float[] uv, int vertexCount)
        {
            if (uv == null || uv.Length < vertexCount * 2)
                return null;
            var result = new Vector2[vertexCount];
            int stride = uv.Length / vertexCount;
            for (int i = 0; i < result.Length; i++)
                result[i] = new Vector2(uv[i * stride], uv[i * stride + 1]);
            return result;
        }

        private sealed class MeshPreviewData
        {
            public Vector3[] Vertices { get; }
            public int[] Indices { get; }
            public Vector3[] Normals { get; }
            public Vector3[] CalculatedNormals { get; }
            public Vector4[] Colors { get; }
            public Vector2[] Uvs { get; }
            public Vector2[] LightmapUvs { get; }
            public Vector4[] Tangents { get; }
            public Vector3 Center { get; }
            public float BaseScale { get; }

            public MeshPreviewData(Vector3[] vertices, int[] indices, Vector3[] normals, Vector3[] calculatedNormals, Vector4[] colors, Vector2[] uvs, Vector2[] lightmapUvs, Vector4[] tangents, Vector3 center, float baseScale)
            {
                Vertices = vertices;
                Indices = indices;
                Normals = normals;
                CalculatedNormals = calculatedNormals;
                Colors = colors;
                Uvs = uvs;
                LightmapUvs = lightmapUvs;
                Tangents = tangents;
                Center = center;
                BaseScale = baseScale;
            }
        }

        private void PreviewSprite(AssetItem assetItem, Sprite m_Sprite)
        {
            var image = m_Sprite.GetImage();
            if (image != null)
            {
                var bitmap = new DirectBitmap(image.ConvertToBytes(), image.Width, image.Height);
                image.Dispose();
                assetItem.InfoText = $"Width: {bitmap.Width}\nHeight: {bitmap.Height}\n";
                PreviewTexture(bitmap);
            }
            else
            {
                StatusStripUpdate("Unsupported sprite for preview.");
            }
        }

        private void PreviewTexture(DirectBitmap bitmap)
        {
            imageTexture?.Dispose();
            imageTexture = bitmap;
            previewPanel.BackgroundImage = imageTexture.Bitmap;
            if (imageTexture.Width > previewPanel.Width || imageTexture.Height > previewPanel.Height)
                previewPanel.BackgroundImageLayout = ImageLayout.Zoom;
            else
                previewPanel.BackgroundImageLayout = ImageLayout.Center;
        }

        private void PreviewText(string text)
        {
            textPreviewBox.Text = text;
            textPreviewBox.Visible = true;
        }

        private void SetProgressBarValue(int value)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => { progressBar1.Value = value; }));
            }
            else
            {
                progressBar1.Value = value;
            }
        }

        private void SetExportRunning(bool running)
        {
            if (IsDisposed || !IsHandleCreated)
                return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => SetExportRunning(running)));
                return;
            }
            cancelExportMenuItem.Enabled = running;
        }

        private void UpdateProgressBarHostWidth()
        {
            if (progressBarHost != null)
            {
                var width = Math.Max(0, splitContainer1.SplitterDistance - 4);
                progressBarHost.Width = width;
                progressBar1.Width = width;
            }
        }

        private sealed class PreviewSubmesh
        {
            public int FirstIndex;
            public int IndexCount;
            public int BaseColorTexture;
            public int MetallicTexture;
            public int SpecularTexture;
            public int NormalTexture;
            public int EmissionTexture;
            public int AmbientOcclusionTexture;
            public Texture2D BaseColorTextureAsset;
            public Texture2D MetallicTextureAsset;
            public Texture2D SpecularTextureAsset;
            public Texture2D NormalTextureAsset;
            public Texture2D EmissionTextureAsset;
            public Texture2D AmbientOcclusionTextureAsset;
            public Vector4 BaseColorFactor;
            public Vector2 BaseColorScale;
            public Vector2 BaseColorOffset;
            public Vector2 MetallicScale = Vector2.One;
            public Vector2 MetallicOffset;
            public Vector2 SpecularScale = Vector2.One;
            public Vector2 SpecularOffset;
            public Vector2 NormalScale = Vector2.One;
            public Vector2 NormalOffset;
            public Vector2 EmissionScale = Vector2.One;
            public Vector2 EmissionOffset;
            public Vector2 AmbientOcclusionScale = Vector2.One;
            public Vector2 AmbientOcclusionOffset;
            public Vector4 SpecularColor = new Vector4(0.04f, 0.04f, 0.04f, 1f);
            public Vector4 EmissionColor;
            public float Shininess = 20f;
            public float Metallic;
            public float Smoothness = 0.5f;
            public float NormalStrength = 1f;
            public float OcclusionStrength = 1f;
            public bool HasAlphaTest;
            public float AlphaCutoff = 0.5f;
            public int LightmapTexture;
            public Texture2D LightmapTextureAsset;
            public Vector2 LightmapScale = Vector2.One;
            public Vector2 LightmapOffset;
        }

        private sealed class PreviewTextureReference
        {
            public Texture2D Texture;
            public bool ShouldPreview;
        }

        private sealed class PreviewTextureReferenceRow
        {
            public string Index { get; }
            public string MaterialName { get; }
            public string ShaderName { get; }
            public string PropertyName { get; }
            public string TextureName { get; }
            public string KindName { get; }
            public string Resolution { get; }
            public string Status { get; }
            public PreviewTextureReference Reference { get; }

            public PreviewTextureReferenceRow(string index, string materialName, string shaderName, string propertyName, string textureName, string kindName, string resolution, string status, PreviewTextureReference reference)
            {
                Index = index;
                MaterialName = materialName;
                ShaderName = shaderName;
                PropertyName = propertyName;
                TextureName = textureName;
                KindName = kindName;
                Resolution = resolution;
                Status = status;
                Reference = reference;
            }
        }

        private sealed class PreviewSubmeshBuildResult
        {
            public List<PreviewSubmesh> Submeshes { get; }
            public List<PreviewTextureReferenceRow> TextureReferences { get; }

            public PreviewSubmeshBuildResult(List<PreviewSubmesh> submeshes, List<PreviewTextureReferenceRow> textureReferences)
            {
                Submeshes = submeshes;
                TextureReferences = textureReferences;
            }
        }

        private enum PreviewTextureKind
        {
            Unsupported,
            BaseColor,
            Metallic,
            Specular,
            Normal,
            Emission,
            AmbientOcclusion
        }

        private static PreviewTextureKind GetPreviewTextureKind(SerializedProperty property)
        {
            if (property == null || property.m_Type != SerializedPropertyType.Texture)
                return PreviewTextureKind.Unsupported;

            string metadata = string.Join(" ", property.m_Attributes ?? Array.Empty<string>()) + " " + property.m_Description;
            return GetPreviewTextureKind(property.m_Name, metadata);
        }

        private static PreviewTextureKind GetPreviewTextureKind(string propertyName, string metadata = null)
        {
            string name = (propertyName ?? string.Empty).Trim();
            if (name.StartsWith("_Detail", StringComparison.OrdinalIgnoreCase)
                || name.Equals("_ParallaxMap", StringComparison.OrdinalIgnoreCase)
                || name.Equals("_HeightMap", StringComparison.OrdinalIgnoreCase))
                return PreviewTextureKind.Unsupported;

            switch (name.ToLowerInvariant())
            {
                case "_maintex": case "_basemap": case "_basecolormap": case "_albedo": case "_albedomap": case "_diffuse": case "_diffusemap":
                    return PreviewTextureKind.BaseColor;
                case "_bumpmap": case "_normalmap":
                    return PreviewTextureKind.Normal;
                case "_metallicglossmap": case "_metallicmap": case "_metalnessmap":
                    return PreviewTextureKind.Metallic;
                case "_specglossmap": case "_specularmap":
                    return PreviewTextureKind.Specular;
                case "_emissionmap": case "_emissivemap":
                    return PreviewTextureKind.Emission;
                case "_occlusionmap": case "_ambientocclusionmap":
                    return PreviewTextureKind.AmbientOcclusion;
            }

            string normalizedName = name.TrimStart('_').Replace("_", string.Empty).ToLowerInvariant();
            metadata = (metadata ?? string.Empty).ToLowerInvariant();

            if (metadata.Contains("normal") || normalizedName.Contains("normal") || normalizedName.Contains("bump"))
                return PreviewTextureKind.Normal;
            if (metadata.Contains("emission") || normalizedName.Contains("emission") || normalizedName.Contains("emissive"))
                return PreviewTextureKind.Emission;
            if (metadata.Contains("occlusion") || normalizedName.Contains("occlusion") || normalizedName.Contains("ambientocclusion"))
                return PreviewTextureKind.AmbientOcclusion;
            if (metadata.Contains("metallic") || metadata.Contains("metalness")
                || normalizedName.Contains("metallic") || normalizedName.Contains("metalness"))
                return PreviewTextureKind.Metallic;
            if (metadata.Contains("specular") || normalizedName.Contains("specular") || normalizedName.Contains("specgloss"))
                return PreviewTextureKind.Specular;
            if (metadata.Contains("albedo") || metadata.Contains("base color") || metadata.Contains("basecolor")
                || metadata.Contains("diffuse") || normalizedName.Contains("maintex") || normalizedName.Contains("basemap")
                || normalizedName.Contains("basecolormap") || normalizedName.Contains("albedo")
                || normalizedName.Contains("diffuse") || normalizedName == "colormap")
                return PreviewTextureKind.BaseColor;

            return PreviewTextureKind.Unsupported;
        }

        private static bool PreviewPropertyMatches(SerializedProperty property, string semantic)
        {
            if (property == null)
                return false;

            string name = (property.m_Name ?? string.Empty).Replace("_", string.Empty).ToLowerInvariant();
            string metadata = (string.Join(" ", property.m_Attributes ?? Array.Empty<string>()) + " " + property.m_Description).ToLowerInvariant();
            return name.Contains(semantic) || metadata.Contains(semantic);
        }

        private PreviewSubmeshBuildResult BuildPreviewSubmeshes(AssetItem assetItem, Mesh mesh, int[] indices, Vector2[] uvs, Vector2[] lightmapUvs, Vector4[] tangents)
        {
            var submeshes = new List<PreviewSubmesh>();
            var textureReferences = new List<PreviewTextureReferenceRow>();
            var renderers = new List<Renderer>();
            if (assetItem.TreeNode?.gameObject is GameObject gameObject)
            {
                if (gameObject.m_MeshFilter?.m_Mesh.TryGet(out var filteredMesh) == true && ReferenceEquals(filteredMesh, mesh))
                {
                    if (gameObject.m_MeshRenderer != null)
                        renderers.Add(gameObject.m_MeshRenderer);
                }
                else if (gameObject.m_SkinnedMeshRenderer?.m_Mesh.TryGet(out var skinnedMesh) == true && ReferenceEquals(skinnedMesh, mesh))
                    renderers.Add(gameObject.m_SkinnedMeshRenderer);
            }
            if (renderers.Count == 0 || renderers[0].m_StaticBatchInfo?.subMeshCount > 0)
            {
                foreach (var candidate in assetsManager.assetsFileList.SelectMany(file => file.Objects).OfType<GameObject>())
                {
                    if (candidate.m_MeshFilter?.m_Mesh.TryGet(out var filteredMesh) == true && ReferenceEquals(filteredMesh, mesh))
                    {
                        if (candidate.m_MeshRenderer != null && !renderers.Contains(candidate.m_MeshRenderer))
                            renderers.Add(candidate.m_MeshRenderer);
                    }
                    if (candidate.m_SkinnedMeshRenderer?.m_Mesh.TryGet(out var skinnedMesh) == true && ReferenceEquals(skinnedMesh, mesh))
                    {
                        if (!renderers.Contains(candidate.m_SkinnedMeshRenderer))
                            renderers.Add(candidate.m_SkinnedMeshRenderer);
                    }
                }
            }

            var materialBySubmesh = new Dictionary<int, Material>();
            var materialReferenceBySubmesh = new Dictionary<int, PPtr<Material>>();
            var rendererBySubmesh = new Dictionary<int, Renderer>();
            var lightmaps = assetsManager.assetsFileList.SelectMany(file => file.Objects).OfType<Texture2D>()
                .Where(texture => texture.m_Name.StartsWith("Lightmap-", StringComparison.Ordinal)
                    && texture.m_Name.EndsWith("_comp_light", StringComparison.Ordinal))
                .OrderBy(texture => int.TryParse(new string(texture.m_Name.Skip("Lightmap-".Length).TakeWhile(char.IsDigit).ToArray()), out int index)
                    ? index : int.MaxValue)
                .ToArray();
            foreach (var renderer in renderers)
            {
                if (renderer.m_Materials == null)
                    continue;
                if (renderer.m_StaticBatchInfo?.subMeshCount > 0)
                {
                    for (int i = 0; i < renderer.m_StaticBatchInfo.subMeshCount && i < renderer.m_Materials.Length; i++)
                    {
                        int submeshIndex = renderer.m_StaticBatchInfo.firstSubMesh + i;
                        materialReferenceBySubmesh[submeshIndex] = renderer.m_Materials[i];
                        if (renderer.m_Materials[i].TryGet(out Material material))
                            materialBySubmesh[submeshIndex] = material;
                        rendererBySubmesh[submeshIndex] = renderer;
                    }
                }
                else if (renderer.m_SubsetIndices?.Length > 0)
                {
                    for (int i = 0; i < renderer.m_SubsetIndices.Length && i < renderer.m_Materials.Length; i++)
                    {
                        int submeshIndex = (int)renderer.m_SubsetIndices[i];
                        materialReferenceBySubmesh[submeshIndex] = renderer.m_Materials[i];
                        if (renderer.m_Materials[i].TryGet(out Material material))
                            materialBySubmesh[submeshIndex] = material;
                        rendererBySubmesh[submeshIndex] = renderer;
                    }
                }
                else
                {
                    for (int i = 0; i < mesh.m_SubMeshes.Length && i < renderer.m_Materials.Length; i++)
                    {
                        materialReferenceBySubmesh[i] = renderer.m_Materials[i];
                        if (renderer.m_Materials[i].TryGet(out Material material))
                            materialBySubmesh[i] = material;
                        rendererBySubmesh[i] = renderer;
                    }
                }
            }

            int firstIndex = 0;
            for (int i = 0; i < mesh.m_SubMeshes.Length; i++)
            {
                int indexCount = (int)mesh.m_SubMeshes[i].indexCount;
                if (indexCount <= 0)
                    continue;
                if (firstIndex + indexCount > indices.Length)
                    break;

                var previewSubmesh = new PreviewSubmesh
                {
                    FirstIndex = firstIndex,
                    IndexCount = indexCount,
                    BaseColorFactor = new Vector4(1f, 1f, 1f, 1f),
                    BaseColorScale = Vector2.One,
                };
                firstIndex += indexCount;

                if (materialBySubmesh.TryGetValue(i, out Material material))
                {
                    var keywords = new HashSet<string>(material.m_ShaderKeywords.Concat(material.m_ValidKeywords), StringComparer.Ordinal);
                    previewSubmesh.HasAlphaTest = keywords.Contains("_ALPHATEST_ON");
                    if (rendererBySubmesh.TryGetValue(i, out var submeshRenderer))
                    {
                        var lightmap = submeshRenderer.m_LightmapIndex == 0xFFFF
                            ? null
                            : lightmaps.ElementAtOrDefault((int)submeshRenderer.m_LightmapIndex);
                        if (lightmapUvs != null && lightmap != null)
                        {
                            previewSubmesh.LightmapTextureAsset = lightmap;
                            previewSubmesh.LightmapScale = new Vector2(submeshRenderer.m_LightmapTilingOffset.X, submeshRenderer.m_LightmapTilingOffset.Y);
                            previewSubmesh.LightmapOffset = new Vector2(submeshRenderer.m_LightmapTilingOffset.Z, submeshRenderer.m_LightmapTilingOffset.W);
                        }
                    }
                    material.m_Shader.TryGet(out Shader shader);
                    string shaderName = shader != null
                        ? (shader.m_ParsedForm?.m_Name ?? shader.m_Name)
                        : material.m_Shader.m_PathID == 0
                            ? Localization.Text("None")
                            : Localization.Text("Missing Shader");
                    var shaderProperties = shader?.m_ParsedForm?.m_PropInfo?.m_Props?
                        .Where(property => !string.IsNullOrEmpty(property.m_Name))
                        .GroupBy(property => property.m_Name, StringComparer.Ordinal)
                        .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

                    foreach (var color in material.m_SavedProperties.m_Colors)
                    {
                        SerializedProperty shaderProperty = null;
                        shaderProperties?.TryGetValue(color.Key, out shaderProperty);
                        if ((color.Key == "_EmissionColor" || PreviewPropertyMatches(shaderProperty, "emission")) && keywords.Contains("_EMISSION"))
                            previewSubmesh.EmissionColor = new Vector4(color.Value.R, color.Value.G, color.Value.B, color.Value.A);
                        else if (color.Key == "_SpecColor" || PreviewPropertyMatches(shaderProperty, "specular"))
                            previewSubmesh.SpecularColor = new Vector4(color.Value.R, color.Value.G, color.Value.B, color.Value.A);
                        else if (color.Key == "_Color" || color.Key == "_BaseColor"
                            || PreviewPropertyMatches(shaderProperty, "albedo")
                            || PreviewPropertyMatches(shaderProperty, "base color")
                            || PreviewPropertyMatches(shaderProperty, "basecolor")
                            || PreviewPropertyMatches(shaderProperty, "diffuse"))
                            previewSubmesh.BaseColorFactor = new Vector4(color.Value.R, color.Value.G, color.Value.B, color.Value.A);
                    }
                    foreach (var value in material.m_SavedProperties.m_Floats)
                    {
                        SerializedProperty shaderProperty = null;
                        shaderProperties?.TryGetValue(value.Key, out shaderProperty);
                        if (value.Key == "_Shininess" || PreviewPropertyMatches(shaderProperty, "shininess"))
                            previewSubmesh.Shininess = Math.Max(1f, value.Value * 128f);
                        else if (value.Key == "_Metallic" || PreviewPropertyMatches(shaderProperty, "metallic")
                            || PreviewPropertyMatches(shaderProperty, "metalness"))
                            previewSubmesh.Metallic = value.Value;
                        else if (value.Key == "_Smoothness" || value.Key == "_Glossiness"
                            || PreviewPropertyMatches(shaderProperty, "smoothness")
                            || PreviewPropertyMatches(shaderProperty, "glossiness"))
                            previewSubmesh.Smoothness = value.Value;
                        else if (value.Key == "_BumpScale" || PreviewPropertyMatches(shaderProperty, "bumpscale"))
                            previewSubmesh.NormalStrength = value.Value;
                        else if (value.Key == "_Cutoff")
                            previewSubmesh.AlphaCutoff = value.Value;
                        else if (value.Key == "_GlossMapScale")
                            previewSubmesh.Smoothness = value.Value;
                        else if (value.Key == "_OcclusionStrength")
                            previewSubmesh.OcclusionStrength = value.Value;
                    }

                    int rowsBefore = textureReferences.Count;
                    foreach (var texEnv in material.m_SavedProperties.m_TexEnvs)
                    {
                        Texture referencedTexture = null;
                        bool hasTexture = texEnv.Value.m_Texture.TryGet<Texture>(out referencedTexture);
                        Texture2D texture = referencedTexture as Texture2D;

                        SerializedProperty shaderProperty = null;
                        if (shaderProperties != null)
                            shaderProperties.TryGetValue(texEnv.Key, out shaderProperty);
                        if (shaderProperty?.m_Type != SerializedPropertyType.Texture)
                            shaderProperty = null;
                        var textureKind = shaderProperty != null
                            ? GetPreviewTextureKind(shaderProperty)
                            : GetPreviewTextureKind(texEnv.Key);
                        string kindName = textureKind == PreviewTextureKind.Unsupported
                            ? Localization.Text("Unrecognized")
                            : Localization.Text(textureKind switch
                            {
                                PreviewTextureKind.BaseColor => "Base Color",
                                PreviewTextureKind.AmbientOcclusion => "Ambient Occlusion",
                                _ => textureKind.ToString()
                            });
                        string textureName = hasTexture
                            ? referencedTexture.m_Name
                            : texEnv.Value.m_Texture.m_PathID == 0
                                ? Localization.Text("None")
                                : Localization.Text("Missing Texture");
                        string status = !hasTexture
                            ? texEnv.Value.m_Texture.m_PathID == 0
                                ? Localization.Text("None")
                                : Localization.Text("Missing Texture")
                            : texture == null ? Localization.Text("Unsupported texture")
                            : textureKind == PreviewTextureKind.Unsupported ? Localization.Text("Not previewed")
                            : uvs == null ? Localization.Text("No UV")
                            : textureKind == PreviewTextureKind.Normal && tangents == null ? Localization.Text("No tangents")
                            : Localization.Text("Pending");

                        bool assigned = false;
                        if (texture != null && uvs != null)
                        {
                            switch (textureKind)
                            {
                                case PreviewTextureKind.BaseColor:
                                    previewSubmesh.BaseColorTextureAsset = texture;
                                    previewSubmesh.BaseColorScale = new Vector2(texEnv.Value.m_Scale.X, texEnv.Value.m_Scale.Y);
                                    previewSubmesh.BaseColorOffset = new Vector2(texEnv.Value.m_Offset.X, texEnv.Value.m_Offset.Y);
                                    assigned = true;
                                    break;
                                case PreviewTextureKind.Metallic:
                                    if (keywords.Contains("_METALLICGLOSSMAP"))
                                    {
                                        previewSubmesh.MetallicTextureAsset = texture;
                                        assigned = true;
                                    }
                                    break;
                                case PreviewTextureKind.Specular:
                                    if (keywords.Contains("_SPECGLOSSMAP"))
                                    {
                                        previewSubmesh.SpecularTextureAsset = texture;
                                        assigned = true;
                                    }
                                    break;
                                case PreviewTextureKind.Normal:
                                    if (tangents != null && keywords.Contains("_NORMALMAP"))
                                    {
                                        previewSubmesh.NormalTextureAsset = texture;
                                        assigned = true;
                                    }
                                    break;
                                case PreviewTextureKind.Emission:
                                    if (keywords.Contains("_EMISSION"))
                                    {
                                        previewSubmesh.EmissionTextureAsset = texture;
                                        assigned = true;
                                    }
                                    break;
                                case PreviewTextureKind.AmbientOcclusion:
                                    previewSubmesh.AmbientOcclusionTextureAsset = texture;
                                    assigned = true;
                                    break;
                            }
                        }
                        if (assigned)
                            SetPreviewMapTransform(previewSubmesh, textureKind, texEnv.Value);
                        var reference = new PreviewTextureReference
                        {
                            Texture = texture,
                            ShouldPreview = assigned && uvs != null
                        };
                        textureReferences.Add(new PreviewTextureReferenceRow(
                            (i + 1).ToString(CultureInfo.InvariantCulture), material.m_Name, shaderName, texEnv.Key,
                            textureName, kindName,
                            texture != null ? $"{texture.m_Width}×{texture.m_Height}" : "—", status, reference));
                    }
                    if (textureReferences.Count == rowsBefore)
                    {
                        // 材质没有任何贴图引用时，也补一行展示其 shader，确保「用了哪个 shader」可见
                        textureReferences.Add(new PreviewTextureReferenceRow(
                            (i + 1).ToString(CultureInfo.InvariantCulture), material.m_Name, shaderName,
                            string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, null));
                    }
                }
                else if (materialReferenceBySubmesh.TryGetValue(i, out var materialReference))
                {
                    string missingMaterial = materialReference.m_PathID == 0
                        ? Localization.Text("None")
                        : Localization.Text("Missing Material");
                    textureReferences.Add(new PreviewTextureReferenceRow(
                        (i + 1).ToString(CultureInfo.InvariantCulture), missingMaterial, string.Empty,
                        string.Empty, string.Empty, string.Empty, string.Empty,
                        materialReference.m_PathID == 0 ? Localization.Text("None") : Localization.Text("Missing Material"), null));
                }

                submeshes.Add(previewSubmesh);
            }
            if (submeshes.Count == 0 && indices.Length > 0)
            {
                submeshes.Add(new PreviewSubmesh
                {
                    IndexCount = indices.Length,
                    BaseColorFactor = new Vector4(1f, 1f, 1f, 1f),
                    BaseColorScale = Vector2.One
                });
            }
            return new PreviewSubmeshBuildResult(submeshes, textureReferences);
        }

        private void PreviewTextureReference_DoubleClick(object sender, EventArgs e)
        {
            if (previewTextureReferences.SelectedItems.Count == 0
                || previewTextureReferences.SelectedItems[0].Tag is not PreviewTextureReference reference
                || reference.Texture == null)
                return;

            int index = visibleAssets.FindIndex(item => ReferenceEquals(item.Asset, reference.Texture));
            if (index >= 0)
            {
                assetListView.SelectedIndices.Clear();
                assetListView.SelectedIndices.Add(index);
                assetListView.EnsureVisible(index);
            }
        }

        private async Task LoadPreviewTexturesAsync(int previewGeneration)
        {
            var textureAssets = previewSubmeshes
                .SelectMany(submesh => new[]
                {
                    submesh.BaseColorTextureAsset,
                    submesh.MetallicTextureAsset,
                    submesh.SpecularTextureAsset,
                    submesh.NormalTextureAsset,
                    submesh.EmissionTextureAsset,
                    submesh.AmbientOcclusionTextureAsset,
                    submesh.LightmapTextureAsset
                })
                .Where(texture => texture != null && !previewTextureCache.ContainsKey(texture))
                .Distinct()
                .ToArray();
            var decodedTextures = await Task.Run(() =>
            {
                var decoded = new List<PreviewTextureData>();
                lock (previewResourceReadLock)
                {
                    foreach (var texture in textureAssets)
                    {
                        var image = DecodePreviewTexture(texture);
                        if (image != null)
                            decoded.Add(image);
                    }
                }
                return decoded;
            });
            if (previewGeneration != meshPreviewGeneration || IsDisposed)
                return;

            glControl1.MakeCurrent();
            foreach (var decoded in decodedTextures)
            {
                if (decoded != null)
                    CreatePreviewTexture(decoded.Texture, decoded.Pixels);
            }

            foreach (var submesh in previewSubmeshes)
            {
                submesh.BaseColorTexture = GetPreviewTextureId(submesh.BaseColorTextureAsset);
                submesh.MetallicTexture = GetPreviewTextureId(submesh.MetallicTextureAsset);
                submesh.SpecularTexture = GetPreviewTextureId(submesh.SpecularTextureAsset);
                submesh.NormalTexture = GetPreviewTextureId(submesh.NormalTextureAsset);
                submesh.EmissionTexture = GetPreviewTextureId(submesh.EmissionTextureAsset);
                submesh.AmbientOcclusionTexture = GetPreviewTextureId(submesh.AmbientOcclusionTextureAsset);
                submesh.LightmapTexture = GetPreviewTextureId(submesh.LightmapTextureAsset);
            }
            foreach (ListViewItem row in previewTextureReferences.Items)
            {
                if (row.Tag is not PreviewTextureReference reference)
                    continue;
                row.SubItems[6].Text = reference.Texture == null
                    ? Localization.Text("Missing")
                    : !reference.ShouldPreview
                        ? Localization.Text("Not previewed")
                        : previewTextureCache.ContainsKey(reference.Texture)
                            ? Localization.Text("Ready")
                            : Localization.Text("Decode failed");
            }
        }

        private static void SetPreviewMapTransform(PreviewSubmesh submesh, PreviewTextureKind property, UnityTexEnv textureEnvironment)
        {
            var scale = new Vector2(textureEnvironment.m_Scale.X, textureEnvironment.m_Scale.Y);
            var offset = new Vector2(textureEnvironment.m_Offset.X, textureEnvironment.m_Offset.Y);
            switch (property)
            {
                case PreviewTextureKind.BaseColor: submesh.BaseColorScale = scale; submesh.BaseColorOffset = offset; break;
                case PreviewTextureKind.Metallic: submesh.MetallicScale = scale; submesh.MetallicOffset = offset; break;
                case PreviewTextureKind.Specular: submesh.SpecularScale = scale; submesh.SpecularOffset = offset; break;
                case PreviewTextureKind.Normal: submesh.NormalScale = scale; submesh.NormalOffset = offset; break;
                case PreviewTextureKind.Emission: submesh.EmissionScale = scale; submesh.EmissionOffset = offset; break;
                case PreviewTextureKind.AmbientOcclusion: submesh.AmbientOcclusionScale = scale; submesh.AmbientOcclusionOffset = offset; break;
            }
        }

        private static PreviewTextureData DecodePreviewTexture(Texture2D texture)
        {
            try
            {
                using (var image = texture.ConvertToImage(false))
                {
                    if (image == null)
                    {
                        Logger.Warning($"Unable to decode preview texture {texture.m_Name}");
                        return null;
                    }

                    var pixels = new byte[image.Width * image.Height * 4];
                    System.Runtime.InteropServices.Marshal.Copy(image.GetPixels(), pixels, 0, pixels.Length);
                    return new PreviewTextureData(texture, pixels);
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Unable to load preview texture {texture.m_Name}: {ex.Message}");
                return null;
            }
        }

        private int GetPreviewTextureId(Texture2D texture)
        {
            return texture != null && previewTextureCache.TryGetValue(texture, out int textureId) ? textureId : 0;
        }

        private int CreatePreviewTexture(Texture2D texture, byte[] pixels)
        {
            try
            {
                GL.GenTextures(1, out int textureId);
                GL.BindTexture(TextureTarget.Texture2D, textureId);
                var filterMode = texture.m_TextureSettings.m_FilterMode == 0 ? TextureMinFilter.Nearest : TextureMinFilter.Linear;
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)filterMode);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter,
                    (int)(filterMode == TextureMinFilter.Nearest ? TextureMagFilter.Nearest : TextureMagFilter.Linear));
                var wrapMode = texture.m_TextureSettings.m_WrapMode == 1 ? TextureWrapMode.ClampToEdge : TextureWrapMode.Repeat;
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)wrapMode);
                GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)wrapMode);
                var pinnedPixels = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);
                try
                {
                    GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, texture.m_Width, texture.m_Height, 0,
                        PixelFormat.Bgra, PixelType.UnsignedByte, pinnedPixels.AddrOfPinnedObject());
                }
                finally
                {
                    pinnedPixels.Free();
                }
                previewTextures.Add(textureId);
                previewTextureCache.Add(texture, textureId);
                return textureId;
            }
            catch (Exception ex)
            {
                Logger.Warning($"Unable to load preview texture {texture.m_Name}: {ex.Message}");
                return 0;
            }
        }

        private sealed class PreviewTextureData
        {
            public Texture2D Texture { get; }
            public byte[] Pixels { get; }

            public PreviewTextureData(Texture2D texture, byte[] pixels)
            {
                Texture = texture;
                Pixels = pixels;
            }
        }

        private void ClearPreviewTextures()
        {
            foreach (int texture in previewTextures)
                GL.DeleteTexture(texture);
            previewTextures.Clear();
            previewTextureCache.Clear();
            previewSubmeshes.Clear();
        }

        private void StatusStripUpdate(string statusText)
        {
            statusText = Localization.Text(statusText)
                .Replace("\r\n", " ")
                .Replace('\r', ' ')
                .Replace('\n', ' ');
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => { toolStripStatusLabel1.Text = statusText; }));
            }
            else
            {
                toolStripStatusLabel1.Text = statusText;
            }
        }

        private void LogToDebugWindow(LoggerEvent loggerEvent, string message)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => LogToDebugWindow(loggerEvent, message)));
                return;
            }

            debugLogControl.AppendLog(loggerEvent, message);
        }

        private void ResetForm(bool clearAssetsManager = true)
        {
            spinePreviewGeneration++;
            ReleaseSpineScene();
            spineListView?.Items.Clear();
            if (spinePreviewPanel != null)
                spinePreviewPanel.Visible = false;
            meshPreviewGeneration++;
            Text = $"AssetStudioGUI v{Application.ProductVersion}";
            previewContainer.Visible = false;
            if (glControlLoaded)
            {
                glControl1.MakeCurrent();
                ClearPreviewTextures();
            }
            if (clearAssetsManager)
            {
                assetsManager.Clear();
            }
            assemblyLoader.Clear();
            exportableAssets.Clear();
            visibleAssets.Clear();
            sceneTreeView.Nodes.Clear();
            sceneTreeModel.Clear();
            assetListView.VirtualListSize = 0;
            assetListView.Items.Clear();
            classesListView.Items.Clear();
            classesListView.Groups.Clear();
            previewPanel.BackgroundImage = Properties.Resources.preview;
            imageTexture?.Dispose();
            imageTexture = null;
            previewPanel.BackgroundImageLayout = ImageLayout.Center;
            assetInfoLabel.Visible = false;
            assetInfoLabel.Text = null;
            textPreviewBox.Visible = false;
            fontPreviewBox.Visible = false;
            glControl1.Visible = false;
            lastSelectedItem = null;
            sortColumn = -1;
            reverseSort = false;
            enableFiltering = false;
            listSearch.Text = Localization.Text(" Filter ");

            PopulateTypeFilterMenu(Array.Empty<ClassIDType>(), new HashSet<ClassIDType>());
            UpdateTypeFilterButton();

            FMODreset();
        }

        private void incrementalLoadingMenuItem_CheckedChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.incrementalLoading = incrementalLoadingMenuItem.Checked;
            Properties.Settings.Default.Save();
        }

        private void preprocessMeshMenuItem_CheckedChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.preprocessMesh = preprocessMeshMenuItem.Checked;
            Properties.Settings.Default.Save();
            assetsManager.PreprocessMesh = preprocessMeshMenuItem.Checked;
        }

        private void assetListView_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && assetListView.SelectedIndices.Count > 0)
            {
                var hitItem = assetListView.HitTest(e.Location).Item;
                if (hitItem is not AssetItem)
                {
                    return;
                }
                goToSceneHierarchyToolStripMenuItem.Visible = false;
                showOriginalFileToolStripMenuItem.Visible = false;
                exportAnimatorwithselectedAnimationClipMenuItem.Visible = false;

                if (assetListView.SelectedIndices.Count == 1)
                {
                    goToSceneHierarchyToolStripMenuItem.Visible = true;
                    showOriginalFileToolStripMenuItem.Visible = true;
                }
                if (assetListView.SelectedIndices.Count >= 1)
                {
                    var selectedAssets = GetSelectedAssets();
                    if (selectedAssets.Any(x => x.Type == ClassIDType.Animator) && selectedAssets.Any(x => x.Type == ClassIDType.AnimationClip))
                    {
                        exportAnimatorwithselectedAnimationClipMenuItem.Visible = true;
                    }
                }

                tempClipboard = assetListView.HitTest(new Point(e.X, e.Y)).SubItem.Text;
                contextMenuStrip1.Show(assetListView, e.X, e.Y);
            }
        }

        private void copyToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Clipboard.SetDataObject(tempClipboard);
        }

        private void exportSelectedAssetsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.Selected, ExportType.Convert);
        }

        private void showOriginalFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var selectasset = GetSelectedAssets().FirstOrDefault();
            if (selectasset == null) return;
            var args = $"/select, \"{selectasset.SourceFile.originalPath ?? selectasset.SourceFile.fullName}\"";
            var pfi = new ProcessStartInfo("explorer.exe", args);
            Process.Start(pfi);
        }

        private void exportAnimatorwithAnimationClipMenuItem_Click(object sender, EventArgs e)
        {
            AssetItem animator = null;
            List<AssetItem> animationList = new List<AssetItem>();
            var selectedAssets = GetSelectedAssets();
            foreach (var assetPreloadData in selectedAssets)
            {
                if (assetPreloadData.Type == ClassIDType.Animator)
                {
                    animator = assetPreloadData;
                }
                else if (assetPreloadData.Type == ClassIDType.AnimationClip)
                {
                    animationList.Add(assetPreloadData);
                }
            }

            if (animator != null)
            {
                var saveFolderDialog = new OpenFolderDialog();
                saveFolderDialog.InitialFolder = saveDirectoryBackup;
                if (saveFolderDialog.ShowDialog(this) == DialogResult.OK)
                {
                    saveDirectoryBackup = saveFolderDialog.Folder;
                    var exportPath = Path.Combine(saveFolderDialog.Folder, "Animator") + Path.DirectorySeparatorChar;
                    ExportAnimatorWithAnimationClip(animator, animationList, exportPath);
                }
            }
        }

        private void exportSelectedObjectsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportObjects(false);
        }

        private void exportObjectswithAnimationClipMenuItem_Click(object sender, EventArgs e)
        {
            ExportObjects(true);
        }

        private void ExportObjects(bool animation)
        {
            if (sceneTreeView.Nodes.Count > 0)
            {
                var saveFolderDialog = new OpenFolderDialog();
                saveFolderDialog.InitialFolder = saveDirectoryBackup;
                if (saveFolderDialog.ShowDialog(this) == DialogResult.OK)
                {
                    saveDirectoryBackup = saveFolderDialog.Folder;
                    var exportPath = Path.Combine(saveFolderDialog.Folder, "GameObject") + Path.DirectorySeparatorChar;
                    List<AssetItem> animationList = null;
                    if (animation)
                    {
                        animationList = GetSelectedAssets().Where(x => x.Type == ClassIDType.AnimationClip).ToList();
                        if (animationList.Count == 0)
                        {
                            animationList = null;
                        }
                    }
                    ExportObjectsWithAnimationClip(exportPath, sceneTreeView.Nodes, animationList);
                }
            }
            else
            {
                StatusStripUpdate("No Objects available for export");
            }
        }

        private void exportSelectedObjectsmergeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportMergeObjects(false, false);
        }

        private void exportSelectedObjectsmergeWithAnimationClipToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportMergeObjects(true, false);
        }

        private void exportMergeCheckedModelsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportMergeObjects(false, true);
        }

        private void ExportMergeObjects(bool animation, bool modelsOnly)
        {
            if (sceneTreeView.Nodes.Count > 0)
            {
                var gameObjects = new List<GameObject>();
                GetSelectedParentNode(sceneTreeView.Nodes, gameObjects);
                if (gameObjects.Count > 0)
                {
                    var saveFileDialog = new SaveFileDialog();
                    saveFileDialog.FileName = gameObjects[0].m_Name + " (merge).fbx";
                    saveFileDialog.AddExtension = false;
                    saveFileDialog.Filter = "Fbx file (*.fbx)|*.fbx";
                    saveFileDialog.InitialDirectory = saveDirectoryBackup;
                    if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
                    {
                        saveDirectoryBackup = Path.GetDirectoryName(saveFileDialog.FileName);
                        var exportPath = saveFileDialog.FileName;
                        List<AssetItem> animationList = null;
                        if (animation)
                        {
                            animationList = GetSelectedAssets().Where(x => x.Type == ClassIDType.AnimationClip).ToList();
                            if (animationList.Count == 0)
                            {
                                animationList = null;
                            }
                        }
                        ExportObjectsMergeWithAnimationClip(exportPath, gameObjects, animationList, modelsOnly);
                    }
                }
                else
                {
                    StatusStripUpdate("No Object selected for export.");
                }
            }
        }

        private void goToSceneHierarchyToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var selectasset = GetSelectedAssets().FirstOrDefault();
            if (selectasset == null) return;
            if (selectasset.TreeNode != null)
            {
                sceneTreeView.SelectedNode = selectasset.TreeNode;
                tabControl1.SelectedTab = tabPage1;
            }
        }

        private void exportAllAssetsMenuItem_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.All, ExportType.Convert);
        }

        private void exportSelectedAssetsMenuItem_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.Selected, ExportType.Convert);
        }

        private void exportSelectedAnimationClipsMenuItem_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.Selected, ExportType.AnimationClip);
        }

        private void exportAllAnimationClipsMenuItem_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.All, ExportType.AnimationClip);
        }

        private void exportFilteredAnimationClipsMenuItem_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.Filtered, ExportType.AnimationClip);
        }

        private void exportFilteredAssetsMenuItem_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.Filtered, ExportType.Convert);
        }

        private void toolStripMenuItem4_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.All, ExportType.Raw);
        }

        private void toolStripMenuItem5_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.Selected, ExportType.Raw);
        }

        private void toolStripMenuItem6_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.Filtered, ExportType.Raw);
        }

        private void toolStripMenuItem7_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.All, ExportType.Dump);
        }

        private void toolStripMenuItem8_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.Selected, ExportType.Dump);
        }

        private void toolStripMenuItem9_Click(object sender, EventArgs e)
        {
            ExportAssets(ExportFilter.Filtered, ExportType.Dump);
        }

        private void toolStripMenuItem11_Click(object sender, EventArgs e)
        {
            ExportAssetsList(ExportFilter.All);
        }

        private void toolStripMenuItem12_Click(object sender, EventArgs e)
        {
            ExportAssetsList(ExportFilter.Selected);
        }

        private void toolStripMenuItem13_Click(object sender, EventArgs e)
        {
            ExportAssetsList(ExportFilter.Filtered);
        }

        private void exportAllObjectssplitToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            if (sceneTreeView.Nodes.Count > 0)
            {
                var saveFolderDialog = new OpenFolderDialog();
                saveFolderDialog.InitialFolder = saveDirectoryBackup;
                if (saveFolderDialog.ShowDialog(this) == DialogResult.OK)
                {
                    saveDirectoryBackup = saveFolderDialog.Folder;
                    var savePath = saveFolderDialog.Folder + Path.DirectorySeparatorChar;
                    ExportSplitObjects(savePath, sceneTreeView.Nodes);
                }
            }
            else
            {
                StatusStripUpdate("No Objects available for export");
            }
        }

        private void exportAllModelsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportModelsOnly(false);
        }

        private void exportCheckedModelsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportModelsOnly(true);
        }

        private void ExportModelsOnly(bool checkedOnly)
        {
            if (sceneTreeView.Nodes.Count == 0)
            {
                StatusStripUpdate("No Objects available for export");
                return;
            }

            var saveFolderDialog = new OpenFolderDialog();
            saveFolderDialog.InitialFolder = saveDirectoryBackup;
            if (saveFolderDialog.ShowDialog(this) == DialogResult.OK)
            {
                saveDirectoryBackup = saveFolderDialog.Folder;
                var savePath = saveFolderDialog.Folder + Path.DirectorySeparatorChar;
                ExportSplitObjects(savePath, sceneTreeView.Nodes, checkedOnly, filterEmptyNodes: true);
            }
        }

        private List<AssetItem> GetSelectedAssets()
        {
            var selectedAssets = new List<AssetItem>(assetListView.SelectedIndices.Count);
            foreach (int index in assetListView.SelectedIndices)
            {
                if (assetListView.Items[index] is AssetItem asset)
                {
                    selectedAssets.Add(asset);
                }
            }

            return selectedAssets;
        }

        private void FilterAssetList()
        {
            assetListView.BeginUpdate();
            assetListView.SelectedIndices.Clear();
            var show = GetSelectedTypes().ToList();
            if (show.Count > 0)
            {
                visibleAssets = exportableAssets.FindAll(x => show.Contains(x.Type));
            }
            else
            {
                visibleAssets = exportableAssets;
            }
            var filter = listSearch.Text;
            if (filter != Localization.Text(" Filter "))
            {
                var exclude = filter.StartsWith("-", StringComparison.Ordinal) && filter.Length > 1;
                if (exclude)
                {
                    filter = filter.Substring(1);
                }

                if (filter.StartsWith("regex:", StringComparison.OrdinalIgnoreCase))
                {
                    var pattern = filter.Substring(6);
                    var options = RegexOptions.IgnoreCase | RegexOptions.Singleline;
                    try
                    {
                        visibleAssets = visibleAssets.FindAll(x =>
                        {
                var matches = Regex.IsMatch(x.Text, pattern, options, TimeSpan.FromMilliseconds(250)) ||
                                Regex.IsMatch(x.SourceGroup, pattern, options, TimeSpan.FromMilliseconds(250)) ||
                                Regex.IsMatch(x.SubItems[1].Text, pattern, options, TimeSpan.FromMilliseconds(250)) ||
                                Regex.IsMatch(x.SubItems[2].Text, pattern, options, TimeSpan.FromMilliseconds(250)) ||
                                Regex.IsMatch(x.SubItems[3].Text, pattern, options, TimeSpan.FromMilliseconds(250)) ||
                                Regex.IsMatch(x.SubItems[4].Text, pattern, options, TimeSpan.FromMilliseconds(250));
                            return exclude ? !matches : matches;
                        });
                    }
                    catch (ArgumentException e)
                    {
                        StatusStripUpdate(Localization.Format("Regex error: {0}", e.Message));
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        StatusStripUpdate(Localization.Text("Regex match timed out."));
                    }
                }
                else
                {
                    visibleAssets = visibleAssets.FindAll(x =>
                    {
                        var matches = x.Text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            x.SourceGroup.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            x.SubItems[1].Text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            x.SubItems[2].Text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            x.SubItems[3].Text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
                        return exclude ? !matches : matches;
                    });
                }
            }
            assetListView.VirtualListSize = visibleAssets.Count;
            assetListView.EndUpdate();
        }

        private void UpdateSceneTree()
        {
            sceneTreeView.BeginUpdate();
            sceneTreeView.Nodes.Clear();
            foreach (var node in sceneTreeModel)
            {
                if (node.Tag is TreeNode fileNode)
                {
                    fileNode.Remove();
                    if (Properties.Settings.Default.showSourceParents)
                    {
                        if (fileNode.Parent != node) node.Nodes.Add(fileNode);
                        sceneTreeView.Nodes.Add(node);
                    }
                    else
                    {
                        sceneTreeView.Nodes.Add(fileNode);
                    }
                }
                else
                {
                    sceneTreeView.Nodes.Add(node);
                }
            }
            sceneTreeView.EndUpdate();
        }

        private void showSourceParentsMenuItem_CheckedChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.showSourceParents = showSourceParentsMenuItem.Checked;
            Properties.Settings.Default.Save();
            assetListView.SelectedIndices.Clear();
            UpdateSceneTree();
        }

        private void showAssetSourceColumnMenuItem_CheckedChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.showAssetSourceColumn = showAssetSourceColumnMenuItem.Checked;
            Properties.Settings.Default.Save();
            UpdateAssetSourceColumn();
        }

        private void UpdateAssetSourceColumn()
        {
            columnHeaderSource.Width = Properties.Settings.Default.showAssetSourceColumn ? 130 : 0;
        }

        private void ExportAssets(ExportFilter type, ExportType exportType)
        {
            if (exportableAssets.Count > 0)
            {
                var saveFolderDialog = new OpenFolderDialog();
                saveFolderDialog.InitialFolder = saveDirectoryBackup;
                if (saveFolderDialog.ShowDialog(this) == DialogResult.OK)
                {
                    timer.Stop();
                    saveDirectoryBackup = saveFolderDialog.Folder;
                    List<AssetItem> toExportAssets = null;
                    switch (type)
                    {
                        case ExportFilter.All:
                            toExportAssets = exportableAssets;
                            break;
                        case ExportFilter.Selected:
                            toExportAssets = GetSelectedAssets();
                            break;
                        case ExportFilter.Filtered:
                            toExportAssets = visibleAssets;
                            break;
                    }
                    Studio.ExportAssets(saveFolderDialog.Folder, toExportAssets, exportType);
                }
            }
            else
            {
                StatusStripUpdate("No exportable assets loaded");
            }
        }

        private void ExportAssetsList(ExportFilter type)
        {
            // XXX: Only exporting as XML for now, but would JSON(/CSV/other) be useful too?

            if (exportableAssets.Count > 0)
            {
                var saveFolderDialog = new OpenFolderDialog();
                saveFolderDialog.InitialFolder = saveDirectoryBackup;
                if (saveFolderDialog.ShowDialog(this) == DialogResult.OK)
                {
                    timer.Stop();
                    saveDirectoryBackup = saveFolderDialog.Folder;
                    List<AssetItem> toExportAssets = null;
                    switch (type)
                    {
                        case ExportFilter.All:
                            toExportAssets = exportableAssets;
                            break;
                        case ExportFilter.Selected:
                            toExportAssets = GetSelectedAssets();
                            break;
                        case ExportFilter.Filtered:
                            toExportAssets = visibleAssets;
                            break;
                    }
                    Studio.ExportAssetsList(saveFolderDialog.Folder, toExportAssets, ExportListType.XML);
                }
            }
            else
            {
                StatusStripUpdate("No exportable assets loaded");
            }
        }

        #region FMOD
        private void FMODinit()
        {
            FMODreset();

            var result = FMOD.Factory.System_Create(out system);
            if (ERRCHECK(result)) { return; }

            result = system.getVersion(out var version);
            ERRCHECK(result);
            if (version < FMOD.VERSION.number)
            {
                MessageBox.Show(Localization.Format("Error!  You are using an old version of FMOD {0:X}.  This program requires {1:X}.", version, FMOD.VERSION.number));
                Application.Exit();
            }

            result = system.init(2, FMOD.INITFLAGS.NORMAL, IntPtr.Zero);
            if (ERRCHECK(result)) { return; }

            result = system.getMasterSoundGroup(out masterSoundGroup);
            if (ERRCHECK(result)) { return; }

            result = masterSoundGroup.setVolume(FMODVolume);
            if (ERRCHECK(result)) { return; }
        }

        private void FMODreset()
        {
            timer.Stop();
            FMODprogressBar.Value = 0;
            FMODtimerLabel.Text = "0:00.0 / 0:00.0";
            FMODstatusLabel.Text = Localization.Text("Stopped");
            FMODinfoLabel.Text = "";

            if (sound != null && sound.isValid())
            {
                var result = sound.release();
                ERRCHECK(result);
                sound = null;
            }
        }

        private void FMODplayButton_Click(object sender, EventArgs e)
        {
            if (sound != null && channel != null)
            {
                timer.Start();
                var result = channel.isPlaying(out var playing);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    if (ERRCHECK(result)) { return; }
                }

                if (playing)
                {
                    result = channel.stop();
                    if (ERRCHECK(result)) { return; }

                    result = system.playSound(sound, null, false, out channel);
                    if (ERRCHECK(result)) { return; }

                    FMODpauseButton.Text = Localization.Text("Pause");
                }
                else
                {
                    result = system.playSound(sound, null, false, out channel);
                    if (ERRCHECK(result)) { return; }
                    FMODstatusLabel.Text = Localization.Text("Playing");

                    if (FMODprogressBar.Value > 0)
                    {
                        uint newms = FMODlenms / 1000 * (uint)FMODprogressBar.Value;

                        result = channel.setPosition(newms, FMOD.TIMEUNIT.MS);
                        if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                        {
                            if (ERRCHECK(result)) { return; }
                        }

                    }
                }
            }
        }

        private void FMODpauseButton_Click(object sender, EventArgs e)
        {
            if (sound != null && channel != null)
            {
                var result = channel.isPlaying(out var playing);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    if (ERRCHECK(result)) { return; }
                }

                if (playing)
                {
                    result = channel.getPaused(out var paused);
                    if (ERRCHECK(result)) { return; }
                    result = channel.setPaused(!paused);
                    if (ERRCHECK(result)) { return; }

                    if (paused)
                    {
                        FMODstatusLabel.Text = Localization.Text("Playing");
                        FMODpauseButton.Text = Localization.Text("Pause");
                        timer.Start();
                    }
                    else
                    {
                        FMODstatusLabel.Text = Localization.Text("Paused");
                        FMODpauseButton.Text = Localization.Text("Resume");
                        timer.Stop();
                    }
                }
            }
        }

        private void FMODstopButton_Click(object sender, EventArgs e)
        {
            if (channel != null)
            {
                var result = channel.isPlaying(out var playing);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    if (ERRCHECK(result)) { return; }
                }

                if (playing)
                {
                    result = channel.stop();
                    if (ERRCHECK(result)) { return; }
                    //channel = null;
                    //don't FMODreset, it will nullify the sound
                    timer.Stop();
                    FMODprogressBar.Value = 0;
                    FMODtimerLabel.Text = "0:00.0 / 0:00.0";
                    FMODstatusLabel.Text = Localization.Text("Stopped");
                    FMODpauseButton.Text = Localization.Text("Pause");
                }
            }
        }

        private void FMODloopButton_CheckedChanged(object sender, EventArgs e)
        {
            FMOD.RESULT result;

            loopMode = FMODloopButton.Checked ? FMOD.MODE.LOOP_NORMAL : FMOD.MODE.LOOP_OFF;

            if (sound != null)
            {
                result = sound.setMode(loopMode);
                if (ERRCHECK(result)) { return; }
            }

            if (channel != null)
            {
                result = channel.isPlaying(out var playing);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    if (ERRCHECK(result)) { return; }
                }

                result = channel.getPaused(out var paused);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    if (ERRCHECK(result)) { return; }
                }

                if (playing || paused)
                {
                    result = channel.setMode(loopMode);
                    if (ERRCHECK(result)) { return; }
                }
            }
        }

        private void FMODvolumeBar_ValueChanged(object sender, EventArgs e)
        {
            FMODVolume = Convert.ToSingle(FMODvolumeBar.Value) / 10;

            var result = masterSoundGroup.setVolume(FMODVolume);
            if (ERRCHECK(result)) { return; }
        }

        private void FMODprogressBar_Scroll(object sender, EventArgs e)
        {
            if (channel != null)
            {
                uint newms = FMODlenms / 1000 * (uint)FMODprogressBar.Value;
                FMODtimerLabel.Text = $"{newms / 1000 / 60}:{newms / 1000 % 60}.{newms / 10 % 100}/{FMODlenms / 1000 / 60}:{FMODlenms / 1000 % 60}.{FMODlenms / 10 % 100}";
            }
        }

        private void FMODprogressBar_MouseDown(object sender, MouseEventArgs e)
        {
            timer.Stop();
        }

        private void FMODprogressBar_MouseUp(object sender, MouseEventArgs e)
        {
            if (channel != null)
            {
                uint newms = FMODlenms / 1000 * (uint)FMODprogressBar.Value;

                var result = channel.setPosition(newms, FMOD.TIMEUNIT.MS);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    if (ERRCHECK(result)) { return; }
                }


                result = channel.isPlaying(out var playing);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    if (ERRCHECK(result)) { return; }
                }

                if (playing) { timer.Start(); }
            }
        }

        private void timer_Tick(object sender, EventArgs e)
        {
            uint ms = 0;
            bool playing = false;
            bool paused = false;

            if (channel != null)
            {
                var result = channel.getPosition(out ms, FMOD.TIMEUNIT.MS);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    ERRCHECK(result);
                }

                result = channel.isPlaying(out playing);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    ERRCHECK(result);
                }

                result = channel.getPaused(out paused);
                if ((result != FMOD.RESULT.OK) && (result != FMOD.RESULT.ERR_INVALID_HANDLE))
                {
                    ERRCHECK(result);
                }
            }

            FMODtimerLabel.Text = $"{ms / 1000 / 60}:{ms / 1000 % 60}.{ms / 10 % 100} / {FMODlenms / 1000 / 60}:{FMODlenms / 1000 % 60}.{FMODlenms / 10 % 100}";
            FMODprogressBar.Value = (int)(ms * 1000 / FMODlenms);
            FMODstatusLabel.Text = paused ? Localization.Text("Paused ") : playing ? Localization.Text("Playing") : Localization.Text("Stopped");

            if (system != null && channel != null)
            {
                system.update();
            }
        }

        private bool ERRCHECK(FMOD.RESULT result)
        {
            if (result != FMOD.RESULT.OK)
            {
                FMODreset();
                StatusStripUpdate($"FMOD error! {result} - {FMOD.Error.String(result)}");
                return true;
            }
            return false;
        }
        #endregion

        #region GLControl
        private void InitOpenTK()
        {
            ChangeGLSize(glControl1.Size);
            GL.ClearColor(System.Drawing.Color.CadetBlue);
            pgmID = GL.CreateProgram();
            LoadShader("vs", ShaderType.VertexShader, pgmID, out int vsID);
            LoadShader("fs", ShaderType.FragmentShader, pgmID, out int fsID);
            GL.BindAttribLocation(pgmID, 0, "vertexPosition");
            GL.BindAttribLocation(pgmID, 1, "normalDirection");
            GL.LinkProgram(pgmID);

            pgmColorID = GL.CreateProgram();
            LoadShader("vs", ShaderType.VertexShader, pgmColorID, out vsID);
            LoadShader("fsColor", ShaderType.FragmentShader, pgmColorID, out fsID);
            GL.BindAttribLocation(pgmColorID, 0, "vertexPosition");
            GL.BindAttribLocation(pgmColorID, 1, "normalDirection");
            GL.BindAttribLocation(pgmColorID, 2, "vertexColor");
            GL.LinkProgram(pgmColorID);

            pgmBlackID = GL.CreateProgram();
            LoadShader("vs", ShaderType.VertexShader, pgmBlackID, out vsID);
            LoadShader("fsBlack", ShaderType.FragmentShader, pgmBlackID, out fsID);
            GL.BindAttribLocation(pgmBlackID, 0, "vertexPosition");
            GL.BindAttribLocation(pgmBlackID, 1, "normalDirection");
            GL.LinkProgram(pgmBlackID);

            pgmTextureID = GL.CreateProgram();
            LoadShader("vsTexture", ShaderType.VertexShader, pgmTextureID, out vsID);
            LoadShader("fsTexture", ShaderType.FragmentShader, pgmTextureID, out fsID);
            GL.BindAttribLocation(pgmTextureID, 0, "vertexPosition");
            GL.BindAttribLocation(pgmTextureID, 1, "normalDirection");
            GL.BindAttribLocation(pgmTextureID, 2, "vertexUV");
            GL.BindAttribLocation(pgmTextureID, 3, "tangentDirection");
            GL.BindAttribLocation(pgmTextureID, 4, "vertexColor");
            GL.BindAttribLocation(pgmTextureID, 5, "vertexLightmapUV");
            GL.LinkProgram(pgmTextureID);

            pgmSolidID = GL.CreateProgram();
            LoadShader("vs", ShaderType.VertexShader, pgmSolidID, out vsID);
            LoadShader("fsSolid", ShaderType.FragmentShader, pgmSolidID, out fsID);
            GL.BindAttribLocation(pgmSolidID, 0, "vertexPosition");
            GL.BindAttribLocation(pgmSolidID, 1, "normalDirection");
            GL.LinkProgram(pgmSolidID);

            attributeVertexPosition = GL.GetAttribLocation(pgmID, "vertexPosition");
            attributeNormalDirection = GL.GetAttribLocation(pgmID, "normalDirection");
            attributeVertexColor = GL.GetAttribLocation(pgmColorID, "vertexColor");
            attributeTextureVertexColor = GL.GetAttribLocation(pgmTextureID, "vertexColor");
            attributeVertexUV = GL.GetAttribLocation(pgmTextureID, "vertexUV");
            textureAttributeVertexPosition = GL.GetAttribLocation(pgmTextureID, "vertexPosition");
            textureAttributeNormalDirection = GL.GetAttribLocation(pgmTextureID, "normalDirection");
            attributeVertexTangent = GL.GetAttribLocation(pgmTextureID, "tangentDirection");
            attributeVertexLightmapUV = GL.GetAttribLocation(pgmTextureID, "vertexLightmapUV");
            uniformModelMatrix = GL.GetUniformLocation(pgmID, "modelMatrix");
            uniformViewMatrix = GL.GetUniformLocation(pgmID, "viewMatrix");
            uniformProjMatrix = GL.GetUniformLocation(pgmID, "projMatrix");
            uniformBaseColorTexture = GL.GetUniformLocation(pgmTextureID, "baseColorTexture");
            uniformBaseColorFactor = GL.GetUniformLocation(pgmTextureID, "baseColorFactor");
            uniformBaseColorScale = GL.GetUniformLocation(pgmTextureID, "baseColorScale");
            uniformBaseColorOffset = GL.GetUniformLocation(pgmTextureID, "baseColorOffset");
            uniformHasBaseColorTexture = GL.GetUniformLocation(pgmTextureID, "hasBaseColorTexture");
            uniformPreviewMode = GL.GetUniformLocation(pgmTextureID, "previewMode");
            uniformSpecularColor = GL.GetUniformLocation(pgmTextureID, "specularColor");
            uniformEmissionColor = GL.GetUniformLocation(pgmTextureID, "emissionColor");
            uniformShininess = GL.GetUniformLocation(pgmTextureID, "shininess");
            uniformMetallicTexture = GL.GetUniformLocation(pgmTextureID, "metallicTexture");
            uniformSpecularTexture = GL.GetUniformLocation(pgmTextureID, "specularTexture");
            uniformNormalTexture = GL.GetUniformLocation(pgmTextureID, "normalTexture");
            uniformEmissionTexture = GL.GetUniformLocation(pgmTextureID, "emissionTexture");
            uniformAmbientOcclusionTexture = GL.GetUniformLocation(pgmTextureID, "ambientOcclusionTexture");
            uniformLightmapTexture = GL.GetUniformLocation(pgmTextureID, "lightmapTexture");
            uniformHasMetallicTexture = GL.GetUniformLocation(pgmTextureID, "hasMetallicTexture");
            uniformHasSpecularTexture = GL.GetUniformLocation(pgmTextureID, "hasSpecularTexture");
            uniformHasNormalTexture = GL.GetUniformLocation(pgmTextureID, "hasNormalTexture");
            uniformHasEmissionTexture = GL.GetUniformLocation(pgmTextureID, "hasEmissionTexture");
            uniformHasAmbientOcclusionTexture = GL.GetUniformLocation(pgmTextureID, "hasAmbientOcclusionTexture");
            uniformMetallic = GL.GetUniformLocation(pgmTextureID, "metallic");
            uniformSmoothness = GL.GetUniformLocation(pgmTextureID, "smoothness");
            uniformMetallicScale = GL.GetUniformLocation(pgmTextureID, "metallicScale");
            uniformMetallicOffset = GL.GetUniformLocation(pgmTextureID, "metallicOffset");
            uniformSpecularScale = GL.GetUniformLocation(pgmTextureID, "specularScale");
            uniformSpecularOffset = GL.GetUniformLocation(pgmTextureID, "specularOffset");
            uniformNormalScale = GL.GetUniformLocation(pgmTextureID, "normalScale");
            uniformNormalOffset = GL.GetUniformLocation(pgmTextureID, "normalOffset");
            uniformEmissionScale = GL.GetUniformLocation(pgmTextureID, "emissionScale");
            uniformEmissionOffset = GL.GetUniformLocation(pgmTextureID, "emissionOffset");
            uniformAmbientOcclusionScale = GL.GetUniformLocation(pgmTextureID, "ambientOcclusionScale");
            uniformAmbientOcclusionOffset = GL.GetUniformLocation(pgmTextureID, "ambientOcclusionOffset");
            uniformNormalStrength = GL.GetUniformLocation(pgmTextureID, "normalStrength");
            uniformHasAlphaTest = GL.GetUniformLocation(pgmTextureID, "hasAlphaTest");
            uniformAlphaCutoff = GL.GetUniformLocation(pgmTextureID, "alphaCutoff");
            uniformHasLightmap = GL.GetUniformLocation(pgmTextureID, "hasLightmap");
            uniformLightmapScale = GL.GetUniformLocation(pgmTextureID, "lightmapScale");
            uniformLightmapOffset = GL.GetUniformLocation(pgmTextureID, "lightmapOffset");
            uniformOcclusionStrength = GL.GetUniformLocation(pgmTextureID, "occlusionStrength");
            uniformSolidColor = GL.GetUniformLocation(pgmSolidID, "solidColor");
        }

        private static void LoadShader(string filename, ShaderType type, int program, out int address)
        {
            address = GL.CreateShader(type);
            var str = (string)Properties.Resources.ResourceManager.GetObject(filename);
            GL.ShaderSource(address, str);
            GL.CompileShader(address);
            GL.GetShader(address, ShaderParameter.CompileStatus, out int compiled);
            if (compiled == 0)
            {
                Logger.Error($"Unable to compile {filename} shader: {GL.GetShaderInfoLog(address)}");
                return;
            }
            GL.AttachShader(program, address);
            GL.DeleteShader(address);
        }

        private static void CreateVBO(out int vboAddress, Vector3[] data, int address, int secondAddress = -1)
        {
            GL.GenBuffers(1, out vboAddress);
            GL.BindBuffer(BufferTarget.ArrayBuffer, vboAddress);
            GL.BufferData(BufferTarget.ArrayBuffer,
                                    (IntPtr)(data.Length * Vector3.SizeInBytes),
                                    data,
                                    BufferUsageHint.StaticDraw);
            GL.VertexAttribPointer(address, 3, VertexAttribPointerType.Float, false, 0, 0);
            GL.EnableVertexAttribArray(address);
            if (secondAddress >= 0)
            {
                GL.VertexAttribPointer(secondAddress, 3, VertexAttribPointerType.Float, false, 0, 0);
                GL.EnableVertexAttribArray(secondAddress);
            }
        }

        private static void CreateVBO(out int vboAddress, Vector4[] data, int address)
        {
            GL.GenBuffers(1, out vboAddress);
            GL.BindBuffer(BufferTarget.ArrayBuffer, vboAddress);
            GL.BufferData(BufferTarget.ArrayBuffer,
                                    (IntPtr)(data.Length * Vector4.SizeInBytes),
                                    data,
                                    BufferUsageHint.StaticDraw);
            GL.VertexAttribPointer(address, 4, VertexAttribPointerType.Float, false, 0, 0);
            GL.EnableVertexAttribArray(address);
        }

        private static void CreateVBO(out int vboAddress, Matrix4 data, int address)
        {
            GL.GenBuffers(1, out vboAddress);
            GL.UniformMatrix4(address, false, ref data);
        }

        private void EnsureCalculatedNormals()
        {
            if (normal2Data != null)
                return;

            normal2Data = new Vector3[vertexData.Length];
            var normalCalculatedCount = new int[vertexData.Length];
            for (int i = 0; i < indiceData.Length; i += 3)
            {
                Vector3 dir1 = vertexData[indiceData[i + 1]] - vertexData[indiceData[i]];
                Vector3 dir2 = vertexData[indiceData[i + 2]] - vertexData[indiceData[i]];
                Vector3 normal = Vector3.Cross(dir1, dir2);
                normal.Normalize();
                for (int j = 0; j < 3; j++)
                {
                    int vertexIndex = indiceData[i + j];
                    normal2Data[vertexIndex] += normal;
                    normalCalculatedCount[vertexIndex]++;
                }
            }
            for (int i = 0; i < normal2Data.Length; i++)
            {
                if (normalCalculatedCount[i] == 0)
                    normal2Data[i] = new Vector3(0, 1, 0);
                else
                    normal2Data[i] /= normalCalculatedCount[i];
            }
        }

        private static void CreateEBO(out int address, int[] data)
        {
            GL.GenBuffers(1, out address);
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, address);
            GL.BufferData(BufferTarget.ElementArrayBuffer,
                            (IntPtr)(data.Length * sizeof(int)),
                            data,
                            BufferUsageHint.StaticDraw);
        }

        private void CreateVAO()
        {
            GL.DeleteVertexArray(vao);
            GL.GenVertexArrays(1, out vao);
            GL.BindVertexArray(vao);
            CreateVBO(out var vboPositions, vertexData, attributeVertexPosition, textureAttributeVertexPosition);
            if (normalMode == 0 && normalData != null)
            {
                CreateVBO(out var vboNormals, normalData, attributeNormalDirection, textureAttributeNormalDirection);
            }
            else
            {
                EnsureCalculatedNormals();
                CreateVBO(out var vboNormals, normal2Data, attributeNormalDirection, textureAttributeNormalDirection);
            }
            CreateVBO(out var vboColors, colorData, attributeVertexColor);
            CreateVBO(out var vboTextureColors, colorData, attributeTextureVertexColor);
            if (uvData != null)
            {
                GL.GenBuffers(1, out int vboUVs);
                GL.BindBuffer(BufferTarget.ArrayBuffer, vboUVs);
                GL.BufferData(BufferTarget.ArrayBuffer, (IntPtr)(uvData.Length * Vector2.SizeInBytes), uvData, BufferUsageHint.StaticDraw);
                GL.VertexAttribPointer(attributeVertexUV, 2, VertexAttribPointerType.Float, false, 0, 0);
                GL.EnableVertexAttribArray(attributeVertexUV);
            }
            if (tangentData != null)
                CreateVBO(out var vboTangents, tangentData, attributeVertexTangent);
            if (lightmapUVData != null)
            {
                GL.GenBuffers(1, out int vboLightmapUVs);
                GL.BindBuffer(BufferTarget.ArrayBuffer, vboLightmapUVs);
                GL.BufferData(BufferTarget.ArrayBuffer, (IntPtr)(lightmapUVData.Length * Vector2.SizeInBytes), lightmapUVData, BufferUsageHint.StaticDraw);
                GL.VertexAttribPointer(attributeVertexLightmapUV, 2, VertexAttribPointerType.Float, false, 0, 0);
                GL.EnableVertexAttribArray(attributeVertexLightmapUV);
            }
            CreateVBO(out var vboModelMatrix, modelMatrixData, uniformModelMatrix);
            CreateVBO(out var vboViewMatrix, viewMatrixData, uniformViewMatrix);
            CreateVBO(out var vboProjMatrix, projMatrixData, uniformProjMatrix);
            CreateEBO(out var eboElements, indiceData);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
            GL.BindVertexArray(0);
        }

        private void ChangeGLSize(Size size)
        {
            if (size.Width <= 0 || size.Height <= 0)
                return;
            GL.Viewport(0, 0, size.Width, size.Height);

            if (size.Width <= size.Height)
            {
                float k = 1.0f * size.Width / size.Height;
                projMatrixData = Matrix4.CreateScale(1, k, 1);
            }
            else
            {
                float k = 1.0f * size.Height / size.Width;
                projMatrixData = Matrix4.CreateScale(k, 1, 1);
            }
            FitModelToView();
        }

        private void FitModelToView()
        {
            if (vertexData == null || vertexData.Length == 0 || modelBaseScale <= 0)
                return;

            var baseModelMatrix = Matrix4.CreateTranslation(-modelCenter) * Matrix4.CreateScale(modelBaseScale);
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            foreach (var vertex in vertexData)
            {
                var transformed = Vector3.TransformPosition(Vector3.TransformPosition(vertex, baseModelMatrix), viewMatrixData);
                minX = Math.Min(minX, transformed.X);
                minY = Math.Min(minY, transformed.Y);
                maxX = Math.Max(maxX, transformed.X);
                maxY = Math.Max(maxY, transformed.Y);
            }

            float projectedHalfWidth = Math.Max(Math.Abs(minX), Math.Abs(maxX)) * Math.Abs(projMatrixData.M11);
            float projectedHalfHeight = Math.Max(Math.Abs(minY), Math.Abs(maxY)) * Math.Abs(projMatrixData.M22);
            float extent = Math.Max(projectedHalfWidth, projectedHalfHeight);
            if (extent > 1e-5f)
                modelMatrixData = Matrix4.CreateTranslation(-modelCenter) * Matrix4.CreateScale(modelBaseScale * 0.9f / extent);
        }

        private void glControl1_Load(object sender, EventArgs e)
        {
            InitOpenTK();
            glControlLoaded = true;
        }

        private void glControl1_Paint(object sender, PaintEventArgs e)
        {
            glControl1.MakeCurrent();
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
            GL.Enable(EnableCap.DepthTest);
            GL.DepthFunc(DepthFunction.Lequal);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            GL.BindVertexArray(vao);
            if (previewMode == PreviewMode.Wireframe)
            {
                GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Line);
                GL.UseProgram(pgmBlackID);
                SetPreviewMatrices(pgmBlackID);
                GL.DrawElements(PrimitiveType.Triangles, indiceData.Length, DrawElementsType.UnsignedInt, IntPtr.Zero);
            }
            else if (previewMode == PreviewMode.Solid)
            {
                GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
                GL.UseProgram(pgmSolidID);
                SetPreviewMatrices(pgmSolidID);
                foreach (var submesh in previewSubmeshes)
                {
                    GL.Uniform4(uniformSolidColor, submesh.BaseColorFactor.X, submesh.BaseColorFactor.Y, submesh.BaseColorFactor.Z, submesh.BaseColorFactor.W);
                    GL.DrawElements(PrimitiveType.Triangles, submesh.IndexCount, DrawElementsType.UnsignedInt, (IntPtr)(submesh.FirstIndex * sizeof(int)));
                }
            }
            else
            {
                GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
                GL.UseProgram(pgmTextureID);
                SetPreviewMatrices(pgmTextureID);
                GL.Uniform1(uniformBaseColorTexture, 0);
                GL.Uniform1(uniformMetallicTexture, 1);
                GL.Uniform1(uniformSpecularTexture, 2);
                GL.Uniform1(uniformNormalTexture, 3);
                GL.Uniform1(uniformEmissionTexture, 4);
                GL.Uniform1(uniformAmbientOcclusionTexture, 5);
                GL.Uniform1(uniformLightmapTexture, 6);
                GL.Uniform1(uniformPreviewMode, previewMode == PreviewMode.Material ? 1 : 2);
                foreach (var submesh in previewSubmeshes)
                {
                    BindPreviewTexture(TextureUnit.Texture0, submesh.BaseColorTexture);
                    BindPreviewTexture(TextureUnit.Texture1, submesh.MetallicTexture);
                    BindPreviewTexture(TextureUnit.Texture2, submesh.SpecularTexture);
                    BindPreviewTexture(TextureUnit.Texture3, submesh.NormalTexture);
                    BindPreviewTexture(TextureUnit.Texture4, submesh.EmissionTexture);
                    BindPreviewTexture(TextureUnit.Texture5, submesh.AmbientOcclusionTexture);
                    BindPreviewTexture(TextureUnit.Texture6, submesh.LightmapTexture);
                    GL.Uniform4(uniformBaseColorFactor, submesh.BaseColorFactor.X, submesh.BaseColorFactor.Y, submesh.BaseColorFactor.Z, submesh.BaseColorFactor.W);
                    GL.Uniform4(uniformSpecularColor, submesh.SpecularColor.X, submesh.SpecularColor.Y, submesh.SpecularColor.Z, submesh.SpecularColor.W);
                    GL.Uniform4(uniformEmissionColor, submesh.EmissionColor.X, submesh.EmissionColor.Y, submesh.EmissionColor.Z, submesh.EmissionColor.W);
                    GL.Uniform1(uniformShininess, submesh.Shininess);
                    GL.Uniform2(uniformBaseColorScale, submesh.BaseColorScale.X, submesh.BaseColorScale.Y);
                    GL.Uniform2(uniformBaseColorOffset, submesh.BaseColorOffset.X, submesh.BaseColorOffset.Y);
                    GL.Uniform2(uniformMetallicScale, submesh.MetallicScale.X, submesh.MetallicScale.Y);
                    GL.Uniform2(uniformMetallicOffset, submesh.MetallicOffset.X, submesh.MetallicOffset.Y);
                    GL.Uniform2(uniformSpecularScale, submesh.SpecularScale.X, submesh.SpecularScale.Y);
                    GL.Uniform2(uniformSpecularOffset, submesh.SpecularOffset.X, submesh.SpecularOffset.Y);
                    GL.Uniform2(uniformNormalScale, submesh.NormalScale.X, submesh.NormalScale.Y);
                    GL.Uniform2(uniformNormalOffset, submesh.NormalOffset.X, submesh.NormalOffset.Y);
                    GL.Uniform2(uniformEmissionScale, submesh.EmissionScale.X, submesh.EmissionScale.Y);
                    GL.Uniform2(uniformEmissionOffset, submesh.EmissionOffset.X, submesh.EmissionOffset.Y);
                    GL.Uniform2(uniformAmbientOcclusionScale, submesh.AmbientOcclusionScale.X, submesh.AmbientOcclusionScale.Y);
                    GL.Uniform2(uniformAmbientOcclusionOffset, submesh.AmbientOcclusionOffset.X, submesh.AmbientOcclusionOffset.Y);
                    GL.Uniform1(uniformNormalStrength, submesh.NormalStrength);
                    GL.Uniform1(uniformOcclusionStrength, submesh.OcclusionStrength);
                    GL.Uniform1(uniformHasAlphaTest, submesh.HasAlphaTest ? 1 : 0);
                    GL.Uniform1(uniformAlphaCutoff, submesh.AlphaCutoff);
                    GL.Uniform1(uniformHasLightmap, submesh.LightmapTexture == 0 ? 0 : 1);
                    GL.Uniform2(uniformLightmapScale, submesh.LightmapScale.X, submesh.LightmapScale.Y);
                    GL.Uniform2(uniformLightmapOffset, submesh.LightmapOffset.X, submesh.LightmapOffset.Y);
                    GL.Uniform1(uniformHasBaseColorTexture, submesh.BaseColorTexture == 0 ? 0 : 1);
                    GL.Uniform1(uniformHasMetallicTexture, submesh.MetallicTexture == 0 ? 0 : 1);
                    GL.Uniform1(uniformHasSpecularTexture, submesh.SpecularTexture == 0 ? 0 : 1);
                    GL.Uniform1(uniformHasNormalTexture, submesh.NormalTexture == 0 ? 0 : 1);
                    GL.Uniform1(uniformHasEmissionTexture, submesh.EmissionTexture == 0 ? 0 : 1);
                    GL.Uniform1(uniformHasAmbientOcclusionTexture, submesh.AmbientOcclusionTexture == 0 ? 0 : 1);
                    GL.Uniform1(uniformMetallic, submesh.Metallic);
                    GL.Uniform1(uniformSmoothness, submesh.Smoothness);
                    GL.DrawElements(PrimitiveType.Triangles, submesh.IndexCount, DrawElementsType.UnsignedInt, (IntPtr)(submesh.FirstIndex * sizeof(int)));
                }
            }
            GL.BindVertexArray(0);
            GL.Flush();
            glControl1.SwapBuffers();
        }

        private static void BindPreviewTexture(TextureUnit unit, int texture)
        {
            GL.ActiveTexture(unit);
            GL.BindTexture(TextureTarget.Texture2D, texture);
        }

        private void SetPreviewMatrices(int program)
        {
            GL.UniformMatrix4(GL.GetUniformLocation(program, "modelMatrix"), false, ref modelMatrixData);
            GL.UniformMatrix4(GL.GetUniformLocation(program, "viewMatrix"), false, ref viewMatrixData);
            GL.UniformMatrix4(GL.GetUniformLocation(program, "projMatrix"), false, ref projMatrixData);
        }

        private void tabControl2_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (previewTextureReferencesButton != null)
                previewTextureReferencesButton.Visible = tabControl2.SelectedIndex == 0 && previewMeshSplit.Visible;
            if (tabControl2.SelectedIndex == 1 && lastSelectedItem != null)
            {
                dumpTextBox.Text = DumpAsset(lastSelectedItem.Asset);
            }
        }

        private void showDebugLogMenuItem_Click(object sender, EventArgs e)
        {
            splitContainerPreviewLog.Panel2Collapsed = !showDebugLogMenuItem.Checked;
        }

        private void glControl1_MouseWheel(object sender, MouseEventArgs e)
        {
            if (glControl1.Visible)
            {
                viewMatrixData *= Matrix4.CreateScale(1 + e.Delta / 1000f);
                glControl1.Invalidate();
            }
        }

        private void glControl1_MouseDown(object sender, MouseEventArgs e)
        {
            mdx = e.X;
            mdy = e.Y;
            if (e.Button == MouseButtons.Left)
            {
                lmdown = true;
            }
            if (e.Button == MouseButtons.Right)
            {
                rmdown = true;
            }
        }

        private void glControl1_MouseMove(object sender, MouseEventArgs e)
        {
            if (lmdown || rmdown)
            {
                float dx = mdx - e.X;
                float dy = mdy - e.Y;
                mdx = e.X;
                mdy = e.Y;
                if (lmdown)
                {
                    dx *= 0.01f;
                    dy *= 0.01f;
                    viewMatrixData *= Matrix4.CreateRotationX(dy);
                    viewMatrixData *= Matrix4.CreateRotationY(dx);
                }
                if (rmdown)
                {
                    dx *= 0.003f;
                    dy *= 0.003f;
                    viewMatrixData *= Matrix4.CreateTranslation(-dx, dy, 0);
                }
                glControl1.Invalidate();
            }
        }

        private void glControl1_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                lmdown = false;
            }
            if (e.Button == MouseButtons.Right)
            {
                rmdown = false;
            }
        }
        #endregion
    }
}
