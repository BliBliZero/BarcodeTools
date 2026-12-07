namespace BarcodeTool
{
    partial class frmBarcodeTool
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(frmBarcodeTool));
            splitMain = new SplitContainer();
            tlpLeft = new TableLayoutPanel();
            lblModeIndicator = new Label();
            picDisplay = new PictureBox();
            lblFormatLabel = new Label();
            txtFormat = new TextBox();
            lblHex = new Label();
            rtbHex = new RichTextBox();
            lblText = new Label();
            rtbText = new RichTextBox();
            tlpRight = new TableLayoutPanel();
            lblMode = new Label();
            cbMode = new ComboBox();
            lblType = new Label();
            btnType = new Button();
            lblEncoding = new Label();
            cbEncoding = new ComboBox();
            pnlOpContainer = new Panel();
            pnlGenOp = new Panel();
            tlpGenFields = new TableLayoutPanel();
            lblContent = new Label();
            txtContent = new TextBox();
            lblWidth = new Label();
            numWidth = new NumericUpDown();
            lblHeight = new Label();
            numHeight = new NumericUpDown();
            lblMargin = new Label();
            numMargin = new NumericUpDown();
            lblPercent = new Label();
            cmbPercent = new ComboBox();
            btnGenerate = new Button();
            btnSave = new Button();
            pnlDecOp = new Panel();
            tlpDecFields = new TableLayoutPanel();
            btnUpload = new Button();
            lblFile = new Label();
            lblFileName = new Label();
            btnDecode = new Button();
            btnCapture = new Button();
            chkCaptureHotkey = new CheckBox();
            btnHotkey = new Button();
            ((System.ComponentModel.ISupportInitialize)splitMain).BeginInit();
            splitMain.Panel1.SuspendLayout();
            splitMain.Panel2.SuspendLayout();
            splitMain.SuspendLayout();
            tlpLeft.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picDisplay).BeginInit();
            tlpRight.SuspendLayout();
            pnlOpContainer.SuspendLayout();
            pnlGenOp.SuspendLayout();
            tlpGenFields.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numWidth).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numHeight).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numMargin).BeginInit();
            pnlDecOp.SuspendLayout();
            tlpDecFields.SuspendLayout();
            SuspendLayout();
            // 
            // splitMain
            // 
            splitMain.BorderStyle = BorderStyle.Fixed3D;
            splitMain.Dock = DockStyle.Fill;
            splitMain.Location = new Point(0, 0);
            splitMain.Name = "splitMain";
            // 
            // splitMain.Panel1
            // 
            splitMain.Panel1.Controls.Add(tlpLeft);
            // 
            // splitMain.Panel2
            // 
            splitMain.Panel2.Controls.Add(tlpRight);
            splitMain.Size = new Size(1200, 850);
            splitMain.SplitterDistance = 820;
            splitMain.SplitterWidth = 5;
            splitMain.TabIndex = 0;
            // 
            // tlpLeft
            // 
            tlpLeft.ColumnCount = 2;
            tlpLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
            tlpLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpLeft.Controls.Add(lblModeIndicator, 0, 0);
            tlpLeft.Controls.Add(picDisplay, 0, 1);
            tlpLeft.Controls.Add(lblFormatLabel, 0, 2);
            tlpLeft.Controls.Add(txtFormat, 1, 2);
            tlpLeft.Controls.Add(lblHex, 0, 3);
            tlpLeft.Controls.Add(rtbHex, 0, 4);
            tlpLeft.Controls.Add(lblText, 0, 5);
            tlpLeft.Controls.Add(rtbText, 0, 6);
            tlpLeft.Dock = DockStyle.Fill;
            tlpLeft.Location = new Point(0, 0);
            tlpLeft.Name = "tlpLeft";
            tlpLeft.Padding = new Padding(6, 7, 6, 7);
            tlpLeft.RowCount = 7;
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            tlpLeft.Size = new Size(816, 846);
            tlpLeft.TabIndex = 0;
            // 
            // lblModeIndicator
            // 
            tlpLeft.SetColumnSpan(lblModeIndicator, 2);
            lblModeIndicator.Dock = DockStyle.Fill;
            lblModeIndicator.Font = new Font("微软雅黑", 10F, FontStyle.Bold, GraphicsUnit.Point);
            lblModeIndicator.Location = new Point(9, 7);
            lblModeIndicator.Name = "lblModeIndicator";
            lblModeIndicator.Size = new Size(798, 34);
            lblModeIndicator.TabIndex = 0;
            lblModeIndicator.Text = "当前模式：生成条码";
            lblModeIndicator.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // picDisplay
            // 
            picDisplay.AllowDrop = true;
            picDisplay.BackColor = Color.White;
            picDisplay.BorderStyle = BorderStyle.FixedSingle;
            tlpLeft.SetColumnSpan(picDisplay, 2);
            picDisplay.Dock = DockStyle.Fill;
            picDisplay.Location = new Point(9, 44);
            picDisplay.Name = "picDisplay";
            picDisplay.Size = new Size(798, 347);
            picDisplay.TabIndex = 1;
            picDisplay.TabStop = false;
            picDisplay.SizeChanged += PicDisplay_SizeChanged;
            picDisplay.DragDrop += PicDisplay_DragDrop;
            picDisplay.DragEnter += PicDisplay_DragEnter;
            picDisplay.Paint += PicDisplay_Paint;
            // 
            // lblFormatLabel
            // 
            lblFormatLabel.Dock = DockStyle.Fill;
            lblFormatLabel.Location = new Point(9, 394);
            lblFormatLabel.Name = "lblFormatLabel";
            lblFormatLabel.Size = new Size(84, 34);
            lblFormatLabel.TabIndex = 2;
            lblFormatLabel.Text = "识别格式:";
            lblFormatLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // txtFormat
            // 
            txtFormat.Dock = DockStyle.Fill;
            txtFormat.Location = new Point(99, 397);
            txtFormat.Name = "txtFormat";
            txtFormat.ReadOnly = true;
            txtFormat.Size = new Size(708, 23);
            txtFormat.TabIndex = 3;
            // 
            // lblHex
            // 
            tlpLeft.SetColumnSpan(lblHex, 2);
            lblHex.Dock = DockStyle.Fill;
            lblHex.Location = new Point(9, 428);
            lblHex.Name = "lblHex";
            lblHex.Size = new Size(798, 29);
            lblHex.TabIndex = 4;
            lblHex.Text = "16 进制内容（载荷字节）:";
            lblHex.TextAlign = ContentAlignment.BottomLeft;
            // 
            // rtbHex
            // 
            rtbHex.BackColor = Color.FromArgb(248, 248, 248);
            tlpLeft.SetColumnSpan(rtbHex, 2);
            rtbHex.Dock = DockStyle.Fill;
            rtbHex.Font = new Font("Consolas", 9F, FontStyle.Regular, GraphicsUnit.Point);
            rtbHex.Location = new Point(9, 460);
            rtbHex.Name = "rtbHex";
            rtbHex.ReadOnly = true;
            rtbHex.Size = new Size(798, 170);
            rtbHex.TabIndex = 5;
            rtbHex.Text = "";
            rtbHex.WordWrap = false;
            // 
            // lblText
            // 
            tlpLeft.SetColumnSpan(lblText, 2);
            lblText.Dock = DockStyle.Fill;
            lblText.Location = new Point(9, 633);
            lblText.Name = "lblText";
            lblText.Size = new Size(798, 29);
            lblText.TabIndex = 6;
            lblText.Text = "解码结果（乱码时切换上方编码即可）:";
            lblText.TextAlign = ContentAlignment.BottomLeft;
            // 
            // rtbText
            // 
            rtbText.BackColor = Color.FromArgb(248, 248, 248);
            tlpLeft.SetColumnSpan(rtbText, 2);
            rtbText.Dock = DockStyle.Fill;
            rtbText.Font = new Font("Consolas", 10F, FontStyle.Regular, GraphicsUnit.Point);
            rtbText.Location = new Point(9, 665);
            rtbText.Name = "rtbText";
            rtbText.ReadOnly = true;
            rtbText.Size = new Size(798, 171);
            rtbText.TabIndex = 7;
            rtbText.Text = "";
            // 
            // tlpRight
            // 
            tlpRight.ColumnCount = 2;
            tlpRight.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            tlpRight.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpRight.Controls.Add(lblMode, 0, 0);
            tlpRight.Controls.Add(cbMode, 1, 0);
            tlpRight.Controls.Add(lblType, 0, 1);
            tlpRight.Controls.Add(btnType, 1, 1);
            tlpRight.Controls.Add(lblEncoding, 0, 2);
            tlpRight.Controls.Add(cbEncoding, 1, 2);
            tlpRight.Controls.Add(pnlOpContainer, 0, 3);
            tlpRight.Dock = DockStyle.Fill;
            tlpRight.Location = new Point(0, 0);
            tlpRight.Name = "tlpRight";
            tlpRight.Padding = new Padding(8, 10, 8, 10);
            tlpRight.RowCount = 4;
            tlpRight.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            tlpRight.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            tlpRight.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            tlpRight.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpRight.Size = new Size(371, 846);
            tlpRight.TabIndex = 0;
            // 
            // lblMode
            // 
            lblMode.Dock = DockStyle.Fill;
            lblMode.Location = new Point(11, 10);
            lblMode.Name = "lblMode";
            lblMode.Size = new Size(74, 39);
            lblMode.TabIndex = 0;
            lblMode.Text = "模式:";
            lblMode.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // cbMode
            // 
            cbMode.Dock = DockStyle.Fill;
            cbMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cbMode.Location = new Point(91, 13);
            cbMode.Name = "cbMode";
            cbMode.Size = new Size(269, 25);
            cbMode.TabIndex = 1;
            cbMode.SelectedIndexChanged += CbMode_SelectedIndexChanged;
            // 
            // lblType
            // 
            lblType.Dock = DockStyle.Fill;
            lblType.Location = new Point(11, 49);
            lblType.Name = "lblType";
            lblType.Size = new Size(74, 39);
            lblType.TabIndex = 2;
            lblType.Text = "条码类型:";
            lblType.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // btnType
            // 
            btnType.Dock = DockStyle.Fill;
            btnType.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 180);
            btnType.FlatStyle = FlatStyle.Flat;
            btnType.Location = new Point(91, 52);
            btnType.Name = "btnType";
            btnType.Size = new Size(269, 33);
            btnType.TabIndex = 3;
            btnType.Text = "CODE128";
            btnType.TextAlign = ContentAlignment.MiddleLeft;
            btnType.UseVisualStyleBackColor = true;
            btnType.Click += BtnType_Click;
            // 
            // lblEncoding
            // 
            lblEncoding.Dock = DockStyle.Fill;
            lblEncoding.Location = new Point(11, 88);
            lblEncoding.Name = "lblEncoding";
            lblEncoding.Size = new Size(74, 39);
            lblEncoding.TabIndex = 4;
            lblEncoding.Text = "编码:";
            lblEncoding.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // cbEncoding
            // 
            cbEncoding.Dock = DockStyle.Fill;
            cbEncoding.DropDownStyle = ComboBoxStyle.DropDownList;
            cbEncoding.Location = new Point(91, 91);
            cbEncoding.Name = "cbEncoding";
            cbEncoding.Size = new Size(269, 25);
            cbEncoding.TabIndex = 5;
            cbEncoding.SelectedIndexChanged += CbEncoding_SelectedIndexChanged;
            // 
            // pnlOpContainer
            // 
            tlpRight.SetColumnSpan(pnlOpContainer, 2);
            pnlOpContainer.Controls.Add(pnlGenOp);
            pnlOpContainer.Controls.Add(pnlDecOp);
            pnlOpContainer.Dock = DockStyle.Fill;
            pnlOpContainer.Location = new Point(11, 130);
            pnlOpContainer.Name = "pnlOpContainer";
            pnlOpContainer.Size = new Size(349, 703);
            pnlOpContainer.TabIndex = 6;
            // 
            // pnlGenOp
            // 
            pnlGenOp.Controls.Add(tlpGenFields);
            pnlGenOp.Dock = DockStyle.Fill;
            pnlGenOp.Location = new Point(0, 0);
            pnlGenOp.Name = "pnlGenOp";
            pnlGenOp.Size = new Size(349, 703);
            pnlGenOp.TabIndex = 0;
            // 
            // tlpGenFields
            // 
            tlpGenFields.ColumnCount = 2;
            tlpGenFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            tlpGenFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpGenFields.Controls.Add(lblContent, 0, 0);
            tlpGenFields.Controls.Add(txtContent, 1, 0);
            tlpGenFields.Controls.Add(lblWidth, 0, 1);
            tlpGenFields.Controls.Add(numWidth, 1, 1);
            tlpGenFields.Controls.Add(lblHeight, 0, 2);
            tlpGenFields.Controls.Add(numHeight, 1, 2);
            tlpGenFields.Controls.Add(lblMargin, 0, 3);
            tlpGenFields.Controls.Add(numMargin, 1, 3);
            tlpGenFields.Controls.Add(lblPercent, 0, 4);
            tlpGenFields.Controls.Add(cmbPercent, 1, 4);
            tlpGenFields.Controls.Add(btnGenerate, 0, 5);
            tlpGenFields.Controls.Add(btnSave, 1, 5);
            tlpGenFields.Dock = DockStyle.Top;
            tlpGenFields.Location = new Point(0, 0);
            tlpGenFields.Name = "tlpGenFields";
            tlpGenFields.RowCount = 6;
            tlpGenFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 73F));
            tlpGenFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            tlpGenFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            tlpGenFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            tlpGenFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            tlpGenFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            tlpGenFields.Size = new Size(349, 426);
            tlpGenFields.TabIndex = 0;
            // 
            // lblContent
            // 
            lblContent.Dock = DockStyle.Fill;
            lblContent.Location = new Point(3, 0);
            lblContent.Name = "lblContent";
            lblContent.Size = new Size(74, 73);
            lblContent.TabIndex = 0;
            lblContent.Text = "内容:";
            // 
            // txtContent
            // 
            txtContent.Dock = DockStyle.Fill;
            txtContent.Location = new Point(83, 3);
            txtContent.Multiline = true;
            txtContent.Name = "txtContent";
            txtContent.ScrollBars = ScrollBars.Vertical;
            txtContent.Size = new Size(263, 67);
            txtContent.TabIndex = 1;
            txtContent.Text = "1234567890";
            txtContent.TextChanged += TxtContent_TextChanged;
            txtContent.KeyDown += TxtContent_KeyDown;
            // 
            // lblWidth
            // 
            lblWidth.Dock = DockStyle.Fill;
            lblWidth.Location = new Point(3, 73);
            lblWidth.Name = "lblWidth";
            lblWidth.Size = new Size(74, 39);
            lblWidth.TabIndex = 2;
            lblWidth.Text = "宽度:";
            lblWidth.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // numWidth
            // 
            numWidth.Dock = DockStyle.Fill;
            numWidth.Location = new Point(83, 76);
            numWidth.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            numWidth.Name = "numWidth";
            numWidth.Size = new Size(263, 23);
            numWidth.TabIndex = 3;
            numWidth.Value = new decimal(new int[] { 300, 0, 0, 0 });
            numWidth.ValueChanged += GenParam_Changed;
            // 
            // lblHeight
            // 
            lblHeight.Dock = DockStyle.Fill;
            lblHeight.Location = new Point(3, 112);
            lblHeight.Name = "lblHeight";
            lblHeight.Size = new Size(74, 39);
            lblHeight.TabIndex = 4;
            lblHeight.Text = "高度:";
            lblHeight.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // numHeight
            // 
            numHeight.Dock = DockStyle.Fill;
            numHeight.Location = new Point(83, 115);
            numHeight.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            numHeight.Name = "numHeight";
            numHeight.Size = new Size(263, 23);
            numHeight.TabIndex = 5;
            numHeight.Value = new decimal(new int[] { 150, 0, 0, 0 });
            numHeight.ValueChanged += GenParam_Changed;
            // 
            // lblMargin
            // 
            lblMargin.Dock = DockStyle.Fill;
            lblMargin.Location = new Point(3, 151);
            lblMargin.Name = "lblMargin";
            lblMargin.Size = new Size(74, 39);
            lblMargin.TabIndex = 6;
            lblMargin.Text = "边距:";
            lblMargin.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // numMargin
            // 
            numMargin.Dock = DockStyle.Fill;
            numMargin.Location = new Point(83, 154);
            numMargin.Maximum = new decimal(new int[] { 200, 0, 0, 0 });
            numMargin.Name = "numMargin";
            numMargin.Size = new Size(263, 23);
            numMargin.TabIndex = 7;
            numMargin.Value = new decimal(new int[] { 1, 0, 0, 0 });
            numMargin.ValueChanged += GenParam_Changed;
            // 
            // lblPercent
            // 
            lblPercent.Dock = DockStyle.Fill;
            lblPercent.Location = new Point(3, 190);
            lblPercent.Name = "lblPercent";
            lblPercent.Size = new Size(74, 39);
            lblPercent.TabIndex = 8;
            lblPercent.Text = "百分比:";
            lblPercent.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // cmbPercent
            cmbPercent.Dock = DockStyle.Fill;
            cmbPercent.DropDownWidth = 100;
            cmbPercent.FormattingEnabled = true;
            cmbPercent.Items.AddRange(new object[] {
                "0", "10", "20", "30", "40", "50", "60", "70", "80", "90", "100"
            });
            cmbPercent.Location = new Point(83, 193);
            cmbPercent.Name = "cmbPercent";
            cmbPercent.Size = new Size(263, 23);
            cmbPercent.TabIndex = 9;
            cmbPercent.TextChanged += GenParam_Changed;
            // 
            // btnGenerate
            // 
            btnGenerate.BackColor = Color.FromArgb(220, 240, 255);
            btnGenerate.Dock = DockStyle.Fill;
            btnGenerate.Location = new Point(3, 232);
            btnGenerate.Name = "btnGenerate";
            btnGenerate.Size = new Size(74, 191);
            btnGenerate.TabIndex = 10;
            btnGenerate.Text = "生成条码";
            btnGenerate.UseVisualStyleBackColor = false;
            btnGenerate.Click += BtnGenerate_Click;
            // 
            // btnSave
            // 
            btnSave.Dock = DockStyle.Fill;
            btnSave.Location = new Point(83, 232);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(263, 191);
            btnSave.TabIndex = 11;
            btnSave.Text = "保存图片";
            btnSave.UseVisualStyleBackColor = true;
            btnSave.Click += BtnSave_Click;
            // 
            // pnlDecOp
            // 
            pnlDecOp.Controls.Add(tlpDecFields);
            pnlDecOp.Dock = DockStyle.Fill;
            pnlDecOp.Location = new Point(0, 0);
            pnlDecOp.Name = "pnlDecOp";
            pnlDecOp.Size = new Size(349, 703);
            pnlDecOp.TabIndex = 1;
            pnlDecOp.Visible = false;
            // 
            // tlpDecFields
            // 
            tlpDecFields.ColumnCount = 2;
            tlpDecFields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            tlpDecFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpDecFields.Controls.Add(btnUpload, 0, 0);
            tlpDecFields.Controls.Add(lblFile, 0, 1);
            tlpDecFields.Controls.Add(lblFileName, 1, 1);
            tlpDecFields.Controls.Add(btnDecode, 0, 2);
            tlpDecFields.Controls.Add(btnCapture, 0, 3);
            tlpDecFields.Controls.Add(chkCaptureHotkey, 0, 4);
            tlpDecFields.Controls.Add(btnHotkey, 1, 4);
            tlpDecFields.Dock = DockStyle.Top;
            tlpDecFields.Location = new Point(0, 0);
            tlpDecFields.Name = "tlpDecFields";
            tlpDecFields.RowCount = 5;
            tlpDecFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            tlpDecFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            tlpDecFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            tlpDecFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            tlpDecFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            tlpDecFields.Size = new Size(349, 211);
            tlpDecFields.TabIndex = 0;
            // 
            // btnUpload
            // 
            btnUpload.BackColor = Color.FromArgb(255, 245, 220);
            tlpDecFields.SetColumnSpan(btnUpload, 2);
            btnUpload.Dock = DockStyle.Fill;
            btnUpload.Location = new Point(3, 3);
            btnUpload.Name = "btnUpload";
            btnUpload.Size = new Size(343, 38);
            btnUpload.TabIndex = 0;
            btnUpload.Text = "上传图片（或拖拽/ Ctrl+V 粘贴）…";
            btnUpload.UseVisualStyleBackColor = false;
            btnUpload.Click += BtnUpload_Click;
            // 
            // lblFile
            // 
            lblFile.Dock = DockStyle.Fill;
            lblFile.Location = new Point(3, 44);
            lblFile.Name = "lblFile";
            lblFile.Size = new Size(74, 39);
            lblFile.TabIndex = 1;
            lblFile.Text = "文件:";
            lblFile.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // lblFileName
            // 
            lblFileName.AutoEllipsis = true;
            lblFileName.Dock = DockStyle.Fill;
            lblFileName.Location = new Point(83, 44);
            lblFileName.Name = "lblFileName";
            lblFileName.Size = new Size(263, 39);
            lblFileName.TabIndex = 2;
            lblFileName.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // btnDecode
            // 
            btnDecode.BackColor = Color.FromArgb(220, 245, 220);
            tlpDecFields.SetColumnSpan(btnDecode, 2);
            btnDecode.Dock = DockStyle.Fill;
            btnDecode.Location = new Point(3, 86);
            btnDecode.Name = "btnDecode";
            btnDecode.Size = new Size(343, 38);
            btnDecode.TabIndex = 3;
            btnDecode.Text = "重新解析";
            btnDecode.UseVisualStyleBackColor = false;
            btnDecode.Click += BtnDecode_Click;
            // 
            // btnCapture
            // 
            btnCapture.BackColor = Color.FromArgb(210, 235, 255);
            tlpDecFields.SetColumnSpan(btnCapture, 2);
            btnCapture.Dock = DockStyle.Fill;
            btnCapture.Location = new Point(3, 130);
            btnCapture.Name = "btnCapture";
            btnCapture.Size = new Size(343, 38);
            btnCapture.TabIndex = 4;
            btnCapture.Text = "截图解析";
            btnCapture.UseVisualStyleBackColor = false;
            btnCapture.Click += BtnCapture_Click;
            // 
            // chkCaptureHotkey
            // 
            chkCaptureHotkey.Checked = true;
            chkCaptureHotkey.CheckState = CheckState.Checked;
            chkCaptureHotkey.Dock = DockStyle.Fill;
            chkCaptureHotkey.Location = new Point(3, 174);
            chkCaptureHotkey.Name = "chkCaptureHotkey";
            chkCaptureHotkey.Size = new Size(74, 34);
            chkCaptureHotkey.TabIndex = 5;
            chkCaptureHotkey.Text = "启用热键";
            chkCaptureHotkey.UseVisualStyleBackColor = true;
            chkCaptureHotkey.CheckedChanged += ChkCaptureHotkey_CheckedChanged;
            // 
            // btnHotkey
            // 
            btnHotkey.BackColor = Color.FromArgb(245, 250, 255);
            btnHotkey.Dock = DockStyle.Fill;
            btnHotkey.Location = new Point(83, 174);
            btnHotkey.Name = "btnHotkey";
            btnHotkey.Size = new Size(263, 34);
            btnHotkey.TabIndex = 6;
            btnHotkey.Text = "Ctrl + Shift + S";
            btnHotkey.UseVisualStyleBackColor = false;
            btnHotkey.Click += BtnHotkey_Click;
            // 
            // frmBarcodeTool
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1200, 850);
            Controls.Add(splitMain);
            Icon = (Icon)resources.GetObject("$this.Icon");
            KeyPreview = true;
            MinimumSize = new Size(1000, 720);
            Name = "frmBarcodeTool";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "条码工具 (ZXing.Net)";
            KeyDown += Form1_KeyDown;
            splitMain.Panel1.ResumeLayout(false);
            splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitMain).EndInit();
            splitMain.ResumeLayout(false);
            tlpLeft.ResumeLayout(false);
            tlpLeft.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)picDisplay).EndInit();
            tlpRight.ResumeLayout(false);
            pnlOpContainer.ResumeLayout(false);
            pnlGenOp.ResumeLayout(false);
            tlpGenFields.ResumeLayout(false);
            tlpGenFields.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numWidth).EndInit();
            ((System.ComponentModel.ISupportInitialize)numHeight).EndInit();
            ((System.ComponentModel.ISupportInitialize)numMargin).EndInit();
            pnlDecOp.ResumeLayout(false);
            tlpDecFields.ResumeLayout(false);
            ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.TableLayoutPanel tlpLeft;
        private System.Windows.Forms.Label lblModeIndicator;
        private System.Windows.Forms.PictureBox picDisplay;
        private System.Windows.Forms.Label lblFormatLabel;
        private System.Windows.Forms.TextBox txtFormat;
        private System.Windows.Forms.Label lblHex;
        private System.Windows.Forms.RichTextBox rtbHex;
        private System.Windows.Forms.Label lblText;
        private System.Windows.Forms.RichTextBox rtbText;
        private System.Windows.Forms.TableLayoutPanel tlpRight;
        private System.Windows.Forms.Label lblMode;
        private System.Windows.Forms.ComboBox cbMode;
        private System.Windows.Forms.Label lblType;
        private System.Windows.Forms.Button btnType;
        private System.Windows.Forms.Label lblEncoding;
        private System.Windows.Forms.ComboBox cbEncoding;
        private System.Windows.Forms.Panel pnlOpContainer;
        private System.Windows.Forms.Panel pnlGenOp;
        private System.Windows.Forms.TableLayoutPanel tlpGenFields;
        private System.Windows.Forms.Label lblContent;
        private System.Windows.Forms.TextBox txtContent;
        private System.Windows.Forms.Label lblWidth;
        private System.Windows.Forms.NumericUpDown numWidth;
        private System.Windows.Forms.Label lblHeight;
        private System.Windows.Forms.NumericUpDown numHeight;
        private System.Windows.Forms.Label lblMargin;
        private System.Windows.Forms.NumericUpDown numMargin;
        private System.Windows.Forms.Label lblPercent;
        private System.Windows.Forms.ComboBox cmbPercent;
        private System.Windows.Forms.Button btnGenerate;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Panel pnlDecOp;
        private System.Windows.Forms.TableLayoutPanel tlpDecFields;
        private System.Windows.Forms.Button btnUpload;
        private System.Windows.Forms.Button btnDecode;
        private System.Windows.Forms.Button btnCapture;
        private System.Windows.Forms.CheckBox chkCaptureHotkey;
        private System.Windows.Forms.Button btnHotkey;
        private System.Windows.Forms.Label lblFile;
        private System.Windows.Forms.Label lblFileName;
    }
}
