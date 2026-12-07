using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using ZXing;
using ZXing.Common;
using ZXing.OneD;
using ZXing.Windows.Compatibility;

namespace BarcodeTool
{
    /// <summary>
    /// 解析结果
    /// </summary>
    public class DecodeResult
    {
        public bool Success { get; set; }
        public string FormatName { get; set; }
        public string Text { get; set; }
        public byte[] RawBytes { get; set; }
        /// <summary>
        /// 纯净的载荷字节（已去除 ECI 声明、模式/长度、填充等位流封装）。
        /// 主要用于 2D 码：取自 BYTE_SEGMENTS 元数据；取不到时为 null（调用方可回退为 Text 的编码字节）。
        /// 注意：RawBytes 对 QR 是整条位流、对 CODE128 等一维码是码词值，均不能直接按文本编码解码。
        /// </summary>
        public byte[] PayloadBytes { get; set; }
        /// <summary>结果在原图上的大致位置（百分比坐标）</summary>
        public RectangleF Bounds { get; set; }
    }

    /// <summary>
    /// 图片质量评估
    /// </summary>
    public class ImageQualityInfo
    {
        /// <summary>平均亮度 (0~255)</summary>
        public double AverageBrightness { get; set; }

        /// <summary>是否光线不足</summary>
        public bool IsTooDark => AverageBrightness < 50;

        /// <summary>是否过曝</summary>
        public bool IsTooBright => AverageBrightness > 230;

        /// <summary>对比度（亮度标准差）</summary>
        public double Contrast { get; set; }

        /// <summary>是否对比度过低（模糊）</summary>
        public bool IsLowContrast => Contrast < 15;

        /// <summary>建议描述</summary>
        public string Warning
        {
            get
            {
                var sb = new StringBuilder();
                if (IsTooDark) sb.Append("光线不足，");
                if (IsTooBright) sb.Append("过曝，");
                if (IsLowContrast) sb.Append("对比度低，");
                return sb.Length > 0 ? sb.ToString().TrimEnd('，') : null;
            }
        }
    }

    /// <summary>
    /// 封装所有 ZXing 调用，避免窗体代码直接引用 ZXing 命名空间
    /// </summary>
    public static class BarcodeService
    {
        /// <summary>将格式名（字符串）转换为 ZXing 的 BarcodeFormat 枚举</summary>
        private static BarcodeFormat ParseFormat(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            return (BarcodeFormat)Enum.Parse(typeof(BarcodeFormat), name);
        }

        /// <summary>检测字符串是否含非 ASCII 字符（如中文）</summary>
        private static bool HasNonAscii(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
                if (c > 127) return true;
            return false;
        }

        /// <summary>仅支持识别的格式：ZXing 未提供对应编码器，生成必然失败</summary>
        private static readonly HashSet<string> ParseOnlyFormats = new HashSet<string>
        {
            "MAXICODE", "IMB", "RSS_14", "RSS_EXPANDED", "UPC_EAN_EXTENSION"
        };

