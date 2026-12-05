using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SimpleScreenshot.UI;
using SimpleScreenshot.UI.Controls;

namespace SimpleScreenshot
{
    /// <summary>Окно «Настройки» в стиле Apricot.</summary>
    internal sealed class SettingsForm : Form
    {
        private const int BaseWidth = 480;
        private const int BaseHeight = 470;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        private readonly float _scale;
        private readonly IconButton _close;
        private readonly Switch _autostart;
        private readonly Switch _sound;
        private readonly Label _folderValue;
        private readonly StatusLine _status;
        private readonly Image _headerIcon;
        private bool _dragging;
        private Point _dragOffset;

        public event Action CaptureRequested;

        public SettingsForm(Icon appIcon)
        {
            using (Graphics graphics = CreateGraphics())
                _scale = graphics.DpiX / 96f;

            Text = "Simple Screenshot — настройки";
            Icon = appIcon;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Tokens.Bg;
            ForeColor = Tokens.Ink;
            Font = Theme.Px(15f);
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;
            ClientSize = new Size(S(BaseWidth), S(BaseHeight));
            MinimumSize = ClientSize;
            MaximumSize = ClientSize;

            using (Icon sized = new Icon(appIcon, new Size(S(40), S(40))))
                _headerIcon = sized.ToBitmap();

            PictureBox iconBox = new PictureBox();
            iconBox.Image = _headerIcon;
            iconBox.SizeMode = PictureBoxSizeMode.Zoom;
            iconBox.BackColor = Tokens.Bg;
            iconBox.SetBounds(S(24), S(24), S(40), S(40));
            Controls.Add(iconBox);
            AttachDrag(iconBox);

            Label title = AddLabel(this, "Simple Screenshot", S(76), S(22), S(300), S(28),
                Theme.Px(20f, FontWeight.Semibold), Tokens.Ink);
            Label subtitle = AddLabel(this, "PrtSc — снимок экрана", S(76), S(50), S(300), S(20),
                Theme.Px(13f), Tokens.Ink2);
            AttachDrag(title);
            AttachDrag(subtitle);
            AttachDrag(this);

            _close = new IconButton();
            _close.Icon = LucideIcon.X;
            _close.ToolTip = "Закрыть";
            _close.SetBounds(S(420), S(24), S(36), S(36));
            _close.Click += delegate { Close(); };
            Controls.Add(_close);

            AddLabel(this, "НАСТРОЙКИ", S(24), S(96), S(200), S(16),
                Theme.Px(12f, FontWeight.Medium), Tokens.Ink2);

            Card options = new Card();
            options.SetBounds(S(24), S(116), S(432), S(112));
            Controls.Add(options);

            Label autostartTitle = AddCardLabel(options, "Запускать при входе", S(16), S(0), S(320), S(56));
            _autostart = new Switch();
            _autostart.SetBounds(S(372), S(15), S(44), S(26));
            _autostart.SetOn(AutoStart.Wanted, false);
            _autostart.Toggled += delegate { SaveAutostart(); };
            options.Controls.Add(_autostart);

            Panel divider = new Panel();
            divider.BackColor = Tokens.Line;
            divider.SetBounds(S(16), S(56), S(400), 1);
            options.Controls.Add(divider);

            Label soundTitle = AddCardLabel(options, "Звук затвора", S(16), S(56), S(320), S(56));
            _sound = new Switch();
            _sound.SetBounds(S(372), S(71), S(44), S(26));
            _sound.SetOn(AppSettings.SoundEnabled, false);
            _sound.Toggled += delegate { SaveSound(); };
            options.Controls.Add(_sound);

            AddLabel(this, "СОХРАНЕНИЕ", S(24), S(244), S(240), S(16),
                Theme.Px(12f, FontWeight.Medium), Tokens.Ink2);

            Card folderCard = new Card();
            folderCard.SetBounds(S(24), S(264), S(432), S(92));
            Controls.Add(folderCard);

            AddCardLabel(folderCard, "Папка для скриншотов", S(16), S(10), S(300), S(22));
            _folderValue = new Label();
            _folderValue.Font = Theme.MonoPx(13f);
            _folderValue.ForeColor = Tokens.Ink2;
            _folderValue.BackColor = Tokens.Surface;
            _folderValue.AutoSize = false;
            _folderValue.AutoEllipsis = true;
            _folderValue.TextAlign = ContentAlignment.MiddleLeft;
            _folderValue.SetBounds(S(16), S(38), S(304), S(24));
            folderCard.Controls.Add(_folderValue);

            ApricotButton changeFolder = new ApricotButton();
            changeFolder.Plain = true;
            changeFolder.Text = "Изменить";
            changeFolder.Font = Theme.Px(13f, FontWeight.Medium);
            changeFolder.SetBounds(S(340), S(29), S(76), S(34));
            changeFolder.Click += delegate { ChooseFolder(); };
            folderCard.Controls.Add(changeFolder);

            _status = new StatusLine();
            _status.Font = Theme.Px(12f);
            _status.SetBounds(S(24), S(364), S(432), S(20));
            _status.Visible = false;
            Controls.Add(_status);

            AddLabel(this, "PrtSc · Shift — весь экран · Esc — отмена", S(24), S(390), S(432), S(20),
                Theme.Px(12f), Tokens.Ink3);

            ApricotButton close = new ApricotButton();
            close.Text = "Закрыть";
            close.TextInset = S(16);
            close.SetBounds(S(176), S(414), S(96), S(34));
            close.Click += delegate { Close(); };
            Controls.Add(close);

            ApricotButton capture = new ApricotButton();
            capture.Primary = true;
            capture.Text = "Сделать снимок";
            capture.Icon = LucideIcon.Camera;
            capture.TextInset = S(14);
            capture.SetBounds(S(280), S(414), S(176), S(34));
            capture.Click += delegate
            {
                Action handler = CaptureRequested;
                if (handler != null)
                    handler();
            };
            Controls.Add(capture);

            UpdateFolder();
        }

