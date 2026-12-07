using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BarcodeTool
{
    /// <summary>
    /// 屏幕区域截图窗体：覆盖整个虚拟屏幕（支持多显示器），鼠标框选区域。
    /// 用法：ShowDialog() 返回 OK 时取 ResultImage（独立位图副本）；Cancel 表示取消。
    /// 坐标说明：进程为 PerMonitorV2 DPI 感知，窗体边界、鼠标坐标、CopyFromScreen
    /// 均为物理像素，坐标系一致，无需额外缩放换算。
    /// 抓屏时机：窗体先以 Opacity=0 显示，等待 150ms（调用方在此期间隐藏主窗口、
    /// 下层窗口完成重绘）后再 CopyFromScreen，避免把本程序拍进截图。
    /// </summary>
    public partial class frmScreenCapture : Form
    {
        private Bitmap _screenBmp;
        private Point _start;
        private Rectangle _selection;
        private bool _selecting;
        private bool _hasSelection;
        private bool _ready;
        private System.Windows.Forms.Timer _initTimer;

        /// <summary>框选完成后的截图（独立副本，调用方负责释放）；取消时为 null</summary>
        public Bitmap ResultImage { get; private set; }

        public frmScreenCapture()
        {
            InitializeComponent();

            // 运行期属性（不写入 Designer，避免影响设计视图）
            Bounds = SystemInformation.VirtualScreen;
            DoubleBuffered = true;
            Opacity = 0;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // 延迟抓屏：等主窗口隐藏、屏幕重绘稳定
            _initTimer = new System.Windows.Forms.Timer { Interval = 150 };
            _initTimer.Tick += InitTimer_Tick;
            _initTimer.Start();
        }

        private void InitTimer_Tick(object sender, EventArgs e)
        {
            _initTimer.Stop();
            // 抓屏失败（锁屏/远程会话断开/显卡驱动异常等）时直接取消截图，不抛异常
            try
            {
                CaptureVirtualScreen();
            }
            catch (Exception ex)
            {
                ErrorLog.Write(ex, "截图窗体抓屏失败");
                MessageBox.Show(this, "屏幕抓取失败：\n" + ex.Message, "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }
            _ready = true;
            Opacity = 1;
            Invalidate();
        }

        /// <summary>截取整个虚拟屏幕（含多显示器），原点为虚拟屏幕左上角</summary>
        private void CaptureVirtualScreen()
        {
            var vs = SystemInformation.VirtualScreen;
            _screenBmp = new Bitmap(vs.Width, vs.Height);
            using (var g = Graphics.FromImage(_screenBmp))
            {
                g.CopyFromScreen(vs.X, vs.Y, 0, 0, vs.Size, CopyPixelOperation.SourceCopy);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;

            if (_ready && _screenBmp != null)
            {
                g.DrawImageUnscaled(_screenBmp, 0, 0);

                using var dimBrush = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
                if (_hasSelection)
                {
                    var r = _selection;
                    // 选区外四块变暗区域
                    g.FillRectangle(dimBrush, 0, 0, ClientSize.Width, r.Top);
                    g.FillRectangle(dimBrush, 0, r.Bottom, ClientSize.Width, ClientSize.Height - r.Bottom);
                    g.FillRectangle(dimBrush, 0, r.Top, r.Left, r.Height);
                    g.FillRectangle(dimBrush, r.Right, r.Top, ClientSize.Width - r.Right, r.Height);

                    // 蓝色选区边框
                    using var pen = new Pen(Color.FromArgb(0, 174, 255), 1.5f);
                    g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
                    DrawCornerHandles(g, r);
                    DrawSizeTip(g, r, $"{r.Width} × {r.Height}");
                }
                else
                {
                    g.FillRectangle(dimBrush, ClientRectangle);
                    DrawCenterHint(g, "按住鼠标左键框选条码区域    ESC / 右键取消");
                }
            }

            base.OnPaint(e);
        }

        private static void DrawCornerHandles(Graphics g, Rectangle r)
        {
            const int len = 10;
            using var pen = new Pen(Color.FromArgb(0, 174, 255), 2.5f);
            // 四角 L 形强化标记
            g.DrawLines(pen, new[]
            {
                new Point(r.X, r.Y + len), new Point(r.X, r.Y), new Point(r.X + len, r.Y)
            });
            g.DrawLines(pen, new[]
            {
                new Point(r.Right - len, r.Y), new Point(r.Right - 1, r.Y), new Point(r.Right - 1, r.Y + len)
            });
            g.DrawLines(pen, new[]
            {
                new Point(r.X, r.Bottom - len), new Point(r.X, r.Bottom - 1), new Point(r.X + len, r.Bottom - 1)
            });
            g.DrawLines(pen, new[]
            {
                new Point(r.Right - len, r.Bottom - 1), new Point(r.Right - 1, r.Bottom - 1), new Point(r.Right - 1, r.Bottom - len)
            });
        }

        private static void DrawSizeTip(Graphics g, Rectangle r, string text)
        {
            using var font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Pixel);
            var size = g.MeasureString(text, font);
            float padX = 6, padY = 3;
            float w = size.Width + padX * 2;
            float h = size.Height + padY * 2;

            // 默认显示在选区上方，空间不足时放下方
            float x = r.X;
            float y = r.Y - h - 4;
            if (y < 0) y = r.Bottom + 4;

            using var bg = new SolidBrush(Color.FromArgb(0, 120, 200));
            g.FillRectangle(bg, x, y, w, h);
            using var fg = new SolidBrush(Color.White);
            g.DrawString(text, font, fg, x + padX, y + padY);
        }

        private static void DrawCenterHint(Graphics g, string text)
        {
            using var font = new Font("Microsoft YaHei UI", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            var size = g.MeasureString(text, font);
            float x = (g.VisibleClipBounds.Width - size.Width) / 2;
            float y = (g.VisibleClipBounds.Height - size.Height) / 2;
            using var shadow = new SolidBrush(Color.FromArgb(160, 0, 0, 0));
            g.DrawString(text, font, shadow, x + 1, y + 1);
            using var fg = new SolidBrush(Color.White);
            g.DrawString(text, font, fg, x, y);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!_ready) return;

            if (e.Button == MouseButtons.Right)
            {
                CancelCapture();
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                _selecting = true;
                _start = e.Location;
                _selection = new Rectangle(e.Location, Size.Empty);
                _hasSelection = false;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_ready || !_selecting) return;

            _selection = NormalizeRect(_start, e.Location);
            _hasSelection = _selection.Width > 0 || _selection.Height > 0;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_ready || !_selecting || e.Button != MouseButtons.Left) return;
            _selecting = false;

            // 选区过小视为误触，取消
            if (!_hasSelection || _selection.Width < 3 || _selection.Height < 3)
            {
                CancelCapture();
                return;
            }

            var rect = _selection;
            rect.Intersect(new Rectangle(0, 0, _screenBmp.Width, _screenBmp.Height));
            if (rect.Width < 3 || rect.Height < 3)
            {
                CancelCapture();
                return;
            }

            ResultImage = _screenBmp.Clone(rect, _screenBmp.PixelFormat);
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!_ready) return;
            if (e.KeyCode == Keys.Escape)
            {
                CancelCapture();
            }
        }

        private void CancelCapture()
        {
            _selecting = false;
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            // ResultImage 是 Clone 出的独立副本，这里只释放整屏截图
            _screenBmp?.Dispose();
            _screenBmp = null;
        }

        private static Rectangle NormalizeRect(Point a, Point b)
        {
            int x = Math.Min(a.X, b.X);
            int y = Math.Min(a.Y, b.Y);
            int w = Math.Abs(a.X - b.X);
            int h = Math.Abs(a.Y - b.Y);
            return new Rectangle(x, y, w, h);
        }
    }
}