        /// <summary>
        /// 生成条码
        /// </summary>
        public static Bitmap Generate(BarcodeEntry entry, string content, int width, int height, int margin, string encodingName)
        {
            // 仅识别类型：ZXing 未提供编码器，生成必然失败，提前给出中文提示
            if (ParseOnlyFormats.Contains(entry.FormatName))
                throw new ArgumentException($"{entry.Display}：仅支持识别，不支持生成。");

            if (entry.IsPharmacode)
            {
                if (!long.TryParse(content.Trim(), out long num))
                    throw new ArgumentException("Pharmacode 内容必须为纯数字。");
                // 几何参数会在生成器内按验证过的比例强制覆盖，此处传入基准窄条宽度
                return PharmacodeGenerator.Generate(num, narrow: 4, wide: 12, gap: 8, height: Math.Max(40, height));
            }

            // 码制内容前置校验：在 ZXing 抛出英文异常前给出用户友好的中文提示
            ValidateContent(entry, content);

            // MSI 追加校验位
            if (!string.IsNullOrEmpty(entry.MsiVariant))
                content = MsiHelper.AppendChecksum(entry.MsiVariant, content);

            // EAN/UPC 系列对静区（两侧留白）要求高，页边距过小时解码器无法识别，强制至少 4 模块
            if (entry.FormatName == "EAN_13" || entry.FormatName == "EAN_8" ||
                entry.FormatName == "UPC_A" || entry.FormatName == "UPC_E")
            {
                margin = Math.Max(margin, 4);
            }

            EncodingOptions options;

            // CODE128 代码集
            if (entry.FormatName == "CODE_128" && !string.IsNullOrEmpty(entry.CodeSet))
            {
                var co = new Code128EncodingOptions
                {
                    Width = width,
                    Height = height,
                    Margin = margin,
                };
                co.ForceCodeset = (Code128EncodingOptions.Codesets)Enum.Parse(
                    typeof(Code128EncodingOptions.Codesets), entry.CodeSet);
                options = co;
            }
            else
            {
                options = new EncodingOptions
                {
                    Width = width,
                    Height = height,
                    Margin = margin,
                };
            }

            // 不写 ECI 声明：让解码端依赖 CHARACTER_SET 提示或用户手动选编码
            options.Hints[EncodeHintType.DISABLE_ECI] = true;

            // DataMatrix 形状：等宽等高条目强制正方形，矩形条目强制矩形
            if (entry.FormatName == "DATA_MATRIX" && !string.IsNullOrEmpty(entry.DmShape))
            {
                options.Hints[EncodeHintType.DATA_MATRIX_SHAPE] =
                    entry.DmShape == "RECTANGLE"
                        ? ZXing.Datamatrix.Encoder.SymbolShapeHint.FORCE_RECTANGLE
                        : ZXing.Datamatrix.Encoder.SymbolShapeHint.FORCE_SQUARE;
            }

            // 一维码不支持非 ASCII 字符（中文等），提前给出清晰提示
            bool is2D = entry.Group1 == "二维码";
            if (!is2D && HasNonAscii(content))
                throw new ArgumentException(
                    $"{entry.Display} 是一维码，仅支持英文、数字和基本标点（ASCII），\n" +
                    $"无法编码中文字符。\n\n" +
                    $"解决方法：\n" +
                    $"1. 切换到二维码类型（QR / DataMatrix / AZTEC）即可编码中文；\n" +
                    $"2. 或将内容改为纯英文/数字。");

            // 二维码：手动按用户选定编码转字节，再经 ISO-8859-1 透传给 ZXing，
            // 确保码图中存储的是用户选定编码的字节（而非 ZXing 默认 UTF-8）
            if (is2D && !string.IsNullOrEmpty(encodingName) &&
                !string.Equals(encodingName, "ISO-8859-1", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var enc = Encoding.GetEncoding(encodingName);
                    var iso = Encoding.GetEncoding("ISO-8859-1");
                    byte[] rawBytes = enc.GetBytes(content);
                    content = iso.GetString(rawBytes);
                    options.Hints[EncodeHintType.CHARACTER_SET] = "ISO-8859-1";
                }
                catch
                {
                    // 编码不支持：已知业务情况，回退原行为
                    options.Hints[EncodeHintType.CHARACTER_SET] = encodingName;
                }
            }
            else
            {
                options.Hints[EncodeHintType.CHARACTER_SET] = encodingName;
            }

            var writer = new BarcodeWriter
            {
                Format = ParseFormat(entry.FormatName),
                Options = options,
            };
            try
            {
                return new Bitmap(writer.Write(content));
            }
            catch (ArgumentException ex) when (entry.FormatName == "DATA_MATRIX" && entry.DmShape == "RECTANGLE")
            {
                // FORCE_RECTANGLE 下内容超出所有矩形符号容量时 ZXing 抛英文异常，转成中文提示
                throw new ArgumentException(
                    "内容超出 DataMatrix 矩形符号的容量上限，请缩短内容或改用正方形 DataMatrix。", ex);
            }
        }

