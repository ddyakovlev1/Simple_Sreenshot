using System;
using System.IO;

namespace SimpleScreenshot
{
    /// <summary>Журнал необработанных ошибок: %LocalAppData%\SimpleScreenshot\error.log.</summary>
    internal static class ErrorLog
    {
        private const long MaxBytes = 256 * 1024;

        public static void Write(Exception ex)
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SimpleScreenshot");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "error.log");
                FileInfo info = new FileInfo(path);
                if (info.Exists && info.Length > MaxBytes)
                    info.Delete();
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " +
                    (ex != null ? ex.ToString() : "unknown error") + Environment.NewLine + Environment.NewLine);
            }
            catch (Exception)
            {
                // Журнал — не повод падать.
            }
        }
    }
}
