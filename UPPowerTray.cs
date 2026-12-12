using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

[assembly: System.Reflection.AssemblyVersion("2.2.0.0")]
[assembly: System.Reflection.AssemblyProduct("UP PowerTray")]
[assembly: System.Reflection.AssemblyTitle("UP PowerTray")]
[assembly: System.Reflection.AssemblyCompany("Unlibre Projects")]

namespace UPPowerTray
{
    internal static class Program
    {
        [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(int processId);

        [STAThread]
        private static void Main(string[] args)
        {
            bool silent = args.Contains("--tray");
            bool created;
            using (var open = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\UP.GamingTray.Show"))
            using (var instance = new Mutex(true, @"Local\UP.GamingTray.1", out created))
            {
                if (!created)
                {
                    if (!silent)
                    {
                        foreach (var process in System.Diagnostics.Process.GetProcessesByName("UPPowerTray"))
                            using (process) AllowSetForegroundWindow(process.Id);
                        open.Set();
                    }
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                try
                {
                    using (var visibility = new TrayVisibility())
                    using (var tray = new TrayApp(open, silent, PowerPlans.SetActive))
                    {
                        visibility.Start(tray.ShowTrayHint);
                        Application.Run(tray);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "UP PowerTray", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally { instance.ReleaseMutex(); }
            }
        }
    }

    internal static class Startup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "UP PowerTray";
        private const string PreviousName = "UP Gaming Tray";
        private static readonly string QuotedPath = "\"" + Application.ExecutablePath + "\"";
        internal static readonly string Command = QuotedPath + " --tray";

        internal static string Read()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                return key == null ? null : (key.GetValue(RunName) ?? key.GetValue(PreviousName)) as string;
        }

        internal static bool Enabled(string command)
        {
            if (String.IsNullOrWhiteSpace(command)) return false;
            string path = command.Trim();
            if (path.EndsWith(" --tray", StringComparison.OrdinalIgnoreCase))
                path = path.Substring(0, path.Length - 7).TrimEnd();
            return path.Equals(QuotedPath, StringComparison.OrdinalIgnoreCase)
                || path.Trim('"').EndsWith(@"\GamingTray.exe", StringComparison.OrdinalIgnoreCase)
                || path.Trim('"').EndsWith(@"\UPPowerTray.exe", StringComparison.OrdinalIgnoreCase);
        }

        internal static void Write(string command)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (command == null) key.DeleteValue(RunName, false);
                else key.SetValue(RunName, command, RegistryValueKind.String);
                if (Enabled(key.GetValue(PreviousName) as string)) key.DeleteValue(PreviousName, false);
            }
        }
    }

    internal enum ClickAction { Wait, Open, Switch, Ignore }

    internal sealed class TrayClicks
    {
        private int? first;
        public ClickAction Left(int now, int interval, bool allowDouble)
        {
            if (first.HasValue && unchecked((uint)(now - first.Value)) <= (uint)interval)
            {
                if (!allowDouble) return ClickAction.Ignore;
                first = null;
                return ClickAction.Open;
            }
            first = now;
            return allowDouble ? ClickAction.Wait : ClickAction.Switch;
        }
        public void Reset() { first = null; }
    }

    internal sealed class TrayApp : ApplicationContext
    {
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly NotifyIcon tray;
        private readonly Timer refresh = new Timer { Interval = 5000 };
        private readonly Timer single = new Timer { Interval = SystemInformation.DoubleClickTime };
        private readonly TrayClicks clicks = new TrayClicks();
        private readonly RegisteredWaitHandle listener;
        private readonly Action<Guid> setActive;
        private readonly Icon fallback = TrayIcons.Create(Plan.Default(Guid.Empty, ""));
        private Icon activeIcon;
        private Guid? active;
        private Preferences saved;
        private Preferences current = new Preferences();
        private SettingsWindow window;
        private bool disposed;
        private bool skipRelease;

        internal TrayApp(EventWaitHandle open, bool silent, Action<Guid> setActive)
        {
            this.setActive = setActive;
            tray = new NotifyIcon { Icon = fallback, Text = "UP PowerTray", ContextMenuStrip = menu, Visible = true };
            try { saved = Preferences.Load(Preferences.FilePath); }
            catch (Exception)
            {
                saved = new Preferences();
                Error("Could not read preferences. Using defaults until you save.");
            }
            PowerPlans.Locale = saved.Locale;
            menu.Items.Add(saved.Locale.Pick("Open window", "Abrir janela"));
            menu.Opening += delegate { CancelClick(); BuildMenu(); };
            tray.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                // Windows reports the double click on the second press. Cancel the
                // timer now, even if the second release is held beyond the timeout.
                skipRelease = e.Clicks == 2;
                if (skipRelease && saved.DoubleClick) OpenWindow();
            };
            tray.MouseUp += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                if (skipRelease) { skipRelease = false; return; }
                switch (clicks.Left(Environment.TickCount, SystemInformation.DoubleClickTime, saved.DoubleClick))
                {
                    case ClickAction.Wait:
                        single.Stop();
                        single.Interval = SystemInformation.DoubleClickTime;
                        single.Start();
                        break;
                    case ClickAction.Open: CancelClick(); OpenWindow(); break;
                    case ClickAction.Switch: Toggle(); break;
                }
            };
            single.Tick += delegate { CancelClick(); Toggle(); };
            refresh.Tick += delegate { RefreshState(false); };
            RefreshState(true);
            refresh.Start();

