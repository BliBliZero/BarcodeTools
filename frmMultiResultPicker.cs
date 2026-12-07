using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace BarcodeTool
{
    public partial class frmMultiResultPicker : Form
    {
        private readonly List<DecodeResult> _results;
        private readonly Bitmap _sourceBitmap;
        private readonly Encoding _encoding;

        // 每个编号在图片坐标系中的圆心（用于命中检测）
        private readonly List<PointF> _badgeCenters = new List<PointF>();
        private float _badgeRadius;

        /// <summary>用户选择的结果索引，-1 表示取消</summary>
        public int SelectedIndex { get; private set; } = -1;

        public frmMultiResultPicker(List<DecodeResult> results, Bitmap sourceBitmap, Encoding encoding)
        {
            InitializeComponent();

            _results = results;
            _sourceBitmap = sourceBitmap;
            _encoding = encoding;

            DrawAnnotatedImage();
        }

        /// <summary>在原图上为每个条码画红框和编号</summary>
        private void DrawAnnotatedImage()
        {
            if (_sourceBitmap == null) return;

            var bmp = new Bitmap(_sourceBitmap);
            _badgeCenters.Clear();
            // 编号圆大小随图片尺寸自适应
            float badgeSize = Math.Max(24f, Math.Min(bmp.Width, bmp.Height) / 22f);
            _badgeRadius = badgeSize / 2f;

            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var font = new Font("Arial", badgeSize * 1.1f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var borderPen = new Pen(Color.Red, Math.Max(4f, badgeSize / 6f)))
                using (var fillBrush = new SolidBrush(Color.FromArgb(230, 220, 30, 30)))
                using (var textBrush = new SolidBrush(Color.White))
                using (var sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                })
                {
                    for (int i = 0; i < _results.Count; i++)
                    {
                        var rect = _results[i].Bounds;
                        if (rect.IsEmpty) continue;

                        // 红框标出条码范围
                        g.DrawRectangle(borderPen, rect.X, rect.Y, rect.Width, rect.Height);

                        // 编号圆（放在框左上角，超出图片边界时移到框内）
                        float cx = rect.X;
                        float cy = rect.Y;
                        if (cx - _badgeRadius < 0 || cy - _badgeRadius < 0)
                        {
                            cx = rect.X + _badgeRadius + 4;
                            cy = rect.Y + _badgeRadius + 4;
                        }
                        _badgeCenters.Add(new PointF(cx, cy));

                        var badgeRect = new RectangleF(cx - _badgeRadius, cy - _badgeRadius, badgeSize, badgeSize);
                        g.FillEllipse(fillBrush, badgeRect);
                        g.DrawString((i + 1).ToString(), font, textBrush, badgeRect, sf);
                    }
                }
            }

            picPreview.Image?.Dispose();
            picPreview.Image = bmp;
        }

        /// <summary>将鼠标坐标换算为图片坐标（Zoom 模式含居中偏移）</summary>
        private bool TryToImageCoords(Point mousePt, out PointF imgPt)
        {
            imgPt = PointF.Empty;
            if (picPreview.Image == null) return false;

            float imgW = picPreview.Image.Width;
            float imgH = picPreview.Image.Height;
            float boxW = picPreview.ClientSize.Width;
            float boxH = picPreview.ClientSize.Height;
            float scale = Math.Min(boxW / imgW, boxH / imgH);
            float offsetX = (boxW - imgW * scale) / 2f;
            float offsetY = (boxH - imgH * scale) / 2f;

            imgPt = new PointF((mousePt.X - offsetX) / scale, (mousePt.Y - offsetY) / scale);
            return true;
        }

        /// <summary>
        /// 命中检测：返回命中的编号索引，未命中返回 -1。
        /// 优先检测编号圆圈，其次检测条码红框区域（红框略外扩方便点中）
        /// </summary>
        private int HitTest(Point mousePt)
        {
            if (!TryToImageCoords(mousePt, out var p)) return -1;

            // 优先：编号圆圈（命中半径为编号的 1.8 倍）
            float hit = _badgeRadius * 1.8f;
            for (int i = 0; i < _badgeCenters.Count; i++)
            {
                float dx = p.X - _badgeCenters[i].X;
                float dy = p.Y - _badgeCenters[i].Y;
                if (dx * dx + dy * dy <= hit * hit) return i;
            }

            // 其次：整个红框矩形区域（外扩 5% 边距）
            for (int i = 0; i < _results.Count; i++)
            {
                var rect = _results[i].Bounds;
                if (rect.IsEmpty) continue;
                float pad = Math.Max(8f, Math.Min(rect.Width, rect.Height) * 0.05f);
                if (p.X >= rect.X - pad && p.X <= rect.Right + pad &&
                    p.Y >= rect.Y - pad && p.Y <= rect.Bottom + pad)
                    return i;
            }
            return -1;
        }

        private void PicPreview_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            int idx = HitTest(e.Location);
            if (idx >= 0)
            {
                SelectedIndex = idx;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void PicPreview_MouseMove(object sender, MouseEventArgs e)
        {
            picPreview.Cursor = HitTest(e.Location) >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 只释放标注图（原图归调用方管理，不能释放）
            var img = picPreview.Image;
            picPreview.Image = null;
            img?.Dispose();
            base.OnFormClosing(e);
        }
    }
}
