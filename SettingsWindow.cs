using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UPPowerTray
{
    internal sealed class SettingsWindow : Form
    {
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(
            IntPtr window, int attribute, ref int value, int size);

        private readonly List<Font> fonts = new List<Font>();
        private readonly ToolTip hints = new ToolTip();
        private readonly Preferences draft;
        private readonly Action<Preferences, bool?> save;
        private readonly PlanList list;
        private readonly Tile[] icons = new Tile[12], colors = new Tile[12];
        private readonly Tile startup, doubleClick, confirm;
        private readonly Tile english, portuguese;
        private readonly List<Action<Language>> translations = new List<Action<Language>>();
        private readonly Label planName, tip;
        private readonly Panel sample;
        private readonly Font small, body, bold;
        private readonly Icon logo;
        private Plan Selected { get { return list.SelectedItem as Plan; } }

        internal SettingsWindow(Preferences preferences, Guid? active, bool? autoStart, Action<Preferences, bool?> onSave,
            bool updateStartup = false)
        {
            draft = preferences;
            save = onSave;
            Text = "UP PowerTray";
            logo = TrayIcons.Create(new Plan { Icon = Symbol.Gamepad, Rgb = 0x703edc });
            Icon = logo;
            BackColor = Ui.Surface;
            ForeColor = Ui.Text;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            DoubleBuffered = true;
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            using (var g = CreateGraphics())
                Ui.Scale = Math.Min(g.DpiX / 96f, Math.Min((area.Width-26)/872f, (area.Height-66)/554f));
            ClientSize = new Size(Ui.Px(872), Ui.Px(554));
            small = MakeFont(14, false);
            body = MakeFont(16, false);
            bold = MakeFont(17, true);
            var title = MakeFont(24, true);
            Font = body;
            Bind(LabelAt("", 25, 17, 410, 36, title, Ui.Text), "Power plans", "Planos de energia");
            Bind(LabelAt("", 26, 59, 410, 27, MakeFont(15, false), Ui.Muted),
                "Select plans and drag to reorder them.", "Marque os planos e arraste para mudar a ordem.");
            list = new PlanList(draft, small) { Bounds = Ui.Box(23, 97, 411, 272), Font = MakeFont(17, false), Active = active };
            list.Height = list.ItemHeight * 4;
            Controls.Add(list);
            if (list.Items.Count == 0)
            {
                var empty = LabelAt("", 30, 125, 383, 90, body, Ui.Muted);
                Bind(empty, "No plans available. Reopen this window to try again.",
                    "Nenhum plano disponível. Reabra a janela para tentar novamente.");
                empty.BringToFront();
            }
            tip = LabelAt("", 53, 391, 385, 43, small, Ui.Muted);

            Bind(LabelAt("", 479, 17, 168, 36, title, Ui.Text), "Icon & color", "Ícone e cor");
            english = MakeButton(Face.Language, "English", Ui.Box(655, 17, 87, 36),
                delegate { SetLanguage(Language.English); });
            portuguese = MakeButton(Face.Language, "Português", Ui.Box(745, 17, 104, 36),
                delegate { SetLanguage(Language.Portuguese); });
            english.Font = portuguese.Font = small;
            sample = new Panel { Bounds = Ui.Box(481, 65, 54, 54) };
            sample.Paint += delegate(object sender, PaintEventArgs e)
            {
                if (Selected != null) TrayIcons.Draw(e.Graphics, sample.ClientRectangle, Selected.Icon, Selected.Background, true);
            };
            Controls.Add(sample);
            planName = LabelAt("", 545, 66, 303, 50, MakeFont(19, true), Ui.Text);
            planName.AutoEllipsis = true;
            planName.UseMnemonic = false;
            for (int i=0; i<icons.Length; i++)
            {
                int index = i;
                icons[i] = MakeButton(Face.Icon, "", Ui.Box(479 + i%6*63, 130 + i/6*59, 54, 54), delegate
                {
                    Selected.Icon = (Symbol)index;
                    UpdatePreview();
                });
                icons[i].Index = i;
            }

            Bind(LabelAt("", 480, 251, 360, 29, bold, Ui.Text), "Background color", "Cor de fundo");
            for (int i=0; i<colors.Length; i++)
            {
                int index = i;
                colors[i] = MakeButton(Face.Swatch, "", Ui.Box(483 + i%6*63, 285 + i/6*48, 45, 45), delegate
                {
                    if (index < TrayIcons.Palette.Length) Selected.Rgb = TrayIcons.Palette[index];
                    else using (var dialog = new ColorDialog { Color = Selected.Background, FullOpen = true, AnyColor = true })
                    {
                        if (dialog.ShowDialog(this) != DialogResult.OK) return;
                        Selected.Rgb = dialog.Color.ToArgb() & 0xffffff;
                    }
                    UpdatePreview();
                });
                colors[i].Index = i;
            }

            startup = MakeButton(Face.Switch, "", Ui.Box(26, 472, 390, 31), ToggleSwitch);
            startup.Chosen = autoStart == true;
            startup.Enabled = autoStart.HasValue;
            Bind(startup, startup.Enabled ? "Start with Windows" : "Start with Windows (unavailable)",
                startup.Enabled ? "Iniciar com o Windows" : "Iniciar com o Windows (indisponível)");
            if (updateStartup)
            {
                var notice = LabelAt("", 272, 468, 157, 40, small, Ui.Muted);
                Bind(notice, "Save to update path.", "Salve para atualizar o caminho.");
                notice.BackColor = Footer;
                notice.BringToFront();
                startup.Width = Ui.Px(243);
                startup.Click += delegate { notice.Visible = startup.Chosen; };
            }
            doubleClick = MakeButton(Face.Switch, "", Ui.Box(26, 508, 390, 31), ToggleSwitch);
            Bind(doubleClick, "Double-click to open this window", "Abrir janela com dois cliques");
            doubleClick.Chosen = draft.DoubleClick;
            var credits = MakeButton(Face.Secondary, "", Ui.Box(441, 482, 119, 48), delegate
            {
                using (var about = new CreditsWindow(draft.Locale, Icon, body, title, small))
                    about.ShowDialog(this);
            });
            Bind(credits, "Credits", "Créditos");
            var cancel = MakeButton(Face.Secondary, "", Ui.Box(570, 482, 131, 48), delegate { Close(); });
            Bind(cancel, "Cancel", "Cancelar");
            CancelButton = cancel;
            confirm = MakeButton(Face.Primary, "", Ui.Box(711, 482, 138, 48), Commit);
            Bind(confirm, "Save", "Salvar");
            confirm.Font = bold;
            list.SelectedIndexChanged += delegate { UpdatePreview(); };
            list.Edited += UpdatePreview;
            if (list.Items.Count > 0) list.SelectedIndex = 0;
            SetLanguage(draft.Locale);
        }

        internal void ShowTrayHint()
        {
            tip.Top = Ui.Px(375);
            tip.Height = Ui.Px(30);
            var hint = LabelAt("", 53, 404, 385, 46, small, Ui.Muted);
            Bind(hint, "Icon hidden? Drag it from the ^ menu to the clock.",
                "Ícone oculto? Arraste-o da seta ^ para perto do relógio.");
            SetLanguage(draft.Locale);
        }

        private void Bind(Control control, string en, string pt)
        {
            translations.Add(language => control.Text = language.Pick(en, pt));
        }

        private void SetLanguage(Language language)
        {
            draft.Locale = language;
            foreach (var translate in translations) translate(language);
            bool pt = language == Language.Portuguese;
            english.Chosen = !pt;
            portuguese.Chosen = pt;
            english.Invalidate();
            portuguese.Invalidate();
            list.AccessibleName = language.Pick("Power plans. Press Space to select, Alt and arrows to reorder.",
                "Planos de energia. Espaço marca o plano. Alt e setas reordenam.");
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i].AccessibleName = (pt ? Translation.IconsPt : Translation.IconsEn)[i];
                colors[i].AccessibleName = (pt ? Translation.ColorsPt : Translation.ColorsEn)[i];
                hints.SetToolTip(icons[i], icons[i].AccessibleName);
                hints.SetToolTip(colors[i], colors[i].AccessibleName);
            }
            UpdatePreview();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int enabled = 1;
            if (DwmSetWindowAttribute(Handle, 20, ref enabled, 4) != 0)
                DwmSetWindowAttribute(Handle, 19, ref enabled, 4);
        }

        private Font MakeFont(int size, bool heavy)
        {
            var font = new Font(heavy ? "Segoe UI Semibold" : "Segoe UI", size * Ui.Scale, FontStyle.Regular, GraphicsUnit.Pixel);
            fonts.Add(font);
            return font;
        }

        private Label LabelAt(string text, int x, int y, int w, int h, Font font, Color color)
        {
            var label = new Label { Text = text, Bounds = Ui.Box(x,y,w,h), Font = font,
                ForeColor = color, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            Controls.Add(label);
            return label;
        }

        private Tile MakeButton(Face kind, string text, Rectangle rect, EventHandler handler)
        {
            var button = new Tile { Kind = kind, Text = text, Bounds = rect, Font = body,
                BackColor = kind == Face.Switch || kind == Face.Primary || kind == Face.Secondary ? Footer : Ui.Surface };
            button.Click += handler;
            Controls.Add(button);
            return button;
        }

        private void ToggleSwitch(object sender, EventArgs e)
        {
            var button = (Tile)sender;
            button.Chosen = !button.Chosen;
            button.Invalidate();
        }

        private void Commit(object sender, EventArgs e)
        {
            draft.DoubleClick = doubleClick.Chosen;
            try { save(draft, startup.Enabled ? (bool?)startup.Chosen : null); }
            catch (Exception ex)
            {
                MessageBox.Show(this, draft.Locale.Pick("Could not save settings.", "Não foi possível salvar.") +
                    Environment.NewLine + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Close();
        }

        public void SetActive(Guid? active)
        {
            list.Active = active;
            list.Invalidate();
        }

        private void UpdatePreview()
        {
            var p = Selected;
            planName.Text = p == null ? "" : p.Name;
            int swatch = p == null ? -1 : Array.IndexOf(TrayIcons.Palette, p.Rgb);
            for (int i=0; i<icons.Length; i++)
            {
                icons[i].Enabled = colors[i].Enabled = p != null;
                icons[i].Chosen = p != null && (int)p.Icon == i;
                colors[i].Chosen = p != null && (swatch == i || (i == TrayIcons.Palette.Length && swatch == -1));
                if (p != null) colors[i].Custom = p.Background;
                colors[i].Invalidate();
                icons[i].Invalidate();
            }
            int count = draft.Plans.Count(row => row.Enabled);
            confirm.Enabled = count > 0;
            tip.Text = count == 0 ? draft.Locale.Pick("Select at least one plan to save.", "Marque pelo menos um plano para salvar.") :
                count == 1 ? draft.Locale.Pick("Click the tray icon to activate this plan.", "Cada clique ativa o único plano marcado.") :
                draft.Locale.Pick("Click the tray icon to switch to the next plan.", "Cada clique no ícone avança um plano.");
            tip.ForeColor = count == 0 ? Color.FromArgb(255, 191, 124) : Ui.Muted;
            sample.Invalidate();
            list.Invalidate();
            Invalidate();
        }

        private static readonly Color Footer = Color.FromArgb(25, 26, 30);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (list == null) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(Footer)) g.FillRectangle(brush, Ui.Box(0, 458, 873, 97));
            using (var line = new Pen(Ui.Line))
            {
                g.DrawLine(line, Ui.Px(456), Ui.Px(23), Ui.Px(456), Ui.Px(434));
                g.DrawLine(line, 0, Ui.Px(458), Width, Ui.Px(458));
            }
            Ui.Round(g, Ui.Box(29, 402, 14, 21), 7, Ui.Surface, Ui.Muted, 1);
            using (var pen = new Pen(Ui.Muted, Ui.Px(2)))
                g.DrawLine(pen, Ui.Px(36), Ui.Px(406), Ui.Px(36), Ui.Px(411));
            Ui.Round(g, Ui.Box(482, 390, 363, 45), 7, Ui.Button, Ui.Line, 1);
            Ui.Write(g, draft.Locale.Pick("Preview", "Prévia"), body, Ui.Box(495, 390, 99, 45), Ui.Text, false);
            using (var pen = new Pen(Ui.Text, Math.Max(1, Ui.Px(2))))
                g.DrawLines(pen, new[] { new Point(Ui.Px(657),Ui.Px(415)), new Point(Ui.Px(663),Ui.Px(409)),
                    new Point(Ui.Px(669),Ui.Px(415)) });
            if (Selected != null) TrayIcons.Draw(g, Ui.Box(686, 402, 21, 21), Selected.Icon, Selected.Background, true);
            TrayIcons.Draw(g, Ui.Box(717, 398, 29, 29), Symbol.Wifi, Ui.Button, false);
            TrayIcons.Draw(g, Ui.Box(748, 399, 27, 27), Symbol.Battery, Ui.Button, false);
            Ui.Write(g, DateTime.Now.ToString("HH:mm"), body, Ui.Box(780, 390, 58, 45), Ui.Text, true);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                hints.Dispose();
                foreach (var font in fonts) font.Dispose();
                fonts.Clear();
                if (logo != null) logo.Dispose();
            }
        }
    }

    internal sealed class CreditsWindow : Form
    {
        internal const string Profile = "https://github.com/MarceloUnlibreProjects";

        internal CreditsWindow(Language language, Icon icon, Font body, Font title, Font small)
        {
            Text = language.Pick("Credits", "Créditos");
            Icon = icon;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = ShowInTaskbar = false;
            BackColor = Ui.Surface;
            ClientSize = new Size(Ui.Px(398), Ui.Px(250));
            var version = typeof(Program).Assembly.GetName().Version.ToString(3);
            AddLine("UP PowerTray", title, 17, 40, Ui.Text);
            AddLine(language.Pick("Version ", "Versão ") + version, small, 58, 24, Ui.Accent);
            AddLine(language.Pick("Developed by Unlibre Projects", "Desenvolvido por Unlibre Projects"),
                body, 98, 28, Ui.Text);
            AddLine("@MarceloUnlibreProjects", small, 128, 24, Ui.Muted);
            var github = new Tile { Text = "GitHub ↗", Kind = Face.Primary, Bounds = Ui.Box(28, 181, 164, 46),
                Font = body, AccessibleDescription = Profile };
            github.Click += delegate
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Profile) { UseShellExecute = true }); }
                catch (Exception)
                {
                    MessageBox.Show(this, language.Pick("Open this link in your browser.", "Abra este link no navegador.") +
                        Environment.NewLine + Profile, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            var close = new Tile { Text = language.Pick("Close", "Fechar"), Kind = Face.Secondary,
                Bounds = Ui.Box(206, 181, 164, 46), Font = body, DialogResult = DialogResult.Cancel };
            Controls.Add(github);
            Controls.Add(close);
            CancelButton = close;
        }

        private void AddLine(string text, Font font, int top, int height, Color color)
        {
            Controls.Add(new Label { Text = text, Font = font, ForeColor = color,
                Bounds = Ui.Box(8, top, 382, height), TextAlign = ContentAlignment.MiddleCenter });
        }
    }
}
