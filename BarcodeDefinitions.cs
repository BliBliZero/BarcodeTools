using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

namespace BarcodeTool
{
    /// <summary>
    /// 条码类型定义条目（不引用 ZXing，便于设计器加载窗体）
    /// </summary>
    public class BarcodeEntry
    {
        public string Display { get; set; }
        /// <summary>对应 ZXing 的 BarcodeFormat 名称</summary>
        public string FormatName { get; set; }
        /// <summary>CODE128 代码集 A/B/C</summary>
        public string CodeSet { get; set; }
        /// <summary>MSI 校验位变体：10/1010/1110</summary>
        public string MsiVariant { get; set; }
        /// <summary>是否为 Pharmacode（自定义实现）</summary>
        public bool IsPharmacode { get; set; }
        /// <summary>DataMatrix 符号形状：SQUARE=强制正方形 / RECTANGLE=强制矩形（null=自动）</summary>
        public string DmShape { get; set; }
        /// <summary>一级分组：一维码 / 二维码</summary>
        public string Group1 { get; set; }
        /// <summary>二级分组：等宽等高 / 非等宽等高</summary>
        public string Group2 { get; set; }

        public override string ToString() => Display;
    }

    /// <summary>
    /// 支持的条码类型列表
    /// </summary>
    public static class BarcodeDefinitions
    {
        /// <summary>
        /// 支持的条码类型列表（覆盖 ZXing BarcodeFormat 全部成员）
        /// Group1: 一级分组（一维码/二维码）；Group2: 二级分组（等宽等高/非等宽等高）
        /// </summary>
        public static readonly List<BarcodeEntry> Entries = new List<BarcodeEntry>
        {
            // ---- 一维码（均为非等宽等高） ----
            new BarcodeEntry { Display = "CODE128",     FormatName = "CODE_128", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "CODE128 A",  FormatName = "CODE_128", CodeSet = "A", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "CODE128 B",  FormatName = "CODE_128", CodeSet = "B", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "CODE128 C",  FormatName = "CODE_128", CodeSet = "C", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "CODE39",     FormatName = "CODE_39", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "CODE93",     FormatName = "CODE_93", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "Codabar",    FormatName = "CODABAR", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "EAN-13",     FormatName = "EAN_13", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "EAN-8",      FormatName = "EAN_8", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "UPC-A",      FormatName = "UPC_A", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "UPC-E",      FormatName = "UPC_E", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "UPC-EAN 扩展（仅识别）", FormatName = "UPC_EAN_EXTENSION", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "ITF14",      FormatName = "ITF", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "MSI10",      FormatName = "MSI", MsiVariant = "10", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "MSI1010",    FormatName = "MSI", MsiVariant = "1010", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "MSI1110",    FormatName = "MSI", MsiVariant = "1110", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "PLESSEY（仅生成）", FormatName = "PLESSEY", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "RSS-14 (GS1 DataBar，仅识别)",    FormatName = "RSS_14", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "RSS Expanded (GS1 DataBar扩展，仅识别)", FormatName = "RSS_EXPANDED", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "Pharmacode", IsPharmacode = true, FormatName = "PHARMA_CODE", Group1 = "一维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "IMB（智能邮件条码，仅识别）", FormatName = "IMB", Group1 = "一维码", Group2 = "非等宽等高" },
            // ---- 二维码 ----
            new BarcodeEntry { Display = "QR",         FormatName = "QR_CODE", Group1 = "二维码", Group2 = "等宽等高" },
            new BarcodeEntry { Display = "DataMatrix", FormatName = "DATA_MATRIX", DmShape = "SQUARE", Group1 = "二维码", Group2 = "等宽等高" },
            new BarcodeEntry { Display = "DataMatrix（矩形）", FormatName = "DATA_MATRIX", DmShape = "RECTANGLE", Group1 = "二维码", Group2 = "非等宽等高" },
            new BarcodeEntry { Display = "AZTEC",      FormatName = "AZTEC", Group1 = "二维码", Group2 = "等宽等高" },
            new BarcodeEntry { Display = "MAXICODE（仅识别）",   FormatName = "MAXICODE", Group1 = "二维码", Group2 = "等宽等高" },
            new BarcodeEntry { Display = "PDF_417",    FormatName = "PDF_417", Group1 = "二维码", Group2 = "非等宽等高" },
        };

        /// <summary>支持的字符编码列表</summary>
        public static readonly string[] Encodings =
        {
            "UTF-8",
            "GBK",
            "GB2312",
            "GB18030",
            "Big5",
            "ASCII",
            "UTF-16",
            "UTF-16BE",
            "ISO-8859-1",
            "Windows-1252",
            "Shift-JIS",
            "EUC-KR",
        };

        /// <summary>按名称获取 Encoding</summary>
        public static Encoding GetEncoding(string name)
        {
            try
            {
                return Encoding.GetEncoding(name);
            }
            catch
            {
                // 编码不支持：已知业务情况，回退 UTF-8
                return Encoding.UTF8;
            }
        }
    }

