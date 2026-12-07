using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace BarcodeTool
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // 注册额外的编码提供程序（GBK/GB2312/Big5 等非默认编码）
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            // PerMonitorV2：高分屏/多显示器下窗体坐标、鼠标坐标、CopyFromScreen 均为物理像素，
            // 保证屏幕截图框选区域不错位（不能放在 app.manifest 中，SDK 会将其移除）
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // ============ 全局防崩溃兜底 ============
            // UI 线程未处理异常统一走 ThreadException（弹提示，不退出程序）
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ShowCrashDialog(e.Exception);
            // 非 UI 线程未处理异常：无法阻止进程退出，至少给出提示
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                    ShowCrashDialog(ex);
            };

            Application.Run(new frmBarcodeTool());
        }

        /// <summary>未处理异常的友好提示（防崩溃兜底，避免程序直接闪退）</summary>
        static void ShowCrashDialog(Exception ex)
        {
            // 先写堆栈日志，再弹提示
            ErrorLog.Write(ex, "全局兜底（未处理异常）");

            try
            {
                MessageBox.Show(
                    "程序遇到一个内部错误，但已自动恢复，不影响继续使用。\n" +
                    "详细堆栈已记录到程序目录 crash.log。\n\n" +
                    "错误信息：" + ex.Message,
                    "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch
            {
                // 提示框本身失败时静默（如正在关闭中），绝不能再抛异常
            }
        }
    }
}