        /// <summary>
        /// 码制内容前置校验：在 ZXing 抛出英文异常前给出用户友好的中文提示
        /// </summary>
        private static void ValidateContent(BarcodeEntry entry, string content)
        {
            bool digits = IsAllDigits(content);
            switch (entry.FormatName)
            {
                case "CODE_128" when entry.CodeSet == "C":
                    if (!digits || content.Length % 2 != 0)
                        throw new ArgumentException("CODE128 C 代码集要求内容为偶数位纯数字（如 12345678）。");
                    break;

                case "EAN_13":
                    if (!digits || (content.Length != 12 && content.Length != 13))
                        throw new ArgumentException("EAN-13 内容必须为 12 或 13 位纯数字（输入 12 位时自动计算校验位）。");
                    if (content.Length == 13 && !CheckStandardUPCEANChecksum(content))
                        throw new ArgumentException("EAN-13 校验位不正确，请核对最后一位数字（输入前 12 位可自动计算校验位）。");
                    break;

                case "EAN_8":
                    if (!digits || (content.Length != 7 && content.Length != 8))
                        throw new ArgumentException("EAN-8 内容必须为 7 或 8 位纯数字（输入 7 位时自动计算校验位）。");
                    if (content.Length == 8 && !CheckStandardUPCEANChecksum(content))
                        throw new ArgumentException("EAN-8 校验位不正确，请核对最后一位数字（输入前 7 位可自动计算校验位）。");
                    break;

                case "UPC_A":
                    if (!digits || (content.Length != 11 && content.Length != 12))
                        throw new ArgumentException("UPC-A 内容必须为 11 或 12 位纯数字（输入 11 位时自动计算校验位）。");
                    if (content.Length == 12 && !CheckStandardUPCEANChecksum(content))
                        throw new ArgumentException("UPC-A 校验位不正确，请核对最后一位数字（输入前 11 位可自动计算校验位）。");
                    break;

                case "UPC_E":
                    if (!digits || (content.Length != 7 && content.Length != 8))
                        throw new ArgumentException("UPC-E 内容必须为 7 或 8 位纯数字（输入 7 位时自动计算校验位）。");
                    if (content[0] != '0' && content[0] != '1')
                        throw new ArgumentException("UPC-E 的首位（数字系统位）只能是 0 或 1。");
                    if (content.Length == 8 && !CheckStandardUPCEANChecksum(ConvertUPCEtoUPCA(content)))
                        throw new ArgumentException("UPC-E 校验位不正确，请核对最后一位数字（输入前 7 位可自动计算校验位）。");
                    break;

                case "ITF":
                    if (!digits || content.Length % 2 != 0)
                        throw new ArgumentException("ITF14 内容必须为偶数位纯数字（标准 ITF-14 为 14 位）。");
                    break;
            }
        }

        private static bool IsAllDigits(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
                if (c < '0' || c > '9') return false;
            return true;
        }

        /// <summary>UPC/EAN 家族校验位校验（含校验位的完整串，模 10 加权），与 ZXing 解码端一致</summary>
        private static bool CheckStandardUPCEANChecksum(string s)
        {
            int sum = 0;
            for (int i = s.Length - 2; i >= 0; i -= 2) sum += (s[i] - '0') * 3;
            for (int i = s.Length - 3; i >= 0; i -= 2) sum += s[i] - '0';
            return (1000 - sum) % 10 == s[s.Length - 1] - '0';
        }

        /// <summary>UPC-E 展开为 UPC-A（与 ZXing UPCEReader.convertUPCEtoUPCA 一致）</summary>
        private static string ConvertUPCEtoUPCA(string upce)
        {
            string text = upce.Substring(1, 6);
            var sb = new StringBuilder(12);
            sb.Append(upce[0]);
            char c = text[5];
            switch (c)
            {
                case '0':
                case '1':
                case '2':
                    sb.Append(text, 0, 2).Append(c).Append("0000").Append(text, 2, 3);
                    break;
                case '3':
                    sb.Append(text, 0, 3).Append("00000").Append(text, 3, 2);
                    break;
                case '4':
                    sb.Append(text, 0, 4).Append("00000").Append(text[4]);
                    break;
                default:
                    sb.Append(text, 0, 5).Append("0000").Append(c);
                    break;
            }
            if (upce.Length >= 8)
                sb.Append(upce[7]);
            return sb.ToString();
        }

        /// <summary>
        /// 评估图片质量（亮度、对比度）
        /// </summary>
        public static ImageQualityInfo AnalyzeImage(Bitmap bitmap)
        {
            // 缩小采样，避免大图耗时
            int sampleW = Math.Min(80, bitmap.Width);
            int sampleH = Math.Min(80, bitmap.Height);
            using (var small = new Bitmap(sampleW, sampleH, PixelFormat.Format24bppRgb))
            using (var g = Graphics.FromImage(small))
            {
                g.DrawImage(bitmap, 0, 0, sampleW, sampleH);

                var data = small.LockBits(
                    new Rectangle(0, 0, sampleW, sampleH),
                    ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);

                int bytes = sampleW * sampleH * 3;
                byte[] rgb = new byte[bytes];
                Marshal.Copy(data.Scan0, rgb, 0, bytes);
                small.UnlockBits(data);

                double sum = 0;
                double sumSq = 0;
                int n = sampleW * sampleH;
                for (int i = 0; i < bytes; i += 3)
                {
                    // 灰度 = 0.299R + 0.587G + 0.114B
                    double gray = 0.299 * rgb[i + 2] + 0.587 * rgb[i + 1] + 0.114 * rgb[i];
                    sum += gray;
                    sumSq += gray * gray;
                }
                double mean = sum / n;
                double variance = sumSq / n - mean * mean;
                double stddev = variance > 0 ? Math.Sqrt(variance) : 0;
                return new ImageQualityInfo
                {
                    AverageBrightness = mean,
                    Contrast = stddev,
                };
            }
        }

