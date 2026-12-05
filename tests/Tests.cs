using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using SimpleScreenshot.Hotkey;
using SimpleScreenshot.UI;
using SimpleScreenshot.UI.Controls;

namespace SimpleScreenshot.Tests
{
    public static class HotkeyRulesTests
    {
        [Test] public static void PrintScreenByVirtualKey()
        {
            Assert.True(HotkeyRules.IsPrintScreen(0x2C, 0x37, true));
        }

        [Test] public static void PrintScreenByExtendedScanCode()
        {
            Assert.True(HotkeyRules.IsPrintScreen(0, 0x37, true));
            Assert.True(HotkeyRules.IsPrintScreen(0, 0x54, true));
        }

        [Test] public static void NumpadMultiplyIsNotPrintScreen()
        {
            Assert.True(!HotkeyRules.IsPrintScreen(0x6A, 0x37, false));
            Assert.True(!HotkeyRules.IsPrintScreen(0, 0x37, false));
        }

        [Test] public static void AltAndWinPassThrough()
        {
            Assert.True(HotkeyRules.ShouldPassThrough(true, false));
            Assert.True(HotkeyRules.ShouldPassThrough(false, true));
            Assert.True(!HotkeyRules.ShouldPassThrough(false, false));
        }
    }

    public static class ThemeTests
    {
        [Test] public static void MixEndpoints()
        {
            Assert.Equal(Tokens.Surface, Theme.Mix(Tokens.Surface, Tokens.Accent, 0f));
            Assert.Equal(Tokens.Accent, Theme.Mix(Tokens.Surface, Tokens.Accent, 1f));
        }

        [Test] public static void ScaleRounds()
        {
            Assert.Equal(5, Theme.S(4, 1.25f));
            Assert.Equal(4, Theme.S(4, 1f));
        }

        [Test] public static void EasingEndpoints()
        {
            Assert.Equal(0.0, Motion.EaseOut(0.0));
            Assert.Equal(1.0, Motion.EaseOut(1.0));
        }

