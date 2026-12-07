using System;
using System.IO;
using System.Text;

namespace BarcodeTool
{
    /// <summary>
    /// 异常日志：全局兜底与各处 catch 捕获统一追加写入程序目录 crash.log，
    /// 便于事后排查（记录失败时静默，绝不向外抛出异常）。
    /// </summary>
    public static class ErrorLog
    {
        private static readonly string LogPath = Path.Combine(AppContext.BaseDirectory, "crash.log");

        /// <summary>记录异常堆栈到 crash.log</summary>
        /// <param name="ex">捕获的异常</param>
        /// <param name="context">发生场景说明（如"粘贴图片"）</param>
        public static void Write(Exception ex, string context)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] 场景: {context}");
                sb.AppendLine($"{ex.GetType().FullName}: {ex.Message}");
                sb.AppendLine("堆栈:");
                sb.AppendLine(ex.StackTrace);
                // 逐层记录内部异常堆栈
                for (var inner = ex.InnerException; inner != null; inner = inner.InnerException)
                {
                    sb.AppendLine($"--- 内部异常: {inner.GetType().FullName}: {inner.Message}");
                    sb.AppendLine(inner.StackTrace);
                }
                sb.AppendLine(new string('-', 60));
                File.AppendAllText(LogPath, sb.ToString());
            }
            catch
            {
                // 日志写入失败（目录只读/磁盘满等）时静默
            }
        }
    }
}
