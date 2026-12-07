using System;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace BarcodeTool
{
    /// <summary>
    /// 用户设置（XML 序列化），保存上次选择项
    /// </summary>
    [Serializable]
    public class UserSettings
    {
        /// <summary>模式索引：0=生成条码，1=解析图片</summary>
        public int ModeIndex { get; set; } = 0;

        /// <summary>条码类型名称（对应 BarcodeEntry.Display，空或"自动检测"=自动）</summary>
        public string BarcodeType { get; set; } = "CODE128";

        /// <summary>解析模式条码类型名称（对应 BarcodeEntry.Display，空或"自动检测"=自动检测）</summary>
        public string ParseBarcodeType { get; set; } = "自动检测";

        /// <summary>编码名称</summary>
        public string EncodingName { get; set; } = "UTF-8";

        /// <summary>宽度</summary>
        public int Width { get; set; } = 300;

        /// <summary>高度</summary>
        public int Height { get; set; } = 150;

        /// <summary>边距</summary>
        public int Margin { get; set; } = 10;

        /// <summary>
        /// 生成条码占控件的百分比（0=自动/未设置）。
        /// 优先级：Width+Height 均>0 → 显式尺寸；Percent>0 → 百分比模式；均为0 → 控件尺寸模式。
        /// </summary>
        public int Percent { get; set; } = 0;

        /// <summary>是否启用截图全局快捷键</summary>
        public bool CaptureHotkeyEnabled { get; set; } = true;

        /// <summary>
        /// 截图快捷键修饰键位掩码（user32 MOD_* 组合：Alt=1、Ctrl=2、Shift=4、Win=8）。
        /// 默认 Ctrl+Shift=6。
        /// </summary>
        public int CaptureHotkeyModifiers { get; set; } = 0x0002 | 0x0004;

        /// <summary>截图快捷键主键的虚拟键码（System.Windows.Forms.Keys 数值），默认 S=83</summary>
        public int CaptureHotkeyKey { get; set; } = (int)Keys.S;

        private static readonly string SettingsPath = Path.Combine(
            AppContext.BaseDirectory, "usersettings.xml");

        /// <summary>加载设置，文件不存在则返回默认实例</summary>
        public static UserSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    var ser = new XmlSerializer(typeof(UserSettings));
                    using (var fs = File.OpenRead(SettingsPath))
                    {
                        return (UserSettings)ser.Deserialize(fs);
                    }
                }
            }
            catch
            {
                // 设置文件损坏等：已知情况，忽略并返回默认值
            }
            return new UserSettings();
        }

        /// <summary>保存设置到 XML 文件</summary>
        public void Save()
        {
            try
            {
                var ser = new XmlSerializer(typeof(UserSettings));
                using (var fs = File.Create(SettingsPath))
                {
                    ser.Serialize(fs, this);
                }
            }
            catch
            {
                // 保存失败：已知情况，忽略
            }
        }
    }
}