        [Test] public static void LucideDrawsPixels()
        {
            using (Bitmap bmp = new Bitmap(24, 24))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Lucide.Draw(g, new RectangleF(0, 0, 24, 24), Tokens.Ink, LucideIcon.Camera);
                bool found = false;
                for (int x = 0; x < 24 && !found; x++)
                    for (int y = 0; y < 24; y++)
                        if (bmp.GetPixel(x, y).A > 0) { found = true; break; }
                Assert.True(found);
            }
        }
    }

    public static class ControlTests
    {
        [Test] public static void SwitchTogglesAndRaisesEvent()
        {
            using (Form host = new Form())
            using (Switch sw = new Switch())
            {
                host.Controls.Add(sw);
                int raised = 0;
                sw.Toggled += delegate { raised++; };
                sw.Toggle();
                Assert.True(sw.IsOn);
                Assert.Equal(1, raised);
                sw.SetOn(false, false);
                Assert.True(!sw.IsOn);
            }
        }

        [Test] public static void ControlsPaintWithoutErrors()
        {
            using (Form host = new Form())
            {
                host.Size = new Size(500, 200);
                Switch sw = new Switch(); sw.SetBounds(10, 10, 44, 26);
                ApricotButton btn = new ApricotButton(); btn.Text = "Сделать снимок"; btn.Primary = true; btn.SetBounds(70, 10, 160, 34);
                IconButton icon = new IconButton(); icon.Icon = LucideIcon.X; icon.SetBounds(240, 10, 36, 36);
                Card card = new Card(); card.SetBounds(10, 60, 300, 100);
                StatusLine status = new StatusLine(); status.Line = "Не удалось сохранить настройки"; status.SetBounds(10, 165, 300, 20);
                host.Controls.Add(sw); host.Controls.Add(btn); host.Controls.Add(icon); host.Controls.Add(card); host.Controls.Add(status);
                using (Bitmap bmp = new Bitmap(500, 200))
                    host.DrawToBitmap(bmp, new Rectangle(0, 0, 500, 200));
            }
        }
    }

    public static class MenuModelTests
    {
        [Test] public static void MenuHasExpectedItems()
        {
            System.Collections.Generic.IReadOnlyList<MenuItemModel> items = MenuModel.Build();
            Assert.Equal(5, items.Count);
            Assert.Equal("Сделать снимок", items[0].Text);
            Assert.Equal(MenuAction.Capture, items[0].Action);
            Assert.True(items[1].Separator);
            Assert.Equal("Настройки…", items[2].Text);
            Assert.Equal(MenuAction.Settings, items[2].Action);
            Assert.True(items[3].Separator);
            Assert.Equal("Выход", items[4].Text);
            Assert.Equal(MenuAction.Exit, items[4].Action);
        }
    }

    public static class SettingsFormTests
    {
        [Test] public static void CentersInsideWorkingArea()
        {
            Point point = SettingsForm.CenterLocation(
                new Rectangle(100, 50, 1920, 1025), new Size(480, 470));
            Assert.Equal(820, point.X);
            Assert.Equal(327, point.Y);
        }
    }

    public static class CaptureOverlayTests
    {
        [Test] public static void OverlayDrawsHint()
        {
            using (Bitmap shot = new Bitmap(400, 300))
            {
                using (Graphics g = Graphics.FromImage(shot))
                    g.Clear(Color.White);

                using (CaptureOverlay overlay = new CaptureOverlay(shot, new Rectangle(0, 0, 400, 300)))
                {
                    overlay.CreateControl();
                    using (Bitmap bmp = new Bitmap(400, 300))
                    {
                        overlay.DrawToBitmap(bmp, new Rectangle(0, 0, 400, 300));
                        int dark = 0;
                        for (int x = 0; x < 400; x++)
                            for (int y = 250; y < 300; y++)
                                if (bmp.GetPixel(x, y).R < 60)
                                    dark++;
                        Assert.True(dark > 100, "hint should be drawn, dark=" + dark);
                    }
                }
            }
        }
    }

    public static class HotkeyServiceTests
    {
        [Test] public static void PollingFallbackFiresOnce()
        {
            bool pressed = false;
            using (HotkeyService service = new HotkeyService(
                delegate(int vk) { return vk == HotkeyRules.VkSnapshot && pressed; }))
            {
                int fired = 0;
                service.CaptureRequested += delegate { Interlocked.Increment(ref fired); };
                Thread.Sleep(100);
                service.DropHookForTest();
                pressed = true;
                service.PollOnceForTest();
                pressed = false;
                service.PollOnceForTest();
                Thread.Sleep(100);
                Assert.Equal(1, fired);
            }
        }

        [Test] public static void PollingFallbackIgnoresAltPrtSc()
        {
            bool pressed = false;
            bool alt = false;
            using (HotkeyService service = new HotkeyService(
                delegate(int vk) { return vk == HotkeyRules.VkSnapshot && pressed; },
                delegate(int vk) { return vk == 0x12 && alt; }))
            {
                int fired = 0;
                service.CaptureRequested += delegate { Interlocked.Increment(ref fired); };
                Thread.Sleep(100);
                service.DropHookForTest();
                alt = true;
                pressed = true;
                service.PollOnceForTest();
                pressed = false;
                service.PollOnceForTest();
                Assert.Equal(0, fired);
            }
        }

        [Test] public static void PollingFallbackIgnoresWinPrtSc()
        {
            bool pressed = false;
            bool win = false;
            using (HotkeyService service = new HotkeyService(
                delegate(int vk) { return vk == HotkeyRules.VkSnapshot && pressed; },
                delegate(int vk) { return vk == 0x5B && win; }))
            {
                int fired = 0;
                service.CaptureRequested += delegate { Interlocked.Increment(ref fired); };
                Thread.Sleep(100);
                service.DropHookForTest();
                win = true;
                pressed = true;
                service.PollOnceForTest();
                pressed = false;
                service.PollOnceForTest();
                Assert.Equal(0, fired);
            }
        }

        [Test] public static void EscCancelsOnlyWhenOverlayActive()
        {
            using (HotkeyService service = new HotkeyService(delegate(int vk) { return false; }))
            {
                int cancelled = 0;
                service.CancelRequested += delegate { Interlocked.Increment(ref cancelled); };

                Assert.True(!service.ProcessKeyForTest(0x1B, true));
                Assert.Equal(0, cancelled);

                service.OverlayActive = true;
                Assert.True(service.ProcessKeyForTest(0x1B, true));
                Assert.Equal(1, cancelled);

                service.OverlayActive = false;
                Assert.True(!service.ProcessKeyForTest(0x1B, true));
                Assert.Equal(1, cancelled);
            }
        }

        [Test] public static void ShiftRequestsFullScreenOnlyWhenOverlayActive()
        {
            using (HotkeyService service = new HotkeyService(delegate(int vk) { return false; }))
            {
                int requested = 0;
                service.FullScreenRequested += delegate { Interlocked.Increment(ref requested); };

                Assert.True(!service.ProcessKeyForTest(0x10, true));
                Assert.Equal(0, requested);

                service.OverlayActive = true;
                Assert.True(!service.ProcessKeyForTest(0x10, true));
                Assert.Equal(1, requested);
            }
        }

        [Test] public static void IsRunningTracksTheThread()
        {
            HotkeyService service = new HotkeyService();
            Thread.Sleep(100);
            Assert.True(service.IsRunning);
            service.Dispose();
            Thread.Sleep(100);
            Assert.True(!service.IsRunning);
        }

        [Test] public static void DebounceIgnoresRepeatedTrigger()
        {
            bool pressed = false;
            using (HotkeyService service = new HotkeyService(delegate(int vk) { return pressed; }))
            {
                int fired = 0;
                service.CaptureRequested += delegate { Interlocked.Increment(ref fired); };
                service.TriggerForTest();
                service.TriggerForTest();
                Thread.Sleep(100);
                Assert.Equal(1, fired);
            }
        }

        [Test] public static void StartsAndStops()
        {
            using (HotkeyService service = new HotkeyService())
            {
                Thread.Sleep(100);
                Assert.True(service.HookInstalledForTest);
            }
        }
    }

    public static class AutoStartTests
    {
        [Test] public static void TaskXmlRunsElevatedWithoutTimeLimit()
        {
            string xml = AutoStart.BuildTaskXml(@"C:\Program Files\Simple & Co\SimpleScreenshot.exe", @"PC\Danil");
            System.Xml.XmlDocument doc = new System.Xml.XmlDocument();
            doc.LoadXml(xml.Replace("encoding=\"UTF-16\"", ""));
            System.Xml.XmlNamespaceManager ns = new System.Xml.XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("t", "http://schemas.microsoft.com/windows/2004/02/mit/task");

            Assert.Equal("HighestAvailable", doc.SelectSingleNode("//t:Principal/t:RunLevel", ns).InnerText);
            Assert.Equal("InteractiveToken", doc.SelectSingleNode("//t:Principal/t:LogonType", ns).InnerText);
            Assert.Equal(@"PC\Danil", doc.SelectSingleNode("//t:LogonTrigger/t:UserId", ns).InnerText);
            Assert.Equal("PT0S", doc.SelectSingleNode("//t:Settings/t:ExecutionTimeLimit", ns).InnerText);
            Assert.Equal("4", doc.SelectSingleNode("//t:Settings/t:Priority", ns).InnerText);
            Assert.Equal("false", doc.SelectSingleNode("//t:Settings/t:DisallowStartIfOnBatteries", ns).InnerText);
            Assert.Equal("false", doc.SelectSingleNode("//t:Settings/t:StopIfGoingOnBatteries", ns).InnerText);
            Assert.Equal("IgnoreNew", doc.SelectSingleNode("//t:Settings/t:MultipleInstancesPolicy", ns).InnerText);
            Assert.Equal("\"C:\\Program Files\\Simple & Co\\SimpleScreenshot.exe\"",
                doc.SelectSingleNode("//t:Exec/t:Command", ns).InnerText);
        }
    }
}