        /// <summary>
        /// 预处理图片：增强暗图，便于识别
        /// </summary>
        public static Bitmap PreprocessForDecode(Bitmap src)
        {
            var q = AnalyzeImage(src);
            if (!q.IsTooDark && !q.IsLowContrast)
                return src; // 无需预处理

            // 转灰度并做线性拉伸（直方图拉伸）
            int w = src.Width;
            int h = src.Height;
            var dst = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            var data = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            var outData = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            int byteCount = w * h * 3;
            byte[] srcBytes = new byte[byteCount];
            byte[] dstBytes = new byte[byteCount];
            Marshal.Copy(data.Scan0, srcBytes, 0, byteCount);
            src.UnlockBits(data);

            // 查找灰度的最小最大值
            byte min = 255, max = 0;
            for (int i = 0; i < byteCount; i += 3)
            {
                byte gray = (byte)(0.299 * srcBytes[i + 2] + 0.587 * srcBytes[i + 1] + 0.114 * srcBytes[i]);
                if (gray < min) min = gray;
                if (gray > max) max = gray;
            }
            if (max <= min) max = (byte)(min + 1);

            // 拉伸到 [0, 255]
            double scale = 255.0 / (max - min);
            for (int i = 0; i < byteCount; i += 3)
            {
                for (int c = 0; c < 3; c++)
                {
                    double v = (srcBytes[i + c] - min) * scale;
                    if (v < 0) v = 0;
                    if (v > 255) v = 255;
                    dstBytes[i + c] = (byte)v;
                }
            }
            Marshal.Copy(dstBytes, 0, outData.Scan0, byteCount);
            dst.UnlockBits(outData);
            return dst;
        }

        /// <summary>
        /// 配置 ZXing Reader 的选项（增强畸变/旋转/低光识别）
        /// </summary>
        /// <param name="encodingName">
        /// 字符集提示：对所有未声明 ECI 的条码（含本工具生成的二维码）生效。
        /// ZXing 会按此编码解释码图中的原始字节，因此生成时选的编码需与解码时一致。
        /// </param>
        /// <summary>二维码格式名集合（用于自动检测时分批扫描）</summary>
        private static readonly HashSet<string> TwoDFormats = new HashSet<string>
        {
            "QR_CODE", "DATA_MATRIX", "AZTEC", "PDF_417", "MAXICODE"
        };

        /// <summary>
        /// 自动检测时排除的格式：PharmaCodeReader 基于宽度比值投票，
        /// 对任何黑白交替的横线（一维码、表格线、分隔线）都可能误判为 Pharmacode。
        /// Pharmacode 为药品专用码，用户需要时手动选择类型即可。
        /// </summary>
        private static readonly HashSet<string> ExcludedFromAutoDetect = new HashSet<string>
        {
            "PHARMA_CODE"
        };

        private static void ConfigureReader(BarcodeReader reader, string formatName, string encodingName)
        {
            if (!string.IsNullOrEmpty(formatName))
            {
                reader.Options.PossibleFormats = new[] { ParseFormat(formatName) };
            }
            else
            {
                // 自动检测：排除误判率高的格式（Pharmacode 等）
                reader.Options.PossibleFormats = BarcodeDefinitions.Entries
                    .Where(e => !ExcludedFromAutoDetect.Contains(e.FormatName))
                    .Select(e => ParseFormat(e.FormatName))
                    .Distinct().ToArray();
            }

            reader.Options.TryHarder = true;
            reader.Options.PureBarcode = false;
            if (!string.IsNullOrEmpty(encodingName))
                reader.Options.CharacterSet = encodingName;
        }

