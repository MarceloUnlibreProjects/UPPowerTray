using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace UPPowerTray
{
    internal static class TrayIcons
    {
        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);

        public static readonly int[] Palette = { 0x703edc, 0x504bda, 0x197bea, 0x14cce6, 0x008e83, 0x0f8258,
            0xffd731, 0xff923a, 0xee404e, 0xe055af, 0x505e70 };

        public static Color Contrast(Color color)
        {
            return (color.R * 299 + color.G * 587 + color.B * 114 > 153000)
                ? Color.FromArgb(30, 30, 36) : Color.White;
        }

        public static Icon Create(Plan plan)
        {
            using (var bitmap = new Bitmap(64, 64))
            using (var g = Graphics.FromImage(bitmap))
            {
                Draw(g, new Rectangle(0, 0, 64, 64), plan.Icon, plan.Background, true);
                IntPtr handle = bitmap.GetHicon();
                try { using (var borrowed = Icon.FromHandle(handle)) return (Icon)borrowed.Clone(); }
                finally { DestroyIcon(handle); }
            }
        }

        public static void Draw(Graphics g, Rectangle box, Symbol symbol, Color background, bool disc)
        {
            var state = g.Save();
            g.TranslateTransform(box.X, box.Y);
            g.ScaleTransform(box.Width / 64f, box.Height / 64f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color ink = disc ? Contrast(background) : Color.White;
            using (var fill = new SolidBrush(ink))
            using (var bg = new SolidBrush(background))
            using (var line = new Pen(ink, 5) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (disc) g.FillEllipse(bg, 1, 1, 62, 62);
                if (symbol == Symbol.Leaf)
                {
                    using (var leaf = new GraphicsPath())
                    {
                        leaf.AddBezier(18, 39, 13, 18, 38, 14, 48, 15);
                        leaf.AddBezier(48, 15, 48, 38, 35, 49, 23, 43);
                        leaf.CloseFigure();
                        g.FillPath(fill, leaf);
                    }
                    using (var vein = new Pen(background, 3)) g.DrawBezier(vein, 21, 44, 26, 34, 33, 29, 40, 23);
                    using (var stem = new Pen(ink, 4))
                    { stem.StartCap = stem.EndCap = LineCap.Round; g.DrawLine(stem, 17, 49, 25, 39); }
                }
                else if (symbol == Symbol.Gamepad)
                {
                    using (var pad = new GraphicsPath())
                    {
                        pad.AddBezier(20, 21, 12, 22, 10, 33, 9, 43);
                        pad.AddBezier(9, 43, 10, 51, 18, 51, 25, 40);
                        pad.AddLine(25, 40, 39, 40);
                        pad.AddBezier(39, 40, 46, 51, 54, 51, 55, 43);
                        pad.AddBezier(55, 43, 54, 33, 52, 22, 44, 21);
                        pad.AddBezier(44, 21, 37, 24, 27, 24, 20, 21);
                        pad.CloseFigure();
                        g.FillPath(fill, pad);
                    }
                    using (var pen = new Pen(background, 4))
                    {
                        g.DrawLine(pen, 17, 31, 28, 31);
                        g.DrawLine(pen, 22.5f, 25.5f, 22.5f, 36.5f);
                    }
                    using (var brush = new SolidBrush(background))
                    { g.FillEllipse(brush, 40, 25, 5, 5); g.FillEllipse(brush, 46, 32, 5, 5); }
                }
                else if (symbol == Symbol.Bolt)
                {
                    using (var bolt = new GraphicsPath())
                    { bolt.AddPolygon(new Point[] { new Point(34, 11), new Point(18, 35), new Point(29, 35),
                        new Point(26, 53), new Point(47, 27), new Point(35, 27) }); g.FillPath(fill, bolt); }
                }
                else switch (symbol)
                {
                    case Symbol.Joystick:
                        g.FillEllipse(fill, 23, 10, 18, 18);
                        g.DrawLine(line, 32, 25, 32, 40);
                        g.FillPolygon(fill, new[] { new Point(16,36), new Point(48,36), new Point(54,49), new Point(10,49) });
                        g.FillRectangle(fill, 10, 48, 44, 4);
                        break;
                    case Symbol.Trophy:
                        g.DrawArc(line, 12, 18, 40, 19, -15, 210);
                        g.FillPie(fill, 20, -5, 24, 45, 0, 180);
                        g.FillRectangle(fill, 20, 14, 24, 8);
                        g.DrawLine(line, 32, 37, 32, 49);
                        g.DrawLine(line, 23, 49, 41, 49);
                        break;
                    case Symbol.Battery:
                        g.DrawRectangle(line, 10, 21, 39, 22);
                        g.FillRectangle(fill, 51, 27, 6, 10);
                        g.FillRectangle(fill, 17, 27, 10, 10);
                        break;
                    case Symbol.Briefcase:
                        g.DrawRectangle(line, 24, 15, 16, 10);
                        g.FillRectangle(fill, 11, 21, 42, 27);
                        g.FillRectangle(bg, 11, 31, 42, 4);
                        g.FillRectangle(fill, 28, 30, 8, 8);
                        break;
                    case Symbol.Laptop:
                        g.DrawRectangle(line, 15, 17, 34, 24);
                        g.DrawLine(line, 10, 46, 54, 46);
                        break;
                    case Symbol.Monitor:
                        g.DrawRectangle(line, 12, 16, 40, 25);
                        g.DrawLine(line, 32, 42, 32, 48);
                        g.DrawLine(line, 23, 49, 41, 49);
                        break;
                    case Symbol.Wifi:
                        for (int r = 10; r <= 30; r += 10) g.DrawArc(line, 32-r, 46-r, r*2, r*2, 225, 90);
                        g.FillEllipse(fill, 28, 42, 8, 8);
                        break;
                    case Symbol.Network:
                        g.DrawLines(line, new[] { new Point(15,44), new Point(32,17), new Point(49,44) });
                        g.FillEllipse(fill, 25, 10, 14, 14);
                        g.FillEllipse(fill, 8, 37, 14, 14);
                        g.FillEllipse(fill, 42, 37, 14, 14);
                        break;
                    case Symbol.Moon:
                        using (var moon = new GraphicsPath())
                        {
                            moon.AddBezier(32, 12, 4, 15, 9, 55, 36, 51);
                            moon.AddBezier(36, 51, 44, 50, 50, 44, 51, 36);
                            moon.AddBezier(51, 36, 35, 41, 24, 25, 32, 12);
                            g.FillPath(fill, moon);
                        }
                        break;
                }
            }
            g.Restore(state);
        }
    }
}
