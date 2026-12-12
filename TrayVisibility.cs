using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace UPPowerTray
{
    // Windows 11 Explorer stores the per-icon toggle here. This is not a
    // documented shell API, so missing or unfamiliar entries are left alone.
    internal sealed class TrayVisibility : IDisposable
    {
        private const string Settings = @"Control Panel\NotifyIconSettings";
        private const string Policy = @"Software\Policies\Microsoft\Windows\Explorer";
        private readonly Timer retry = new Timer { Interval = 250 };
        private readonly bool supported;
        private readonly bool hasChoice;
        private int attempts;

        [DllImport("shell32.dll")]
        private static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);

        internal static bool Matches(string registeredPath, string executable, object uid)
        {
            // The application's first and only WinForms NotifyIcon has UID 1.
            if (String.IsNullOrEmpty(registeredPath) || !Object.Equals(uid, 1)) return false;
            string path = Environment.ExpandEnvironmentVariables(registeredPath);
            if (path.StartsWith("{", StringComparison.Ordinal) && path.Length > 38 && path[38] == '\\')
            {
                Guid folder;
                if (!Guid.TryParse(path.Substring(0, 38), out folder)) return false;
                IntPtr value;
                int result = SHGetKnownFolderPath(ref folder, 0x4000, IntPtr.Zero, out value);
                try
                {
                    if (result != 0 || value == IntPtr.Zero) return false;
                    path = Path.Combine(Marshal.PtrToStringUni(value), path.Substring(39));
                }
                finally { Marshal.FreeCoTaskMem(value); }
            }
            return String.Equals(path, executable, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsOurs(RegistryKey entry)
        {
            if (entry == null) return false;
            var path = entry.GetValue("ExecutablePath") as string;
            string exe = Application.ExecutablePath;
            return path != null && path.EndsWith("\\" + Path.GetFileName(exe), StringComparison.OrdinalIgnoreCase)
                && Matches(path, exe, entry.GetValue("UID"));
        }

        private static string Find(RegistryKey root)
        {
            if (root == null) return null;
            foreach (var name in root.GetSubKeyNames())
                using (var entry = root.OpenSubKey(name))
                    if (IsOurs(entry)) return name;
            return null;
        }

        // Inspect the previous state before registering the icon. An explicit
        // choice, including "hidden", belongs to the user on subsequent runs.
        internal TrayVisibility()
        {
            try
            {
                if (Environment.OSVersion.Version.Build < 22000) return;
                using (var policy = Registry.CurrentUser.OpenSubKey(Policy))
                    if (policy != null && Object.Equals(policy.GetValue("NoSystraySystemPromotion"), 1)) return;
                using (var root = Registry.CurrentUser.OpenSubKey(Settings))
                {
                    string name = Find(root);
                    if (name != null)
                        using (var entry = root.OpenSubKey(name))
                            hasChoice = entry != null && entry.GetValue("IsPromoted") != null;
                }
                supported = true;
            }
            catch (Exception) { supported = false; }
        }

        internal void Start(Action showHint)
        {
            if (hasChoice) return;
            if (!supported) { showHint(); return; }
            retry.Tick += delegate { TryShow(showHint); };
            TryShow(showHint);
        }

        private void TryShow(Action showHint)
        {
            retry.Stop();
            try
            {
                using (var root = Registry.CurrentUser.OpenSubKey(Settings))
                {
                    string name = Find(root);
                    if (name == null)
                    {
                        // Explorer creates the entry asynchronously at login.
                        if (++attempts < 9)
                        {
                            retry.Interval = Math.Min(2000, attempts * 250);
                            retry.Start();
                            return;
                        }
                    }
                    else using (var entry = root.OpenSubKey(name, true))
                    {
                        if (IsOurs(entry))
                        {
                            if (!Object.Equals(entry.GetValue("IsPromoted"), 1))
                                entry.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                            if (Object.Equals(entry.GetValue("IsPromoted"), 1)) return;
                        }
                    }
                }
            }
            catch (Exception) { /* Leave the working notification icon in place. */ }
            showHint();
        }

        public void Dispose() { retry.Dispose(); }
    }
}
