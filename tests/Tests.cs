using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using UPPowerTray;
using Microsoft.Win32;

class Tests
{
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        Console.WriteLine("OK " + name);
    }

    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var active = PowerPlans.GetActive();
            var installed = PowerPlans.Enumerate();
            Check(installed.Any(p => p.Id == active), "Windows: " + String.Join(", ", installed.Select(p => p.Name)));
            Logic();
            Window(installed, active, args[0].Substring("--preview=".Length));
            if (args[1] == "--tray=True" || args[2] == "--visibility=True") Tray(args[2] == "--visibility=True");
            Check(PowerPlans.GetActive() == active, "Plano ativo preservado");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static void Logic()
    {
        var a = Plan.Default(Guid.NewGuid(), "A");
        var b = Plan.Default(Guid.NewGuid(), "B");
        var c = Plan.Default(Guid.NewGuid(), "C");
        var d = Plan.Default(Guid.NewGuid(), "D");
        var plans = new List<Plan> { a, b, c, d };
        var settings = new Preferences();
        Check(settings.Locale == Language.English, "Inglês por padrão");
        string exe = @"C:\Games\UPPowerTray.exe";
        Check(TrayVisibility.Matches(@"c:\games\UPPOWERTRAY.EXE", exe, 1) &&
            !TrayVisibility.Matches(@"C:\Other\UPPowerTray.exe", exe, 1) &&
            !TrayVisibility.Matches(exe, exe, 2) && !TrayVisibility.Matches(null, exe, 1),
            "Visibilidade limitada ao caminho e ao ícone corretos");
        Check(TrayVisibility.Matches(@"{F1B32785-6FBA-4FCF-9D55-7B8E7F157091}\UPPowerTray.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UPPowerTray.exe"), 1),
            "Caminho do Explorer com GUID de pasta");
        Check(settings.Next(a.Id) == null, "Sem planos");
        Check(settings.Match(plans.Take(1).ToList(), a.Id).Next(a.Id) == a.Id, "Um plano");
        settings = settings.Match(plans, a.Id);
        Check(settings.Next(a.Id) == b.Id && settings.Next(b.Id) == a.Id, "Dois planos");
        settings.Plans[3].Enabled = true;
        settings.Plans.Reverse();
        Check(settings.Next(d.Id) == b.Id && settings.Next(b.Id) == a.Id && settings.Next(a.Id) == d.Id
            && settings.Next(c.Id) == d.Id, "Ordem, ciclo, plano externo");
        var draft = settings.Match(plans, a.Id);
        draft.Plans[0].Rgb = 0x337799;
        draft.Plans[0].Icon = Symbol.Network;
        draft.DoubleClick = false;
        draft.Locale = Language.Portuguese;
        Check(settings.Plans[0].Rgb != draft.Plans[0].Rgb, "Rascunho independente");
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xml");
        try
        {
            File.WriteAllText(path, "<Preferences><DoubleClick>false</DoubleClick></Preferences>");
            var legacy = Preferences.Load(path);
            Check(legacy.Locale == Language.English && !legacy.DoubleClick, "Configuração anterior sem idioma");
            settings.Save(path, delegate {});
            draft.Save(path, delegate {});
            try { settings.Save(path, delegate { throw new UnauthorizedAccessException(); }); }
            catch (UnauthorizedAccessException) { }
            var loaded = Preferences.Load(path);
            d.Name = "Alterado";
            var actual = loaded.Match(new List<Plan> { a, d }, a.Id);
            Check(actual.Locale == Language.Portuguese, "Idioma salvo e restaurado");
            Check(actual.Plans.Count == 2 && actual.Plans[0].Id == d.Id && actual.Plans[0].Name == d.Name &&
                actual.Plans[0].Rgb == 0x337799 && actual.Plans[0].Icon == Symbol.Network && !actual.DoubleClick,
                "Persistência, falha de gravação, plano renomeado e removido");
        }
        finally { if (File.Exists(path)) File.Delete(path); }

        var clicks = new TrayClicks();
        Check(clicks.Left(0, 500, true) == ClickAction.Wait && clicks.Left(200, 500, true) == ClickAction.Open,
            "Duplo clique sem troca");
        Check(clicks.Left(700, 500, false) == ClickAction.Switch && clicks.Left(800, 500, false) == ClickAction.Ignore
            && clicks.Left(1250, 500, false) == ClickAction.Switch, "Duplo clique desligado");
        Check(Startup.Command.EndsWith("\" --tray") && Startup.Enabled(Startup.Command), "Comando silencioso");
        Check(Startup.Enabled("\"C:\\Antigo\\UPPowerTray.exe\"") && !Startup.Enabled(null) &&
            !Startup.Enabled("\"C:\\Outro.exe\""), "Compatibilidade com a inicialização antiga");
    }

    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr handle, int msg, IntPtr w, IntPtr l);
    static void Mouse(PlanList list, int message, int x, int y)
    {
        SendMessage(list.Handle, message, new IntPtr(message == 514 ? 0 : 1), new IntPtr(Ui.Px(x) | (Ui.Px(y) << 16)));
    }
    static void Window(List<Plan> installed, Guid active, string preview)
    {
        var prefs = new Preferences().Match(installed, active);
        bool didSave = false;
        using (var form = new SettingsWindow(prefs, active, true, delegate(Preferences p, bool? startup)
            { didSave = !p.DoubleClick && startup == false && p.Locale == Language.Portuguese; }, true))
        {
            form.ShowInTaskbar = false;
            form.Opacity = 0;
            form.Show();
            Application.DoEvents();
            var list = form.Controls.OfType<PlanList>().Single();
            var buttons = form.Controls.OfType<Tile>();
            Check(buttons.Any(t => t.Text == "Save") && buttons.Single(t => t.Text == "English").Chosen,
                "Interface inicial em inglês");
            if (list.Items.Count > 1)
            {
                Guid first = prefs.Plans[0].Id;
                Mouse(list, 513, 18, 34);
                Mouse(list, 512, 18, 102);
                Mouse(list, 514, 18, 102);
                Check(prefs.Plans[1].Id == first, "Arrastar pela alça");
                Mouse(list, 513, 18, 102);
                Mouse(list, 512, 18, 34);
                Mouse(list, 514, 18, 34);
                Check(prefs.Plans[0].Id == first, "Restaurar ordem");
                list.SelectedIndex = 1;
            }
            if (!String.IsNullOrEmpty(preview))
                using (var image = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                    image.Save(preview, System.Drawing.Imaging.ImageFormat.Png);
                }
            int selected = list.SelectedIndex;
            buttons.Single(t => t.Text == "Português").PerformClick();
            Check(buttons.Any(t => t.Text == "Salvar") && buttons.Any(t => t.AccessibleName == "Controle") &&
                list.SelectedIndex == selected, "Tradução imediata sem perder a seleção");
            form.ShowTrayHint();
            buttons.Single(t => t.Text == "English").PerformClick();
            Check(buttons.Any(t => t.Text == "Save") && buttons.Any(t => t.AccessibleName == "Gamepad") &&
                form.Controls.OfType<Label>().Any(t => t.Text.StartsWith("Icon hidden?")), "Voltar ao inglês e traduzir a ajuda");
            buttons.Single(t => t.Text == "Português").PerformClick();
            if (!String.IsNullOrEmpty(preview))
                using (var image = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                    image.Save(Path.ChangeExtension(preview, ".pt.png"), System.Drawing.Imaging.ImageFormat.Png);
                }
            using (var inspect = new Timer { Interval = 100 })
            {
                bool ok = false;
                inspect.Tick += delegate
                {
                    inspect.Stop();
                    var about = Application.OpenForms.OfType<CreditsWindow>().Single();
                    ok = about.Text == "Créditos" && about.Controls.OfType<Tile>().Any(t =>
                        t.AccessibleDescription == "https://github.com/MarceloUnlibreProjects");
                    if (!String.IsNullOrEmpty(preview))
                        using (var image = new Bitmap(about.Width, about.Height))
                        {
                            about.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                            image.Save(Path.ChangeExtension(preview, ".credits.png"), System.Drawing.Imaging.ImageFormat.Png);
                        }
                    about.Close();
                };
                inspect.Start();
                buttons.Single(t => t.Text == "Créditos").PerformClick();
                Check(ok && form.Text == "UP PowerTray", "Créditos e destino do GitHub");
            }
            Mouse(list, 513, 52, 34);
            Mouse(list, 514, 52, 34);
            Check(!prefs.Plans[0].Enabled, "Desmarcar plano");
            Mouse(list, 513, 52, 34);
            Mouse(list, 514, 52, 34);
            Check(prefs.Plans[0].Enabled, "Marcar plano");
            foreach (var button in buttons.Where(t => t.Kind == Face.Icon)) button.PerformClick();
            buttons.Single(t => t.Kind == Face.Swatch && t.Index == 6).PerformClick();
            Check(prefs.Plans[0].Icon == Symbol.Moon && prefs.Plans[0].Rgb == 0xffd731, "Ícones e cores");
            foreach (var button in buttons.Where(t => t.Kind == Face.Switch)) button.PerformClick();
            buttons.Single(t => t.Kind == Face.Primary).PerformClick();
            Check(didSave, "Salvar as duas opções");
        }
        using (var form = new SettingsWindow(new Preferences(), null, null, delegate { throw new Exception("Save"); }))
        {
            Check(!form.Controls.OfType<Tile>().Single(t => t.Kind == Face.Primary).Enabled, "Lista vazia");
        }
        var many = new Preferences();
        for (int i = 0; i < 20; i++) many.Plans.Add(Plan.Default(Guid.NewGuid(), new String('X', 250)));
        many.Plans[0].Enabled = true;
        bool committed = false;
        using (var form = new SettingsWindow(many, null, false, delegate { committed = true; }))
        {
            form.ShowInTaskbar = false;
            form.Opacity = 0;
            form.Show();
            Application.DoEvents();
            var list = form.Controls.OfType<PlanList>().Single();
            Mouse(list, 513, 52, 34);
            Mouse(list, 514, 52, 34);
            Check(!form.Controls.OfType<Tile>().Single(t => t.Kind == Face.Primary).Enabled, "Impedir salvar sem seleção");
            list.SelectedIndex = 19;
            Check(list.TopIndex > 0, "Rolagem com 20 planos");
            form.Controls.OfType<Tile>().Single(t => t.Text == "Cancel").PerformClick();
            Check(!committed && form.IsDisposed, "Cancelar descarta alterações");
        }
    }

    static void Click(NotifyIcon tray, int count)
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        foreach (var name in new[] { "OnMouseDown", "OnMouseUp" })
            typeof(NotifyIcon).GetMethod(name, flags).Invoke(tray, new object[] {
                new MouseEventArgs(MouseButtons.Left, count, 0, 0, 0) });
    }

    static void WaitForClick()
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        while (elapsed.ElapsedMilliseconds < SystemInformation.DoubleClickTime + 100)
        { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
    }

    static void CheckVisibility(TrayVisibility visibility)
    {
        bool failed = false;
        visibility.Start(delegate { failed = true; });
        var clock = System.Diagnostics.Stopwatch.StartNew();
        using (var root = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings"))
        {
            while (!failed && root != null && clock.ElapsedMilliseconds < 13000)
            {
                Application.DoEvents();
                foreach (var name in root.GetSubKeyNames())
                using (var entry = root.OpenSubKey(name))
                {
                    if (entry == null || !String.Equals(entry.GetValue("ExecutablePath") as string,
                        Application.ExecutablePath, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!Object.Equals(entry.GetValue("IsPromoted"), 1)) continue;
                    Check(!failed, "Windows 11 registrou o ícone temporário como visível");
                    // Only this test's randomly named temporary executable is touched.
                    using (var test = root.OpenSubKey(name, true))
                    {
                        if (!String.Equals(test.GetValue("ExecutablePath") as string, Application.ExecutablePath,
                            StringComparison.OrdinalIgnoreCase)) throw new Exception("Unexpected test icon");
                        test.SetValue("IsPromoted", 0, RegistryValueKind.DWord);
                        using (var restart = new TrayVisibility())
                            restart.Start(delegate { failed = true; });
                        Check(!failed && Object.Equals(test.GetValue("IsPromoted"), 0), "Respeitar ocultação posterior");
                        test.DeleteValue("IsPromoted", false);
                    }
                    return;
                }
                System.Threading.Thread.Sleep(50);
            }
        }
        throw new Exception("Explorer não confirmou a visibilidade do ícone de teste.");
    }

    static void Tray(bool testVisibility)
    {
        var requested = new List<Guid>();
        using (var visibility = testVisibility ? new TrayVisibility() : null)
        using (var signal = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset))
        using (var app = new TrayApp(signal, true, requested.Add))
        {
            if (visibility != null) CheckVisibility(visibility);
            Check(Application.OpenForms.Count == 0, "Inicialização silenciosa");
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var method = typeof(TrayApp).GetMethod("BuildMenu", flags);
            var saved = (Preferences)typeof(TrayApp).GetField("saved", flags).GetValue(app);
            saved.Locale = Language.English;
            method.Invoke(app, null);
            var menu = (ContextMenuStrip)typeof(TrayApp).GetField("menu", flags).GetValue(app);
            Check(menu.Items.Cast<ToolStripItem>().Any(t => t.Text == "Open window") &&
                menu.Items.Cast<ToolStripItem>().Any(t => t.Text == "Exit"), "Menu em inglês");
            saved.Locale = Language.Portuguese;
            method.Invoke(app, null);
            Check(menu.Items.Cast<ToolStripItem>().Any(t => t.Text == "Sair"), "Menu em português");
            menu.Items.Cast<ToolStripItem>().Single(t => t.Text == "Abrir janela").PerformClick();
            Application.DoEvents();
            Check(Application.OpenForms.Count == 1, "Abrir pelo menu");
            var window = Application.OpenForms[0];
            signal.Set();
            for (int i = 0; i < 25; i++) { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
            Check(Application.OpenForms.Count == 1 && Application.OpenForms[0] == window, "Janela única");
            window.Close();
            Check(Application.OpenForms.Count == 0, "Fechar pelo X");
            signal.Set();
            for (int i = 0; i < 40 && Application.OpenForms.Count == 0; i++)
            { Application.DoEvents(); System.Threading.Thread.Sleep(10); }
            Check(Application.OpenForms.Count == 1, "Reabrir por sinal da segunda instância");
            Application.OpenForms[0].Close();
            var icon = (NotifyIcon)typeof(TrayApp).GetField("tray", flags).GetValue(app);
            var active = PowerPlans.GetActive();
            var prefs = new Preferences().Match(PowerPlans.Enumerate(), active);
            typeof(TrayApp).GetField("saved", flags).SetValue(app, prefs);
            Click(icon, 1);
            Click(icon, 2);
            WaitForClick();
            Check(Application.OpenForms.Count == 1 && requested.Count == 0, "Duplo clique cancela o temporizador");
            Application.OpenForms[0].Close();
            if (prefs.Plans.Count > 1)
            {
                Click(icon, 1);
                Check(requested.Count == 0, "Aguardar intervalo do Windows");
                WaitForClick();
                Check(requested.Count == 1 && requested[0] == prefs.Next(active), "Troca simulada após clique simples");
                prefs.DoubleClick = false;
                Click(icon, 1);
                Click(icon, 2);
                Check(requested.Count == 2 && Application.OpenForms.Count == 0, "Troca imediata única com duplo clique desativado");
            }
        }
        using (var signal = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset))
        using (var app = new TrayApp(signal, false, requested.Add))
        {
            Check(Application.OpenForms.Count == 1, "Execução manual abre configurações");
            Application.OpenForms[0].Close();
        }
    }
}
