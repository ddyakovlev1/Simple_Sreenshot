using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace SimpleScreenshot.Hotkey
{
    /// <summary>
    /// Global Print Screen handling on a dedicated message-loop thread.
    /// The low-level hook is the primary channel; polling and RegisterHotKey
    /// are fallbacks for the moments Windows silently drops the hook.
    /// </summary>
    internal sealed class HotkeyService : IDisposable
    {
        private const int HotkeyId = 1;
        private const int DebounceMs = 500;

        private sealed class ServiceForm : Form
        {
            public Action Hotkey;
            public Action<IntPtr> RawInput;

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
                {
                    Action handler = Hotkey;
                    if (handler != null)
                        handler();
                    return;
                }
                if (m.Msg == NativeMethods.WM_INPUT)
                {
                    Action<IntPtr> raw = RawInput;
                    if (raw != null)
                        raw(m.LParam);
                    base.WndProc(ref m);
                    return;
                }
                base.WndProc(ref m);
            }
        }

        private readonly Func<int, bool> _keyDown;
        private readonly Func<int, bool> _modifierDown;
        private readonly Thread _thread;
        private readonly ManualResetEvent _ready = new ManualResetEvent(false);
        private readonly NativeMethods.LowLevelKeyboardProc _proc;

        private ServiceForm _form;
        private System.Windows.Forms.Timer _pollTimer;
        private System.Windows.Forms.Timer _watchdogTimer;
        private IntPtr _hook = IntPtr.Zero;
        private bool _registered;
        private bool _rawInputRegistered;
        private int _lastFire;
        private bool _pollWasDown;
        private int _disposed;
        private volatile bool _overlayActive;

        public event Action CaptureRequested;
        public event Action CancelRequested;
        public event Action FullScreenRequested;

        public HotkeyService() : this(NativeMethods.IsKeyDown, NativeMethods.IsKeyDown)
        {
        }

        internal HotkeyService(Func<int, bool> keyDown) : this(keyDown, keyDown)
        {
        }

        internal HotkeyService(Func<int, bool> keyDown, Func<int, bool> modifierDown)
        {
            _keyDown = keyDown;
            _modifierDown = modifierDown;
            _proc = HookProc;
            _thread = new Thread(Run);
            _thread.IsBackground = true;
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
            _ready.WaitOne(2000);
        }

        internal bool HookInstalledForTest
        {
            get
            {
                bool installed = false;
                InvokeOnService(delegate { installed = _hook != IntPtr.Zero; });
                return installed;
            }
        }

        internal bool OverlayActive
        {
            get { return _overlayActive; }
            set { _overlayActive = value; }
        }

        internal bool IsRunning
        {
            get
            {
                Thread thread = _thread;
                return thread != null && thread.IsAlive;
            }
        }

        internal bool RawInputRegisteredForTest
        {
            get { return _rawInputRegistered; }
        }

        internal bool ProcessKeyForTest(int vkCode, bool down)
        {
            return ProcessKey(vkCode, 0, false, down);
        }

        internal void DropHookForTest()
        {
            InvokeOnService(UninstallHook);
        }

        internal void PollOnceForTest()
        {
            InvokeOnService(PollOnce);
        }

        internal void TriggerForTest()
        {
            InvokeOnService(Raise);
        }

        private void Run()
        {
            try
            {
                _form = new ServiceForm();
                _form.Text = "SimpleScreenshot hotkey";
                _form.FormBorderStyle = FormBorderStyle.None;
                _form.ShowInTaskbar = false;
                _form.StartPosition = FormStartPosition.Manual;
                _form.Location = new Point(-32000, -32000);
                _form.Size = new Size(1, 1);
                _form.Hotkey = Raise;
                _form.HandleCreated += OnFormHandleCreated;

                Application.Run(_form);
            }
            catch (Exception)
            {
                // A hotkey failure must never bring the tray application down.
            }
            finally
            {
                _ready.Set();
                Cleanup();
            }
        }

        private void OnFormHandleCreated(object sender, EventArgs e)
        {
            EnsureHook();

            _registered = NativeMethods.RegisterHotKey(
                _form.Handle, HotkeyId, NativeMethods.MOD_NOREPEAT, HotkeyRules.VkSnapshot);

            _form.RawInput = HandleRawInput;
            NativeMethods.RAWINPUTDEVICE[] devices = new NativeMethods.RAWINPUTDEVICE[1];
            devices[0].UsagePage = 1;
            devices[0].Usage = 6;
            devices[0].Flags = NativeMethods.RIDEV_INPUTSINK;
            devices[0].Target = _form.Handle;
            _rawInputRegistered = NativeMethods.RegisterRawInputDevices(
                devices, 1, (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTDEVICE)));

            _pollTimer = new System.Windows.Forms.Timer();
            _pollTimer.Interval = 40;
            _pollTimer.Tick += delegate { PollOnce(); };
            _pollTimer.Start();

            _watchdogTimer = new System.Windows.Forms.Timer();
            _watchdogTimer.Interval = 10000;
            _watchdogTimer.Tick += delegate { ReinstallHook(); };
            _watchdogTimer.Start();

            _ready.Set();
        }

        private void EnsureHook()
        {
            if (_hook != IntPtr.Zero)
                return;

            _hook = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_KEYBOARD_LL, _proc, NativeMethods.GetModuleHandle(null), 0);
        }

        private void UninstallHook()
        {
            if (_hook == IntPtr.Zero)
                return;
            NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }

        private void ReinstallHook()
        {
            UninstallHook();
            EnsureHook();
        }

        private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN ||
                    msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP)
                {
                    NativeMethods.KBDLLHOOKSTRUCT data = (NativeMethods.KBDLLHOOKSTRUCT)
                        Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
                    bool extended = (data.flags & 1) != 0;
                    bool down = msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN;
                    if (ProcessKey(data.vkCode, data.scanCode, extended, down))
                        return new IntPtr(1);
                }
            }

            return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        private void HandleRawInput(IntPtr rawInput)
        {
            uint size = 0;
            uint headerSize = (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTHEADER));
            if (NativeMethods.GetRawInputData(
                rawInput, NativeMethods.RID_INPUT, IntPtr.Zero, ref size, headerSize) != 0)
                return;
            if (size == 0)
                return;

            IntPtr buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                uint got = NativeMethods.GetRawInputData(
                    rawInput, NativeMethods.RID_INPUT, buffer, ref size, headerSize);
                if (got == 0)
                    return;

                NativeMethods.RAWINPUT raw = (NativeMethods.RAWINPUT)
                    Marshal.PtrToStructure(buffer, typeof(NativeMethods.RAWINPUT));
                if (raw.Header.Type != NativeMethods.RIM_TYPEKEYBOARD)
                    return;

                bool down = (raw.Keyboard.Flags & 1) == 0;
                bool extended = (raw.Keyboard.Flags & 2) != 0;
                if (!down)
                    return;

                if (HotkeyRules.IsPrintScreen(
                    raw.Keyboard.VKey, raw.Keyboard.MakeCode, extended) &&
                    !HotkeyRules.ShouldPassThrough(AltDown(), WinDown()))
                    Raise();
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        private bool ProcessKey(int vkCode, int scanCode, bool extended, bool down)
        {
            if (HotkeyRules.IsPrintScreen(vkCode, scanCode, extended))
            {
                if (HotkeyRules.ShouldPassThrough(AltDown(), WinDown()))
                    return false;

                if (down)
                    Raise();
                return true;
            }

            if (_overlayActive)
            {
                if (vkCode == NativeMethods.VK_ESCAPE)
                {
                    if (down)
                        RaiseCancel();
                    return true;
                }

                if (vkCode == NativeMethods.VK_SHIFT ||
                    vkCode == NativeMethods.VK_LSHIFT ||
                    vkCode == NativeMethods.VK_RSHIFT)
                {
                    if (down)
                        RaiseFullScreen();
                    return false;
                }
            }

            return false;
        }

        private bool AltDown()
        {
            return _modifierDown(NativeMethods.VK_MENU);
        }

        private bool WinDown()
        {
            return _modifierDown(NativeMethods.VK_LWIN) || _modifierDown(NativeMethods.VK_RWIN);
        }

        private void PollOnce()
        {
            bool down = false;
            try
            {
                down = _keyDown(HotkeyRules.VkSnapshot);
            }
            catch (Exception)
            {
            }

            if (down && !_pollWasDown && !HotkeyRules.ShouldPassThrough(AltDown(), WinDown()))
                Raise();
            _pollWasDown = down;

            if (_hook == IntPtr.Zero)
                EnsureHook();
        }

        private void Raise()
        {
            int now = Environment.TickCount;
            int elapsed = unchecked(now - _lastFire);
            if (_lastFire != 0 && elapsed >= 0 && elapsed < DebounceMs)
                return;

            _lastFire = now;
            RaiseEvent(CaptureRequested);
        }

        private void RaiseCancel()
        {
            RaiseEvent(CancelRequested);
        }

        private void RaiseFullScreen()
        {
            RaiseEvent(FullScreenRequested);
        }

        private static void RaiseEvent(Action handler)
        {
            if (handler == null)
                return;

            try
            {
                handler();
            }
            catch (Exception)
            {
                // Never let a subscriber break the keyboard hook.
            }
        }

        private void InvokeOnService(Action action)
        {
            ServiceForm form = _form;
            if (form == null)
                return;

            try
            {
                if (form.IsDisposed || !form.IsHandleCreated)
                    return;
                if (form.InvokeRequired)
                    form.Invoke(action);
                else
                    action();
            }
            catch (Exception)
            {
            }
        }

        private void Cleanup()
        {
            if (_pollTimer != null)
            {
                _pollTimer.Stop();
                _pollTimer.Dispose();
                _pollTimer = null;
            }
            if (_watchdogTimer != null)
            {
                _watchdogTimer.Stop();
                _watchdogTimer.Dispose();
                _watchdogTimer = null;
            }
            if (_registered && _form != null && _form.IsHandleCreated)
            {
                NativeMethods.UnregisterHotKey(_form.Handle, HotkeyId);
                _registered = false;
            }
            if (_rawInputRegistered)
            {
                NativeMethods.RAWINPUTDEVICE[] remove = new NativeMethods.RAWINPUTDEVICE[1];
                remove[0].UsagePage = 1;
                remove[0].Usage = 6;
                remove[0].Flags = NativeMethods.RIDEV_REMOVE;
                remove[0].Target = IntPtr.Zero;
                NativeMethods.RegisterRawInputDevices(
                    remove, 1, (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTDEVICE)));
                _rawInputRegistered = false;
            }
            UninstallHook();
            if (_form != null)
            {
                try
                {
                    _form.Dispose();
                }
                catch (Exception)
                {
                }
            }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            ServiceForm form = _form;
            if (form != null && form.IsHandleCreated && !form.IsDisposed)
            {
                try
                {
                    form.BeginInvoke(new Action(delegate
                    {
                        if (_pollTimer != null)
                        {
                            _pollTimer.Stop();
                            _pollTimer.Dispose();
                            _pollTimer = null;
                        }
                        if (_watchdogTimer != null)
                        {
                            _watchdogTimer.Stop();
                            _watchdogTimer.Dispose();
                            _watchdogTimer = null;
                        }
                        if (_registered)
                        {
                            NativeMethods.UnregisterHotKey(form.Handle, HotkeyId);
                            _registered = false;
                        }
                        UninstallHook();
                        form.Close();
                        Application.ExitThread();
                    }));
                }
                catch (Exception)
                {
                }
            }

            if (_thread != null && _thread.IsAlive)
                _thread.Join(2000);
            _ready.Close();
        }
    }
}
