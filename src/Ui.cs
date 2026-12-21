// Look & feel: graphite palette from the v5 mockup, one bright green only on the main action.
// Views are drawn by hand on a Canvas (fast, no flicker, few window handles) with clickable hit areas.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FreeDrop
{
    static class UI
    {
        public static readonly Color A0 = C(0x1C1E21), A1 = C(0x24272B), A2 = C(0x2B2E33), A3 = C(0x34373D), Ln = C(0x393D43),
            T = C(0xF0F1F3), T2 = C(0xA5AAB3), Pri = C(0x2FC477), PriHover = C(0x45D08A), PriText = C(0x062814),
            Ok = C(0xA5CBB6), Att = C(0xD9B572), Err = C(0xE18B8B), Sw = C(0x7A8494), Av = C(0x3A3E44);

        static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        public static Font F(float size, bool bold = false)
        {
            string k = size + (bold ? "b" : "");
            Font f;
            if (!fonts.TryGetValue(k, out f)) fonts[k] = f = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
            return f;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
        public static void Dark(Form f)
        {
            f.HandleCreated += (o, e) =>
            {
                int on = 1, round = 2, cap = 0x00211E1C; // COLORREF of A0: caption matches the window
                DwmSetWindowAttribute(f.Handle, 20, ref on, 4);
                DwmSetWindowAttribute(f.Handle, 33, ref round, 4);
                DwmSetWindowAttribute(f.Handle, 35, ref cap, 4);
            };
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = rad * 2;
            if (rad <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }

        public static void Fill(Graphics g, Rectangle r, Color c, int rad = 8)
        {
            using (var p = Round(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
        }

        // Placeholder bar for data that is still being fetched; MainForm flips the phase every 450 ms
        public static bool SkelPhase;
        public static bool ForceSkel, ForcePanel, ForceDemo, ForceTab, ForcePend;
        // One 900 ms pulse for every window that shows placeholders; each hook redraws only if it has something to wait for
        static readonly List<Action> pulseHooks = new List<Action>();
        static Timer pulseTimer;
        public static void OnPulse(Action hook)
        {
            pulseHooks.Add(hook);
            if (pulseTimer != null) return;
            pulseTimer = new Timer { Interval = 900 };
            pulseTimer.Tick += (o, e) => { SkelPhase = !SkelPhase; foreach (var h in pulseHooks) h(); };
            pulseTimer.Start();
        }
        public static void Skel(Graphics g, Rectangle r, int rad = 4) { Fill(g, r, SkelPhase ? C(0x3A3E45) : C(0x30343A), Math.Min(rad, r.Height / 2)); }

        public static void Stroke(Graphics g, Rectangle r, Color c, int rad = 8)
        {
            using (var p = Round(new RectangleF(r.X + .5f, r.Y + .5f, r.Width - 1, r.Height - 1), rad)) using (var pen = new Pen(c)) g.DrawPath(pen, p);
        }

        public static void Text(Graphics g, string s, Font f, Color c, Rectangle r, bool right = false, bool center = false, bool wrap = false)
        {
            if (center && !wrap) { Centered(g, s, f, c, r); return; }
            var fl = TextFormatFlags.NoPrefix | (wrap ? TextFormatFlags.WordBreak : TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter)
                | (right ? TextFormatFlags.Right : center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left);
            TextRenderer.DrawText(g, s, f, r, c, fl);
        }

        // Optical centering for pills, circles and buttons: the middle of capital letters and digits sits
        // exactly on the middle of the box (GDI's own vertical centering puts them 1–2 px low)
        static void Centered(Graphics g, string s, Font f, Color c, Rectangle r)
        {
            var fl = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            int w = Math.Min(TextRenderer.MeasureText(g, s, f, Size.Empty, fl).Width, r.Width);
            var ff = f.FontFamily;
            float em = f.SizeInPoints * g.DpiY / 72f;
            float ascent = em * ff.GetCellAscent(f.Style) / ff.GetEmHeight(f.Style);
            float cap = em * 0.70f; // Segoe UI cap height
            int top = (int)Math.Round(r.Y + r.Height / 2f + cap / 2f - ascent);
            int left = r.X + (r.Width - w) / 2;
            TextRenderer.DrawText(g, s, f, new Rectangle(left, top, w + 1, (int)Math.Ceiling(em * 1.4f)), c, fl | TextFormatFlags.EndEllipsis);
        }

        // Left-aligned text whose capital letters are centred on the line y = cy (for dots and icons next to text)
        public static void TextMid(Graphics g, string s, Font f, Color c, int x, int cy, int width)
        {
            var fl = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            var ff = f.FontFamily;
            float em = f.SizeInPoints * g.DpiY / 72f;
            float ascent = em * ff.GetCellAscent(f.Style) / ff.GetEmHeight(f.Style);
            int top = (int)Math.Round(cy + em * 0.70f / 2f - ascent);
            TextRenderer.DrawText(g, s, f, new Rectangle(x, top, width, (int)Math.Ceiling(em * 1.4f)), c, fl);
        }

        public static int W(string s, Font f) { return TextRenderer.MeasureText(s, f, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width; }

        // Status pill: kind "ok" | "okm" (outlined) | "att" | "err" | "" (neutral) | "tag"
        public static int Pill(Graphics g, string s, string kind, int x, int y, bool alignRight = false)
        {
            var f = F(8.5f, true);
            int w = W(s, f) + 18, h = 22;
            if (alignRight) x -= w;
            var r = new Rectangle(x, y, w, h);
            Color fg = kind == "ok" || kind == "okm" ? Ok : kind == "att" ? Att : kind == "err" ? Err : kind == "tag" ? T : T2;
            if (kind == "okm") Stroke(g, r, Color.FromArgb(110, Ok), 11);
            else Fill(g, r, kind == "tag" ? A3 : Color.FromArgb(kind == "" ? 22 : 36, fg), 11);
            Text(g, s, f, fg, r, center: true);
            return w;
        }

        public static void Avatar(Graphics g, string s, int x, int y, int d = 26)
        {
            using (var b = new SolidBrush(Av)) g.FillEllipse(b, x, y, d, d);
            Text(g, s, F(8.5f, true), T, new Rectangle(x, y, d, d), center: true);
        }

        // Gift glyph used for the app icon, the tray and the window titles
        public static void Gift(Graphics g, Rectangle r, Color accent)
        {
            float u = r.Width / 24f, x = r.X, y = r.Y;
            using (var a = new SolidBrush(accent)) using (var w = new SolidBrush(Color.FromArgb(233, 236, 241))) using (var d = new SolidBrush(A0)) using (var pen = new Pen(accent, 2 * u))
            {
                g.FillRectangle(a, x + 3 * u, y + 10 * u, 18 * u, 4 * u);
                g.FillRectangle(w, x + 5 * u, y + 14 * u, 14 * u, 7 * u);
                g.FillRectangle(d, x + 11 * u, y + 10 * u, 2 * u, 11 * u);
                g.DrawEllipse(pen, x + 5.5f * u, y + 4.5f * u, 6 * u, 5 * u);
                g.DrawEllipse(pen, x + 12.5f * u, y + 4.5f * u, 6 * u, 5 * u);
            }
        }

        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        // Same look for the tray and the window: a rounded green tile filling the whole icon (like the other tools),
        // a gift on it, and a round badge with the number of games still to claim in the bottom-right corner
        public static Icon AppIcon(int size, bool dot) { return AppIcon(size, dot ? 1 : 0); }
        public static Icon AppIcon(int size, int badge)
        {
            using (var b = new Bitmap(size, size))
            {
                using (var g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    using (var p = Round(new RectangleF(0, 0, size - 1, size - 1), size * 0.22f)) using (var br = new SolidBrush(Pri)) g.FillPath(br, p);
                    int gs = size * 22 / 32, go = (size - gs) / 2;
                    Gift(g, new Rectangle(go, go - size / 32, gs, gs), A0);
                    if (badge > 0)
                    {
                        int rd = size * 17 / 32, fd = rd - size * 4 / 32, x0 = size - rd, y0 = size - rd;
                        using (var ring = new SolidBrush(A0)) g.FillEllipse(ring, x0, y0, rd, rd);
                        using (var st = new SolidBrush(Att)) g.FillEllipse(st, x0 + (rd - fd) / 2, y0 + (rd - fd) / 2, fd, fd);
                        string t = badge > 9 ? "9+" : badge.ToString();
                        using (var f = new Font("Segoe UI", badge > 9 ? size * 0.19f : size * 0.25f, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (var tb = new SolidBrush(A0))
                        {
                            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                            g.DrawString(t, f, tb, new RectangleF(x0, y0, rd, rd + 1), sf);
                        }
                    }
                }
                IntPtr h = b.GetHicon();
                var ic = (Icon)Icon.FromHandle(h).Clone();
                DestroyIcon(h);
                return ic;
            }
        }

        public static void Cover(Graphics g, Image img, Rectangle r, string fallbackText)
        {
            using (var clip = Round(r, 6))
            {
                var st = g.Save();
                g.SetClip(clip);
                if (img != null)
                {
                    // cover-fit: fill the box, crop the rest
                    float s = Math.Max((float)r.Width / img.Width, (float)r.Height / img.Height);
                    float w = img.Width * s, h = img.Height * s;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(img, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
                }
                else
                {
                    using (var b = new SolidBrush(A3)) g.FillRectangle(b, r);
                    Text(g, fallbackText, F(9, true), T2, Rectangle.Inflate(r, -8, -6), wrap: true);
                }
                g.Restore(st);
            }
        }
    }

    // Hand-drawn surface with clickable areas; redraws on demand
    class Canvas : Control
    {
        class Hit { public Rectangle R; public Action A; public bool Button; }
        readonly List<Hit> hits = new List<Hit>();
        public Action<Graphics> Draw;
        Point mouse = new Point(-1, -1);

        public Canvas()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = UI.A0;
        }

        public bool Hover(Rectangle r) { return r.Contains(mouse); }

        public void Hot(Rectangle r, Action a) { hits.Add(new Hit { R = r, A = a }); }

        // Button: green = primary (only one per screen), otherwise neutral
        public void Button(Graphics g, Rectangle r, string text, bool primary, Action a, bool enabled = true)
        {
            bool h = enabled && Hover(r);
            if (primary) UI.Fill(g, r, enabled ? (h ? UI.PriHover : UI.Pri) : UI.A3, 6);
            else { UI.Fill(g, r, h ? UI.A3 : UI.A2, 6); UI.Stroke(g, r, UI.Ln, 6); }
            UI.Text(g, text, UI.F(9, true), primary && enabled ? UI.PriText : enabled ? UI.T : UI.T2, r, center: true);
            if (enabled && a != null) hits.Add(new Hit { R = r, A = a, Button = true });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            hits.Clear();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (var b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
            if (Draw != null) Draw(e.Graphics);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            var old = hits.FirstOrDefault(h => h.R.Contains(mouse));
            mouse = e.Location;
            var now = hits.FirstOrDefault(h => h.R.Contains(mouse));
            Cursor = now != null ? Cursors.Hand : Cursors.Default;
            if (old != now) Invalidate();
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { mouse = new Point(-1, -1); Cursor = Cursors.Default; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var h = hits.LastOrDefault(x => x.R.Contains(e.Location));
            if (h != null) h.A();
            base.OnMouseClick(e);
        }
    }

    class Toggle : Control
    {
        bool on;
        public event Action Changed;
        public bool Checked { get { return on; } set { if (on == value) return; on = value; Invalidate(); if (Changed != null) Changed(); } }

        public Toggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(42, 40); Cursor = Cursors.Hand; BackColor = Color.Transparent; TabStop = true;
        }

        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) Checked = !Checked; base.OnKeyDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            int ty = (Height - 22) / 2;   // the control is 40 px high for the click, the switch itself is 22
            var r = new Rectangle(1, ty + 1, Width - 3, 19);
            using (var path = UI.Round(r, r.Height / 2f))
            {
                if (on) using (var b = new SolidBrush(UI.Sw)) g.FillPath(b, path);
                else using (var p = new Pen(UI.T2, 1.3f)) g.DrawPath(p, path);
                if (Focused) using (var p = new Pen(UI.T, 1f) { DashStyle = DashStyle.Dot }) g.DrawPath(p, path);
            }
            int d = 12, x = on ? Width - d - 6 : 5;
            using (var k = new SolidBrush(on ? UI.T : UI.T2)) g.FillEllipse(k, x, ty + 5, d, d);
        }
    }

    // Exactly one option selected (Windows 11 style)
    class Segmented : Control
    {
        readonly string[] items;
        int sel;
        public event Action Changed;
        public int Selected { get { return sel; } set { sel = Math.Max(0, Math.Min(items.Length - 1, value)); Invalidate(); } }

        public Segmented(string[] items, int selected)
        {
            this.items = items; sel = Math.Max(0, selected);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent; Cursor = Cursors.Hand; Height = 40; Font = UI.F(9);
            Width = items.Sum(i => UI.W(i, Font) + 24) + 6;
        }

        // Every option is as wide as its own text: equal cells cut the long ones
        public Rectangle Cell(int i)
        {
            int x = 3; for (int k = 0; k < i; k++) x += UI.W(items[k], Font) + 24;
            return new Rectangle(x, 3, UI.W(items[i], Font) + 24, Height - 7);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = 0; while (i < items.Length - 1 && e.X >= Cell(i).Right) i++;
            if (i != sel) { sel = i; Invalidate(); if (Changed != null) Changed(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            UI.Fill(g, new Rectangle(0, 0, Width - 1, Height - 1), UI.A0, 6);
            UI.Stroke(g, new Rectangle(0, 0, Width - 1, Height - 1), UI.Ln, 6);
            for (int i = 0; i < items.Length; i++)
            {
                var cell = Cell(i);
                if (i == sel) UI.Fill(g, cell, UI.A3, 4);
                TextRenderer.DrawText(g, items[i], Font, cell, i == sel ? UI.T : UI.T2, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }
}