        /// <summary>按格式名列表配置 PossibleFormats（用于自动检测时分批扫描）</summary>
        private static void ConfigureReaderByFormats(BarcodeReader reader, string[] formatNames, string encodingName)
        {
            if (formatNames != null && formatNames.Length > 0)
                reader.Options.PossibleFormats = formatNames.Select(ParseFormat).ToArray();
            else
                reader.Options.PossibleFormats = null;

            reader.Options.TryHarder = true;
            reader.Options.PureBarcode = false;
            if (!string.IsNullOrEmpty(encodingName))
                reader.Options.CharacterSet = encodingName;
        }

        /// <summary>两个结果是否为同一条码（按文本+格式+位置去重）</summary>
        private static bool IsSameBarcode(DecodeResult a, DecodeResult b)
        {
            if (a.Text != b.Text) return false;
            if (a.FormatName != b.FormatName) return false;
            // 位置重叠度检查：两码中心距离 < 较小边长的 20% 视为同一条码
            float acx = a.Bounds.X + a.Bounds.Width / 2f;
            float acy = a.Bounds.Y + a.Bounds.Height / 2f;
            float bcx = b.Bounds.X + b.Bounds.Width / 2f;
            float bcy = b.Bounds.Y + b.Bounds.Height / 2f;
            float dx = acx - bcx, dy = acy - bcy;
            float minDim = Math.Min(a.Bounds.Width, b.Bounds.Width);
            if (minDim <= 0) minDim = Math.Max(a.Bounds.Width, b.Bounds.Width);
            if (minDim <= 0) return dx * dx + dy * dy < 100;
            return dx * dx + dy * dy < (minDim * 0.2f) * (minDim * 0.2f);
        }

