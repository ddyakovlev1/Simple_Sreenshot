using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using SimpleScreenshot.Hotkey;
using SimpleScreenshot.UI;

namespace SimpleScreenshot
{
    /// <summary>
    /// Фоновое приложение: значок в трее, перехват PrtSc, сохранение снимков.
    /// </summary>
    internal sealed class TrayApp : ApplicationContext
    {
        private readonly NotifyIcon _tray;
        private readonly Icon _icon;     // значок в трее
        private readonly Icon _appIcon;  // значок окна настроек
        private readonly Control _invoker; // чтобы выполнять действия в UI-потоке
        private readonly ShutterSound _shutter;
        private readonly bool _openSettingsOnStart;
        private readonly HotkeyService _hotkey;
        private readonly System.Windows.Forms.Timer _health;
        private bool _hotkeyWarningShown;
        private TrayMenuForm _menu;
        private CaptureOverlay _overlay;
        private SettingsForm _settings;

        public TrayApp(string[] args)
        {
            _openSettingsOnStart = HasArg(args, "--settings");

            _invoker = new Control();
            _invoker.CreateControl();

            _icon = Resources.TrayIcon(SystemInformation.SmallIconSize);
            _appIcon = Resources.AppIcon();
            _shutter = new ShutterSound();

            _tray = new NotifyIcon
            {
                Icon = _icon,
                Text = "Simple Screenshot — нажми PrtSc",
                Visible = true
            };
            _tray.MouseDoubleClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                    OpenSettings();
            };
            _tray.MouseUp += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right)
                    ShowTrayMenu();
            };

            // schtasks работает пару сотен миллисекунд — не задерживаем появление значка.
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    AutoStart.Apply(AutoStart.Wanted);
                }
                catch (Exception)
                {
                    // Нет прав или Планировщик недоступен — приложение всё равно работает,
                    // ошибку увидят в настройках при переключении автозапуска.
                }
            });

            _hotkey = new HotkeyService();
            _hotkey.CaptureRequested += delegate { PostToUi(BeginCaptureFromUi); };
            _hotkey.CancelRequested += delegate
            {
                PostToUi(delegate
                {
                    if (_overlay != null)
                        _overlay.Cancel();
                });
            };
            _hotkey.FullScreenRequested += delegate
            {
                PostToUi(delegate
                {
                    if (_overlay != null)
                        _overlay.CaptureFullScreen();
                });
            };

            _health = new System.Windows.Forms.Timer();
            _health.Interval = 30000;
            _health.Tick += delegate { CheckHotkeyHealth(); };
            _health.Start();

            if (_openSettingsOnStart)
                _invoker.BeginInvoke(new Action(OpenSettings));
        }

        private static bool HasArg(string[] args, string value)
        {
            if (args == null)
                return false;
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], value, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private void PostToUi(Action action)
        {
            try
            {
                _invoker.BeginInvoke(action);
            }
            catch (Exception)
            {
                // Приложение уже закрывается.
            }
        }

        private void CheckHotkeyHealth()
        {
            if (_hotkey.IsRunning)
            {
                _hotkeyWarningShown = false;
                return;
            }

            if (_hotkeyWarningShown)
                return;

            _hotkeyWarningShown = true;
            ShowError("Перехват PrtSc остановился. Перезапустите Simple Screenshot.");
        }

        // ---------- Снимок ----------

        private void StartCapture()
        {
            if (_overlay != null)
                return;

            Rectangle virt = SystemInformation.VirtualScreen;
            Bitmap shot = null;
            try
            {
                shot = new Bitmap(virt.Width, virt.Height, PixelFormat.Format32bppRgb);
                using (var g = Graphics.FromImage(shot))
                    g.CopyFromScreen(virt.Left, virt.Top, 0, 0, virt.Size, CopyPixelOperation.SourceCopy);
            }
            catch (Exception ex)
            {
                if (shot != null)
                    shot.Dispose();
                ShowError("Не удалось сделать снимок экрана: " + ex.Message);
                return;
            }

            CaptureOverlay overlay;
            try
            {
                overlay = new CaptureOverlay(shot, virt);
            }
            catch (Exception ex)
            {
                shot.Dispose();
                ShowError("Не удалось открыть выбор области: " + ex.Message);
                return;
            }

            _overlay = overlay;
            overlay.FormClosed += delegate
            {
                // Окно, открытое через Show(), освобождается само при закрытии.
                Bitmap result = overlay.Result;
                _hotkey.OverlayActive = false;
                _overlay = null;
                shot.Dispose();

                if (result != null)
                {
                    if (AppSettings.SoundEnabled)
                        _shutter.Play();

                    using (result)
                        Save(result);
                }
            };
            try
            {
                overlay.Show();
                // Esc и Shift глобально перехватываются только пока оверлей реально на экране.
                _hotkey.OverlayActive = true;
            }
            catch (Exception ex)
            {
                _hotkey.OverlayActive = false;
                _overlay = null;
                try { overlay.Dispose(); }
                catch (Exception) { }
                shot.Dispose();
                ShowError("Не удалось открыть выбор области: " + ex.Message);
            }
        }

        private void Save(Bitmap image)
        {
            try
            {
                string dir = AppSettings.SaveFolder;
                Directory.CreateDirectory(dir);
                string name = "Скриншот " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss");
                string path = Path.Combine(dir, name + ".png");
                for (int i = 2; File.Exists(path); i++)
                    path = Path.Combine(dir, name + " (" + i + ").png");

                image.Save(path, ImageFormat.Png);
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить скриншот: " + ex.Message);
            }
        }

        // ---------- Меню ----------

        private void OpenSettings()
        {
            // Окно уже открыто — просто выводим его наверх.
            if (_settings != null)
            {
                if (_settings.WindowState == FormWindowState.Minimized)
                    _settings.WindowState = FormWindowState.Normal;
                _settings.Activate();
                return;
            }

            _settings = new SettingsForm(_appIcon);
            _settings.CaptureRequested += delegate { BeginCaptureFromUi(); };
            _settings.FormClosed += delegate { _settings = null; };
            _settings.ShowAndActivate();
        }

        private void ShowTrayMenu()
        {
            if (_menu != null)
            {
                _menu.Close();
                _menu = null;
                return;
            }

            TrayMenuForm menu = new TrayMenuForm(MenuModel.Build());
            menu.Command += OnMenuCommand;
            menu.FormClosed += delegate
            {
                if (ReferenceEquals(_menu, menu))
                    _menu = null;
            };
            _menu = menu;
            menu.ShowAt(Cursor.Position);
        }

        private void OnMenuCommand(MenuAction action)
        {
            if (action == MenuAction.Capture)
                BeginCaptureFromUi();
            else if (action == MenuAction.Settings)
                OpenSettings();
            else if (action == MenuAction.Exit)
                ExitThread();
        }

        private void BeginCaptureFromUi()
        {
            if (_menu != null)
            {
                _menu.Close();
                _menu = null;
            }

            if (_overlay == null)
                StartCapture();
        }

        private void ShowError(string message)
        {
            try
            {
                _tray.ShowBalloonTip(5000, "Simple Screenshot", message, ToolTipIcon.Error);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Необработанная ошибка в UI-потоке: показываем её в трее и возвращаем
        /// перехват PrtSc в рабочее состояние, чтобы Esc не остался «съеденным».
        /// </summary>
        public void ReportUnhandled(Exception ex)
        {
            if (_overlay != null && (_overlay.IsDisposed || !_overlay.Visible))
            {
                _overlay = null;
                _hotkey.OverlayActive = false;
            }
            ShowError("Ошибка: " + (ex != null ? ex.Message : "неизвестная"));
        }

        // ---------- Выход ----------

        protected override void ExitThreadCore()
        {
            if (_menu != null)
            {
                _menu.Close();
                _menu = null;
            }
            if (_overlay != null)
                _overlay.Cancel();
            if (_settings != null)
                _settings.Close();

            _health.Stop();
            _health.Dispose();
            _hotkey.Dispose();
            _shutter.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            _invoker.Dispose();
            base.ExitThreadCore();
        }
    }
}
