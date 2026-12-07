using AssetStudio;
using Newtonsoft.Json;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using System;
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
using Vector4 = OpenTK.Mathematics.Vector4;
using Matrix4 = OpenTK.Mathematics.Matrix4;

namespace AssetStudioGUI
{
    partial class AssetStudioGUIForm : Form
    {
        private AssetItem lastSelectedItem;
        private readonly List<TreeNode> sceneTreeModel = new List<TreeNode>();
        private DirectBitmap imageTexture;
        private string tempClipboard;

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
        private int pgmID, pgmColorID, pgmBlackID;
        private int attributeVertexPosition;
        private int attributeNormalDirection;
        private int attributeVertexColor;
        private int uniformModelMatrix;
        private int uniformViewMatrix;
        private int uniformProjMatrix;
        private int vao;
        private Vector3[] vertexData;
        private Vector3[] normalData;
        private Vector3[] normal2Data;
        private Vector4[] colorData;
        private Matrix4 modelMatrixData;
        private Matrix4 viewMatrixData;
        private Matrix4 projMatrixData;
        private int[] indiceData;
        private int wireFrameMode;
        private int shadeMode;
        private int normalMode;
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
            progressBarHost.Height = 10;
            splitContainer1.SplitterMoved += (sender, args) => UpdateProgressBarHostWidth();
            splitContainer1.SizeChanged += (sender, args) => UpdateProgressBarHostWidth();
            UpdateProgressBarHostWidth();
            debugLogControl = new DebugLogControl();
            splitContainerPreviewLog.Panel2.Controls.Add(debugLogControl);
            Localization.Apply(this);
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
            optionsToolStripMenuItem.DropDownItems.Remove(showExpOpt);
            var sceneExportItems = modelToolStripMenuItem.DropDownItems.Cast<ToolStripItem>().ToArray();
            modelToolStripMenuItem.DropDownItems.Clear();
            modelToolStripMenuItem.Text = "Scene Hierarchy";
            modelToolStripMenuItem.Enabled = false;
            exportToolStripMenuItem.DropDownItems.Clear();
            exportToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                modelToolStripMenuItem
            });
            exportToolStripMenuItem.DropDownItems.AddRange(sceneExportItems);
            exportToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                new ToolStripSeparator(),
                new ToolStripMenuItem("Asset List") { Enabled = false },
                exportAllAssetsMenuItem,
                exportSelectedAssetsMenuItem,
                exportSelectedAnimationClipsMenuItem,
                exportFilteredAssetsMenuItem,
                toolStripSeparator3,
                exportAnimatorWithSelectedAnimationClipToolStripMenuItem,
                toolStripSeparator4,
                toolStripMenuItem2,
                toolStripMenuItem3,
                toolStripSeparator2,
                toolStripMenuItem10,
                new ToolStripSeparator(),
                new ToolStripMenuItem("Other") { Enabled = false },
                exportClassStructuresMenuItem,
                showExpOpt
            });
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

        private void ApplyTheme()
        {
            palette = Application.IsDarkModeEnabled ? ThemePalette.Dark : ThemePalette.Light;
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
            fontPreviewBox.BackColor = palette.Surface;
            fontPreviewBox.ForeColor = palette.Text;

            progressbarPanel.BackColor = palette.Canvas;
            statusStrip1.BackColor = palette.Canvas;
            statusStrip1.ForeColor = palette.Muted;
            toolStripStatusLabel1.ForeColor = palette.Muted;
            debugLogControl.ApplyTheme(palette.Surface, tabControl2.BackColor, palette.Border, palette.Text);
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
            if (loadCancellation != null)
            {
                return;
            }

            var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (paths.Length > 0)
            {
                ResetForm(!incrementalLoadingMenuItem.Checked);
                assetsManager.SpecifyUnityVersion = specifyUnityVersion.Text;
                if (paths.Length == 1 && Directory.Exists(paths[0]))
                {
                    await LoadAssetsAsync(token => assetsManager.LoadFolder(paths[0], token));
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
                ResetForm(!incrementalLoadingMenuItem.Checked);
                openDirectoryBackup = Path.GetDirectoryName(openFileDialog1.FileNames[0]);
                assetsManager.SpecifyUnityVersion = specifyUnityVersion.Text;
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
                ResetForm(!incrementalLoadingMenuItem.Checked);
                openDirectoryBackup = openFolderDialog.Folder;
                assetsManager.SpecifyUnityVersion = specifyUnityVersion.Text;
                var folder = openFolderDialog.Folder;
                await LoadAssetsAsync(token => assetsManager.LoadFolder(folder, token));
            }
        }

        private async Task LoadAssetsAsync(Action<CancellationToken> load)
        {
            loadCancellation = new CancellationTokenSource();
            loadFileToolStripMenuItem.Enabled = false;
            loadFolderToolStripMenuItem.Enabled = false;
            clearCacheToolStripMenuItem.Enabled = false;
            cancelLoadToolStripMenuItem.Enabled = true;
            try
            {
                var cancellationToken = loadCancellation.Token;
                await Task.Run(() => load(cancellationToken));
                cancelLoadToolStripMenuItem.Enabled = false;
                await BuildAssetStructures();
            }
            catch (OperationCanceledException)
            {
                await BuildAssetStructures();
                StatusStripUpdate("Loading cancelled.");
            }
            finally
            {
                loadCancellation.Dispose();
                loadCancellation = null;
                loadFileToolStripMenuItem.Enabled = true;
                loadFolderToolStripMenuItem.Enabled = true;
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
                            //Toggle WireFrame
                            wireFrameMode = (wireFrameMode + 1) % 3;
                            glControl1.Invalidate();
                            break;
                        case Keys.S:
                            //Toggle Shade
                            shadeMode = (shadeMode + 1) % 2;
                            glControl1.Invalidate();
                            break;
                        case Keys.N:
                            //Normal mode
                            normalMode = (normalMode + 1) % 2;
                            CreateVAO();
                            glControl1.Invalidate();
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
                        PreviewMesh(m_Mesh);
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

        private void PreviewMesh(Mesh m_Mesh)
        {
            m_Mesh.ProcessData();
            if (m_Mesh.m_VertexCount > 0)
            {
                viewMatrixData = Matrix4.CreateRotationY(-(float)Math.PI / 4) * Matrix4.CreateRotationX(-(float)Math.PI / 6);
                #region Vertices
                if (m_Mesh.m_Vertices == null || m_Mesh.m_Vertices.Length == 0)
                {
                    StatusStripUpdate("Mesh can't be previewed.");
                    return;
                }
                int count = 3;
                if (m_Mesh.m_Vertices.Length == m_Mesh.m_VertexCount * 4)
                {
                    count = 4;
                }
                vertexData = new Vector3[m_Mesh.m_VertexCount];
                // Calculate Bounding
                float[] min = new float[3];
                float[] max = new float[3];
                for (int i = 0; i < 3; i++)
                {
                    min[i] = m_Mesh.m_Vertices[i];
                    max[i] = m_Mesh.m_Vertices[i];
                }
                for (int v = 0; v < m_Mesh.m_VertexCount; v++)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        min[i] = Math.Min(min[i], m_Mesh.m_Vertices[v * count + i]);
                        max[i] = Math.Max(max[i], m_Mesh.m_Vertices[v * count + i]);
                    }
                    vertexData[v] = new Vector3(
                        m_Mesh.m_Vertices[v * count],
                        m_Mesh.m_Vertices[v * count + 1],
                        m_Mesh.m_Vertices[v * count + 2]);
                }

                // Calculate modelMatrix
                Vector3 dist = Vector3.One, offset = Vector3.Zero;
                for (int i = 0; i < 3; i++)
                {
                    dist[i] = max[i] - min[i];
                    offset[i] = (max[i] + min[i]) / 2;
                }
                float d = Math.Max(1e-5f, dist.Length);
                modelMatrixData = Matrix4.CreateTranslation(-offset) * Matrix4.CreateScale(2f / d);
                #endregion
                #region Indicies
                indiceData = new int[m_Mesh.m_Indices.Count];
                for (int i = 0; i < m_Mesh.m_Indices.Count; i = i + 3)
                {
                    indiceData[i] = (int)m_Mesh.m_Indices[i];
                    indiceData[i + 1] = (int)m_Mesh.m_Indices[i + 1];
                    indiceData[i + 2] = (int)m_Mesh.m_Indices[i + 2];
                }
                #endregion
                #region Normals
                if (m_Mesh.m_Normals != null && m_Mesh.m_Normals.Length > 0)
                {
                    if (m_Mesh.m_Normals.Length == m_Mesh.m_VertexCount * 3)
                        count = 3;
                    else if (m_Mesh.m_Normals.Length == m_Mesh.m_VertexCount * 4)
                        count = 4;
                    normalData = new Vector3[m_Mesh.m_VertexCount];
                    for (int n = 0; n < m_Mesh.m_VertexCount; n++)
                    {
                        normalData[n] = new Vector3(
                            m_Mesh.m_Normals[n * count],
                            m_Mesh.m_Normals[n * count + 1],
                            m_Mesh.m_Normals[n * count + 2]);
                    }
                }
                else
                    normalData = null;
                // calculate normal by ourself
                normal2Data = new Vector3[m_Mesh.m_VertexCount];
                int[] normalCalculatedCount = new int[m_Mesh.m_VertexCount];
                for (int i = 0; i < m_Mesh.m_VertexCount; i++)
                {
                    normal2Data[i] = Vector3.Zero;
                    normalCalculatedCount[i] = 0;
                }
                for (int i = 0; i < m_Mesh.m_Indices.Count; i = i + 3)
                {
                    Vector3 dir1 = vertexData[indiceData[i + 1]] - vertexData[indiceData[i]];
                    Vector3 dir2 = vertexData[indiceData[i + 2]] - vertexData[indiceData[i]];
                    Vector3 normal = Vector3.Cross(dir1, dir2);
                    normal.Normalize();
                    for (int j = 0; j < 3; j++)
                    {
                        normal2Data[indiceData[i + j]] += normal;
                        normalCalculatedCount[indiceData[i + j]]++;
                    }
                }
                for (int i = 0; i < m_Mesh.m_VertexCount; i++)
                {
                    if (normalCalculatedCount[i] == 0)
                        normal2Data[i] = new Vector3(0, 1, 0);
                    else
                        normal2Data[i] /= normalCalculatedCount[i];
                }
                #endregion
                #region Colors
                if (m_Mesh.m_Colors != null && m_Mesh.m_Colors.Length == m_Mesh.m_VertexCount * 3)
                {
                    colorData = new Vector4[m_Mesh.m_VertexCount];
                    for (int c = 0; c < m_Mesh.m_VertexCount; c++)
                    {
                        colorData[c] = new Vector4(
                            m_Mesh.m_Colors[c * 3],
                            m_Mesh.m_Colors[c * 3 + 1],
                            m_Mesh.m_Colors[c * 3 + 2],
                            1.0f);
                    }
                }
                else if (m_Mesh.m_Colors != null && m_Mesh.m_Colors.Length == m_Mesh.m_VertexCount * 4)
                {
                    colorData = new Vector4[m_Mesh.m_VertexCount];
                    for (int c = 0; c < m_Mesh.m_VertexCount; c++)
                    {
                        colorData[c] = new Vector4(
                        m_Mesh.m_Colors[c * 4],
                        m_Mesh.m_Colors[c * 4 + 1],
                        m_Mesh.m_Colors[c * 4 + 2],
                        m_Mesh.m_Colors[c * 4 + 3]);
                    }
                }
                else
                {
                    colorData = new Vector4[m_Mesh.m_VertexCount];
                    for (int c = 0; c < m_Mesh.m_VertexCount; c++)
                    {
                        colorData[c] = new Vector4(0.5f, 0.5f, 0.5f, 1.0f);
                    }
                }
                #endregion
                glControl1.Visible = true;
                CreateVAO();
                StatusStripUpdate("Using OpenGL Version: " + GL.GetString(StringName.Version) + "\n"
                                  + "'Mouse Left'=Rotate | 'Mouse Right'=Move | 'Mouse Wheel'=Zoom \n"
                                  + "'Ctrl W'=Wireframe | 'Ctrl S'=Shade | 'Ctrl N'=ReNormal ");
            }
            else
            {
                StatusStripUpdate("Unable to preview this mesh");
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

        private void UpdateProgressBarHostWidth()
        {
            if (progressBarHost != null)
            {
                var width = Math.Max(0, splitContainer1.SplitterDistance - 4);
                progressBarHost.Width = width;
                progressBar1.Width = width;
            }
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
            Text = $"AssetStudioGUI v{Application.ProductVersion}";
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
            ExportMergeObjects(false);
        }

        private void exportSelectedObjectsmergeWithAnimationClipToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportMergeObjects(true);
        }

        private void ExportMergeObjects(bool animation)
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
                        ExportObjectsMergeWithAnimationClip(exportPath, gameObjects, animationList);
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
            GL.LinkProgram(pgmID);

            pgmColorID = GL.CreateProgram();
            LoadShader("vs", ShaderType.VertexShader, pgmColorID, out vsID);
            LoadShader("fsColor", ShaderType.FragmentShader, pgmColorID, out fsID);
            GL.LinkProgram(pgmColorID);

            pgmBlackID = GL.CreateProgram();
            LoadShader("vs", ShaderType.VertexShader, pgmBlackID, out vsID);
            LoadShader("fsBlack", ShaderType.FragmentShader, pgmBlackID, out fsID);
            GL.LinkProgram(pgmBlackID);

            attributeVertexPosition = GL.GetAttribLocation(pgmID, "vertexPosition");
            attributeNormalDirection = GL.GetAttribLocation(pgmID, "normalDirection");
            attributeVertexColor = GL.GetAttribLocation(pgmColorID, "vertexColor");
            uniformModelMatrix = GL.GetUniformLocation(pgmID, "modelMatrix");
            uniformViewMatrix = GL.GetUniformLocation(pgmID, "viewMatrix");
            uniformProjMatrix = GL.GetUniformLocation(pgmID, "projMatrix");
        }

        private static void LoadShader(string filename, ShaderType type, int program, out int address)
        {
            address = GL.CreateShader(type);
            var str = (string)Properties.Resources.ResourceManager.GetObject(filename);
            GL.ShaderSource(address, str);
            GL.CompileShader(address);
            GL.AttachShader(program, address);
            GL.DeleteShader(address);
        }

        private static void CreateVBO(out int vboAddress, Vector3[] data, int address)
        {
            GL.GenBuffers(1, out vboAddress);
            GL.BindBuffer(BufferTarget.ArrayBuffer, vboAddress);
            GL.BufferData(BufferTarget.ArrayBuffer,
                                    (IntPtr)(data.Length * Vector3.SizeInBytes),
                                    data,
                                    BufferUsageHint.StaticDraw);
            GL.VertexAttribPointer(address, 3, VertexAttribPointerType.Float, false, 0, 0);
            GL.EnableVertexAttribArray(address);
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
            CreateVBO(out var vboPositions, vertexData, attributeVertexPosition);
            if (normalMode == 0)
            {
                CreateVBO(out var vboNormals, normal2Data, attributeNormalDirection);
            }
            else
            {
                if (normalData != null)
                    CreateVBO(out var vboNormals, normalData, attributeNormalDirection);
            }
            CreateVBO(out var vboColors, colorData, attributeVertexColor);
            CreateVBO(out var vboModelMatrix, modelMatrixData, uniformModelMatrix);
            CreateVBO(out var vboViewMatrix, viewMatrixData, uniformViewMatrix);
            CreateVBO(out var vboProjMatrix, projMatrixData, uniformProjMatrix);
            CreateEBO(out var eboElements, indiceData);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
            GL.BindVertexArray(0);
        }

        private void ChangeGLSize(Size size)
        {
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
            GL.BindVertexArray(vao);
            if (wireFrameMode == 0 || wireFrameMode == 2)
            {
                GL.UseProgram(shadeMode == 0 ? pgmID : pgmColorID);
                GL.UniformMatrix4(uniformModelMatrix, false, ref modelMatrixData);
                GL.UniformMatrix4(uniformViewMatrix, false, ref viewMatrixData);
                GL.UniformMatrix4(uniformProjMatrix, false, ref projMatrixData);
                GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
                GL.DrawElements(BeginMode.Triangles, indiceData.Length, DrawElementsType.UnsignedInt, 0);
            }
            //Wireframe
            if (wireFrameMode == 1 || wireFrameMode == 2)
            {
                GL.Enable(EnableCap.PolygonOffsetLine);
                GL.PolygonOffset(-1, -1);
                GL.UseProgram(pgmBlackID);
                GL.UniformMatrix4(uniformModelMatrix, false, ref modelMatrixData);
                GL.UniformMatrix4(uniformViewMatrix, false, ref viewMatrixData);
                GL.UniformMatrix4(uniformProjMatrix, false, ref projMatrixData);
                GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Line);
                GL.DrawElements(BeginMode.Triangles, indiceData.Length, DrawElementsType.UnsignedInt, 0);
                GL.Disable(EnableCap.PolygonOffsetLine);
            }
            GL.BindVertexArray(0);
            GL.Flush();
            glControl1.SwapBuffers();
        }

        private void tabControl2_SelectedIndexChanged(object sender, EventArgs e)
        {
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