        public void ShowAndActivate()
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Location = CenterLocation(area, Size);
            Show();
            Activate();
            BringToFront();
        }

        internal static Point CenterLocation(Rectangle area, Size size)
        {
            return new Point(
                area.Left + (area.Width - size.Width) / 2,
                area.Top + (area.Height - size.Height) / 2);
        }

        private int S(int px)
        {
            return Theme.S(px, _scale);
        }

        private Label AddLabel(Control parent, string text, int x, int y, int width, int height, Font font, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = font;
            label.ForeColor = color;
            label.BackColor = parent is Card ? Tokens.Surface : Tokens.Bg;
            label.AutoSize = false;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.SetBounds(x, y, width, height);
            parent.Controls.Add(label);
            return label;
        }

        private Label AddCardLabel(Control parent, string text, int x, int y, int width, int height)
        {
            return AddLabel(parent, text, x, y, width, height, Theme.Px(15f), Tokens.Ink);
        }

        private void AttachDrag(Control control)
        {
            control.MouseDown += DragDown;
            control.MouseMove += DragMove;
            control.MouseUp += DragUp;
        }

        private void DragDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;
            _dragging = true;
            _dragOffset = new Point(e.X, e.Y);
        }

        private void DragMove(object sender, MouseEventArgs e)
        {
            if (!_dragging)
                return;
            Point screen = ((Control)sender).PointToScreen(new Point(e.X, e.Y));
            Location = new Point(screen.X - _dragOffset.X, screen.Y - _dragOffset.Y);
        }

        private void DragUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }

        private void SaveAutostart()
        {
            bool wanted = _autostart.IsOn;
            try
            {
                AutoStart.Apply(wanted);
                ClearError();
            }
            catch (Exception ex)
            {
                _autostart.SetOn(!wanted, true);
                ShowError("Не удалось изменить автозапуск: " + ex.Message);
            }
        }

        private void SaveSound()
        {
            try
            {
                AppSettings.SoundEnabled = _sound.IsOn;
                ClearError();
            }
            catch (Exception ex)
            {
                _sound.SetOn(!_sound.IsOn, true);
                ShowError("Не удалось сохранить звук: " + ex.Message);
            }
        }

        private void ChooseFolder()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Куда сохранять скриншоты";
                dialog.ShowNewFolderButton = true;
                if (Directory.Exists(AppSettings.SaveFolder))
                    dialog.SelectedPath = AppSettings.SaveFolder;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    Directory.CreateDirectory(dialog.SelectedPath);
                    AppSettings.SaveFolder = dialog.SelectedPath;
                    UpdateFolder();
                    ClearError();
                }
                catch (Exception ex)
                {
                    ShowError("Не получается использовать эту папку: " + ex.Message);
                }
            }
        }

        private void UpdateFolder()
        {
            _folderValue.Text = AppSettings.SaveFolder;
        }

        private void ShowError(string message)
        {
            _status.Line = message;
            _status.Tone = Tokens.Danger;
            _status.TextColor = Tokens.Danger;
            _status.Visible = true;
        }

        private void ClearError()
        {
            _status.Visible = false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Theme.NoteKeyboard();
            if (e.KeyCode == Keys.Escape)
            {
                Close();
                e.Handled = true;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            NativeMethods.SetForegroundWindow(Handle);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int round = 1;
                DwmSetWindowAttribute(Handle, 33, ref round, 4);
                int noBorder = unchecked((int)0xFFFFFFFE);
                DwmSetWindowAttribute(Handle, 34, ref noBorder, 4);
                int dark = 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, 4);
                DwmSetWindowAttribute(Handle, 19, ref dark, 4);
            }
            catch (Exception)
            {
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath path = Theme.RoundRect(
                new RectangleF(0, 0, Width - 1, Height - 1), S(Tokens.RadiusXl)))
                Region = new Region(path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Theme.RoundRect(
                new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), S(Tokens.RadiusXl)))
            using (Pen pen = new Pen(Tokens.Line, Math.Max(1f, _scale)))
                e.Graphics.DrawPath(pen, path);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_headerIcon != null)
                    _headerIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
