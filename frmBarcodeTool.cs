using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace BarcodeTool
{
    public partial class frmBarcodeTool : Form
    {
        // 运行期位图（共用一个显示控件，需要区分当前是生成还是解析）
        private Bitmap _currentBitmap;
        private bool _isGenerateMode = true;
        private UserSettings _settings;
        // 防止初始化时触发自动生成
        private bool _suppressAutoGenerate = true;
        // 启动初始化中，生成失败不弹窗
        private bool _isInitializing;
        // 程序赋值控件时阻止事件回弹（与 _suppressAutoGenerate 配合）
        private bool _updatingDisplay = false;
        // 用户实际设定的尺寸值（0=自动/未设置），与控件显示值分离
        private int _userWidth = 300;
        private int _userHeight = 150;
        private int _userPercent = 0;
        // 防抖计时器：输入停止后再生成，避免每次按键都触发
        private readonly System.Windows.Forms.Timer _debounceTimer;
        // 标记是否有待处理的生成请求（用于按键强制生成后取消挂起请求）
        private bool _pendingGenerate;
        // 生成模式下当前选中的条码类型
        private BarcodeEntry _selectedEntry;
        // 生成模式下上次选择的条码类型（切到解析再切回来时恢复）
        private BarcodeEntry _lastGenEntry;
        // 解析模式下选中的条码类型（null = 自动检测，排除易误判格式）
        private BarcodeEntry _parseEntry;
        // 条码类型树形下拉（无边框窗体承载）
        private Form _typeDropDownForm;
        private TreeView _typeTree;
        private List<Font> _typeTreeFonts; // 树节点粗体字体（TreeView.Dispose 不会自动释放 NodeFont）

        // ============================== 截图全局热键 ==============================
        private const int WM_HOTKEY_MSG = 0x0312;
        private const int HOTKEY_ID_CAPTURE = 0xB001;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;
        private const uint MOD_NOREPEAT = 0x4000;
        private const int ERROR_HOTKEY_ALREADY_REGISTERED = 1409;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        // 当前热键配置（默认 Ctrl+Shift+S）
        private uint _hotkeyMods = MOD_CONTROL | MOD_SHIFT;
        private Keys _hotkeyKey = Keys.S;
        private bool _hotkeyRegistered;
        // 设置界面是否已完成初始化（防止 ApplySettings 赋值时误触发注册）
        private bool _hotkeyReady;
        // 是否正在录制新组合键
        private bool _recordingHotkey;
        // 录制期间 Win 键状态（Win 不在 KeyEventArgs.Modifiers 中，需单独跟踪）
        private bool _winDown;
        // 防止截图重入（热键连按）
        private bool _captureActive;

        public frmBarcodeTool()
        {
            InitializeComponent();

            // 初始化防抖计时器：300ms 无新输入才生成
            _debounceTimer = new System.Windows.Forms.Timer();
            _debounceTimer.Interval = 300;
            _debounceTimer.Tick += DebounceTimer_Tick;

            // 设计时跳过业务数据填充
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;

            // 模式下拉框
            cbMode.Items.AddRange(new object[] { "生成条码", "解析图片" });

            // 编码下拉框
            foreach (var enc in BarcodeDefinitions.Encodings) cbEncoding.Items.Add(enc);

            // 加载上次设置
            _settings = UserSettings.Load();
            ApplySettings(_settings);

            UpdateModeUI();

            // 初始化完成，启用自动生成
            _suppressAutoGenerate = false;
            // 启动时静默生成一次，失败不弹窗（用户尚未操作，不友好）
            _isInitializing = true;
            try
            {
                if (_isGenerateMode)
                    BtnGenerate_Click(this, EventArgs.Empty);
            }
            finally
            {
                _isInitializing = false;
            }
        }

        // ============================== 设置加载/保存 ==============================

        private void ApplySettings(UserSettings s)
        {
            // 模式
            if (s.ModeIndex >= 0 && s.ModeIndex < cbMode.Items.Count)
                cbMode.SelectedIndex = s.ModeIndex;
            else
                cbMode.SelectedIndex = 0;

            // 生成模式条码类型：按名称查找，空或"自动检测"=null
            string typeName = s.BarcodeType?.Trim();
            _selectedEntry = !string.IsNullOrEmpty(typeName) && typeName != "自动检测"
                ? BarcodeDefinitions.Entries.FirstOrDefault(e => e.Display == typeName)
                : null;
            _lastGenEntry = _selectedEntry; // 记录初始类型，切到解析再切回时恢复

            // 解析模式条码类型：按名称查找，空或"自动检测"=null（自动检测模式）
            string parseTypeName = s.ParseBarcodeType?.Trim();
            _parseEntry = !string.IsNullOrEmpty(parseTypeName) && parseTypeName != "自动检测"
                ? BarcodeDefinitions.Entries.FirstOrDefault(e => e.Display == parseTypeName)
                : null;

            // 按当前模式显示对应类型
            btnType.Text = (_isGenerateMode ? _selectedEntry : _parseEntry)?.Display ?? "自动检测";

            // 编码
            int encIdx = cbEncoding.Items.IndexOf(s.EncodingName);
            cbEncoding.SelectedIndex = encIdx >= 0 ? encIdx : 0;

            // 生成参数（内容不持久化，始终用 ASCII 安全的默认值，避免一维码启动报错）
            // Pharmacode 范围 3~131070，用 12345；其余用 1234567890
            bool isPharma = _selectedEntry?.IsPharmacode == true;
            txtContent.Text = isPharma ? "12345" : "1234567890";
            _userWidth = Math.Max(0, s.Width);
            _userHeight = Math.Max(0, s.Height);
            _userPercent = Math.Max(0, Math.Min(100, s.Percent));
            _updatingDisplay = true;
            numWidth.Value = Math.Max(numWidth.Minimum, Math.Min(numWidth.Maximum, _userWidth));
            numHeight.Value = Math.Max(numHeight.Minimum, Math.Min(numHeight.Maximum, _userHeight));
            cmbPercent.Text = _userPercent.ToString();
            _updatingDisplay = false;
            // 恢复宽高/百分比的 Enabled 状态
            if (_userPercent > 0)
            {
                numWidth.Enabled = false;
                numHeight.Enabled = false;
            }
            else
            {
                numWidth.Enabled = true;
                numHeight.Enabled = true;
            }
            numMargin.Value = Math.Max(numMargin.Minimum, Math.Min(numMargin.Maximum, s.Margin));

            // 截图热键配置（非法/旧配置回退默认 Ctrl+Shift+S）
            _hotkeyMods = s.CaptureHotkeyModifiers > 0 ? (uint)s.CaptureHotkeyModifiers : (MOD_CONTROL | MOD_SHIFT);
            _hotkeyKey = s.CaptureHotkeyKey > 0 ? (Keys)s.CaptureHotkeyKey : Keys.S;
            _hotkeyReady = false;
            chkCaptureHotkey.Checked = s.CaptureHotkeyEnabled;
            btnHotkey.Text = FormatHotkey(_hotkeyMods, _hotkeyKey);
            _hotkeyReady = true;
            UpdateCaptureButtonText();
        }

        private UserSettings CollectSettings()
        {
            return new UserSettings
            {
                ModeIndex = cbMode.SelectedIndex,
                // 生成模式类型：保存当前选择，解析模式下保存上次生成模式的选择
                BarcodeType = (_selectedEntry ?? _lastGenEntry)?.Display ?? "自动检测",
                // 解析模式类型：null = 自动检测
                ParseBarcodeType = _parseEntry?.Display ?? "自动检测",
                EncodingName = (string)cbEncoding.SelectedItem ?? "UTF-8",
                Width = _userWidth,
                Height = _userHeight,
                Margin = (int)numMargin.Value,
                Percent = _userPercent,
                CaptureHotkeyEnabled = chkCaptureHotkey.Checked,
                CaptureHotkeyModifiers = (int)_hotkeyMods,
                CaptureHotkeyKey = (int)_hotkeyKey,
            };
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // 窗口句柄已创建，按配置注册全局热键；失败给出明确提示并回滚为禁用
            if (chkCaptureHotkey.Checked && !TryRefreshHotkeyRegistration(out var error))
            {
                MessageBox.Show(this,
                    "截图快捷键注册失败，已暂时禁用：\n" + error,
                    "快捷键不可用", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _hotkeyReady = false;
                chkCaptureHotkey.Checked = false;
                _hotkeyReady = true;
                UpdateCaptureButtonText();
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_HOTKEY_MSG && m.WParam.ToInt32() == HOTKEY_ID_CAPTURE)
            {
                // 全局热键在任意程序前台按下都会收到，切回 UI 线程执行截图
                if (IsHandleCreated && !_captureActive)
                {
                    try
                    {
                        BeginInvoke(new Action(StartScreenCapture));
                    }
                    catch (InvalidOperationException ex)
                    {
                        // 窗体正在关闭时的竞态：忽略本次热键
                        ErrorLog.Write(ex, "全局热键 BeginInvoke");
                    }
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 停止防抖计时器
            _debounceTimer?.Stop();
            _debounceTimer?.Dispose();
            // 注销全局热键
            if (_hotkeyRegistered)
            {
                UnregisterHotKey(Handle, HOTKEY_ID_CAPTURE);
                _hotkeyRegistered = false;
            }
            // 关闭类型下拉窗体（若打开）
            CloseTypeDropDown();
            // 释放当前位图
            _currentBitmap?.Dispose();
            _currentBitmap = null;
            // 关闭时保存设置
            _settings = CollectSettings();
            _settings.Save();
            base.OnFormClosing(e);
        }

        // ============================== 模式切换 ==============================

        private void CbMode_SelectedIndexChanged(object sender, EventArgs e)
        {
            _isGenerateMode = cbMode.SelectedIndex == 0;
            UpdateModeUI();
            // 切换模式时清空显示区
            ClearDisplay();
            // 切到生成模式时自动生成一次
            if (_isGenerateMode && !_suppressAutoGenerate)
            {
                BtnGenerate_Click(this, EventArgs.Empty);
            }
        }

        private void UpdateModeUI()
        {
            if (_isGenerateMode)
            {
                pnlGenOp.Visible = true;
                pnlDecOp.Visible = false;
                lblModeIndicator.Text = "当前模式：生成条码";
                // 生成模式下必须选定具体类型：优先恢复上次选择
                if (_selectedEntry == null)
                    _selectedEntry = _lastGenEntry ?? BarcodeDefinitions.Entries[0];
                _lastGenEntry = _selectedEntry;
                btnType.Text = _selectedEntry.Display;

                // 隐藏解析结果区，让图片显示区占满
                lblFormatLabel.Visible = false;
                txtFormat.Visible = false;
                lblHex.Visible = false;
                rtbHex.Visible = false;
                lblText.Visible = false;
                rtbText.Visible = false;
                // 行高归零收回空间（picDisplay 的 Percent 行会自动扩展）
                tlpLeft.RowStyles[2] = new RowStyle(SizeType.Absolute, 0);
                tlpLeft.RowStyles[3] = new RowStyle(SizeType.Absolute, 0);
                tlpLeft.RowStyles[4] = new RowStyle(SizeType.Absolute, 0);
                tlpLeft.RowStyles[5] = new RowStyle(SizeType.Absolute, 0);
                tlpLeft.RowStyles[6] = new RowStyle(SizeType.Absolute, 0);
            }
            else
            {
                pnlGenOp.Visible = false;
                pnlDecOp.Visible = true;
                lblModeIndicator.Text = "当前模式：解析图片（拖拽/粘贴/上传后自动解析）";
                // 解析模式使用独立的类型选择（_parseEntry），不影响生成模式的选择
                _lastGenEntry = _selectedEntry;
                btnType.Text = _parseEntry?.Display ?? "自动检测";

                // 显示解析结果区
                lblFormatLabel.Visible = true;
                txtFormat.Visible = true;
                lblHex.Visible = true;
                rtbHex.Visible = true;
                lblText.Visible = true;
                rtbText.Visible = true;
                // 恢复原行高
                tlpLeft.RowStyles[2] = new RowStyle(SizeType.Absolute, 34F);
                tlpLeft.RowStyles[3] = new RowStyle(SizeType.Absolute, 29F);
                tlpLeft.RowStyles[4] = new RowStyle(SizeType.Percent, 25F);
                tlpLeft.RowStyles[5] = new RowStyle(SizeType.Absolute, 29F);
                tlpLeft.RowStyles[6] = new RowStyle(SizeType.Percent, 25F);
            }
        }

        // ============================== 条码类型树形选择 ==============================

        private void BtnType_Click(object sender, EventArgs e)
        {
            // 已打开则关闭
            if (_typeDropDownForm != null)
            {
                CloseTypeDropDown();
                return;
            }

            _typeTree = new TreeView
            {
                Dock = DockStyle.Fill,
                HideSelection = false,
                FullRowSelect = true,
                ShowLines = true,
                BorderStyle = BorderStyle.FixedSingle,
            };

            // 收集创建的 Font 对象，TreeView.Dispose 不会自动释放 NodeFont
            var nodeFonts = new List<Font>();

            // 根："自动检测"（叶子，仅解析模式有意义）
            var autoNode = _typeTree.Nodes.Add("自动检测");
            autoNode.Tag = null;

            // 一级分组（一维码/二维码）→ 二级分组（等宽等高/非等宽等高）→ 三级实际类型
            var g1Nodes = new Dictionary<string, TreeNode>();
            var g2Nodes = new Dictionary<string, TreeNode>();
            foreach (var entry in BarcodeDefinitions.Entries)
            {
                if (!g1Nodes.TryGetValue(entry.Group1, out var g1))
                {
                    g1 = _typeTree.Nodes.Add(entry.Group1);
                    var boldFont = new Font(_typeTree.Font, FontStyle.Bold);
                    g1.NodeFont = boldFont;
                    nodeFonts.Add(boldFont);
                    g1Nodes[entry.Group1] = g1;
                }
                string g2Key = entry.Group1 + "/" + entry.Group2;
                if (!g2Nodes.TryGetValue(g2Key, out var g2))
                {
                    g2 = g1.Nodes.Add(entry.Group2);
                    g2Nodes[g2Key] = g2;
                }
                var leaf = g2.Nodes.Add(entry.Display);
                leaf.Tag = entry;
            }

            _typeTree.ExpandAll();
            _typeTree.NodeMouseClick += TypeTree_NodeMouseClick;

            // 用无边框窗体承载树（比 ToolStripControlHost 兼容性好）
            _typeDropDownForm = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                TopMost = true,
                AutoScaleMode = AutoScaleMode.None,
                Size = new Size(340, 480),
            };
            _typeDropDownForm.Controls.Add(_typeTree);
            _typeDropDownForm.Deactivate += (s, ev) => CloseTypeDropDown();

            // 定位：按钮下方，超出屏幕时向上翻转
            var screen = Screen.FromControl(this).WorkingArea;
            var loc = btnType.PointToScreen(new Point(0, btnType.Height + 1));
            if (loc.Y + _typeDropDownForm.Height > screen.Bottom)
                loc.Y = Math.Max(screen.Top, btnType.PointToScreen(new Point(0, 0)).Y - _typeDropDownForm.Height - 1);
            if (loc.X + _typeDropDownForm.Width > screen.Right)
                loc.X = screen.Right - _typeDropDownForm.Width;
            loc.X = Math.Max(screen.Left, loc.X);
            _typeDropDownForm.Location = loc;
            _typeDropDownForm.Show(this);
            _typeTree.Focus();
        }

        /// <summary>
        /// 关闭条码类型下拉窗体（统一出口）。
        /// TreeView 内部的 tooltip 在窗体销毁瞬间仍可能向其 WndProc 投递 WM_NOTIFY，
        /// 同步 Dispose 会让 WmNotify 访问已释放的句柄并抛 ObjectDisposedException，
        /// 因此先隐藏并解除引用，延迟到下一轮消息循环再真正释放。
        /// </summary>
        private void CloseTypeDropDown()
        {
            var f = _typeDropDownForm;
            if (f == null) return;

            _typeDropDownForm = null;
            _typeTree = null;
            var fonts = _typeTreeFonts;
            _typeTreeFonts = null;

            f.Hide(); // 先视觉消失，避免延迟释放期间残留交互

            void Release()
            {
                f.Dispose();
                // 释放 NodeFont（TreeView.Dispose 不会自动释放）
                if (fonts != null)
                    foreach (var ft in fonts) ft?.Dispose();
            }

            try
            {
                if (IsHandleCreated && !IsDisposed)
                    BeginInvoke(new Action(Release)); // 等当前消息处理完再释放
                else
                    Release();
            }
            catch (InvalidOperationException ex)
            {
                ErrorLog.Write(ex, "类型下拉窗体延迟释放 BeginInvoke");
                Release(); // 句柄恰好在检查后销毁（窗体正在关闭）
            }
        }

        private void TypeTree_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            var node = e.Node;
            bool isAuto = node.Level == 0 && node.Text == "自动检测";
            bool isLeaf = node.Level == 2;
            if (!isAuto && !isLeaf)
            {
                // 分组节点：单击展开/收起，不可选中
                node.Toggle();
                return;
            }

            // 只能选择实际条码类型（或自动检测）
            BarcodeEntry picked = node.Tag as BarcodeEntry;
            btnType.Text = node.Text;
            CloseTypeDropDown();

            if (_isGenerateMode)
            {
                _selectedEntry = picked;
                // 记录选择，切到解析再切回时恢复
                if (_selectedEntry != null)
                    _lastGenEntry = _selectedEntry;

                // 切换到 Pharmacode 时若当前内容不合法，自动填一个合法值
                if (_selectedEntry?.IsPharmacode == true)
                {
                    if (!long.TryParse(txtContent.Text.Trim(), out long n) || n < 3 || n > 131070)
                        txtContent.Text = "12345";
                }

                // 类型变更，触发防抖重新生成
                ScheduleDebouncedGenerate();
            }
            else
            {
                // 解析模式：设置独立的解析类型选择
                _parseEntry = picked;
                // 如果已有图片，立即重新解析（不清除图片，只触发解码）
                if (_currentBitmap != null)
                {
                    txtFormat.Clear();
                    rtbHex.Clear();
                    rtbText.Clear();
                    BtnDecode_Click(this, EventArgs.Empty);
                }
            }
        }

        private void ClearDisplay()
        {
            _currentBitmap?.Dispose();
            _currentBitmap = null;
            picDisplay.Invalidate();
            txtFormat.Clear();
            rtbHex.Clear();
            rtbText.Clear();
            lblFileName.Text = string.Empty;
        }

        // ============================== 图片显示（NearestNeighbor 保持黑白方块锐利） ==============================

        private void PicDisplay_Paint(object sender, PaintEventArgs e)
        {
            if (_currentBitmap == null) return;

            // 绘制失败静默忽略：Paint 中弹窗会递归触发重绘，绝不能在 Paint 里抛异常/弹窗
            try
            {
                // 显示前裁掉 ZXing 生成的大片白边
                using (var display = CropWhitespace(_currentBitmap))
                {
                    var img = display.Size;
                    var box = picDisplay.ClientSize;

                    int drawW, drawH;

                    if (_isGenerateMode && _userPercent > 0)
                    {
                        // 百分比模式：按百分比×控件尺寸绘制，不铺满
                        int targetW = (int)(box.Width * _userPercent / 100m);
                        int targetH = (int)(box.Height * _userPercent / 100m);
                        float scale = Math.Min((float)targetW / img.Width, (float)targetH / img.Height);
                        drawW = (int)(img.Width * scale);
                        drawH = (int)(img.Height * scale);
                    }
                    else
                    {
                        // 其他模式：等比缩放填满控件
                        float scale = Math.Min((float)box.Width / img.Width, (float)box.Height / img.Height);
                        drawW = (int)(img.Width * scale);
                        drawH = (int)(img.Height * scale);
                    }

                    int x = (box.Width - drawW) / 2;
                    int y = (box.Height - drawH) / 2;

                    var g = e.Graphics;
                    // 最近邻插值：二维码/条码的黑白方块缩放时边缘不模糊
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                    g.DrawImage(display, x, y, drawW, drawH);
                }
            }
            catch (Exception ex)
            {
                // 位图恰在重绘间隙被释放等竞态：本帧跳过绘制即可
                ErrorLog.Write(ex, "条码图片绘制 Paint");
            }
        }

        /// <summary>
        /// 显示区大小变化时，仅百分比模式随窗体缩放重新生成；
        /// 显式宽高和默认模式尺寸固定，Paint 自动缩放显示。
        /// </summary>
        private void PicDisplay_SizeChanged(object sender, EventArgs e)
        {
            if (_suppressAutoGenerate || !_isGenerateMode) return;
            // 显式宽高和默认模式都不随缩放重新生成（默认模式尺寸固定，Paint 自动缩放显示）
            if (_userWidth > 0 && _userHeight > 0) return;
            if (_userPercent == 0) return; // 默认模式
            ScheduleDebouncedGenerate();
        }

        // ============================== 拖拽上传图片 ==============================

        private void PicDisplay_DragEnter(object sender, DragEventArgs e)
        {
            // 支持拖拽文件或图片数据
            if (e.Data.GetDataPresent(DataFormats.FileDrop) ||
                e.Data.GetDataPresent(DataFormats.Bitmap))
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void PicDisplay_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                // 自动切换到解析模式
                if (_isGenerateMode)
                {
                    cbMode.SelectedIndex = 1;
                }

                Bitmap bmp = null;
                string fileName = null;

                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    if (files != null && files.Length > 0)
                    {
                        fileName = System.IO.Path.GetFileName(files[0]);
                        bmp = new Bitmap(files[0]);
                    }
                }
                else if (e.Data.GetDataPresent(DataFormats.Bitmap))
                {
                    var img = (Image)e.Data.GetData(DataFormats.Bitmap);
                    try
                    {
                        bmp = new Bitmap(img);
                        fileName = "（拖拽图片）";
                    }
                    finally
                    {
                        img?.Dispose();
                    }
                }

                if (bmp != null)
                {
                    LoadImageForDecode(bmp, fileName);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "加载图片失败：\n" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ============================== 粘贴剪切板图片 ==============================

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            // 正在录制快捷键：拦截全部按键用于组合键录制
            if (_recordingHotkey)
            {
                HandleHotkeyRecording(e);
                return;
            }

            // Ctrl+V 粘贴图片
            if (e.Control && e.KeyCode == Keys.V)
            {
                PasteClipboardImage();
                e.Handled = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            // Win 键状态单独跟踪（KeyEventArgs.Modifiers 不含 Win）
            if (e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin)
            {
                _winDown = false;
            }
        }

        /// <summary>
        /// 切换字符编码：解析模式下若已加载图片，立即按新编码重新解析
        /// （对码内未声明编码的老式 GBK 码等场景，免去重新上传）。
        /// </summary>
        private void CbEncoding_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressAutoGenerate) return;
            if (!_isGenerateMode && _currentBitmap != null)
            {
                BtnDecode_Click(this, EventArgs.Empty);
            }
        }

        /// <summary>支持的图片文件扩展名</summary>
        private static readonly HashSet<string> SupportedImageExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".ico"
        };

        private void PasteClipboardImage()
        {
            try
            {
                // 1) 剪切板中是文件：判断是否为支持的图片格式
                if (Clipboard.ContainsFileDropList())
                {
                    var files = Clipboard.GetFileDropList();
                    string imgFile = null;
                    foreach (string f in files)
                    {
                        if (File.Exists(f) && SupportedImageExts.Contains(Path.GetExtension(f)))
                        {
                            imgFile = f;
                            break;
                        }
                    }

                    if (imgFile != null)
                    {
                        // 读取文件到内存再解码，避免锁定源文件
                        using (var ms = new MemoryStream())
                        {
                            using (var fs = File.OpenRead(imgFile))
                            {
                                fs.CopyTo(ms);
                            }
                            ms.Position = 0;
                            using (var tmp = Image.FromStream(ms))
                            {
                                var bmp = new Bitmap(tmp);
                                LoadImageForDecode(bmp, Path.GetFileName(imgFile));
                            }
                        }
                    }
                    else
                    {
                        MessageBox.Show(this,
                            "剪切板中的文件不是支持的图片格式。\n支持：" +
                            string.Join(" / ", SupportedImageExts),
                            "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    return;
                }

                // 2) 剪切板中是图片数据（截图等）
                if (Clipboard.ContainsImage())
                {
                    // 自动切换到解析模式
                    if (_isGenerateMode)
                    {
                        cbMode.SelectedIndex = 1;
                    }

                    var img = Clipboard.GetImage();
                    try
                    {
                        var bmp = new Bitmap(img);
                        LoadImageForDecode(bmp, "（剪切板粘贴）");
                    }
                    finally
                    {
                        img?.Dispose();
                    }
                    return;
                }

                MessageBox.Show(this, "剪切板中没有图片或图片文件。", "提示");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "粘贴图片失败：\n" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ============================== 屏幕截图解析 + 全局热键 ==============================

        private void BtnCapture_Click(object sender, EventArgs e)
        {
            StartScreenCapture();
        }

        /// <summary>
        /// 打开全屏框选截图窗体，框选完成后自动加载并解析条码。
        /// 调用前隐藏主窗口（截图窗体会等待屏幕重绘后再抓屏），避免把本工具拍进截图。
        /// </summary>
        private void StartScreenCapture()
        {
            if (_captureActive) return;
            _captureActive = true;
            bool wasVisible = Visible;
            try
            {
                if (wasVisible) Hide();

                using var f = new frmScreenCapture();
                var result = f.ShowDialog(this);

                if (wasVisible) Show();

                if (result == DialogResult.OK && f.ResultImage != null)
                {
                    // 自动切换到解析模式（会同步触发模式切换的界面更新）
                    if (_isGenerateMode)
                    {
                        cbMode.SelectedIndex = 1;
                    }
                    // 位图所有权转移给 LoadImageForDecode（最终由 _currentBitmap 管理）
                    LoadImageForDecode(f.ResultImage, "（屏幕截图）");
                }
                else
                {
                    f.ResultImage?.Dispose();
                }
            }
            catch (Exception ex)
            {
                if (wasVisible && !Visible) Show();
                MessageBox.Show(this, "截图失败：\n" + ex.Message, "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                _captureActive = false;
            }
        }

        // ---------- 热键启用/禁用 ----------

        private void ChkCaptureHotkey_CheckedChanged(object sender, EventArgs e)
        {
            if (!_hotkeyReady) return;

            if (!TryRefreshHotkeyRegistration(out var error))
            {
                MessageBox.Show(this,
                    "快捷键启用失败：\n" + error,
                    "快捷键不可用", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                // 回滚复选框（临时关闭守卫，避免递归）
                _hotkeyReady = false;
                chkCaptureHotkey.Checked = false;
                _hotkeyReady = true;
            }

            UpdateCaptureButtonText();
            PersistHotkeySettings();
        }

        /// <summary>
        /// 按当前复选框状态与组合键重新注册全局热键（先注销旧的）。
        /// 禁用或组合键为空视为"不注册"且返回成功；返回 false 时 error 含原因。
        /// </summary>
        private bool TryRefreshHotkeyRegistration(out string error)
        {
            error = null;

            if (_hotkeyRegistered)
            {
                UnregisterHotKey(Handle, HOTKEY_ID_CAPTURE);
                _hotkeyRegistered = false;
            }

            if (!chkCaptureHotkey.Checked) return true;
            if (_hotkeyMods == 0 || _hotkeyKey == Keys.None) return true;

            if (!RegisterHotKey(Handle, HOTKEY_ID_CAPTURE, _hotkeyMods | MOD_NOREPEAT, (uint)_hotkeyKey))
            {
                int err = Marshal.GetLastWin32Error();
                error = err == ERROR_HOTKEY_ALREADY_REGISTERED
                    ? "该组合键已被系统或其他程序占用，请更换。"
                    : $"注册失败（系统错误码 {err}）。";
                return false;
            }

            _hotkeyRegistered = true;
            return true;
        }

        private void PersistHotkeySettings()
        {
            _settings.CaptureHotkeyEnabled = chkCaptureHotkey.Checked;
            _settings.CaptureHotkeyModifiers = (int)_hotkeyMods;
            _settings.CaptureHotkeyKey = (int)_hotkeyKey;
            _settings.Save();
        }

        /// <summary>截图按钮文字附带当前热键提示</summary>
        private void UpdateCaptureButtonText()
        {
            btnCapture.Text = chkCaptureHotkey.Checked
                ? "截图解析（" + FormatHotkey(_hotkeyMods, _hotkeyKey) + "）"
                : "截图解析";
        }

        // ---------- 热键录制 ----------

        private void BtnHotkey_Click(object sender, EventArgs e)
        {
            StartHotkeyRecording();
        }

        private void StartHotkeyRecording()
        {
            _recordingHotkey = true;
            _winDown = false;
            // 录制期间先注销当前热键：否则按下当前组合键会被系统直接转成截图触发
            if (_hotkeyRegistered)
            {
                UnregisterHotKey(Handle, HOTKEY_ID_CAPTURE);
                _hotkeyRegistered = false;
            }
            btnHotkey.BackColor = Color.FromArgb(255, 240, 200);
            btnHotkey.Text = "请按组合键…（Esc 取消）";
            btnHotkey.Focus();
        }

        private void CancelHotkeyRecording()
        {
            _recordingHotkey = false;
            _winDown = false;
            btnHotkey.BackColor = Color.FromArgb(245, 250, 255);
            btnHotkey.Text = FormatHotkey(_hotkeyMods, _hotkeyKey);
            // 恢复旧组合键的注册状态（复选框保持不变）
            TryRefreshHotkeyRegistration(out _);
            UpdateCaptureButtonText();
        }

        private void HandleHotkeyRecording(KeyEventArgs e)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;

            Keys code = e.KeyCode;

            // Esc 取消录制
            if (code == Keys.Escape)
            {
                CancelHotkeyRecording();
                return;
            }

            if (code == Keys.LWin || code == Keys.RWin)
            {
                _winDown = true;
            }

            uint mods = 0;
            if ((e.Modifiers & Keys.Control) != 0) mods |= MOD_CONTROL;
            if ((e.Modifiers & Keys.Alt) != 0) mods |= MOD_ALT;
            if ((e.Modifiers & Keys.Shift) != 0) mods |= MOD_SHIFT;
            if (_winDown) mods |= MOD_WIN;

            // 只按了修饰键：等待主键，实时显示已按修饰键
            if (IsModifierOnlyKey(code) || code == Keys.None)
            {
                btnHotkey.Text = mods == 0
                    ? "请按组合键…（Esc 取消）"
                    : ModifiersPrefix(mods) + "…请按主键";
                return;
            }

            // 全局热键必须含至少一个修饰键，避免独占系统单键
            if (mods == 0)
            {
                btnHotkey.Text = "需含 Ctrl/Alt/Shift/Win，请再按…";
                return;
            }

            // 尝试提交新组合键
            uint oldMods = _hotkeyMods;
            Keys oldKey = _hotkeyKey;
            _hotkeyMods = mods;
            _hotkeyKey = code;

            // 保存新组合键即视为启用
            _hotkeyReady = false;
            chkCaptureHotkey.Checked = true;
            _hotkeyReady = true;

            if (!TryRefreshHotkeyRegistration(out var error))
            {
                // 注册失败：回滚到上一次可用配置
                _hotkeyMods = oldMods;
                _hotkeyKey = oldKey;
                TryRefreshHotkeyRegistration(out _);
                _recordingHotkey = false;
                _winDown = false;
                btnHotkey.BackColor = Color.FromArgb(245, 250, 255);
                btnHotkey.Text = FormatHotkey(oldMods, oldKey);
                UpdateCaptureButtonText();
                MessageBox.Show(this,
                    "该快捷键不可用，已保留原设置：\n" + error,
                    "快捷键冲突", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _recordingHotkey = false;
            _winDown = false;
            btnHotkey.BackColor = Color.FromArgb(245, 250, 255);
            btnHotkey.Text = FormatHotkey(mods, code);
            UpdateCaptureButtonText();
            PersistHotkeySettings();
        }

        /// <summary>仅修饰键/锁定键，不能作为热键主键，录制时继续等待</summary>
        private static bool IsModifierOnlyKey(Keys k)
        {
            return k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu
                || k == Keys.LControlKey || k == Keys.RControlKey
                || k == Keys.LShiftKey || k == Keys.RShiftKey
                || k == Keys.LMenu || k == Keys.RMenu
                || k == Keys.LWin || k == Keys.RWin
                || k == Keys.Capital || k == Keys.NumLock || k == Keys.Scroll;
        }

        // ---------- 组合键显示格式化 ----------

        private static string ModifiersPrefix(uint mods)
        {
            var sb = new StringBuilder();
            if ((mods & MOD_CONTROL) != 0) sb.Append("Ctrl + ");
            if ((mods & MOD_ALT) != 0) sb.Append("Alt + ");
            if ((mods & MOD_SHIFT) != 0) sb.Append("Shift + ");
            if ((mods & MOD_WIN) != 0) sb.Append("Win + ");
            return sb.ToString();
        }

        private static string FormatHotkey(uint mods, Keys key)
        {
            return ModifiersPrefix(mods) + KeyToDisplay(key);
        }

        private static string KeyToDisplay(Keys key)
        {
            if (key >= Keys.A && key <= Keys.Z)
                return ((char)('A' + (key - Keys.A))).ToString();
            if (key >= Keys.D0 && key <= Keys.D9)
                return ((char)('0' + (key - Keys.D0))).ToString();
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                return "Num" + (char)('0' + (key - Keys.NumPad0));

            switch (key)
            {
                case Keys.Space: return "Space";
                case Keys.Return: return "Enter";
                case Keys.Back: return "Backspace";
                case Keys.Delete: return "Delete";
                case Keys.Insert: return "Insert";
                case Keys.Home: return "Home";
                case Keys.End: return "End";
                case Keys.PageUp: return "PageUp";
                case Keys.PageDown: return "PageDown";
                case Keys.Left: return "←";
                case Keys.Right: return "→";
                case Keys.Up: return "↑";
                case Keys.Down: return "↓";
                case Keys.OemMinus: return "-";
                case Keys.Oemplus: return "=";
                case Keys.Oemcomma: return ",";
                case Keys.OemPeriod: return ".";
                case Keys.OemQuestion: return "/";
                case Keys.OemQuotes: return "'";
                case Keys.OemSemicolon: return ";";
                case Keys.OemOpenBrackets: return "[";
                case Keys.Oem6: return "]";
                case Keys.Oem5: return "\\";
                case Keys.Oemtilde: return "`";
                default: return key.ToString();
            }
        }

        // ============================== 加载图片到显示区（解析用） ==============================

        private void LoadImageForDecode(Bitmap bmp, string fileName)
        {
            _currentBitmap?.Dispose();
            _currentBitmap = bmp;
            picDisplay.Invalidate();
            lblFileName.Text = fileName ?? string.Empty;

            // 清空上次的解析结果
            txtFormat.Clear();
            rtbHex.Clear();
            rtbText.Clear();

            // 自动解析
            BtnDecode_Click(this, EventArgs.Empty);
        }

        // ============================== 生成逻辑 ==============================

        /// <summary>防抖计时器到期，执行挂起的生成请求</summary>
        private void DebounceTimer_Tick(object sender, EventArgs e)
        {
            _debounceTimer.Stop();
            _pendingGenerate = false;
            BtnGenerate_Click(this, EventArgs.Empty);
        }

        /// <summary>启动/重置防抖计时器（300ms 后生成）</summary>
        private void ScheduleDebouncedGenerate()
        {
            if (_suppressAutoGenerate || !_isGenerateMode)
                return;
            _pendingGenerate = true;
            _debounceTimer.Stop();
            _debounceTimer.Start();
        }

        /// <summary>内容变更时自动生成条码（防抖）</summary>
        private void TxtContent_TextChanged(object sender, EventArgs e)
        {
            ScheduleDebouncedGenerate();
        }

        /// <summary>条码类型/编码/宽高边距/百分比变更时自动重新生成（防抖）</summary>
        private void GenParam_Changed(object sender, EventArgs e)
        {
            if (_updatingDisplay) return;

            // 读取用户实际输入值
            _userWidth = (int)numWidth.Value;
            _userHeight = (int)numHeight.Value;
            _userPercent = Math.Max(0, Math.Min(100, int.TryParse(cmbPercent.Text, out int pv) ? pv : 0));

            // 互斥逻辑：
            // - 百分比>0 → 百分比模式，清零宽高并灰色禁用
            // - 百分比=0 且宽高均>0 → 显式模式
            // - 百分比=0 且宽高有任一=0 → 默认模式
            if (_userPercent > 0)
            {
                // 百分比模式：清零宽高
                if (_userWidth != 0 || _userHeight != 0)
                {
                    _updatingDisplay = true;
                    numWidth.Value = 0;
                    numHeight.Value = 0;
                    _userWidth = 0;
                    _userHeight = 0;
                    _updatingDisplay = false;
                }
                // 灰色禁用宽高
                numWidth.Enabled = false;
                numHeight.Enabled = false;
            }
            else
            {
                // 百分比为 0：允许设置宽高
                numWidth.Enabled = true;
                numHeight.Enabled = true;

                // 如果宽高只有一个 >0，另一个补 0 进入默认模式
                // （实际逻辑在 BtnGenerate_Click 中处理：宽高均>0 才是显式模式）
            }

            ScheduleDebouncedGenerate();
        }

        private void TxtContent_KeyDown(object sender, KeyEventArgs e)
        {
            // 输入内容后按回车直接预览条码
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                // 取消挂起的防抖请求，避免稍后重复生成
                if (_pendingGenerate)
                {
                    _debounceTimer.Stop();
                    _pendingGenerate = false;
                }
                BtnGenerate_Click(sender, e);
            }
        }

        private void BtnGenerate_Click(object sender, EventArgs e)
        {
            // 自动切到生成模式
            if (!_isGenerateMode)
            {
                cbMode.SelectedIndex = 0;
            }

            // 生成模式必须选定具体类型
            if (_selectedEntry == null)
            {
                MessageBox.Show(this, "请选择具体的条码类型。", "提示");
                return;
            }
            var entry = _selectedEntry;

            string content = txtContent.Text ?? string.Empty;
            int margin = (int)numMargin.Value;
            string encodingName = (string)cbEncoding.SelectedItem;

            // ---- 尺寸模式计算 ----
            // 优先级：宽高均>0 → 显式；百分比>0 → 百分比；均为0 → 默认尺寸
            int ctrlW = Math.Max(1, picDisplay.ClientSize.Width);
            int ctrlH = Math.Max(1, picDisplay.ClientSize.Height);
            bool isSquare = entry.Group2 == "等宽等高";
            int shortSide = Math.Min(ctrlW, ctrlH);

            int actualW, actualH;
            bool autoDisplay;

            if (_userWidth > 0 && _userHeight > 0)
            {
                actualW = _userWidth;
                actualH = _userHeight;
                autoDisplay = false;
            }
            else if (_userPercent > 0)
            {
                int pct = _userPercent;
                if (isSquare)
                    actualW = actualH = (int)(shortSide * pct / 100m);
                else
                {
                    actualW = (int)(ctrlW * pct / 100m);
                    actualH = (int)(ctrlH * pct / 100m);
                }
                autoDisplay = true;
            }
            else
            {
                // 默认模式：用固定合理尺寸生成，显示由 Paint 缩放
                if (isSquare)
                    actualW = actualH = 300;
                else
                {
                    actualW = 400;
                    actualH = 120;
                }
                autoDisplay = true;
            }

            actualW = Math.Max(1, actualW);
            actualH = Math.Max(1, actualH);

            try
            {
                _currentBitmap?.Dispose();
                _currentBitmap = BarcodeService.Generate(entry, content, actualW, actualH, margin, encodingName);

                // 自动模式：把计算出的值回显到控件（不触发事件、不覆盖 _user 值）
                if (autoDisplay)
                {
                    _updatingDisplay = true;
                    numWidth.Value = Math.Min(numWidth.Maximum, actualW);
                    numHeight.Value = Math.Min(numHeight.Maximum, actualH);
                    if (_userPercent == 0)
                        cmbPercent.Text = "100"; // 控件尺寸模式显示 100%
                    _updatingDisplay = false;
                }

                picDisplay.Invalidate();

                // 清空解析结果区
                txtFormat.Clear();
                rtbHex.Clear();
                rtbText.Clear();
            }
            catch (Exception ex)
            {
                _currentBitmap?.Dispose();
                _currentBitmap = null;
                picDisplay.Invalidate();
                // 启动初始化时静默跳过，用户操作时才提示
                if (!_isInitializing)
                    MessageBox.Show(this, "生成失败：\n" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (_currentBitmap == null || !_isGenerateMode)
            {
                MessageBox.Show(this, "请先生成条码。", "提示");
                return;
            }
            using (var sfd = new SaveFileDialog
            {
                Filter = "PNG 图片|*.png|JPEG 图片|*.jpg|BMP 图片|*.bmp",
                FileName = "barcode.png",
            })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    ImageFormat fmt = ImageFormat.Png;
                    string ext = System.IO.Path.GetExtension(sfd.FileName).ToLower();
                    if (ext == ".jpg" || ext == ".jpeg") fmt = ImageFormat.Jpeg;
                    else if (ext == ".bmp") fmt = ImageFormat.Bmp;

                    // 裁掉纯白边框，只保存条码区域
                    using (var cropped = CropWhitespace(_currentBitmap))
                    {
                        cropped.Save(sfd.FileName, fmt);
                    }
                    MessageBox.Show(this, "已保存：" + sfd.FileName, "完成");
                }
            }
        }

        /// <summary>
        /// 裁剪图片四周的纯白边框，返回只含条码内容的紧凑图片。
        /// </summary>
        private static Bitmap CropWhitespace(Bitmap src)
        {
            int w = src.Width;
            int h = src.Height;

            // 统一转为 32bppArgb 处理，避免不同像素格式 stride 不一致
            var fmt = PixelFormat.Format32bppArgb;
            var data = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, fmt);
            int stride = data.Stride;
            byte[] pixels = new byte[stride * h];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            src.UnlockBits(data);

            // 32bppArgb：每像素 4 字节 (B, G, R, A)
            bool IsWhite(int x, int y)
            {
                int off = y * stride + x * 4;
                return pixels[off] >= 240 && pixels[off + 1] >= 240 && pixels[off + 2] >= 240;
            }

            int top = 0, bottom = h, left = 0, right = w;

            // 上
            for (int y = 0; y < h; y++)
            {
                bool found = false;
                for (int x = 0; x < w; x++)
                    if (!IsWhite(x, y)) { found = true; break; }
                if (found) { top = y; break; }
            }
            // 下
            for (int y = h - 1; y >= 0; y--)
            {
                bool found = false;
                for (int x = 0; x < w; x++)
                    if (!IsWhite(x, y)) { found = true; break; }
                if (found) { bottom = y + 1; break; }
            }
            // 左
            for (int x = 0; x < w; x++)
            {
                bool found = false;
                for (int y = top; y < bottom; y++)
                    if (!IsWhite(x, y)) { found = true; break; }
                if (found) { left = x; break; }
            }
            // 右
            for (int x = w - 1; x >= 0; x--)
            {
                bool found = false;
                for (int y = top; y < bottom; y++)
                    if (!IsWhite(x, y)) { found = true; break; }
                if (found) { right = x + 1; break; }
            }

            // 按图片 DPI 计算保留边距（目标 2.5mm），不超出原图边界
            float dpi = Math.Max(1, Math.Min(src.HorizontalResolution, src.VerticalResolution));
            int pad = (int)Math.Round(2.5f / 25.4f * dpi); // 2.5mm → 像素
            left = Math.Max(0, left - pad);
            top = Math.Max(0, top - pad);
            right = Math.Min(w, right + pad);
            bottom = Math.Min(h, bottom + pad);

            int cropW = right - left;
            int cropH = bottom - top;
            if (cropW <= 0 || cropH <= 0) return src; // 全白，不裁

            var dst = new Bitmap(cropW, cropH, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(dst))
            {
                g.DrawImage(src, new Rectangle(0, 0, cropW, cropH),
                    new Rectangle(left, top, cropW, cropH), GraphicsUnit.Pixel);
            }
            return dst;
        }

        // ============================== 解析逻辑 ==============================

        private void BtnUpload_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog
            {
                Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tiff|所有文件|*.*",
            })
            {
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        var bmp = new Bitmap(ofd.FileName);
                        LoadImageForDecode(bmp, System.IO.Path.GetFileName(ofd.FileName));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "加载图片失败：\n" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void BtnDecode_Click(object sender, EventArgs e)
        {
            if (_currentBitmap == null)
            {
                MessageBox.Show(this, "请先上传条码图片。", "提示");
                return;
            }

            string encodingName = (string)cbEncoding.SelectedItem;
            Encoding enc = BarcodeDefinitions.GetEncoding(encodingName);

            try
            {
                // 确定指定的格式名（null = 自动检测，排除易误判格式如 Pharmacode）
                string formatName = _parseEntry?.FormatName;

                // 1) 评估图片质量
                var quality = BarcodeService.AnalyzeImage(_currentBitmap);
                string warning = quality.Warning;

                // 2) 多码识别（把用户选择的字符集传给 ZXing：未声明编码的条码按此解码）
                var results = BarcodeService.DecodeMultiple(_currentBitmap, formatName, encodingName, out string internalError);
                // 过滤掉空结果
                if (results == null || results.Count == 0)
                {
                    txtFormat.Clear();
                    string msg = "（未识别到条码）\r\n\r\n已自动尝试：原图识别、旋转/反色识别、对比度增强、缩放识别。\r\n\r\n建议：\r\n1. 确认图片中条码完整、清晰、无遮挡；\r\n2. 照片模糊或反光请重新拍摄；\r\n3. 在右侧指定正确的条码类型后重新上传（可提高识别率）；\r\n4. 条码在图中占比过小时，裁剪出条码区域再上传。";
                    if (!string.IsNullOrEmpty(internalError))
                    {
                        msg += "\r\n\r\n解码库在处理该图像时出现内部错误（已自动跳过并尝试其他识别方式）：\r\n"
                             + internalError + "\r\n该错误通常表示条码符号部分损坏、印刷不标准或为特殊规格，建议裁剪放大条码区域后重试。";
                    }
                    if (!string.IsNullOrEmpty(warning))
                        msg += "\r\n\r\n图片质量提示：\r\n" + warning;
                    rtbText.Text = msg;
                    rtbHex.Clear();
                    return;
                }

                // 3) 单结果直接显示
                DecodeResult selected;
                if (results.Count == 1)
                {
                    selected = results[0];
                }
                else
                {
                    // 多个结果，让用户选择
                    using (var picker = new frmMultiResultPicker(results, _currentBitmap, enc))
                    {
                        if (picker.ShowDialog(this) != DialogResult.OK || picker.SelectedIndex < 0)
                        {
                            txtFormat.Clear();
                            rtbText.Text = $"（检测到 {results.Count} 个条码，已取消选择）";
                            rtbHex.Clear();
                            return;
                        }
                        selected = results[picker.SelectedIndex];
                    }
                }

                // 4) 显示选中结果
                txtFormat.Text = FormatToDisplay(selected.FormatName);

                // 内容字节：优先用 ZXing 提供的纯净载荷（BYTE_SEGMENTS，已剔除 ECI/模式/填充）；
                // 一维码等没有该元数据时，用文本按所选编码反推
                byte[] payload = selected.PayloadBytes;
                if (payload == null || payload.Length == 0)
                    payload = enc.GetBytes(selected.Text ?? string.Empty);

                // 判断是否识别到条码但内容为空
                string zxingText = selected.Text ?? string.Empty;
                bool emptyContent = string.IsNullOrEmpty(zxingText)
                    && (selected.PayloadBytes == null || selected.PayloadBytes.Length == 0)
                    && (selected.RawBytes == null || selected.RawBytes.Length == 0);

                // 16 进制：展示内容载荷字节（不是含封装的 RawBytes/码词）
                rtbHex.Text = BytesToHex(payload);
                if (emptyContent)
                    rtbHex.Text = "（未解析出原始字节数据）";

                var sb = new StringBuilder();
                if (emptyContent)
                {
                    // 识别到条码但内容为空
                    sb.AppendLine($"（已识别到 {FormatToDisplay(selected.FormatName)} 条码，但未解析出文本内容）");
                    sb.AppendLine();
                    sb.AppendLine("可能原因：");
                    sb.AppendLine("1. 条码内容本身为空或只有空白字符；");
                    sb.AppendLine("2. 图片中的条码破损/模糊，部分数据未解码；");
                    sb.AppendLine("3. 当前编码不匹配，可尝试切换其他编码后重新上传解析。");
                }
                else
                {
                    // ZXing 的 Text 即唯一权威结果：
                    //  - 码内带 ECI 声明（本工具生成的二维码）：ZXing 按声明解码，必然正确；
                    //  - 码内无声明（老式 GBK 码等）：按上方"编码"下拉框所选字符集解码，
                    //    若出现乱码，直接切换编码即会自动重新解析，无需再次上传。
                    sb.AppendLine(zxingText);
                    sb.AppendLine();
                    sb.AppendLine($"（解码编码：{encodingName}；如乱码请切换编码重试）");
                }

                if (results.Count > 1)
                {
                    sb.AppendLine();
                    sb.AppendLine($"（共检测到 {results.Count} 个条码，已选择第 {results.IndexOf(selected) + 1} 个）");
                }

                if (!string.IsNullOrEmpty(warning))
                {
                    sb.AppendLine();
                    sb.AppendLine("【图片质量提示】");
                    sb.AppendLine(warning + "（已做预处理优化识别）");
                }

                rtbText.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "解析失败：\n" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string BytesToHex(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return string.Empty;
            var sb = new StringBuilder(bytes.Length * 3);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(bytes[i].ToString("X2"));
                sb.Append(' ');
                if ((i + 1) % 16 == 0) sb.AppendLine();
            }
            return sb.ToString().TrimEnd();
        }

        /// <summary>
        /// 将 ZXing 的格式枚举名映射为用户友好的显示名（如 QR_CODE → QR）。
        /// 优先从 BarcodeDefinitions 查找匹配项，找不到则用内置映射兜底。
        /// </summary>
        private static string FormatToDisplay(string formatName)
        {
            if (string.IsNullOrEmpty(formatName)) return "未知";

            // 优先从已定义的条目中查找匹配（按 FormatName）
            var entry = BarcodeDefinitions.Entries.FirstOrDefault(e => e.FormatName == formatName);
            if (entry != null) return entry.Display;

            // 内置兜底映射
            switch (formatName)
            {
                case "QR_CODE":      return "QR 码";
                case "DATA_MATRIX":  return "DataMatrix";
                case "AZTEC":         return "AZTEC";
                case "PDF_417":       return "PDF417";
                case "MAXICODE":      return "MaxiCode";
                case "CODE_128":      return "CODE128";
                case "CODE_39":       return "CODE39";
                case "CODE_93":       return "CODE93";
                case "CODABAR":       return "Codabar";
                case "EAN_13":        return "EAN-13";
                case "EAN_8":         return "EAN-8";
                case "UPC_A":         return "UPC-A";
                case "UPC_E":         return "UPC-E";
                case "UPC_EAN_EXTENSION": return "UPC/EAN 扩展";
                case "ITF":           return "ITF14";
                case "MSI":           return "MSI";
                case "PLESSEY":       return "Plessey";
                case "RSS_14":        return "RSS-14 (GS1 DataBar)";
                case "RSS_EXPANDED":  return "RSS Expanded";
                case "PHARMA_CODE":   return "Pharmacode";
                case "IMB":           return "IMB";
                case "All_1D":        return "一维码（全部）";
                default:              return formatName;
            }
        }
    }
}
