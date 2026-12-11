namespace AssetStudioGUI
{
    partial class ExportOptions
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.OKbutton = new System.Windows.Forms.Button();
            this.Cancel = new System.Windows.Forms.Button();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.spineGroupBox = new System.Windows.Forms.GroupBox();
            this.openAfterExport = new System.Windows.Forms.CheckBox();
            this.restoreExtensionName = new System.Windows.Forms.CheckBox();
            this.assetGroupOptions = new System.Windows.Forms.ComboBox();
            this.label6 = new System.Windows.Forms.Label();
            this.convertAudio = new System.Windows.Forms.CheckBox();
            this.panel1 = new System.Windows.Forms.Panel();
            this.totga = new System.Windows.Forms.RadioButton();
            this.tojpg = new System.Windows.Forms.RadioButton();
            this.topng = new System.Windows.Forms.RadioButton();
            this.tobmp = new System.Windows.Forms.RadioButton();
            this.converttexture = new System.Windows.Forms.CheckBox();
            this.spineExportVersionLabel = new System.Windows.Forms.Label();
            this.spineExportVersion = new System.Windows.Forms.ComboBox();
            this.spineAlphaMask = new System.Windows.Forms.CheckBox();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.exportLights = new System.Windows.Forms.CheckBox();
            this.exportAreaLights = new System.Windows.Forms.CheckBox();
            this.exportLightShadows = new System.Windows.Forms.CheckBox();
            this.correctLightAxis = new System.Windows.Forms.CheckBox();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.label7 = new System.Windows.Forms.Label();
            this.fbxFormat = new System.Windows.Forms.ComboBox();
            this.fbxVersion = new System.Windows.Forms.ComboBox();
            this.unitMode = new System.Windows.Forms.ComboBox();
            this.scaleFactor = new System.Windows.Forms.NumericUpDown();
            this.scaleFactorUnitLabel = new System.Windows.Forms.Label();
            this.boneSize = new System.Windows.Forms.NumericUpDown();
            this.filterPrecision = new System.Windows.Forms.NumericUpDown();
            this.label8 = new System.Windows.Forms.Label();
            this.eulerFilter = new System.Windows.Forms.CheckBox();
            this.exportAllNodes = new System.Windows.Forms.CheckBox();
            this.exportSkins = new System.Windows.Forms.CheckBox();
            this.exportAnimations = new System.Windows.Forms.CheckBox();
            this.exportBlendShape = new System.Windows.Forms.CheckBox();
            this.castToBone = new System.Windows.Forms.CheckBox();
            this.exportAllUvsAsDiffuseMaps = new System.Windows.Forms.CheckBox();
            this.exportSelectedNodeAsRoot = new System.Windows.Forms.CheckBox();
            this.label9 = new System.Windows.Forms.Label();
            this.exportNormals = new System.Windows.Forms.CheckBox();
            this.exportTangents = new System.Windows.Forms.CheckBox();
            this.exportVertexColors = new System.Windows.Forms.CheckBox();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.label5 = new System.Windows.Forms.Label();
            this.unitModeLabel = new System.Windows.Forms.Label();
            this.sectionFont = new System.Drawing.Font(this.Font, System.Drawing.FontStyle.Bold);
            this.exportUvsTooltip = new System.Windows.Forms.ToolTip(this.components);
            this.groupBox1.SuspendLayout();
            this.panel1.SuspendLayout();
            this.groupBox3.SuspendLayout();
            this.groupBox2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scaleFactor)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.boneSize)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.filterPrecision)).BeginInit();
            this.SuspendLayout();
            // 
            // OKbutton
            // 
            this.OKbutton.Location = new System.Drawing.Point(436, 528);
            this.OKbutton.Name = "OKbutton";
            this.OKbutton.Size = new System.Drawing.Size(75, 23);
            this.OKbutton.TabIndex = 3;
            this.OKbutton.Text = "OK";
            this.OKbutton.UseVisualStyleBackColor = true;
            this.OKbutton.Click += new System.EventHandler(this.OKbutton_Click);
            // 
            // Cancel
            // 
            this.Cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.Cancel.Location = new System.Drawing.Point(519, 528);
            this.Cancel.Name = "Cancel";
            this.Cancel.Size = new System.Drawing.Size(75, 23);
            this.Cancel.TabIndex = 4;
            this.Cancel.Text = "Cancel";
            this.Cancel.UseVisualStyleBackColor = true;
            this.Cancel.Click += new System.EventHandler(this.Cancel_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.openAfterExport);
            this.groupBox1.Controls.Add(this.restoreExtensionName);
            this.groupBox1.Controls.Add(this.assetGroupOptions);
            this.groupBox1.Controls.Add(this.label6);
            this.groupBox1.Controls.Add(this.convertAudio);
            this.groupBox1.Controls.Add(this.panel1);
            this.groupBox1.Controls.Add(this.converttexture);
            this.groupBox1.Location = new System.Drawing.Point(12, 12);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(250, 224);
            this.groupBox1.TabIndex = 0;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Export";
            //
            // spineGroupBox
            //
            this.spineGroupBox.Controls.Add(this.spineExportVersionLabel);
            this.spineGroupBox.Controls.Add(this.spineExportVersion);
            this.spineGroupBox.Controls.Add(this.spineAlphaMask);
            this.spineGroupBox.Location = new System.Drawing.Point(12, 248);
            this.spineGroupBox.Name = "spineGroupBox";
            this.spineGroupBox.Size = new System.Drawing.Size(250, 88);
            this.spineGroupBox.TabIndex = 4;
            this.spineGroupBox.TabStop = false;
            this.spineGroupBox.Text = "Spine";
            // 
            // openAfterExport
            // 
            this.openAfterExport.AutoSize = true;
            this.openAfterExport.Checked = true;
            this.openAfterExport.CheckState = System.Windows.Forms.CheckState.Checked;
            this.openAfterExport.Location = new System.Drawing.Point(10, 196);
            this.openAfterExport.Name = "openAfterExport";
            this.openAfterExport.Size = new System.Drawing.Size(168, 16);
            this.openAfterExport.TabIndex = 6;
            this.openAfterExport.Text = "Open folder after export";
            this.openAfterExport.UseVisualStyleBackColor = true;
            // 
            // restoreExtensionName
            // 
            this.restoreExtensionName.AutoSize = true;
            this.restoreExtensionName.Checked = true;
            this.restoreExtensionName.CheckState = System.Windows.Forms.CheckState.Checked;
            this.restoreExtensionName.Location = new System.Drawing.Point(10, 82);
            this.restoreExtensionName.Name = "restoreExtensionName";
            this.restoreExtensionName.Size = new System.Drawing.Size(216, 16);
            this.restoreExtensionName.TabIndex = 2;
            this.restoreExtensionName.Text = "Restore TextAsset extension name";
            this.restoreExtensionName.UseVisualStyleBackColor = true;
            // 
            // assetGroupOptions
            // 
            this.assetGroupOptions.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.assetGroupOptions.FormattingEnabled = true;
            this.assetGroupOptions.Items.AddRange(new object[] {
            "type name",
            "container path",
            "source file name",
            "do not group"});
            this.assetGroupOptions.Location = new System.Drawing.Point(10, 46);
            this.assetGroupOptions.Name = "assetGroupOptions";
            this.assetGroupOptions.Size = new System.Drawing.Size(230, 20);
            this.assetGroupOptions.TabIndex = 1;
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(10, 28);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(149, 12);
            this.label6.TabIndex = 0;
            this.label6.Text = "Group exported assets by";
            // 
            // convertAudio
            // 
            this.convertAudio.AutoSize = true;
            this.convertAudio.Checked = true;
            this.convertAudio.CheckState = System.Windows.Forms.CheckState.Checked;
            this.convertAudio.Location = new System.Drawing.Point(10, 170);
            this.convertAudio.Name = "convertAudio";
            this.convertAudio.Size = new System.Drawing.Size(198, 16);
            this.convertAudio.TabIndex = 5;
            this.convertAudio.Text = "Convert AudioClip to WAV(PCM)";
            this.convertAudio.UseVisualStyleBackColor = true;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.totga);
            this.panel1.Controls.Add(this.tojpg);
            this.panel1.Controls.Add(this.topng);
            this.panel1.Controls.Add(this.tobmp);
            this.panel1.Location = new System.Drawing.Point(10, 138);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(228, 20);
            this.panel1.TabIndex = 4;
            // 
            // totga
            // 
            this.totga.AutoSize = true;
            this.totga.Location = new System.Drawing.Point(176, 2);
            this.totga.Name = "totga";
            this.totga.Size = new System.Drawing.Size(44, 16);
            this.totga.TabIndex = 3;
            this.totga.Text = "TGA";
            this.totga.UseVisualStyleBackColor = true;
            // 
            // tojpg
            // 
            this.tojpg.AutoSize = true;
            this.tojpg.Location = new System.Drawing.Point(116, 2);
            this.tojpg.Name = "tojpg";
            this.tojpg.Size = new System.Drawing.Size(50, 16);
            this.tojpg.TabIndex = 2;
            this.tojpg.Text = "JPEG";
            this.tojpg.UseVisualStyleBackColor = true;
            // 
            // topng
            // 
            this.topng.AutoSize = true;
            this.topng.Checked = true;
            this.topng.Location = new System.Drawing.Point(58, 2);
            this.topng.Name = "topng";
            this.topng.Size = new System.Drawing.Size(48, 16);
            this.topng.TabIndex = 1;
            this.topng.TabStop = true;
            this.topng.Text = "PNG";
            this.topng.UseVisualStyleBackColor = true;
            // 
            // tobmp
            // 
            this.tobmp.AutoSize = true;
            this.tobmp.Location = new System.Drawing.Point(0, 2);
            this.tobmp.Name = "tobmp";
            this.tobmp.Size = new System.Drawing.Size(48, 16);
            this.tobmp.TabIndex = 0;
            this.tobmp.Text = "BMP";
            this.tobmp.UseVisualStyleBackColor = true;
            // 
            // converttexture
            // 
            this.converttexture.AutoSize = true;
            this.converttexture.Checked = true;
            this.converttexture.CheckState = System.Windows.Forms.CheckState.Checked;
            this.converttexture.Location = new System.Drawing.Point(10, 110);
            this.converttexture.Name = "converttexture";
            this.converttexture.Size = new System.Drawing.Size(126, 16);
            this.converttexture.TabIndex = 3;
            this.converttexture.Text = "Convert Texture2D";
            this.converttexture.UseVisualStyleBackColor = true;
            //
            // spineExportVersionLabel
            //
            this.spineExportVersionLabel.AutoSize = true;
            this.spineExportVersionLabel.Location = new System.Drawing.Point(10, 26);
            this.spineExportVersionLabel.Name = "spineExportVersionLabel";
            this.spineExportVersionLabel.Size = new System.Drawing.Size(83, 12);
            this.spineExportVersionLabel.TabIndex = 7;
            this.spineExportVersionLabel.Text = "Spine version";
            //
            // spineExportVersion
            //
            this.spineExportVersion.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.spineExportVersion.FormattingEnabled = true;
            this.spineExportVersion.Items.AddRange(new object[] {
            "3.8",
            "4.0",
            "4.1",
            "4.2",
            "4.3"});
            this.spineExportVersion.Location = new System.Drawing.Point(112, 22);
            this.spineExportVersion.Name = "spineExportVersion";
            this.spineExportVersion.Size = new System.Drawing.Size(120, 20);
            this.spineExportVersion.TabIndex = 8;
            //
            // spineAlphaMask
            //
            this.spineAlphaMask.AutoSize = true;
            this.spineAlphaMask.Location = new System.Drawing.Point(10, 52);
            this.spineAlphaMask.Name = "spineAlphaMask";
            this.spineAlphaMask.Size = new System.Drawing.Size(190, 16);
            this.spineAlphaMask.TabIndex = 10;
            this.spineAlphaMask.Text = "Apply external alpha mask";
            this.spineAlphaMask.UseVisualStyleBackColor = true;
            // 
            // groupBox3
            // 
            this.groupBox3.Controls.Add(this.exportLights);
            this.groupBox3.Controls.Add(this.exportAreaLights);
            this.groupBox3.Controls.Add(this.exportLightShadows);
            this.groupBox3.Controls.Add(this.correctLightAxis);
            this.groupBox3.Location = new System.Drawing.Point(12, 348);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Size = new System.Drawing.Size(250, 140);
            this.groupBox3.TabIndex = 1;
            this.groupBox3.TabStop = false;
            this.groupBox3.Text = "Lighting";
            // 
            // exportLights
            // 
            this.exportLights.AutoSize = true;
            this.exportLights.Checked = true;
            this.exportLights.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportLights.Location = new System.Drawing.Point(10, 28);
            this.exportLights.Name = "exportLights";
            this.exportLights.Size = new System.Drawing.Size(87, 16);
            this.exportLights.TabIndex = 0;
            this.exportLights.Text = "Export lights";
            this.exportLights.UseVisualStyleBackColor = true;
            // 
            // exportAreaLights
            // 
            this.exportAreaLights.AutoSize = true;
            this.exportAreaLights.Checked = true;
            this.exportAreaLights.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportAreaLights.Location = new System.Drawing.Point(10, 56);
            this.exportAreaLights.Name = "exportAreaLights";
            this.exportAreaLights.Size = new System.Drawing.Size(115, 16);
            this.exportAreaLights.TabIndex = 1;
            this.exportAreaLights.Text = "Export area lights";
            this.exportAreaLights.UseVisualStyleBackColor = true;
            // 
            // exportLightShadows
            // 
            this.exportLightShadows.AutoSize = true;
            this.exportLightShadows.Checked = true;
            this.exportLightShadows.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportLightShadows.Location = new System.Drawing.Point(10, 84);
            this.exportLightShadows.Name = "exportLightShadows";
            this.exportLightShadows.Size = new System.Drawing.Size(126, 16);
            this.exportLightShadows.TabIndex = 2;
            this.exportLightShadows.Text = "Export light shadows";
            this.exportLightShadows.UseVisualStyleBackColor = true;
            // 
            // correctLightAxis
            // 
            this.correctLightAxis.AutoSize = true;
            this.correctLightAxis.Checked = true;
            this.correctLightAxis.CheckState = System.Windows.Forms.CheckState.Checked;
            this.correctLightAxis.Location = new System.Drawing.Point(10, 112);
            this.correctLightAxis.Name = "correctLightAxis";
            this.correctLightAxis.Size = new System.Drawing.Size(156, 16);
            this.correctLightAxis.TabIndex = 3;
            this.correctLightAxis.Text = "Correct light direction for Unity";
            this.correctLightAxis.UseVisualStyleBackColor = true;
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.label7);
            this.groupBox2.Controls.Add(this.label1);
            this.groupBox2.Controls.Add(this.fbxFormat);
            this.groupBox2.Controls.Add(this.label3);
            this.groupBox2.Controls.Add(this.fbxVersion);
            this.groupBox2.Controls.Add(this.unitModeLabel);
            this.groupBox2.Controls.Add(this.unitMode);
            this.groupBox2.Controls.Add(this.label5);
            this.groupBox2.Controls.Add(this.scaleFactor);
            this.groupBox2.Controls.Add(this.scaleFactorUnitLabel);
            this.groupBox2.Controls.Add(this.label2);
            this.groupBox2.Controls.Add(this.boneSize);
            this.groupBox2.Controls.Add(this.label4);
            this.groupBox2.Controls.Add(this.filterPrecision);
            this.groupBox2.Controls.Add(this.label8);
            this.groupBox2.Controls.Add(this.eulerFilter);
            this.groupBox2.Controls.Add(this.exportAllNodes);
            this.groupBox2.Controls.Add(this.exportSkins);
            this.groupBox2.Controls.Add(this.exportAnimations);
            this.groupBox2.Controls.Add(this.exportBlendShape);
            this.groupBox2.Controls.Add(this.castToBone);
            this.groupBox2.Controls.Add(this.exportAllUvsAsDiffuseMaps);
            this.groupBox2.Controls.Add(this.exportSelectedNodeAsRoot);
            this.groupBox2.Controls.Add(this.label9);
            this.groupBox2.Controls.Add(this.exportNormals);
            this.groupBox2.Controls.Add(this.exportTangents);
            this.groupBox2.Controls.Add(this.exportVertexColors);
            this.groupBox2.Location = new System.Drawing.Point(270, 12);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(324, 400);
            this.groupBox2.TabIndex = 2;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "FBX";
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Font = this.sectionFont;
            this.label7.Location = new System.Drawing.Point(10, 20);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(44, 12);
            this.label7.TabIndex = 0;
            this.label7.Text = "Format";
            // 
            // label1
            // 
            this.label1.AutoSize = false;
            this.label1.Location = new System.Drawing.Point(10, 40);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(96, 21);
            this.label1.TabIndex = 1;
            this.label1.Text = "FBX format";
            this.label1.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // fbxFormat
            // 
            this.fbxFormat.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.fbxFormat.FormattingEnabled = true;
            this.fbxFormat.Items.AddRange(new object[] {
            "Binary",
            "Ascii"});
            this.fbxFormat.Location = new System.Drawing.Point(112, 40);
            this.fbxFormat.Name = "fbxFormat";
            this.fbxFormat.Size = new System.Drawing.Size(84, 20);
            this.fbxFormat.TabIndex = 2;
            // 
            // label3
            // 
            this.label3.AutoSize = false;
            this.label3.Location = new System.Drawing.Point(10, 65);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(96, 21);
            this.label3.TabIndex = 3;
            this.label3.Text = "FBX version";
            this.label3.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // fbxVersion
            // 
            this.fbxVersion.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.fbxVersion.FormattingEnabled = true;
            this.fbxVersion.Items.AddRange(new object[] {
            "6.1",
            "7.1",
            "7.2",
            "7.3",
            "7.4",
            "7.5"});
            this.fbxVersion.Location = new System.Drawing.Point(112, 65);
            this.fbxVersion.Name = "fbxVersion";
            this.fbxVersion.Size = new System.Drawing.Size(60, 20);
            this.fbxVersion.TabIndex = 4;
            // 
            // unitModeLabel
            // 
            this.unitModeLabel.AutoSize = false;
            this.unitModeLabel.Location = new System.Drawing.Point(10, 90);
            this.unitModeLabel.Name = "unitModeLabel";
            this.unitModeLabel.Size = new System.Drawing.Size(96, 21);
            this.unitModeLabel.TabIndex = 5;
            this.unitModeLabel.Text = "Units";
            this.unitModeLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // unitMode
            // 
            this.unitMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.unitMode.FormattingEnabled = true;
            this.unitMode.Items.AddRange(new object[] {
            "Unity (meter)",
            "Centimeter",
            "Custom"});
            this.unitMode.Location = new System.Drawing.Point(112, 90);
            this.unitMode.Name = "unitMode";
            this.unitMode.Size = new System.Drawing.Size(120, 20);
            this.unitMode.TabIndex = 6;
            this.unitMode.SelectedIndexChanged += new System.EventHandler(this.unitMode_SelectedIndexChanged);
            // 
            // label5
            // 
            this.label5.AutoSize = false;
            this.label5.Location = new System.Drawing.Point(10, 115);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(96, 21);
            this.label5.TabIndex = 7;
            this.label5.Text = "Custom unit (cm)";
            this.label5.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // scaleFactor
            // 
            this.scaleFactor.DecimalPlaces = 2;
            this.scaleFactor.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.scaleFactor.Location = new System.Drawing.Point(112, 115);
            this.scaleFactor.Maximum = new decimal(new int[] {
            1000000,
            0,
            0,
            0});
            this.scaleFactor.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.scaleFactor.Name = "scaleFactor";
            this.scaleFactor.Size = new System.Drawing.Size(60, 21);
            this.scaleFactor.TabIndex = 8;
            this.scaleFactor.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
            this.scaleFactor.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            // 
            // scaleFactorUnitLabel
            // 
            this.scaleFactorUnitLabel.AutoSize = true;
            this.scaleFactorUnitLabel.Location = new System.Drawing.Point(180, 121);
            this.scaleFactorUnitLabel.Name = "scaleFactorUnitLabel";
            this.scaleFactorUnitLabel.Size = new System.Drawing.Size(42, 12);
            this.scaleFactorUnitLabel.TabIndex = 9;
            this.scaleFactorUnitLabel.Text = "cm / unit";
            // 
            // label2
            // 
            this.label2.AutoSize = false;
            this.label2.Location = new System.Drawing.Point(10, 140);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(96, 21);
            this.label2.TabIndex = 10;
            this.label2.Text = "Bone size";
            this.label2.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // boneSize
            // 
            this.boneSize.Location = new System.Drawing.Point(112, 140);
            this.boneSize.Name = "boneSize";
            this.boneSize.Size = new System.Drawing.Size(60, 21);
            this.boneSize.TabIndex = 11;
            this.boneSize.Value = new decimal(new int[] {
            10,
            0,
            0,
            0});
            // 
            // label4
            // 
            this.label4.AutoSize = false;
            this.label4.Location = new System.Drawing.Point(10, 165);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(96, 21);
            this.label4.TabIndex = 12;
            this.label4.Text = "Filter precision";
            this.label4.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // filterPrecision
            // 
            this.filterPrecision.DecimalPlaces = 2;
            this.filterPrecision.Increment = new decimal(new int[] {
            1,
            0,
            0,
            131072});
            this.filterPrecision.Location = new System.Drawing.Point(112, 165);
            this.filterPrecision.Name = "filterPrecision";
            this.filterPrecision.Size = new System.Drawing.Size(60, 21);
            this.filterPrecision.TabIndex = 13;
            this.filterPrecision.Value = new decimal(new int[] {
            25,
            0,
            0,
            131072});
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Font = this.sectionFont;
            this.label8.Location = new System.Drawing.Point(10, 198);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(53, 12);
            this.label8.TabIndex = 14;
            this.label8.Text = "Geometry";
            // 
            // eulerFilter
            // 
            this.eulerFilter.AutoSize = true;
            this.eulerFilter.Checked = true;
            this.eulerFilter.CheckState = System.Windows.Forms.CheckState.Checked;
            this.eulerFilter.Location = new System.Drawing.Point(10, 216);
            this.eulerFilter.Name = "eulerFilter";
            this.eulerFilter.Size = new System.Drawing.Size(78, 16);
            this.eulerFilter.TabIndex = 15;
            this.eulerFilter.Text = "Euler filter";
            this.eulerFilter.UseVisualStyleBackColor = true;
            // 
            // exportAllNodes
            // 
            this.exportAllNodes.AutoSize = true;
            this.exportAllNodes.Checked = true;
            this.exportAllNodes.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportAllNodes.Location = new System.Drawing.Point(150, 216);
            this.exportAllNodes.Name = "exportAllNodes";
            this.exportAllNodes.Size = new System.Drawing.Size(109, 16);
            this.exportAllNodes.TabIndex = 16;
            this.exportAllNodes.Text = "Export all nodes";
            this.exportAllNodes.UseVisualStyleBackColor = true;
            // 
            // exportSkins
            // 
            this.exportSkins.AutoSize = true;
            this.exportSkins.Checked = true;
            this.exportSkins.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportSkins.Location = new System.Drawing.Point(10, 238);
            this.exportSkins.Name = "exportSkins";
            this.exportSkins.Size = new System.Drawing.Size(85, 16);
            this.exportSkins.TabIndex = 17;
            this.exportSkins.Text = "Export skins";
            this.exportSkins.UseVisualStyleBackColor = true;
            // 
            // exportAnimations
            // 
            this.exportAnimations.AutoSize = true;
            this.exportAnimations.Checked = true;
            this.exportAnimations.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportAnimations.Location = new System.Drawing.Point(150, 238);
            this.exportAnimations.Name = "exportAnimations";
            this.exportAnimations.Size = new System.Drawing.Size(113, 16);
            this.exportAnimations.TabIndex = 18;
            this.exportAnimations.Text = "Export animations";
            this.exportAnimations.UseVisualStyleBackColor = true;
            // 
            // exportBlendShape
            // 
            this.exportBlendShape.AutoSize = true;
            this.exportBlendShape.Checked = true;
            this.exportBlendShape.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportBlendShape.Location = new System.Drawing.Point(10, 260);
            this.exportBlendShape.Name = "exportBlendShape";
            this.exportBlendShape.Size = new System.Drawing.Size(111, 16);
            this.exportBlendShape.TabIndex = 19;
            this.exportBlendShape.Text = "Export blendshape";
            this.exportBlendShape.UseVisualStyleBackColor = true;
            // 
            // castToBone
            // 
            this.castToBone.AutoSize = true;
            this.castToBone.Location = new System.Drawing.Point(150, 260);
            this.castToBone.Name = "castToBone";
            this.castToBone.Size = new System.Drawing.Size(139, 16);
            this.castToBone.TabIndex = 20;
            this.castToBone.Text = "All nodes cast to bone";
            this.castToBone.UseVisualStyleBackColor = true;
            // 
            // exportAllUvsAsDiffuseMaps
            // 
            this.exportAllUvsAsDiffuseMaps.AutoSize = true;
            this.exportAllUvsAsDiffuseMaps.Checked = true;
            this.exportAllUvsAsDiffuseMaps.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportAllUvsAsDiffuseMaps.Location = new System.Drawing.Point(10, 282);
            this.exportAllUvsAsDiffuseMaps.Name = "exportAllUvsAsDiffuseMaps";
            this.exportAllUvsAsDiffuseMaps.Size = new System.Drawing.Size(181, 16);
            this.exportAllUvsAsDiffuseMaps.TabIndex = 21;
            this.exportAllUvsAsDiffuseMaps.Text = "Preserve all UV channels";
            this.exportAllUvsAsDiffuseMaps.UseVisualStyleBackColor = true;
            this.exportUvsTooltip.SetToolTip(this.exportAllUvsAsDiffuseMaps, "Stores UV1 as a regular UV set so Unity can import lightmap UVs.");
            // 
            // exportSelectedNodeAsRoot
            // 
            this.exportSelectedNodeAsRoot.AutoSize = true;
            this.exportSelectedNodeAsRoot.Location = new System.Drawing.Point(10, 304);
            this.exportSelectedNodeAsRoot.Name = "exportSelectedNodeAsRoot";
            this.exportSelectedNodeAsRoot.Size = new System.Drawing.Size(282, 16);
            this.exportSelectedNodeAsRoot.TabIndex = 22;
            this.exportSelectedNodeAsRoot.Text = "Export selected node as root (applies to Model-Only Split)";
            this.exportSelectedNodeAsRoot.UseVisualStyleBackColor = true;
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Font = this.sectionFont;
            this.label9.Location = new System.Drawing.Point(10, 332);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(35, 12);
            this.label9.TabIndex = 23;
            this.label9.Text = "Mesh";
            // 
            // exportNormals
            // 
            this.exportNormals.AutoSize = true;
            this.exportNormals.Checked = true;
            this.exportNormals.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportNormals.Location = new System.Drawing.Point(10, 350);
            this.exportNormals.Name = "exportNormals";
            this.exportNormals.Size = new System.Drawing.Size(95, 16);
            this.exportNormals.TabIndex = 24;
            this.exportNormals.Text = "Export normals";
            this.exportNormals.UseVisualStyleBackColor = true;
            // 
            // exportTangents
            // 
            this.exportTangents.AutoSize = true;
            this.exportTangents.Checked = true;
            this.exportTangents.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportTangents.Location = new System.Drawing.Point(150, 350);
            this.exportTangents.Name = "exportTangents";
            this.exportTangents.Size = new System.Drawing.Size(100, 16);
            this.exportTangents.TabIndex = 25;
            this.exportTangents.Text = "Export tangents";
            this.exportTangents.UseVisualStyleBackColor = true;
            // 
            // exportVertexColors
            // 
            this.exportVertexColors.AutoSize = true;
            this.exportVertexColors.Checked = true;
            this.exportVertexColors.CheckState = System.Windows.Forms.CheckState.Checked;
            this.exportVertexColors.Location = new System.Drawing.Point(10, 372);
            this.exportVertexColors.Name = "exportVertexColors";
            this.exportVertexColors.Size = new System.Drawing.Size(124, 16);
            this.exportVertexColors.TabIndex = 26;
            this.exportVertexColors.Text = "Export vertex colors";
            this.exportVertexColors.UseVisualStyleBackColor = true;
            // 
            // ExportOptions
            // 
            this.AcceptButton = this.OKbutton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.Cancel;
            this.ClientSize = new System.Drawing.Size(606, 563);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.spineGroupBox);
            this.Controls.Add(this.groupBox3);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.Cancel);
            this.Controls.Add(this.OKbutton);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ExportOptions";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Export options";
            this.TopMost = true;
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scaleFactor)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.boneSize)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.filterPrecision)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.Button OKbutton;
        private System.Windows.Forms.Button Cancel;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.GroupBox spineGroupBox;
        private System.Windows.Forms.CheckBox converttexture;
        private System.Windows.Forms.Label spineExportVersionLabel;
        private System.Windows.Forms.ComboBox spineExportVersion;
        private System.Windows.Forms.CheckBox spineAlphaMask;
        private System.Windows.Forms.RadioButton tojpg;
        private System.Windows.Forms.RadioButton topng;
        private System.Windows.Forms.RadioButton tobmp;
        private System.Windows.Forms.RadioButton totga;
        private System.Windows.Forms.CheckBox convertAudio;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.GroupBox groupBox2;
        private System.Windows.Forms.NumericUpDown boneSize;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.CheckBox exportSkins;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.NumericUpDown filterPrecision;
        private System.Windows.Forms.CheckBox castToBone;
        private System.Windows.Forms.CheckBox exportAllNodes;
        private System.Windows.Forms.CheckBox eulerFilter;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.ComboBox fbxVersion;
        private System.Windows.Forms.ComboBox fbxFormat;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.NumericUpDown scaleFactor;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.CheckBox exportBlendShape;
        private System.Windows.Forms.CheckBox exportAnimations;
        private System.Windows.Forms.ComboBox assetGroupOptions;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.CheckBox restoreExtensionName;
        private System.Windows.Forms.CheckBox openAfterExport;
        private System.Windows.Forms.CheckBox exportAllUvsAsDiffuseMaps;
        private System.Windows.Forms.CheckBox exportSelectedNodeAsRoot;
        private System.Windows.Forms.CheckBox exportLights;
        private System.Windows.Forms.CheckBox exportAreaLights;
        private System.Windows.Forms.CheckBox exportLightShadows;
        private System.Windows.Forms.CheckBox correctLightAxis;
        private System.Windows.Forms.CheckBox exportNormals;
        private System.Windows.Forms.CheckBox exportTangents;
        private System.Windows.Forms.CheckBox exportVertexColors;
        private System.Windows.Forms.ComboBox unitMode;
        private System.Windows.Forms.Label unitModeLabel;
        private System.Windows.Forms.Label scaleFactorUnitLabel;
        private System.Windows.Forms.ToolTip exportUvsTooltip;
        private System.Windows.Forms.GroupBox groupBox3;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.Label label9;
        private System.Drawing.Font sectionFont;
    }
}