            // Marshal requests from a second launch onto the tray's UI thread.
            var handle = menu.Handle;
            listener = ThreadPool.RegisterWaitForSingleObject(open, delegate
            {
                try { menu.BeginInvoke(new Action(OpenWindow)); }
                catch (InvalidOperationException) { /* Application exiting. */ }
            }, null, Timeout.Infinite, false);
            if (!silent) OpenWindow();
        }

        private void CancelClick() { single.Stop(); clicks.Reset(); }

        private void OpenWindow()
        {
            if (disposed) return;
            CancelClick();
            if (window != null)
            {
                if (window.WindowState == FormWindowState.Minimized) window.WindowState = FormWindowState.Normal;
                if (window.Enabled) window.Activate();
                else if (Form.ActiveForm != null) Form.ActiveForm.Activate();
                return;
            }
            RefreshState(true);
            bool? startup = null;
            string command = null;
            try { command = Startup.Read(); startup = Startup.Enabled(command); }
            catch { /* Show unavailable switch. */ }
            var draft = saved.Match(current.Plans, active);
            window = new SettingsWindow(draft, active, startup, Save, startup == true &&
                !String.Equals(command, Startup.Command, StringComparison.OrdinalIgnoreCase));
            window.FormClosed += delegate { window = null; };
            window.Show();
        }

        private void Save(Preferences draft, bool? startup)
        {
            string oldCommand = startup.HasValue ? Startup.Read() : null;
            bool changed = false;
            try
            {
                draft.Save(Preferences.FilePath, delegate
                {
                    if (!startup.HasValue) return;
                    if (startup.Value ? oldCommand != Startup.Command : Startup.Enabled(oldCommand))
                    {
                        Startup.Write(startup.Value ? Startup.Command : null);
                        changed = true;
                    }
                });
            }
            catch
            {
                if (changed) Startup.Write(oldCommand);
                throw;
            }
            CancelClick();
            saved = draft;
            PowerPlans.Locale = saved.Locale;
            RefreshState(true);
        }

        private void BuildMenu()
        {
            RefreshState(true);
            while (menu.Items.Count > 0)
            {
                var item = menu.Items[0];
                if (item.Image != null) item.Image.Dispose();
                item.Dispose();
            }
            menu.ShowCheckMargin = true;
            menu.ShowImageMargin = true;
            var selected = current.Plans.Find(p => p.Id == active);
            menu.Items.Add(selected == null ? saved.Locale.Pick("Plan unavailable", "Plano indisponível") :
                saved.Locale.Pick("Active: ", "Ativo: ") + Escape(selected.Name)).Enabled = false;
            menu.Items.Add(new ToolStripSeparator());
            foreach (var plan in current.Plans)
            {
                Guid id = plan.Id;
                var bitmap = new Bitmap(32, 32);
                using (var g = Graphics.FromImage(bitmap))
                    TrayIcons.Draw(g, new Rectangle(0, 0, 32, 32), plan.Icon, plan.Background, true);
                var item = new ToolStripMenuItem(Escape(plan.Name), bitmap, delegate { Activate(id); });
                item.Checked = active == id;
                menu.Items.Add(item);
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(saved.Locale.Pick("Open window", "Abrir janela"), null, delegate { OpenWindow(); });
            menu.Items.Add(saved.Locale.Pick("Exit", "Sair"), null, delegate { ExitThread(); });
        }

        private static string Escape(string name)
        {
            if (name.Length > 65) name = name.Substring(0, 64) + "…";
            return name.Replace("&", "&&");
        }

        private void Toggle()
        {
            try
            {
                Guid id = PowerPlans.GetActive();
                var list = saved.Match(PowerPlans.Enumerate(), id);
                var next = list.Next(id);
                if (!next.HasValue) { Error(saved.Locale.Pick("No power plans available.", "Nenhum plano de energia disponível.")); return; }
                if (next.Value != id) Activate(next.Value);
                else RefreshState(true);
            }
            catch (Exception ex) { Error(ex.Message); }
        }

        private void Activate(Guid id)
        {
            try { setActive(id); }
            catch (Exception ex) { Error(ex.Message); }
            RefreshState(true);
        }

        private void RefreshState(bool force)
        {
            try
            {
                var id = PowerPlans.GetActive();
                if (!force && id == active) return;
                current = saved.Match(PowerPlans.Enumerate(), id);
                // Keep the initial pair fixed when the user switches before the first save.
                if (saved.Plans.Count == 0 && current.Plans.Count > 0) saved = current;
                var plan = current.Plans.Find(p => p.Id == id) ?? Plan.Default(id, PowerPlans.GetName(id));
                var icon = TrayIcons.Create(plan);
                tray.Icon = icon;
                if (activeIcon != null) activeIcon.Dispose();
                activeIcon = icon;
                string title = "UP PowerTray · " + plan.Name;
                tray.Text = title.Length <= 63 ? title : title.Substring(0, 62) + "…";
                active = id;
            }
            catch (Exception)
            {
                active = null;
                tray.Icon = fallback;
                tray.Text = "UP PowerTray · " + saved.Locale.Pick("Could not read the active plan", "Falha ao consultar plano");
            }
            if (window != null) window.SetActive(active);
        }

        internal void ShowTrayHint()
        {
            if (window != null) window.ShowTrayHint();
        }

        private void Error(string message)
        {
            tray.ShowBalloonTip(6000, "UP PowerTray", message, ToolTipIcon.Warning);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !disposed)
            {
                disposed = true;
                listener.Unregister(null);
                refresh.Dispose();
                single.Dispose();
                if (window != null) window.Dispose();
                tray.Visible = false;
                tray.Dispose();
                menu.Dispose();
                if (activeIcon != null) activeIcon.Dispose();
                fallback.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
