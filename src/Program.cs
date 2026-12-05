using System;
using System.Threading;
using System.Windows.Forms;

namespace SimpleScreenshot
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "SimpleScreenshot_SingleInstance", out createdNew))
            {
                // Приложение уже запущено — второй экземпляр не нужен.
                if (!createdNew)
                    return;

                // Реальные пиксели на экранах с масштабом 125%, 150% и т. д.
                NativeMethods.EnableDpiAwareness();

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // Ошибки UI-потока не должны показывать стандартное светлое окно .NET
                // или ронять программу из трея.
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    ErrorLog.Write(e.ExceptionObject as Exception);
                };

                TrayApp app = new TrayApp(args);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    ErrorLog.Write(e.Exception);
                    app.ReportUnhandled(e.Exception);
                };
                Application.Run(app);
            }
        }
    }
}
