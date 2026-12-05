using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SimpleScreenshot
{
    /// <summary>
    /// Автозапуск через Планировщик задач с наивысшими правами: при входе программа
    /// стартует от администратора без запроса UAC, поэтому PrtSc работает и поверх
    /// окон, запущенных от администратора.
    /// </summary>
    internal static class AutoStart
    {
        public const string TaskName = "SimpleScreenshot";

        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValue = "SimpleScreenshot";

        /// <summary>Хочет ли пользователь автозапуск. По умолчанию — да.</summary>
        public static bool Wanted
        {
            get { return AppSettings.ReadBool("Autostart", true); }
        }

        /// <summary>
        /// Создаёт или удаляет задачу автозапуска. При включении путь к exe обновляется,
        /// так что после переноса файла автозапуск продолжит работать. Старая запись
        /// в HKCU\...\Run удаляется всегда: с ней при входе стартовала бы вторая копия
        /// и спрашивал бы UAC.
        /// </summary>
        public static void Apply(bool enabled)
        {
            AppSettings.WriteBool("Autostart", enabled);
            RemoveLegacyRunEntry();

            if (enabled)
                CreateTask(Application.ExecutablePath, CurrentUser());
            else
                DeleteTask();
        }

        public static void RemoveLegacyRunEntry()
        {
            using (RegistryKey run = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (run != null)
                    run.DeleteValue(RunValue, false);
            }
        }

        private static void CreateTask(string exePath, string user)
        {
            // Задача запускается с правами администратора, поэтому файл с её описанием
            // не должен успеть подменить никто другой: случайное имя, CreateNew
            // (не открываем чужой заранее подложенный файл) и держим файл открытым
            // без права записи и удаления для остальных, пока schtasks его читает.
            string xmlPath = Path.Combine(Path.GetTempPath(), "SimpleScreenshot-task-" + Guid.NewGuid().ToString("N") + ".xml");
            byte[] bytes = Encoding.Unicode.GetPreamble();
            byte[] body = Encoding.Unicode.GetBytes(BuildTaskXml(exePath, user));
            try
            {
                using (FileStream file = new FileStream(xmlPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Write(body, 0, body.Length);
                    file.Flush(true);

                    string output;
                    int code = RunSchtasks("/Create /TN " + TaskName + " /XML \"" + xmlPath + "\" /F", out output);
                    if (code != 0)
                        throw new InvalidOperationException(output.Trim().Length > 0 ? output.Trim() : "schtasks, код " + code);
                }
            }
            finally
            {
                try { File.Delete(xmlPath); }
                catch (Exception) { }
            }
        }

        private static void DeleteTask()
        {
            string output;
            if (RunSchtasks("/Query /TN " + TaskName, out output) != 0)
                return; // задачи и так нет

            int code = RunSchtasks("/Delete /TN " + TaskName + " /F", out output);
            if (code != 0)
                throw new InvalidOperationException(output.Trim().Length > 0 ? output.Trim() : "schtasks, код " + code);
        }

        private static string CurrentUser()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                return identity.Name;
        }

        /// <summary>
        /// Описание задачи. Важное отличие от schtasks /SC ONLOGON по умолчанию:
        /// без лимита времени (иначе Windows убьёт программу через 72 часа),
        /// работает от батареи и с обычным приоритетом (по умолчанию у задач он понижен).
        /// </summary>
        internal static string BuildTaskXml(string exePath, string user)
        {
            string u = SecurityElement.Escape(user);
            string exe = SecurityElement.Escape("\"" + exePath + "\"");
            return
                "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\n" +
                "  <RegistrationInfo><Description>Simple Screenshot: PrtSc в трее</Description></RegistrationInfo>\n" +
                "  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + u + "</UserId></LogonTrigger></Triggers>\n" +
                "  <Principals><Principal id=\"Author\"><UserId>" + u + "</UserId>" +
                "<LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\n" +
                "  <Settings>\n" +
                "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\n" +
                "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\n" +
                "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\n" +
                "    <AllowHardTerminate>true</AllowHardTerminate>\n" +
                "    <StartWhenAvailable>false</StartWhenAvailable>\n" +
                "    <IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>\n" +
                "    <AllowStartOnDemand>true</AllowStartOnDemand>\n" +
                "    <Enabled>true</Enabled>\n" +
                "    <Hidden>false</Hidden>\n" +
                "    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\n" +
                "    <Priority>4</Priority>\n" +
                "  </Settings>\n" +
                "  <Actions Context=\"Author\"><Exec><Command>" + exe + "</Command></Exec></Actions>\n" +
                "</Task>\n";
        }

        private static int RunSchtasks(string arguments, out string output)
        {
            ProcessStartInfo info = new ProcessStartInfo();
            info.FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "schtasks.exe");
            info.Arguments = arguments;
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            try
            {
                // schtasks пишет в OEM-кодировке (866), иначе текст ошибки будет кракозябрами.
                Encoding oem = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
                info.StandardOutputEncoding = oem;
                info.StandardErrorEncoding = oem;
            }
            catch (Exception)
            {
            }

            using (Process process = Process.Start(info))
            {
                string stdout = process.StandardOutput.ReadToEnd();
                string stderr = process.StandardError.ReadToEnd();
                if (!process.WaitForExit(10000))
                {
                    try { process.Kill(); }
                    catch (Exception) { }
                    output = "schtasks не ответил за 10 с";
                    return -1;
                }
                output = stdout + stderr;
                return process.ExitCode;
            }
        }
    }
}
