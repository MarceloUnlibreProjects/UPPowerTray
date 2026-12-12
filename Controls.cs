using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace UPPowerTray
{
    internal static class Ui
    {
        public static readonly Color Surface = Color.FromArgb(30, 31, 35);
        public static readonly Color Text = Color.FromArgb(247, 247, 249);
        public static readonly Color Muted = Color.FromArgb(197, 198, 206);
        public static readonly Color Line = Color.FromArgb(67, 68, 75);
        public static readonly Color Accent = Color.FromArgb(208, 165, 255);
        public static readonly Color Selected = Color.FromArgb(62, 49, 78);
        public static readonly Color Hover = Color.FromArgb(54, 55, 62);
        public static readonly Color Button = Color.FromArgb(41, 42, 47);
        public static float Scale = 1;
        public static int Px(int value) { return (int)Math.Round(value * Scale); }
        public static Rectangle Box(int x, int y, int w, int h)
        { return new Rectangle(Px(x), Px(y), Px(w), Px(h)); }

        public static void Round(Graphics g, Rectangle r, int radius, Color fill, Color edge, int width)
        {
            int d = Math.Min(Px(radius * 2), r.Height);
            using (var path = new GraphicsPath())
            {
                path.AddArc(r.X, r.Y, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
                if (width > 0)
                    using (var pen = new Pen(edge, Math.Max(1, Px(width)))) g.DrawPath(pen, path);
            }
        }

        public static void Tick(Graphics g, Rectangle r, Color color)
        {
            using (var pen = new Pen(color, Math.Max(2, r.Width / 10f))
                { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLines(pen, new[] { new PointF(r.X+r.Width*.24f, r.Y+r.Height*.52f),
                    new PointF(r.X+r.Width*.43f, r.Y+r.Height*.71f), new PointF(r.X+r.Width*.77f, r.Y+r.Height*.32f) });
        }

        public static void Write(Graphics g, string text, Font font, Rectangle r, Color color, bool center)
        {
            TextRenderer.DrawText(g, text, font, r, color, TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
                (center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
        }
    }

    internal enum Face { Icon, Swatch, Primary, Secondary, Switch, Language }

    internal sealed class Tile : Button
    {
        public Face Kind;
        public int Index;
        public bool Chosen;
        public Color Custom;
        private bool hot;

        public Tile()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hot = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = Rectangle.Inflate(ClientRectangle, -Ui.Px(2), -Ui.Px(2));
            bool focus = Focused && ShowFocusCues;
            var edge = focus ? Color.White : hot ? Ui.Muted : Ui.Line;
            switch (Kind)
            {
                case Face.Icon:
                    Ui.Round(g, r, 7, Chosen ? Ui.Selected : hot ? Ui.Hover : Ui.Button,
                        Chosen && !focus ? Ui.Accent : edge, Chosen || focus ? 2 : 1);
                    TrayIcons.Draw(g, Rectangle.Inflate(r, -Ui.Px(4), -Ui.Px(4)), (Symbol)Index,
                        Chosen ? Ui.Selected : hot ? Ui.Hover : Ui.Button, false);
                    break;
                case Face.Swatch:
                    var circle = Rectangle.Inflate(r, -Ui.Px(3), -Ui.Px(3));
                    if (Index < TrayIcons.Palette.Length || Chosen)
                    {
                        var color = Index == TrayIcons.Palette.Length ? Custom :
                            Color.FromArgb(TrayIcons.Palette[Index] | unchecked((int)0xff000000));
                        using (var brush = new SolidBrush(color)) g.FillEllipse(brush, circle);
                        if (Chosen) Ui.Tick(g, circle, TrayIcons.Contrast(color));
                    }
                    else
                    {
                        using (var brush = new LinearGradientBrush(circle, Color.Red, Color.Magenta, 35f))
                        {
                            brush.InterpolationColors = new ColorBlend
                            {
                                Colors = new[] { Color.Red, Color.Orange, Color.Yellow, Color.LimeGreen,
                                    Color.DeepSkyBlue, Color.BlueViolet, Color.Magenta },
                                Positions = new[] { 0f, .16f, .32f, .49f, .65f, .81f, 1f }
                            };
                            g.FillEllipse(brush, circle);
                        }
                    }
                    if (hot || focus || Chosen)
                        using (var pen = new Pen(focus ? Ui.Accent : Color.White, Ui.Px(2))) g.DrawEllipse(pen, r);
                    break;
                case Face.Switch:
                    var track = Ui.Box(2, 5, 39, 21);
                    Ui.Round(g, track, 11, Chosen ? Ui.Accent : Ui.Line, focus || hot ? Ui.Text : Ui.Muted, Chosen && !focus ? 0 : 1);
                    using (var brush = new SolidBrush(Chosen ? Ui.Surface : Ui.Text))
                        g.FillEllipse(brush, Ui.Box(Chosen ? 23 : 5, 8, 15, 15));
                    Ui.Write(g, Text, Font, new Rectangle(Ui.Px(50), 0, Width-Ui.Px(50), Height),
                        Enabled ? Ui.Text : Ui.Muted, false);
                    break;
                default:
                    bool primary = (Kind == Face.Primary || (Kind == Face.Language && Chosen)) && Enabled;
                    Ui.Round(g, r, 7, primary ? hot ? Color.FromArgb(222, 192, 255) : Ui.Accent :
                        hot ? Ui.Hover : Ui.Button, edge, focus ? 2 : primary ? 0 : 1);
                    Ui.Write(g, Text, Font, r, primary ? Ui.Surface : Enabled ? Ui.Text : Ui.Muted, true);
                    break;
            }
        }
    }

    internal sealed class PlanList : ListBox
    {
        private readonly Preferences draft;
        private readonly Font badgeFont;
        private int dragging = -1;
        public Guid? Active;
        public event Action Edited;

        public PlanList(Preferences preferences, Font small)
        {
            draft = preferences;
            badgeFont = small;
            DrawMode = DrawMode.OwnerDrawFixed;
            IntegralHeight = false;
            BorderStyle = BorderStyle.None;
            BackColor = Ui.Surface;
            ForeColor = Ui.Text;
            ItemHeight = Ui.Px(68);
            Items.AddRange(preferences.Plans.ToArray());
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            var p = (Plan)Items[e.Index];
            bool selected = (e.State & DrawItemState.Selected) != 0;
            var g = e.Graphics;
            var r = e.Bounds;
            int y = r.Y + r.Height / 2;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Ui.Surface)) g.FillRectangle(bg, r);
            if (selected)
                Ui.Round(g, Rectangle.Inflate(r, -Ui.Px(2), -Ui.Px(3)), 8, Ui.Selected,
                    Focused && ShowFocusCues ? Color.White : Ui.Accent, 2);
            else
                using (var line = new Pen(Ui.Line)) g.DrawLine(line, Ui.Px(6), r.Bottom-1, r.Right-Ui.Px(6), r.Bottom-1);
            using (var dots = new SolidBrush(Ui.Muted))
                for (int i=0; i<6; i++)
                    g.FillEllipse(dots, Ui.Px(13 + (i%2)*7), y + Ui.Px(-9 + (i/2)*7), Ui.Px(4), Ui.Px(4));

            var check = new Rectangle(Ui.Px(44), y-Ui.Px(10), Ui.Px(20), Ui.Px(20));
            Ui.Round(g, check, 4, p.Enabled ? Ui.Accent : Ui.Button, Ui.Muted, p.Enabled ? 0 : 1);
            if (p.Enabled) Ui.Tick(g, check, Ui.Surface);
            TrayIcons.Draw(g, new Rectangle(Ui.Px(82), y-Ui.Px(20), Ui.Px(40), Ui.Px(40)), p.Icon, p.Background, true);
            int right = r.Right-Ui.Px(12);
            if (p.Id == Active)
            {
                var badge = new Rectangle(right-Ui.Px(55), y-Ui.Px(13), Ui.Px(55), Ui.Px(26));
                Ui.Round(g, badge, 6, Color.FromArgb(26, 92, 58), Color.Empty, 0);
                Ui.Write(g, draft.Locale.Pick("Active", "Ativo"), badgeFont, badge, Color.FromArgb(195, 255, 211), true);
                right = badge.Left - Ui.Px(4);
            }
            Ui.Write(g, p.Name, Font, new Rectangle(Ui.Px(130), r.Y, right-Ui.Px(130), r.Height), Ui.Text, false);
        }

        private void Toggle()
        {
            var plan = SelectedItem as Plan;
            if (plan == null) return;
            plan.Enabled = !plan.Enabled;
            Invalidate();
            if (Edited != null) Edited();
        }

        private void MoveRow(int to)
        {
            int from = SelectedIndex;
            if (from < 0 || to < 0 || to >= Items.Count || to == from) return;
            var plan = draft.Plans[from];
            draft.Plans.RemoveAt(from);
            draft.Plans.Insert(to, plan);
            BeginUpdate();
            Items.RemoveAt(from);
            Items.Insert(to, plan);
            SelectedIndex = to;
            EndUpdate();
        }

        // Consume the grip and checkbox messages before the native list starts
        // tracking selection. It would otherwise move the selection under the drag.
        protected override void WndProc(ref Message m)
        {
            const int Down = 0x201, Up = 0x202, Double = 0x203, MoveMouse = 0x200, CaptureChanged = 0x215;
            if (m.Msg == CaptureChanged) dragging = -1;
            if (m.Msg == Down || m.Msg == Double || m.Msg == MoveMouse || m.Msg == Up)
            {
                int packed = unchecked((int)m.LParam.ToInt64());
                Point point = new Point((short)packed, (short)(packed >> 16));
                if ((m.Msg == Down || m.Msg == Double) && point.X < Ui.Px(75))
                {
                    int index = IndexFromPoint(point);
                    if (index < 0) return;
                    Focus();
                    SelectedIndex = index;
                    if (point.X < Ui.Px(36)) { dragging = index; Capture = true; }
                    else Toggle();
                    return;
                }
                if (m.Msg == MoveMouse && dragging >= 0)
                {
                    DragRow(point);
                    return;
                }
                if (m.Msg == Up && dragging >= 0)
                {
                    dragging = -1;
                    Capture = false;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = dragging >= 0 || e.X < Ui.Px(36) ? Cursors.SizeNS : Cursors.Hand;
            base.OnMouseMove(e);
        }

        private void DragRow(Point point)
        {
            int to = IndexFromPoint(point);
            if (point.Y < 0) to = Math.Max(0, TopIndex-1);
            if (point.Y >= Height) to = Math.Min(Items.Count-1, TopIndex+Height/ItemHeight);
            if (to < 0 || to == dragging) return;
            SelectedIndex = dragging;
            MoveRow(to);
            dragging = to;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Space) { Toggle(); return true; }
            if (keyData == (Keys.Alt | Keys.Up)) { MoveRow(SelectedIndex-1); return true; }
            if (keyData == (Keys.Alt | Keys.Down)) { MoveRow(SelectedIndex+1); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