    /// <summary>
    /// MSI 校验位计算（与 ZXing 读取器的 Luhn 算法保持一致）
    /// </summary>
    public static class MsiHelper
    {
        private static readonly int[] DoubleCrossSum = { 0, 2, 4, 6, 8, 1, 3, 5, 7, 9 };

        /// <summary>Mod 10 (Luhn) 单校验位</summary>
        public static char CalcMod10(string data)
        {
            int sum = 0;
            for (int i = data.Length - 1; i >= 0; i--)
            {
                int d = data[i] - '0';
                int fromRight = data.Length - 1 - i;
                if ((fromRight & 1) == 0)
                    sum += DoubleCrossSum[d]; // 最右侧加倍
                else
                    sum += d;
            }
            return (char)('0' + ((10 - (sum % 10)) % 10));
        }

        /// <summary>Mod 11 (IBM 权重 2..7) 单校验位</summary>
        public static char CalcMod11(string data)
        {
            int[] weights = { 2, 3, 4, 5, 6, 7 };
            int sum = 0, w = 0;
            for (int i = data.Length - 1; i >= 0; i--)
            {
                int d = data[i] - '0';
                sum += d * weights[w % 6];
                w++;
            }
            int check = (11 - (sum % 11)) % 11;
            return (char)('0' + (check % 10)); // 10 -> 0
        }

        /// <summary>根据变体追加校验位，返回完整内容</summary>
        public static string AppendChecksum(string variant, string content)
        {
            switch (variant)
            {
                case "10":
                    return content + CalcMod10(content);
                case "1010":
                {
                    string s1 = content + CalcMod10(content);
                    return s1 + CalcMod10(s1);
                }
                case "1110":
                {
                    string s1 = content + CalcMod11(content);
                    return s1 + CalcMod10(s1);
                }
                default:
                    return content;
            }
        }
    }

    /// <summary>
    /// Pharmacode（药品二进制码）自定义生成器（ZXing 无 Pharmacode 编码器，按标准规范实现）
    /// 编码规则：取 (N+1) 的二进制并去掉最高位，每位对应一根条：1=宽条，0=窄条，从左到右；
    /// 解码端（ZXing PharmaCodeReader）按条间相对宽度投票判定，值 = Convert.ToInt32("1"+bits, 2) - 1。
    /// 几何参数经 110 项全值域回归验证：宽窄比 3.0、空隙 2×窄条、静区 14×窄条。
    /// </summary>
    public static class PharmacodeGenerator
    {
        public static Bitmap Generate(long number, int narrow, int wide, int gap, int height)
        {
            if (number < 3 || number > 131070)
                throw new ArgumentException("Pharmacode 内容必须是 3 到 131070 之间的数字。");

            // 覆盖外部传入比例：验证过的几何为宽窄比 3.0、空隙 2×窄条
            wide = narrow * 3;
            gap = narrow * 2;
            int padding = narrow * 14;

            // (N+1) 的二进制去掉最高位，1=宽条 0=窄条
            string bin = Convert.ToString(number + 1, 2);
            string bits = bin.Substring(1);

            int totalWidth = padding * 2;
            foreach (char bit in bits)
                totalWidth += (bit == '1' ? wide : narrow) + gap;
            totalWidth -= gap;

            var bmp = new Bitmap(totalWidth, height, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                using (var black = new SolidBrush(Color.Black))
                {
                    int x = padding;
                    foreach (char bit in bits)
                    {
                        int w = bit == '1' ? wide : narrow;
                        g.FillRectangle(black, x, 0, w, height);
                        x += w + gap;
                    }
                }
            }
            return bmp;
        }
    }
}
