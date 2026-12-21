// Side panel at the screen edge: a small tab (dot + number of accounts still to claim) that opens a panel.
// The open panel closes itself when you click elsewhere. Hidden during full-screen games.
using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FreeDrop
{
    class SidePanel : Form
    {
        readonly App app;
        readonly Canvas cv = new Canvas { Dock = DockStyle.Fill, BackColor = UI.A1 };
        bool open;
        readonly ToolTip tip = new ToolTip();
        const int PanelW = 284, TabW = 40, TabH = 80, PanelH = 580;

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80; return cp; } // WS_EX_TOOLWINDOW: no taskbar button, not in Alt+Tab
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        public SidePanel(App app)
        {
            this.app = app;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            BackColor = UI.A1; Font = UI.F(9.5f);
            Controls.Add(cv);
            cv.Draw = Draw;
            Deactivate += (o, e) => { if (open) SetOpen(false); };
            UI.OnPulse(() => { if (open && Visible && Waits) cv.Invalidate(); });
            Place();
        }

        // activate=false at startup: never steal focus from what the user is doing
        public void SetOpen(bool v, bool activate = true) { open = v; Place(); if (open && activate) Activate(); cv.Invalidate(); }

        public void Place()
        {
            var scr = Screen.AllScreens.FirstOrDefault(s => s.DeviceName == app.S.PanelScreen) ?? Screen.PrimaryScreen;
            var wa = scr.WorkingArea;
            bool right = app.S.PanelRight;
            if (open) { int ph = Math.Min(wa.Height, PanelH); SetBounds(right ? wa.Right - PanelW : wa.Left, wa.Top + (wa.Height - ph) / 2, PanelW, ph); } // content height, centred on the screen edge
            else SetBounds(right ? wa.Right - TabW : wa.Left, wa.Top + (wa.Height - TabH) / 2, TabW, TabH); // centred on the edge, flush with it
            Region = open ? null : new Region(UI.Round(new RectangleF(right ? 0 : -10, 0, TabW + 10, TabH), 8));
            cv.Invalidate();
        }

        public void Redraw() { cv.Invalidate(); }

        // nothing to show yet because the first check has not finished
        bool Waits { get { return UI.ForceSkel || (app.Offers.Count == 0 && (app.Checking || app.LastOkLocal == DateTime.MinValue)); } }

        // Windows' own answer (D3D full screen, presentation) or a borderless window covering the whole monitor
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }

        public static bool GameRunning()
        {
            int st;
            if (SHQueryUserNotificationState(out st) == 0 && (st == 2 || st == 3 || st == 4)) return true;
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == GetShellWindow() || fg == GetDesktopWindow()) return false;
            RECT r;
            if (!GetWindowRect(fg, out r)) return false;
            var s = Screen.FromHandle(fg).Bounds;
            var cls = new System.Text.StringBuilder(64);
            GetClassName(fg, cls, 64);
            if (cls.ToString() == "WorkerW" || cls.ToString() == "Progman") return false; // the desktop itself
            return r.L <= s.Left && r.T <= s.Top && r.R >= s.Right && r.B >= s.Bottom;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);

        void Draw(Graphics g)
        {
            bool right = app.S.PanelRight;
            int pend = UI.ForcePend ? 2 : app.PendingTotal(); // --pending: show the "something to claim" state in a screenshot
            if (!open)
            {
                // two 40 x 40 zones, nothing else: "open" (bright with the number when something is waiting) and "hide until new"
                var openR = new Rectangle(0, 0, TabW, 40); var hideR = new Rectangle(0, 40, TabW, 40);
                bool ho = cv.Hover(openR), hh = cv.Hover(hideR);
                if (pend > 0)
                {
                    UI.Fill(g, openR, ho ? UI.PriHover : UI.Pri, 0);
                    UI.Text(g, pend.ToString(), UI.F(12, true), UI.PriText, openR, center: true);
                }
                else
                {
                    if (ho) UI.Fill(g, openR, UI.A3, 0);
                    UI.Text(g, "✓", UI.F(11, true), ho ? UI.T : UI.T2, openR, center: true);
                }
                if (hh) UI.Fill(g, hideR, UI.A3, 0);
                using (var dl = new Pen(UI.Ln)) g.DrawLine(dl, 8, 40, TabW - 8, 40);
                UI.Text(g, "×", UI.F(11), hh ? UI.T : UI.T2, hideR, center: true);
                tip.SetToolTip(cv, hh ? L.S("hide_new") : L.S("m_open") + " FreeDrop");
                cv.Hot(openR, () => SetOpen(true));
                cv.Hot(hideR, app.HidePanelUntilNew);
                return;
            }
            int x = 16, w = PanelW - 32, y = 14;
            UI.Text(g, "FreeDrop", UI.F(9), UI.T2, new Rectangle(x, y, 120, 20));
            var col = new Rectangle(x + w - 100, y, 100, 20);
            UI.Text(g, L.S("collapse"), UI.F(9), cv.Hover(col) ? UI.T : UI.T2, col, right: true);
            cv.Hot(col, () => SetOpen(false));
            y += 30;
            var now = DateTime.UtcNow;
            var act = app.Offers.Where(o => o.ActiveAt(now) && (app.S.ShowDlc || !o.Dlc)).ToList();
            var o0 = UI.ForceSkel ? null : act.OrderByDescending(o => app.St.Pending(o.Id).Count).FirstOrDefault(); // --skel: loading state for a screenshot
            if (o0 == null && Waits)
            {
                UI.Skel(g, new Rectangle(x, y, w, w * 9 / 16), 6);
                y += w * 9 / 16 + 10;
                UI.Skel(g, new Rectangle(x, y + 2, 190, 20)); y += 24;
                UI.Skel(g, new Rectangle(x, y + 2, 140, 14)); y += 26;
                UI.Skel(g, new Rectangle(x, y + 2, 120, 12)); y += 28;
                UI.Skel(g, new Rectangle(x, y, w, 40), 6);
                y += 48;
            }
            else if (o0 == null)
            {
                UI.Text(g, app.LastOkLocal == DateTime.MinValue ? L.S("no_data") : L.S("no_offers", app.LastOkLocal.ToString("HH:mm")), UI.F(9.5f), UI.T2, new Rectangle(x, y, w, 60), wrap: true);
                y += 70;
            }
            else
            {
                UI.Cover(g, Covers.Get(o0.ImageWide), new Rectangle(x, y, w, w * 9 / 16), o0.Title);
                y += w * 9 / 16 + 10;
                UI.Text(g, o0.Title, UI.F(11, true), UI.T, new Rectangle(x, y, w, 24)); y += 24;
                string kind = L.S(o0.Mystery ? "kind_mystery" : o0.Dlc ? "kind_dlc" : "kind_game");
                UI.Text(g, kind + " · " + L.S("toast_left", L.Span(o0.EndUtc - now)), UI.F(9), UI.T2, new Rectangle(x, y, w, 20)); y += 26;
                int n = app.St.Active.Count(), got = app.St.ReceivedCount(o0.Id);
                if (n > 0) { UI.Text(g, L.S("got_n", got, n), UI.F(9), UI.T2, new Rectangle(x, y, w, 18)); y += 26; }
                int p = app.St.Pending(o0.Id).Count;
                if (n == 0) cv.Button(g, new Rectangle(x, y, w, 40), L.S("add_account"), true, () => { SetOpen(false); app.AddAccount(); });
                else if (p > 0 && !o0.PriceAboveZero) cv.Button(g, new Rectangle(x, y, w, 40), L.S("start_claim1"), true, () => { SetOpen(false); app.StartClaim(o0); });
                else cv.Button(g, new Rectangle(x, y, w, 40), L.S("q_check"), true, app.CheckNow);
                y += 48;
            }
            var up = app.Offers.Where(o => o.StartUtc > now).Take(3).ToList();
            if (up.Count > 0)
            {
                using (var pen = new Pen(UI.Ln)) g.DrawLine(pen, x, y, x + w, y);
                y += 10;
                UI.Text(g, L.S("soon"), UI.F(9), UI.T2, new Rectangle(x, y, w, 20)); y += 24;
                foreach (var o in up)
                {
                    UI.Text(g, o.Mystery && o.Slug == null ? L.S("kind_mystery") : o.Title, UI.F(9), UI.T, new Rectangle(x + 2, y, w - 134, 30));
                    UI.Text(g, L.S("in_x", L.Span(o.StartUtc - now)), UI.F(8.5f), UI.T2, new Rectangle(x + w - 130, y, 130, 30), right: true);
                    y += 32;
                }
            }
            var hn = new Rectangle(x, Height - 138, w, 40);
            cv.Button(g, hn, L.S("hide_new"), false, () => { SetOpen(false); app.HidePanelUntilNew(); });
            var openMain = new Rectangle(x, Height - 90, w, 40);
            cv.Button(g, openMain, L.S("m_open") + " FreeDrop", false, () => { SetOpen(false); app.ShowMain(0); });
            if (app.LastCheckLocal != DateTime.MinValue)
                UI.Text(g, L.S("checked_at", app.LastCheckLocal.ToString("HH:mm"), app.NextCheckLocal.ToString("HH:mm")), UI.F(8), UI.T2, new Rectangle(x, Height - 40, w, 20));
        }
    }
}