        /// <summary>按倍率缩放图片（小图放大/大图缩小用）</summary>
        private static Bitmap ScaleBitmap(Bitmap src, double factor)
        {
            int w = Math.Max(1, (int)(src.Width * factor));
            int h = Math.Max(1, (int)(src.Height * factor));
            var dst = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(dst))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(src, 0, 0, w, h);
            }
            return dst;
        }

        /// <summary>
        /// 把任意像素格式的位图统一转换为 32bppArgb。
        /// 工业图片常见的 1/4/8 位索引、16 位等格式在部分 ZXing 亮度源实现中会触发越界，
        /// 解码前统一转换可消除这一类问题。
        /// </summary>
        private static Bitmap NormalizeBitmap(Bitmap src)
        {
            if (src.PixelFormat == PixelFormat.Format32bppArgb ||
                src.PixelFormat == PixelFormat.Format24bppRgb)
                return src;
            return src.Clone(new Rectangle(0, 0, src.Width, src.Height), PixelFormat.Format32bppArgb);
        }

        /// <summary>
        /// 判断是否为 ZXing 解码库的“非业务”内部错误（检测器/解析器在不标准、残缺符号上的越界等）。
        /// 这类异常不表示用户操作错误，应跳过当前尝试继续后续策略，而不是中断整个解析。
        /// </summary>
        private static bool IsReaderInternalFault(Exception ex)
        {
            return ex is IndexOutOfRangeException
                || ex is NullReferenceException
                || ex is ArgumentException
                || ex is ZXing.ReaderException;
        }

        /// <summary>单次读取配置：多码/单码 × 是否旋转 × 是否反色</summary>
        private struct ReadAttempt
        {
            public bool Multiple;
            public bool AutoRotate;
            public bool TryInverted;
        }

        /// <summary>
        /// 执行一张变体图的全部读取尝试，多码优先、单码兜底，
        /// 并增加关闭旋转/反色的保守配置，避开个别包装器在特定图像上的内部错误。
        /// </summary>
        /// <summary>将变体图上的 bounds 缩放回归一化图坐标</summary>
        private static void ScaleBoundsToOriginal(List<DecodeResult> list, int variantW, int variantH, int origW, int origH)
        {
            if (variantW == origW && variantH == origH) return;
            float sx = (float)origW / variantW;
            float sy = (float)origH / variantH;
            foreach (var r in list)
                r.Bounds = new RectangleF(r.Bounds.X * sx, r.Bounds.Y * sy, r.Bounds.Width * sx, r.Bounds.Height * sy);
        }

        private static List<DecodeResult> TryDecode(Bitmap bmp, string formatName, string encodingName,
            ref string lastInternalError)
        {
            return TryDecode(bmp, formatName, null, encodingName, ref lastInternalError);
        }

        /// <summary>
        /// 执行一张变体图的全部读取尝试（可按格式列表配置 PossibleFormats）。
        /// formatNames 非空时按列表过滤；为 null 时用 formatName 单格式或自动检测。
        /// </summary>
        private static List<DecodeResult> TryDecode(Bitmap bmp, string formatName, string[] formatNames,
            string encodingName, ref string lastInternalError)
        {
            var attempts = new[]
            {
                new ReadAttempt { Multiple = true,  AutoRotate = true,  TryInverted = true  },
                new ReadAttempt { Multiple = false, AutoRotate = true,  TryInverted = true  },
                new ReadAttempt { Multiple = true,  AutoRotate = false, TryInverted = true  },
                new ReadAttempt { Multiple = false, AutoRotate = false, TryInverted = false },
            };

            var list = new List<DecodeResult>();
            foreach (var attempt in attempts)
            {
                list.Clear();
                var reader = new BarcodeReader
                {
                    AutoRotate = attempt.AutoRotate,
                    Options = { TryInverted = attempt.TryInverted },
                };
                if (formatNames != null)
                    ConfigureReaderByFormats(reader, formatNames, encodingName);
                else
                    ConfigureReader(reader, formatName, encodingName);

                try
                {
                    if (attempt.Multiple)
                    {
                        var results = reader.DecodeMultiple(bmp);
                        if (results != null)
                        {
                            foreach (var r in results)
                                if (r != null)
                                    list.Add(CorrectEncoding(ToDecodeResult(r, bmp.Width, bmp.Height), encodingName));
                        }
                    }
                    else
                    {
                        var single = reader.Decode(bmp);
                        if (single != null)
                            list.Add(CorrectEncoding(ToDecodeResult(single, bmp.Width, bmp.Height), encodingName));
                    }
                }
                catch (Exception ex) when (IsReaderInternalFault(ex))
                {
                    // 记录解码库内部错误，继续尝试下一种配置
                    ErrorLog.Write(ex, "解码库内部故障（多策略重试跳过该配置）");
                    lastInternalError = ex.GetType().Name + ": " + ex.Message;
                    continue;
                }

                if (list.Count > 0) return list;
            }
            return list;
        }

        /// <summary>
        /// 多策略解析：原图 → 增强对比 → 缩放，任一策略成功即返回。
        /// 单个变体或单次读取出现解码库内部错误时跳过，不中断整体解析。
        /// </summary>
        /// <param name="encodingName">字符集提示，未声明编码的条码按此编码解码（如 GBK）</param>
        /// <param name="internalError">所有尝试均失败时，回传最后一次解码库内部错误（无则为 null）</param>
        public static List<DecodeResult> DecodeMultiple(Bitmap bitmap, string formatName, string encodingName,
            out string internalError)
        {
            internalError = null;

            // 先统一像素格式，再生成各变体：原图（归一化）、直方图拉伸、缩放
            Bitmap normalized = null;
            Bitmap pre = null;
            Bitmap scaled = null;
            try
            {
                normalized = NormalizeBitmap(bitmap);

                var variants = new List<Bitmap> { normalized };

                pre = PreprocessForDecode(normalized);
                if (!ReferenceEquals(pre, normalized))
                    variants.Add(pre);

                if (normalized.Width < 1000 || normalized.Height < 1000)
                {
                    scaled = ScaleBitmap(normalized, 2.0);
                    variants.Add(scaled);
                }
                else if (normalized.Width > 3000 || normalized.Height > 3000)
                {
                    scaled = ScaleBitmap(normalized, 0.5);
                    variants.Add(scaled);
                }

                string lastError = null;

                // 指定格式：直接走单路径
                if (!string.IsNullOrEmpty(formatName))
                {
                    // 指定格式：先走单格式快速路径
                    foreach (var variant in variants)
                    {
                        var list = TryDecode(variant, formatName, encodingName, ref lastError);
                        if (list.Count > 0)
                        {
                            ScaleBoundsToOriginal(list, variant.Width, variant.Height, normalized.Width, normalized.Height);
                            return list;
                        }
                    }
                    // 回退：单格式检测失败时，用全格式扫描后按指定格式过滤
                    // （ZXing 的 DecodeMultiple 在限定 PossibleFormats 时可能检测不到混合图中的条码）
                    foreach (var variant in variants)
                    {
                        var allList = TryDecode(variant, null, encodingName, ref lastError);
                        if (allList.Count > 0)
                        {
                            ScaleBoundsToOriginal(allList, variant.Width, variant.Height, normalized.Width, normalized.Height);
                            var filtered = allList.Where(r => r.FormatName == formatName).ToList();
                            if (filtered.Count > 0)
                                return filtered;
                        }
                    }
                    internalError = lastError;
                    return new List<DecodeResult>();
                }

                // 自动检测：先做一次全格式多码检测
                foreach (var variant in variants)
                {
                    var list = TryDecode(variant, null, encodingName, ref lastError);
                    if (list.Count > 0)
                    {
                        ScaleBoundsToOriginal(list, variant.Width, variant.Height, normalized.Width, normalized.Height);
                        // 全格式检测已找到 2+ 个结果，直接返回
                        if (list.Count >= 2)
                            return list;

                        // 只找到 1 个：可能遗漏了其他类型的条码（ZXing DecodeMultiple 在混合一维/二维时
                        // 可能只检测到其中一种），分批补充扫描
                        var first = list[0];
                        bool firstIs2D = TwoDFormats.Contains(first.FormatName);

                        // 补充扫描：排除已检测到的格式类型，检测另一类型
                        // 同时排除误判率高的格式（Pharmacode 等）
                        string[] supplementFormats = firstIs2D
                            ? BarcodeDefinitions.Entries
                                .Where(e => !TwoDFormats.Contains(e.FormatName)
                                    && !ExcludedFromAutoDetect.Contains(e.FormatName))
                                .Select(e => e.FormatName).Distinct().ToArray()
                            : TwoDFormats.Except(ExcludedFromAutoDetect).ToArray();

                        foreach (var sv in variants)
                        {
                            var sList = TryDecode(sv, null, supplementFormats, encodingName, ref lastError);
                            if (sList.Count > 0)
                            {
                                ScaleBoundsToOriginal(sList, sv.Width, sv.Height, normalized.Width, normalized.Height);
                                // 合并去重
                                var merged = new List<DecodeResult>(list);
                                foreach (var r in sList)
                                    if (!merged.Any(m => IsSameBarcode(m, r)))
                                        merged.Add(r);
                                return merged;
                            }
                        }
                        return list;
                    }
                }
                internalError = lastError;
                return new List<DecodeResult>();
            }
            finally
            {
                if (pre != null && !ReferenceEquals(pre, normalized)) pre.Dispose();
                scaled?.Dispose();
                if (normalized != null && !ReferenceEquals(normalized, bitmap)) normalized.Dispose();
            }
        }

        private static DecodeResult ToDecodeResult(ZXing.Result result, int imgWidth, int imgHeight)
        {
            // 提取位置
            var points = result.ResultPoints;
            RectangleF bounds = RectangleF.Empty;
            if (points != null && points.Length > 0)
            {
                // AutoRotate 模式下，ZXing 旋转图像后检测条码，ResultPoints 是旋转后坐标。
                // 通过 ORIENTATION 元数据映射回原始图像坐标。
                int orientation = 0;
                if (result.ResultMetadata != null && result.ResultMetadata.ContainsKey(ZXing.ResultMetadataType.ORIENTATION))
                    orientation = Convert.ToInt32(result.ResultMetadata[ZXing.ResultMetadataType.ORIENTATION]);

                var mapped = new List<ZXing.ResultPoint>(points.Length);
                foreach (var p in points)
                {
                    float x = p.X, y = p.Y;
                    switch (orientation)
                    {
                        case 90:
                            // ORIENTATION=90：旋转后 -> 原始(y', H-1-x')
                            x = p.Y;
                            y = imgHeight - 1 - p.X;
                            break;
                        case 180:
                            // 180度：旋转后 -> 原始(W-1-x', H-1-y')
                            x = imgWidth - 1 - p.X;
                            y = imgHeight - 1 - p.Y;
                            break;
                        case 270:
                            // ORIENTATION=270：旋转后 -> 原始(W-1-y', x')
                            x = imgWidth - 1 - p.Y;
                            y = p.X;
                            break;
                    }
                    mapped.Add(new ZXing.ResultPoint(x, y));
                }

                float minX = float.MaxValue, minY = float.MaxValue;
                float maxX = float.MinValue, maxY = float.MinValue;
                foreach (var p in mapped)
                {
                    if (p.X < minX) minX = p.X;
                    if (p.Y < minY) minY = p.Y;
                    if (p.X > maxX) maxX = p.X;
                    if (p.Y > maxY) maxY = p.Y;
                }
                bounds = new RectangleF(minX, minY, Math.Max(1, maxX - minX), Math.Max(1, maxY - minY));

                // 一维码的 ResultPoints 通常只有起止两点（条码行左右两端），
                // bounds 在垂直方向退化为 1px。按条码方向扩展，使红框覆盖实际条码区域。
                string fmt = result.BarcodeFormat.ToString();
                if (!TwoDFormats.Contains(fmt))
                {
                    float w = bounds.Width, h = bounds.Height;
                    if (h < w * 0.15f)
                    {
                        // 横向条码：高度太小，以宽度的 30% 估算高度并居中扩展
                        float expand = w * 0.3f;
                        float cy = bounds.Y + h / 2f;
                        bounds = new RectangleF(bounds.X, cy - expand / 2f, w, expand);
                    }
                    else if (w < h * 0.15f)
                    {
                        // 纵向条码：宽度太小，以高度的 30% 估算宽度并居中扩展
                        float expand = h * 0.3f;
                        float cx = bounds.X + w / 2f;
                        bounds = new RectangleF(cx - expand / 2f, bounds.Y, expand, h);
                    }
                }
            }
            return new DecodeResult
            {
                Success = true,
                FormatName = result.BarcodeFormat.ToString(),
                Text = result.Text ?? string.Empty,
                RawBytes = result.RawBytes,
                PayloadBytes = ExtractPayloadBytes(result),
                Bounds = bounds,
            };
        }

        /// <summary>
        /// 提取去除位流封装后的纯净载荷字节（QR 等 2D 码由解码期写入 BYTE_SEGMENTS 元数据，
        /// 已剔除 ECI 声明、模式/长度指示和结尾填充）。不存在时返回 null。
        /// </summary>
        private static byte[] ExtractPayloadBytes(ZXing.Result result)
        {
            if (result.ResultMetadata == null) return null;
            if (!result.ResultMetadata.TryGetValue(ResultMetadataType.BYTE_SEGMENTS, out var value)) return null;
            if (!(value is IEnumerable<byte[]> segments)) return null;

            var list = new List<byte>();
            foreach (var seg in segments)
            {
                if (seg != null) list.AddRange(seg);
            }
            return list.Count > 0 ? list.ToArray() : null;
        }

        /// <summary>
        /// 修正 ZXing.Net 忽略 CHARACTER_SET 提示导致的乱码：
        /// DataMatrix / AZTEC 等解码器对无 ECI 声明的字节段固定按 ISO-8859-1 解释，
        /// 导致用户切换编码无效（Text 恒为 Latin-1 误读结果）。
        /// 判据：Text 的全部字符都落在 Latin-1 范围（≤U+00FF）且含高位字符（>0x7F）时，
        /// Text 即"原始字节经 ISO-8859-1 的一一映射"，可完整逆变换：
        /// 先 iso.GetBytes(Text) 还原原始字节，再用用户所选编码重新解码。
        /// 码内带 ECI 声明或解码器已按提示正确解出中文时，Text 含 >U+00FF 字符，不会命中（声明优先）。
        /// </summary>
        private static DecodeResult CorrectEncoding(DecodeResult result, string encodingName)
        {
            if (result?.Text == null || result.Text.Length == 0)
                return result;
            if (string.IsNullOrEmpty(encodingName) ||
                string.Equals(encodingName, "ISO-8859-1", StringComparison.OrdinalIgnoreCase))
                return result;

            // 仅修正 2D 码（一维码内容限定 ASCII，不存在该问题）
            switch (result.FormatName)
            {
                case "DATA_MATRIX":
                case "QR_CODE":
                case "AZTEC":
                case "PDF_417":
                case "MAXICODE":
                    break;
                default:
                    return result;
            }

            bool hasHigh = false;
            foreach (var c in result.Text)
            {
                if (c > '\u00FF') return result; // 已按正确编码解出（如中文），保持
                if (c > '\u007F') hasHigh = true;
            }
            if (!hasHigh)
                return result;

            try
            {
                var iso = Encoding.GetEncoding("ISO-8859-1");
                result.Text = BarcodeDefinitions.GetEncoding(encodingName).GetString(iso.GetBytes(result.Text));
            }
            catch
            {
                // 编码不可用：已知业务情况，保持 ZXing 原文本
            }
            return result;
        }
    }
}
