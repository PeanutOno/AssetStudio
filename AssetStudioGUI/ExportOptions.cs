using AssetStudio;
using System;
using System.Windows.Forms;

namespace AssetStudioGUI
{
    public partial class ExportOptions : Form
    {
        public ExportOptions()
        {
            InitializeComponent();
            Exporter.EnsureFbxUnitModeInitialized();
            foreach (Control control in panel1.Controls)
            {
                var radio = (RadioButton)control;
                radio.Tag = (ImageFormat)Enum.Parse(typeof(ImageFormat), radio.Text, true);
            }
            Localization.Apply(this);
            for (var i = 0; i < unitMode.Items.Count; i++)
                unitMode.Items[i] = Localization.Text((string)unitMode.Items[i]);
            // ToolTip 组件的文本不随控件翻译，需单独处理
            exportUvsTooltip.SetToolTip(exportAllUvsAsDiffuseMaps,
                Localization.Text("Stores UV1 as a regular UV set so Unity can import lightmap UVs."));
            for (var i = 0; i < assetGroupOptions.Items.Count; i++)
            {
                assetGroupOptions.Items[i] = Localization.Text((string)assetGroupOptions.Items[i]);
            }
            assetGroupOptions.SelectedIndex = Properties.Settings.Default.assetGroupOption;
            restoreExtensionName.Checked = Properties.Settings.Default.restoreExtensionName;
            converttexture.Checked = Properties.Settings.Default.convertTexture;
            convertAudio.Checked = Properties.Settings.Default.convertAudio;
            foreach (Control c in panel1.Controls)
            {
                if ((ImageFormat)c.Tag == Properties.Settings.Default.convertType)
                {
                    ((RadioButton)c).Checked = true;
                    break;
                }
            }
            openAfterExport.Checked = Properties.Settings.Default.openAfterExport;
            eulerFilter.Checked = Properties.Settings.Default.eulerFilter;
            filterPrecision.Value = Properties.Settings.Default.filterPrecision;
            exportAllNodes.Checked = Properties.Settings.Default.exportAllNodes;
            exportSkins.Checked = Properties.Settings.Default.exportSkins;
            exportAnimations.Checked = Properties.Settings.Default.exportAnimations;
            exportBlendShape.Checked = Properties.Settings.Default.exportBlendShape;
            castToBone.Checked = Properties.Settings.Default.castToBone;
            exportAllUvsAsDiffuseMaps.Checked = Properties.Settings.Default.exportAllUvsAsDiffuseMaps;
            exportSelectedNodeAsRoot.Checked = Properties.Settings.Default.exportSelectedNodeAsRoot;
            exportLights.Checked = Properties.Settings.Default.exportLights;
            exportAreaLights.Checked = Properties.Settings.Default.exportAreaLights;
            exportLightShadows.Checked = Properties.Settings.Default.exportLightShadows;
            correctLightAxis.Checked = Properties.Settings.Default.correctLightAxis;
            exportNormals.Checked = Properties.Settings.Default.exportNormals;
            exportTangents.Checked = Properties.Settings.Default.exportTangents;
            exportVertexColors.Checked = Properties.Settings.Default.exportVertexColors;
            boneSize.Value = Properties.Settings.Default.boneSize;
            scaleFactor.Value = Math.Clamp(Properties.Settings.Default.scaleFactor, scaleFactor.Minimum, scaleFactor.Maximum);
            unitMode.SelectedIndex = Math.Clamp(Properties.Settings.Default.fbxUnitMode, 0, 2);
            UpdateUnitControls();
            fbxVersion.SelectedIndex = Properties.Settings.Default.fbxVersion;
            fbxFormat.SelectedIndex = Properties.Settings.Default.fbxFormat;
            spineExportVersion.SelectedItem = Properties.Settings.Default.spineExportVersion;
            if (spineExportVersion.SelectedIndex < 0)
                spineExportVersion.SelectedItem = "4.3";
            spineAlphaMask.Checked = Properties.Settings.Default.spineAlphaMask;

        }

        private void OKbutton_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.assetGroupOption = assetGroupOptions.SelectedIndex;
            Properties.Settings.Default.restoreExtensionName = restoreExtensionName.Checked;
            Properties.Settings.Default.convertTexture = converttexture.Checked;
            Properties.Settings.Default.convertAudio = convertAudio.Checked;
            foreach (Control c in panel1.Controls)
            {
                if (((RadioButton)c).Checked)
                {
                    Properties.Settings.Default.convertType = (ImageFormat)c.Tag;
                    break;
                }
            }
            Properties.Settings.Default.openAfterExport = openAfterExport.Checked;
            Properties.Settings.Default.eulerFilter = eulerFilter.Checked;
            Properties.Settings.Default.filterPrecision = filterPrecision.Value;
            Properties.Settings.Default.exportAllNodes = exportAllNodes.Checked;
            Properties.Settings.Default.exportSkins = exportSkins.Checked;
            Properties.Settings.Default.exportAnimations = exportAnimations.Checked;
            Properties.Settings.Default.exportBlendShape = exportBlendShape.Checked;
            Properties.Settings.Default.castToBone = castToBone.Checked;
            Properties.Settings.Default.exportAllUvsAsDiffuseMaps = exportAllUvsAsDiffuseMaps.Checked;
            Properties.Settings.Default.exportSelectedNodeAsRoot = exportSelectedNodeAsRoot.Checked;
            Properties.Settings.Default.exportLights = exportLights.Checked;
            Properties.Settings.Default.exportAreaLights = exportAreaLights.Checked;
            Properties.Settings.Default.exportLightShadows = exportLightShadows.Checked;
            Properties.Settings.Default.correctLightAxis = correctLightAxis.Checked;
            Properties.Settings.Default.exportNormals = exportNormals.Checked;
            Properties.Settings.Default.exportTangents = exportTangents.Checked;
            Properties.Settings.Default.exportVertexColors = exportVertexColors.Checked;
            Properties.Settings.Default.boneSize = boneSize.Value;
            Properties.Settings.Default.scaleFactor = scaleFactor.Value;
            Properties.Settings.Default.fbxUnitMode = unitMode.SelectedIndex;
            Properties.Settings.Default.fbxVersion = fbxVersion.SelectedIndex;
            Properties.Settings.Default.fbxFormat = fbxFormat.SelectedIndex;
            Properties.Settings.Default.spineExportVersion = (string)spineExportVersion.SelectedItem;
            Properties.Settings.Default.spineAlphaMask = spineAlphaMask.Checked;
            Properties.Settings.Default.Save();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void Cancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void unitMode_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateUnitControls();
        }

        private void UpdateUnitControls()
        {
            var isCustomUnit = unitMode.SelectedIndex == 2;
            scaleFactor.Enabled = isCustomUnit;
            scaleFactorUnitLabel.Enabled = isCustomUnit;
            label5.Enabled = isCustomUnit;
        }

    }
}
