// Main window (v5 mockup): tabs on top, the selected view on the left, accounts and status on the right.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace FreeDrop
{
    class MainForm : Form
    {
        readonly App app;
        readonly Canvas top = new Canvas { Dock = DockStyle.Top, Height = 46 };
        readonly Canvas foot = new Canvas { Dock = DockStyle.Bottom, Height = 30 };
        readonly Canvas side = new Canvas { Dock = DockStyle.Right, Width = 320, BackColor = UI.A1 };
        readonly Canvas view = new Canvas { Dock = DockStyle.Fill };
        readonly Panel settings = new Panel { Dock = DockStyle.Fill, BackColor = UI.A0, Visible = false, AutoScroll = true };
        int tab;            // 0 home, 1 giveaways, 2 accounts, 3 settings
        int offersSeg;      // 0 now, 1 soon, 2 history
        string sel;         // selected offer id
        string cat = "c_general";

        public MainForm(App app)
        {
            this.app = app;
            Text = "FreeDrop";
            ClientSize = new Size(1080, 560); MinimumSize = new Size(980, 520);
            StartPosition = FormStartPosition.CenterScreen; BackColor = UI.A0; ForeColor = UI.T; Font = UI.F(9.5f);
            Icon = UI.AppIcon(32, false);
            UI.Dark(this);
            Controls.Add(view); Controls.Add(settings); Controls.Add(side); Controls.Add(foot); Controls.Add(top);
            top.Draw = DrawTop; view.Draw = DrawView; side.Draw = DrawSide; foot.Draw = DrawFoot;
            UI.OnPulse(() => { if (Visible && WaitsForData) view.Invalidate(); }); // skeleton pulse, only while there is something to wait for
            var tick = new Timer { Interval = 30000 }; // countdowns
            tick.Tick += (o, e) => { if (Visible) RefreshAll(); };
            tick.Start();
            FormClosing += (o, e) => { if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); Program.Trim(); } };
        }

        // first load: no offers yet and a check is running (or none has ever finished)
        bool WaitsForData { get { return tab == 0 && (UI.ForceSkel || Active.Count == 0) && (app.Checking || app.LastOkLocal == DateTime.MinValue); } }

        // --demo (screenshots for the README): account names are replaced when drawn, nothing is changed or saved
        static string[] DemoNames { get { return L.Lang == "ru" ? new[] { "Основной", "Второй", "Третий", "Четвёртый" } : L.Lang == "uk" ? new[] { "Основний", "Другий", "Третій", "Четвертий" } : new[] { "Main", "Second", "Third", "Fourth" }; } }
        string Dn(string s)
        {
            if (!UI.ForceDemo || s == null) return s;
            for (int i = 0; i < app.St.accounts.Count; i++) { string n = app.St.accounts[i].name; if (!string.IsNullOrEmpty(n)) s = s.Replace(n, DemoNames[Math.Min(i, DemoNames.Length - 1)]); }
            return s;
        }

        // --demo: the log keeps lines in the language they were written in, so a screenshot in another language gets its own lines
        static List<KeyValuePair<DateTime, string>> DemoRecent()
        {
            var d = DateTime.Today;
            return new List<KeyValuePair<DateTime, string>>
            {
                new KeyValuePair<DateTime, string>(d.AddHours(18).AddMinutes(32), L.S("log_got", "Demonic Mahjong", 3, 3)),
                new KeyValuePair<DateTime, string>(d.AddHours(18).AddMinutes(27), L.S("log_got", "Demonic Mahjong", 2, 3)),
                new KeyValuePair<DateTime, string>(d.AddHours(18).AddMinutes(3), L.S("log_check", 1))
            };
        }

        public void RefreshAll() { top.Invalidate(); view.Invalidate(); side.Invalidate(); foot.Invalidate(); }

        public void ShowTab(int t, string offerId = null)
        {
            tab = t; if (offerId != null) sel = offerId;
            view.Visible = tab != 3; settings.Visible = tab == 3;
            side.Visible = tab <= 1; // accounts and settings show their own lists: a second copy on the right only repeats them
            if (tab == 3) BuildSettings();
            RefreshAll();
        }

        List<Offer> Active { get { var now = DateTime.UtcNow; return app.Offers.Where(o => o.ActiveAt(now) && (app.S.ShowDlc || !o.Dlc)).ToList(); } }
        List<Offer> Upcoming { get { var now = DateTime.UtcNow; return app.Offers.Where(o => o.StartUtc > now && (app.S.ShowDlc || !o.Dlc)).ToList(); } }

        Offer Selected
        {
            get
            {
                var a = Active;
                return a.FirstOrDefault(o => o.Id == sel) ?? a.FirstOrDefault();
            }
        }

        static string Kind(Offer o) { return L.S(o.Mystery ? "kind_mystery" : o.Dlc ? "kind_dlc" : "kind_game"); }

        // ---------------- top bar ----------------
        void DrawTop(Graphics g)
        {
            UI.Gift(g, new Rectangle(14, 13, 20, 20), UI.Pri);
            string[] tabs = { L.S("tab_home"), L.S("tab_offers"), L.S("tab_accounts"), L.S("tab_settings") };
            int x = 46;
            for (int i = 0; i < tabs.Length; i++)
            {
                int w = UI.W(tabs[i], UI.F(9.5f)) + 26;
                var r = new Rectangle(x, 8, w, 30);
                if (i == tab) UI.Fill(g, r, UI.A2, 6); else if (top.Hover(r)) UI.Fill(g, r, UI.A1, 6);
                UI.Text(g, tabs[i], UI.F(9.5f), i == tab ? UI.T : UI.T2, r, center: true);
                int k = i; top.Hot(r, () => ShowTab(k));
                x += w + 4;
            }
            string st = app.Checking ? L.S("checking") : app.LastCheckLocal == DateTime.MinValue ? "" :
                L.S("checked_at", app.LastCheckLocal.ToString("HH:mm"), app.NextCheckLocal.ToString("HH:mm"));
            int sw = UI.W(st, UI.F(8.5f));
            int mid = 23; // the middle of the tab buttons (8 + 30 / 2)
            using (var b = new SolidBrush(app.Online ? UI.Ok : UI.Att)) g.FillEllipse(b, top.Width - sw - 30, mid - 4, 8, 8);
            UI.TextMid(g, st, UI.F(8.5f), UI.T2, top.Width - sw - 16, mid, sw + 4);
            using (var p = new Pen(UI.Ln)) g.DrawLine(p, 0, top.Height - 1, top.Width, top.Height - 1);
        }

        // ---------------- footer ----------------
        void DrawFoot(Graphics g)
        {
            using (var p = new Pen(UI.Ln)) g.DrawLine(p, 0, 0, foot.Width, 0);
            // left: version and update state; click = check now
            string vs = "v" + Program.Version + " · " + (app.Upd != null ? L.S("upd_have", app.Upd.Version) : app.UpdMsg ?? L.S("upd_check_link"));
            int vw = UI.W(vs, UI.F(8.5f)) + 6;
            var v = new Rectangle(14, 1, vw, 29);
            if (app.Upd != null) using (var b = new SolidBrush(UI.Pri)) g.FillEllipse(b, 14, 11, 8, 8);
            UI.Text(g, vs, UI.F(8.5f), app.Upd != null ? UI.T : foot.Hover(v) ? UI.T : UI.T2, app.Upd != null ? new Rectangle(28, 1, vw, 29) : v);
            if (app.Upd == null) foot.Hot(v, () => app.CheckUpdateNow(m => { app.UpdMsg = m; foot.Invalidate(); }));
            int x2 = (app.Upd != null ? 28 : 14) + vw + 8;
            if (app.Upd != null)
            {
                string s = L.S("upd_install", app.Upd.Version);
                int w = UI.W(s, UI.F(9, true)) + 24;
                foot.Button(g, new Rectangle(x2, 3, w, 24), s, false, app.InstallUpdate);
                x2 += w + 12;
            }
            var gh = new Rectangle(x2, 1, UI.W("GitHub", UI.F(8.5f)) + 6, 29);
            UI.Text(g, "GitHub", UI.F(8.5f), foot.Hover(gh) ? UI.T : UI.T2, gh);
            foot.Hot(gh, () => Process.Start("https://github.com/" + Updater.Repo));
            x2 += gh.Width + 14;
            foreach (var lk in new[] { new KeyValuePair<string, Action>(L.S("q_log"), app.OpenLog), new KeyValuePair<string, Action>(L.S("q_panel"), app.ShowSidePanel) })
            {
                var lr = new Rectangle(x2, 1, UI.W(lk.Key, UI.F(8.5f)) + 6, 29);
                UI.Text(g, lk.Key, UI.F(8.5f), foot.Hover(lr) ? UI.T : UI.T2, lr);
                foot.Hot(lr, lk.Value); x2 += lr.Width + 14;
            }
            string n = L.S("no_servers");
            UI.Text(g, n, UI.F(8.5f), UI.T2, new Rectangle(foot.Width - 14 - UI.W(n, UI.F(8.5f)) - 4, 1, UI.W(n, UI.F(8.5f)) + 4, 29));
        }

        // ---------------- right panel ----------------
        void DrawSide(Graphics g)
        {
            using (var p = new Pen(UI.Ln)) g.DrawLine(p, 0, 0, 0, side.Height);
            int x = 16, w = side.Width - 32, y = 16;
            var o = Selected;
            UI.Text(g, L.S("my_accounts", app.St.accounts.Count), UI.F(10.5f, true), UI.T, new Rectangle(x, y, w - 100, 40));
            int aw = UI.W(L.S("add"), UI.F(9, true)) + 22;
            side.Button(g, new Rectangle(x + w - aw, y, aw, 40), L.S("add"), false, app.AddAccount);
            y += 48;
            foreach (var a in app.St.accounts)
            {
                var r = new Rectangle(x, y, w, 40);
                UI.Fill(g, r, side.Hover(r) ? UI.A3 : UI.A2, 6);
                UI.Text(g, Dn(a.name), UI.F(9.5f), a.on ? UI.T : UI.T2, new Rectangle(x + 12, y, w - 140, 40));
                string k, kind;
                StatusOf(o, a, out k, out kind);
                UI.Text(g, L.S(k), UI.F(9), kind == "att" ? UI.Att : UI.T2, new Rectangle(r.Right - 118, y, 106, 40), right: true); // plain text: one result line in the card, no badge per account
                var acc = a; side.Hot(r, () => AccountMenu(acc, side, new Point(r.Right - 40, r.Bottom)));
                y += 44;
                if (y > side.Height - 200) break; // keep the status block visible with many accounts
            }
            if (app.St.accounts.Count == 0)
            {
                UI.Text(g, L.S("w_acc_hint"), UI.F(9), UI.T2, new Rectangle(x, y, w, 40), wrap: true); y += 44;
            }
            UI.Text(g, L.S("acc_hint"), UI.F(8.5f), UI.T2, new Rectangle(x, y + 2, w, 34), wrap: true);
            y += 44;
            using (var p = new Pen(UI.Ln)) g.DrawLine(p, x, y, x + w, y);
            y += 12;
            UI.Text(g, L.S("state"), UI.F(10.5f, true), UI.T, new Rectangle(x, y, w, 24)); y += 28;
            int signed = app.St.accounts.Count(a => a.signedIn);
            Kv(g, x, ref y, w, L.S("internet"), app.Online ? L.S("online") : L.S("offline_s"), app.Online ? UI.T : UI.Att);
            Kv(g, x, ref y, w, L.S("tab_accounts"), L.S("signed_in_n", signed, app.St.accounts.Count), signed < app.St.accounts.Count ? UI.Att : UI.T);
            // details only when something is wrong or new: WebView2 missing, an update is out
            if (app.WebViewVersion == null) Kv(g, x, ref y, w, "WebView2", L.S("missing"), UI.Att);
            if (app.Upd != null) Kv(g, x, ref y, w, L.S("updates"), L.S("upd_have", app.Upd.Version), UI.T);
        }

        void StatusOf(Offer o, Account a, out string key, out string kind)
        {
            string s = o == null ? "" : app.St.Status(o.Id, a.id);
            if (!a.on) { key = "st_off"; kind = ""; }
            else if (s == "got") { key = "st_got"; kind = "ok"; }
            else if (s == "manual") { key = "st_manual"; kind = "okm"; }
            else if (!a.signedIn) { key = "st_login"; kind = "att"; }
            else { key = "st_not"; kind = ""; }
        }

        void Kv(Graphics g, int x, ref int y, int w, string k, string v, Color vc)
        {
            UI.Text(g, k, UI.F(9), UI.T2, new Rectangle(x, y, w / 2, 22));
            UI.Text(g, v, UI.F(9), vc, new Rectangle(x + w / 2, y, w / 2, 22), right: true);
            y += 24;
        }

        // ---------------- views ----------------
        void DrawView(Graphics g)
        {
            if (tab == 0) DrawHome(g);
            else if (tab == 1) DrawOffers(g);
            else if (tab == 2) DrawAccounts(g);
        }

        void DrawHome(Graphics g)
        {
            int x = 20, w = view.Width - 40, y = 16;
            UI.Text(g, L.S("home_title"), UI.F(14, true), UI.T, new Rectangle(x, y, w, 30)); y += 32;
            UI.Text(g, L.S("app_sub"), UI.F(9.5f), UI.T2, new Rectangle(x, y, w, 20)); y += 30;
            if (app.Upd != null)
            {
                var ub = new Rectangle(x, y, w, 40);
                UI.Fill(g, ub, Color.FromArgb(34, UI.Pri), 8);
                UI.Text(g, L.S("upd_banner", app.Upd.Version), UI.F(9.5f), UI.T, new Rectangle(x + 14, y, w - 200, 40));
                string bt = L.S("upd_install", app.Upd.Version);
                int bw = UI.W(bt, UI.F(9, true)) + 28;
                view.Button(g, new Rectangle(ub.Right - bw - 6, y + 5, bw, 30), bt, false, app.InstallUpdate);
                y += 48;
            }
            if (!app.Online && app.LastOkLocal != DateTime.MinValue)
            {
                var b = new Rectangle(x, y, w, 30);
                UI.Fill(g, b, Color.FromArgb(36, UI.Att), 6);
                UI.Text(g, L.S("offline", app.LastOkLocal.ToString("d MMM, HH:mm", L.Culture)), UI.F(9), UI.Att, Rectangle.Inflate(b, -12, 0));
                y += 38;
            }
            var act = UI.ForceSkel ? new List<Offer>() : Active; // --skel: keep the loading state for a screenshot
            var s = Selected;
            if (act.Count == 0 && (UI.ForceSkel || app.Checking || app.LastOkLocal == DateTime.MinValue))
            {
                // same shape as the real card: nothing jumps when the offers arrive
                var sc = new Rectangle(x, y, w, 136);
                UI.Fill(g, sc, UI.A2, 8); UI.Stroke(g, sc, Color.FromArgb(48, 255, 255, 255), 8);
                UI.Skel(g, new Rectangle(x + 12, y + 12 + (112 - 200 * 9 / 16) / 2, 200, 200 * 9 / 16), 6);
                int sx = x + 12 + 200 + 16;
                UI.Skel(g, new Rectangle(sx, y + 14, 96, 22), 11);
                UI.Skel(g, new Rectangle(sx, y + 44, 280, 24));
                UI.Skel(g, new Rectangle(sx, y + 78, 200, 14));
                UI.Skel(g, new Rectangle(sc.Right - 12 - 230, y + 16, 230, 36), 6);
                y += 144;
            }
            else if (act.Count == 0)
            {
                var b = new Rectangle(x, y, w, 64);
                UI.Fill(g, b, UI.A1, 8); UI.Stroke(g, b, UI.Ln, 8);
                string msg = app.LastOkLocal == DateTime.MinValue ? L.S("no_data") : L.S("no_offers", app.LastOkLocal.ToString("HH:mm"));
                UI.Text(g, msg, UI.F(10), UI.T2, Rectangle.Inflate(b, -16, 0));
                y += 76;
            }
            foreach (var o in act)
            {
                if (o == s) y = BigCard(g, o, x, y, w) + 8;
                else y = SmallCard(g, o, x, y, w) + 8;
                if (y > view.Height - 200) break;
            }
            var up = Upcoming;
            if (up.Count > 0 && y < view.Height - 100)
            {
                y += 6;
                UI.Text(g, L.S("upcoming", up.Count), UI.F(10.5f, true), UI.T, new Rectangle(x, y, w, 24)); y += 28;
                int i = 0;
                foreach (var o in up.Take(3))
                {
                    var r = new Rectangle(x, y, w, 34);
                    if (i++ > 0) using (var dl = new Pen(UI.Ln)) g.DrawLine(dl, x, y, x + w, y);
                    UI.Text(g, o.Mystery ? L.S("kind_mystery") + (o.Slug == null ? "" : " · " + o.Title) : o.Title, UI.F(9.5f), UI.T, new Rectangle(x + 4, y, w / 2, 34));
                    UI.Text(g, L.S("starts", L.When(o.StartUtc), L.Span(o.StartUtc - DateTime.UtcNow)), UI.F(8.5f), UI.T2, new Rectangle(x + w / 2, y, w / 2 - 10, 34), right: true);
                    y += 36;
                }
            }
            var rec = UI.ForceDemo ? DemoRecent() : Log.Recent(3);
            if (rec.Count > 0 && y < view.Height - 80)
            {
                y += 10;
                UI.Text(g, L.S("recent"), UI.F(10.5f, true), UI.T, new Rectangle(x, y, w, 24)); y += 28;
                int i = 0;
                foreach (var e in rec)
                {
                    if (y > view.Height - 40) break;
                    var r = new Rectangle(x, y, w, 32);
                    if (i++ > 0) using (var dl = new Pen(UI.Ln)) g.DrawLine(dl, x, y, x + w, y);
                    UI.Text(g, Dn(e.Value), UI.F(9), UI.T, new Rectangle(x + 4, y, w * 2 / 3, 32));
                    UI.Text(g, L.Ago(e.Key), UI.F(8.5f), UI.T2, new Rectangle(x + w * 2 / 3, y, w / 3 - 12, 32), right: true);
                    y += 34;
                }
            }
        }

        int BigCard(Graphics g, Offer o, int x, int y, int w)
        {
            var r = new Rectangle(x, y, w, 136);
            UI.Fill(g, r, UI.A2, 8); UI.Stroke(g, r, Color.FromArgb(48, 255, 255, 255), 8);
            // narrow window: smaller cover and action column, so the title keeps its room
            bool narrow = w < 760;
            int cvw = narrow ? 160 : 200, cw = narrow ? 200 : 230;
            UI.Cover(g, Covers.Get(o.ImageWide), new Rectangle(x + 12, y + 12 + (112 - cvw * 9 / 16) / 2, cvw, cvw * 9 / 16), o.Title);
            int tx = x + 12 + cvw + 16, tw = r.Right - 12 - cw - 12 - tx;
            int px = tx;
            px += UI.Pill(g, L.S("now_free"), "tag", px, y + 14) + 6;
            bool kindPill = px + UI.W(Kind(o), UI.F(8.5f, true)) + 18 <= tx + tw;
            if (kindPill) UI.Pill(g, Kind(o), "tag", px, y + 14); // no room: the kind goes into the line below
            UI.Text(g, o.Title, UI.F(13, true), UI.T, new Rectangle(tx, y + 40, tw, 28));
            UI.Text(g, (kindPill ? "" : Kind(o) + " · ") + L.S("left", L.Span(o.EndUtc - DateTime.UtcNow), L.When(o.EndUtc)), UI.F(9), UI.T2, new Rectangle(tx, y + 68, tw, 20));
            int n = app.St.Active.Count(), got = app.St.ReceivedCount(o.Id);
            if (n > 0)
            {
                UI.Text(g, L.S("got_n", got, n), UI.F(8.5f), UI.T2, new Rectangle(tx, y + 96, 130, 20));
            }
            int cx = r.Right - cw - 12;
            int pend = app.St.Pending(o.Id).Count;
            if (o.PriceAboveZero)
                UI.Text(g, L.S("price_warn", o.Title), UI.F(8.5f), UI.Att, new Rectangle(cx, y + 12, cw, 64), wrap: true);
            else if (n == 0)
                view.Button(g, new Rectangle(cx, y + 12, cw, 40), L.S("add_account"), true, app.AddAccount);
            else if (pend > 0)
            {
                view.Button(g, new Rectangle(cx, y + 12, cw, 40), L.S("start_claim", pend), true, () => app.StartClaim(o));
                UI.Text(g, L.S("confirm_each"), UI.F(8), UI.T2, new Rectangle(cx, y + 54, cw, 18), center: true);
            }
            else view.Button(g, new Rectangle(cx, y + 12, cw, 40), L.S("q_check"), true, app.CheckNow); // everything is received: the one useful action is to look again
            view.Button(g, new Rectangle(cx, y + 84, cw, 40), L.S("open_site"), false, () => Process.Start(o.PageUrl));
            return r.Bottom;
        }

        int SmallCard(Graphics g, Offer o, int x, int y, int w)
        {
            var r = new Rectangle(x, y, w, 84);
            UI.Fill(g, r, view.Hover(r) ? UI.A2 : UI.A1, 8); UI.Stroke(g, r, UI.Ln, 8);
            UI.Cover(g, Covers.Get(o.ImageWide), new Rectangle(x + 12, y + 10, 114, 64), o.Title);
            UI.Pill(g, Kind(o), "tag", x + 140, y + 10);
            UI.Text(g, o.Title, UI.F(10, true), UI.T, new Rectangle(x + 140, y + 34, w - 360, 22));
            UI.Text(g, L.S("left", L.Span(o.EndUtc - DateTime.UtcNow), L.When(o.EndUtc)), UI.F(8.5f), UI.T2, new Rectangle(x + 140, y + 56, w - 360, 20));
            int n = app.St.Active.Count(), got = app.St.ReceivedCount(o.Id);
            if (n > 0) UI.Pill(g, L.S("got_n", got, n), got == n ? "ok" : "", r.Right - 12, y + 31, true);
            var id = o.Id; view.Hot(r, () => { sel = id; RefreshAll(); });
            return r.Bottom;
        }

        void DrawOffers(Graphics g)
        {
            int x = 20, w = view.Width - 40, y = 16;
            UI.Text(g, L.S("tab_offers"), UI.F(14, true), UI.T, new Rectangle(x, y, 300, 30));
            string[] seg = { L.S("now_free"), L.S("soon"), "≡" };
            seg[2] = L.Lang == "ru" ? "История" : L.Lang == "uk" ? "Історія" : "History";
            int sx = x + w;
            for (int i = seg.Length - 1; i >= 0; i--)
            {
                int sw = UI.W(seg[i], UI.F(9)) + 24; sx -= sw + 4;
                var r = new Rectangle(sx, y, sw, 30);
                if (i == offersSeg) UI.Fill(g, r, UI.A3, 6); else UI.Stroke(g, r, UI.Ln, 6);
                UI.Text(g, seg[i], UI.F(9), i == offersSeg ? UI.T : UI.T2, r, center: true);
                int k = i; view.Hot(r, () => { offersSeg = k; view.Invalidate(); });
            }
            y += 46;
            int n = app.St.Active.Count();
            var rows = new List<Tuple<string, string, string, string, string>>(); // title, sub, pill, kind, Epic page (null = none)
            if (offersSeg == 0) foreach (var o in Active) rows.Add(Tuple.Create(o.Title, Kind(o) + " · " + L.S("left", L.Span(o.EndUtc - DateTime.UtcNow), L.When(o.EndUtc)), n > 0 ? L.S("got_n", app.St.ReceivedCount(o.Id), n) : "", app.St.ReceivedCount(o.Id) == n && n > 0 ? "ok" : "", o.PageUrl));
            if (offersSeg == 1) foreach (var o in Upcoming) rows.Add(Tuple.Create(o.Mystery && o.Slug == null ? L.S("kind_mystery") : o.Title, L.S("starts", L.When(o.StartUtc), L.Span(o.StartUtc - DateTime.UtcNow)), "", "", o.Slug != null ? o.PageUrl : null));
            if (offersSeg == 2)
                foreach (var h in Enumerable.Reverse(app.St.history))
                {
                    int got = app.St.accounts.Count(a => app.St.Received(h.id, a.id));
                    DateTime e; DateTime.TryParse(h.endUtc, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out e);
                    rows.Add(Tuple.Create(h.title, e == DateTime.MinValue ? "" : L.When(e), n > 0 ? L.S("got_n", got, n) : "", got == n && n > 0 ? "ok" : got > 0 ? "att" : "", h.Url));
                }
            int i2 = 0;
            foreach (var t in rows)
            {
                if (y > view.Height - 40) break;
                var r = new Rectangle(x, y, w, 40);
                if (i2++ % 2 == 0) UI.Fill(g, r, Color.FromArgb(10, 255, 255, 255), 6);
                // title | details | pill: details get all the room left of the pill
                int pw = t.Item3.Length > 0 ? UI.W(t.Item3, UI.F(8.5f, true)) + 30 : 0;
                var tr = new Rectangle(x + 12, y, w / 3 - 12, 40);
                UI.Text(g, t.Item5 != null ? t.Item1 + "  ↗" : t.Item1, UI.F(9.5f, true), UI.T, tr);
                if (t.Item5 != null) { string u = t.Item5; view.Hot(tr, () => Process.Start(u)); }
                UI.Text(g, t.Item2, UI.F(9), UI.T2, new Rectangle(x + w / 3, y, w - w / 3 - pw - 12, 40));
                if (t.Item3.Length > 0) UI.Pill(g, t.Item3, t.Item4, r.Right - 12, y + 9, true);
                y += 42;
            }
            if (rows.Count == 0) UI.Text(g, "—", UI.F(10), UI.T2, new Rectangle(x, y, w, 30));
        }

        void DrawAccounts(Graphics g)
        {
            int x = 20, w = view.Width - 40, y = 16;
            UI.Text(g, L.S("tab_accounts"), UI.F(14, true), UI.T, new Rectangle(x, y, 300, 30));
            int aw = UI.W(L.S("add_account"), UI.F(9, true)) + 28;
            view.Button(g, new Rectangle(x + w - aw, y, aw, 40), L.S("add_account"), true, app.AddAccount);
            y += 52;
            foreach (var a in app.St.accounts.ToList())
            {
                var r = new Rectangle(x, y, w, 56);
                UI.Fill(g, r, UI.A1, 8); UI.Stroke(g, r, UI.Ln, 8);
                UI.Text(g, Dn(a.name), UI.F(10, true), a.on ? UI.T : UI.T2, new Rectangle(x + 14, y + 8, 300, 22));
                UI.Text(g, a.signedIn ? L.S("signed") : L.S("need_signin"), UI.F(8.5f), a.signedIn ? UI.T2 : UI.Att, new Rectangle(x + 14, y + 28, 300, 20));
                var acc = a;
                int bx = r.Right - 12;
                var more = new Rectangle(bx - 40, y + 8, 40, 40); bx -= 48;
                view.Button(g, more, "⋯", false, () => AccountMenu(acc, view, new Point(more.Left, more.Bottom)));
                string sb = a.signedIn ? L.S("signin_again") : L.S("signin");
                int sbw = UI.W(sb, UI.F(9, true)) + 26;
                view.Button(g, new Rectangle(bx - sbw, y + 8, sbw, 40), sb, false, () => app.SignIn(acc)); bx -= sbw + 18;
                // takes part: switch drawn in place
                var sw = new Rectangle(bx - 42, y + 17, 42, 22);
                using (var p = UI.Round(sw, 11))
                {
                    if (a.on) using (var b = new SolidBrush(UI.Sw)) g.FillPath(b, p); else using (var pen = new Pen(UI.T2, 1.3f)) g.DrawPath(pen, p);
                }
                using (var k = new SolidBrush(a.on ? UI.T : UI.T2)) g.FillEllipse(k, a.on ? sw.Right - 18 : sw.X + 4, sw.Y + 4, 14, 14);
                view.Hot(sw, () => { acc.on = !acc.on; app.Save(); RefreshAll(); });
                string tp = L.S("participates");
                UI.Text(g, tp, UI.F(8.5f), UI.T2, new Rectangle(sw.X - UI.W(tp, UI.F(8.5f)) - 12, y, UI.W(tp, UI.F(8.5f)) + 4, 56));
                y += 64;
                if (y > view.Height - 120) break;
            }
            if (app.St.accounts.Count == 0) { UI.Text(g, L.S("w_acc_hint"), UI.F(10), UI.T2, new Rectangle(x, y, w, 30)); y += 40; }
            y += 6;
            UI.Text(g, L.S("tos_note"), UI.F(9), UI.T2, new Rectangle(x, y, w, 40), wrap: true);
        }

        public void AccountMenu(Account a, Control owner, Point at)
        {
            var m = new ContextMenuStrip();
            m.Items.Add(a.signedIn ? L.S("signin_again") : L.S("signin"), null, (o, e) => app.SignIn(a));
            m.Items.Add(L.S("rename"), null, (o, e) => app.Rename(a));
            var so = Selected;
            if (so != null && app.St.Status(so.Id, a.id) != "")
                m.Items.Add(L.S("unmark"), null, (o, e) => { Dictionary<string, string> mm; if (app.St.claims.TryGetValue(so.Id, out mm)) mm.Remove(a.id); app.Save(); RefreshAll(); });
            int idx = app.St.accounts.IndexOf(a);
            if (idx > 0) m.Items.Add(L.S("move_up"), null, (o, e) => { app.St.accounts.RemoveAt(idx); app.St.accounts.Insert(idx - 1, a); app.Save(); RefreshAll(); });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(L.S("signout"), null, (o, e) => app.SignOut(a));
            m.Items.Add(L.S("remove"), null, (o, e) => app.RemoveAccount(a));
            m.Show(owner, at);
        }

        // ---------------- settings: categories on the left, real controls on the right ----------------
        void BuildSettings()
        {
            settings.SuspendLayout();
            foreach (Control c in settings.Controls.Cast<Control>().ToList()) c.Dispose();
            settings.Controls.Clear();
            var cats = new Canvas { Location = new Point(16, 16), Size = new Size(200, 330), BackColor = UI.A0 };
            string[] keys = { "c_general", "c_offers", "c_notify", "c_widgets", "c_data", "c_updates" };
            cats.Draw = g =>
            {
                int y = 0;
                foreach (var k in keys)
                {
                    var r = new Rectangle(0, y, 196, 36);
                    if (k == cat) UI.Fill(g, r, UI.A2, 6); else if (cats.Hover(r)) UI.Fill(g, r, UI.A1, 6);
                    UI.Text(g, L.S(k), UI.F(9.5f), k == cat ? UI.T : UI.T2, new Rectangle(12, y, 180, 36));
                    string kk = k; cats.Hot(r, () => { cat = kk; BuildSettings(); });
                    y += 40;
                }
            };
            settings.Controls.Add(cats);
            var card = new Panel { Location = new Point(232, 16), Size = new Size(Math.Max(420, settings.Width - 260), 420), BackColor = UI.A1 };
            settings.Controls.Add(card);
            int yy = 12;
            var S = app.S;
            Action save = () => { S.Save(); app.SettingsChanged(); };
            if (cat == "c_general")
            {
                var t = Tg(card, ref yy, L.S("s_autostart"), S.Autostart); t.Changed += () => { S.Autostart = t.Checked; Setup.ApplyAutostart(S); save(); };
                string[] langs = { "auto", "ru", "uk", "en" };
                var sg = Sg(card, ref yy, L.S("s_lang"), new[] { L.S("s_auto"), "RU", "UA", "EN" }, Math.Max(0, Array.IndexOf(langs, S.Lang)));
                sg.Changed += () => { S.Lang = langs[sg.Selected]; L.Apply(S); save(); BuildSettings(); RefreshAll(); };
            }
            else if (cat == "c_offers")
            {
                int[] hrs = { 3, 6, 12 };
                var sg = Sg(card, ref yy, L.S("s_every"), new[] { "3 " + L.S("u_h"), "6 " + L.S("u_h"), "12 " + L.S("u_h") }, Array.IndexOf(hrs, S.CheckHours));
                sg.Changed += () => { S.CheckHours = hrs[sg.Selected]; save(); };
                var t1 = Tg(card, ref yy, L.S("s_atchange"), S.CheckAtChange); t1.Changed += () => { S.CheckAtChange = t1.Checked; save(); };
                var t2 = Tg(card, ref yy, L.S("s_dlc"), S.ShowDlc); t2.Changed += () => { S.ShowDlc = t2.Checked; save(); RefreshAll(); };
                var cm = Sg(card, ref yy, L.S("s_claim_mode"), new[] { L.S("cm_manual"), L.S("cm_auto") }, S.AutoClick ? 1 : 0);
                cm.Changed += () =>
                {
                    if (cm.Selected == 1 && !App.ConfirmAuto()) { cm.Selected = 0; return; }
                    S.AutoClick = cm.Selected == 1; save();
                };
                Note(card, ref yy, L.S("cm_manual_note"));
                Note(card, ref yy, L.S("s_auto_warn"));
                Note(card, ref yy, L.S("s_region") + ": " + Epic.Country);
            }
            else if (cat == "c_notify")
            {
                var t1 = Tg(card, ref yy, L.S("s_new"), S.NotifyNew); t1.Changed += () => { S.NotifyNew = t1.Checked; save(); };
                int[] rh = { 1, 6, 0 };
                var sg = Sg(card, ref yy, L.S("s_remind"), new[] { "1 " + L.S("u_h"), "6 " + L.S("u_h"), L.S("s_none") }, Array.IndexOf(rh, S.RemindHours));
                sg.Changed += () => { S.RemindHours = rh[sg.Selected]; save(); };
                var t3 = Tg(card, ref yy, L.S("s_games"), S.QuietInGames); t3.Changed += () => { S.QuietInGames = t3.Checked; save(); };
                Note(card, ref yy, L.S("w_notif") + ": " + (Toast.Enabled ? L.S("found") : L.S("missing")));
            }
            else if (cat == "c_widgets")
            {
                var pm = Sg(card, ref yy, L.S("s_panel_mode"), new[] { L.S("pm_need"), L.S("pm_always"), L.S("pm_never") }, S.PanelMode);
                pm.Changed += () => { S.PanelMode = pm.Selected; if (S.PanelMode == 1) { app.St.panelHidden.Clear(); app.Save(); } save(); }; // choosing "always" shows the panel at once
                Note(card, ref yy, L.S("pm_hint"));
                var scr = Screen.AllScreens;
                if (scr.Length > 1)
                {
                    var names = new[] { L.S("scr_main") }.Concat(Enumerable.Range(1, scr.Length).Select(i => L.S("scr_n", i))).ToArray();
                    int cur = S.PanelScreen == "" ? 0 : Array.FindIndex(scr, x => x.DeviceName == S.PanelScreen) + 1;
                    var sc = Sg(card, ref yy, L.S("s_screen"), names, Math.Max(0, cur));
                    sc.Changed += () => { S.PanelScreen = sc.Selected == 0 ? "" : scr[sc.Selected - 1].DeviceName; save(); };
                }
                var sg = Sg(card, ref yy, L.S("s_side"), new[] { L.S("s_left"), L.S("s_right") }, S.PanelRight ? 1 : 0);
                sg.Changed += () => { S.PanelRight = sg.Selected == 1; save(); };
                var t2 = Tg(card, ref yy, L.S("s_collapsed"), S.PanelCollapsed); t2.Changed += () => { S.PanelCollapsed = t2.Checked; save(); };
                Note(card, ref yy, L.S("s_v11"));
            }
            else if (cat == "c_data")
            {
                Btn(card, ref yy, L.S("s_folder") + ": %LOCALAPPDATA%\\FreeDrop", L.S("s_open"), () => Process.Start("explorer.exe", Settings.Dir));
                Btn(card, ref yy, L.S("q_log"), L.S("s_open"), app.OpenLog);
                Btn(card, ref yy, L.S("s_wipe"), L.S("s_wipe_btn"), app.WipeAll);
                Note(card, ref yy, L.S("not_epic"));
            }
            else if (cat == "c_updates")
            {
                var t1 = Tg(card, ref yy, L.S("s_upd_auto"), S.CheckUpdates); t1.Changed += () => { S.CheckUpdates = t1.Checked; save(); };
                Note(card, ref yy, L.S("s_upd_sig"));
                Label res = null;
                Btn(card, ref yy, L.S("about_line", Program.Version), L.S("upd_check"), () => app.CheckUpdateNow(msg => { if (res != null) res.Text = msg; }));
                res = new Label { Location = new Point(16, yy), Size = new Size(card.Width - 32, 24), ForeColor = UI.T2, Font = UI.F(9), BackColor = UI.A1 };
                card.Controls.Add(res); yy += 28;
            }
            card.Height = yy + 12;
            settings.ResumeLayout();
        }

        static Toggle Tg(Panel card, ref int y, string text, bool val)
        {
            card.Controls.Add(new Label { Text = text, Location = new Point(16, y), Size = new Size(card.Width - 100, 40), TextAlign = ContentAlignment.MiddleLeft, ForeColor = UI.T, Font = UI.F(9.5f), BackColor = UI.A1 });
            var t = new Toggle { Checked = val, BackColor = UI.A1 };
            t.Location = new Point(card.Width - 16 - t.Width, y);
            card.Controls.Add(t);
            y += 46; return t;
        }

        static Segmented Sg(Panel card, ref int y, string text, string[] items, int sel)
        {
            var s = new Segmented(items, Math.Max(0, sel)) { BackColor = UI.A1 };
            card.Controls.Add(new Label { Text = text, Location = new Point(16, y), Size = new Size(card.Width - s.Width - 48, 40), TextAlign = ContentAlignment.MiddleLeft, ForeColor = UI.T, Font = UI.F(9.5f), BackColor = UI.A1 });
            s.Location = new Point(card.Width - 16 - s.Width, y);
            card.Controls.Add(s);
            y += 46; return s;
        }

        static void Btn(Panel card, ref int y, string text, string btn, Action a)
        {
            card.Controls.Add(new Label { Text = text, Location = new Point(16, y), Size = new Size(card.Width - 180, 40), TextAlign = ContentAlignment.MiddleLeft, ForeColor = UI.T, Font = UI.F(9.5f), BackColor = UI.A1 });
            var c = new Canvas { BackColor = UI.A1, Size = new Size(UI.W(btn, UI.F(9, true)) + 30, 40) };
            c.Location = new Point(card.Width - 16 - c.Width, y);
            c.Draw = g => c.Button(g, new Rectangle(0, 0, c.Width, c.Height), btn, false, a);
            card.Controls.Add(c);
            y += 46;
        }

        static void Note(Panel card, ref int y, string text)
        {
            int h = Math.Max(40, TextRenderer.MeasureText(text, UI.F(9), new Size(card.Width - 32, 0), TextFormatFlags.WordBreak).Height + 10);
            card.Controls.Add(new Label { Text = text, Location = new Point(16, y), Size = new Size(card.Width - 32, h), TextAlign = ContentAlignment.MiddleLeft, ForeColor = UI.T2, Font = UI.F(9), BackColor = UI.A1 });
            y += h + 4;
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); if (tab == 3 && settings.Visible) BuildSettings(); }
    }

    // One-line text input in the app's style (account names)
    class AskForm : Form
    {
        readonly TextBox box = new TextBox();
        public string Value { get { return box.Text.Trim(); } }

        public AskForm(string title, string value)
        {
            Text = "FreeDrop"; ClientSize = new Size(420, 130);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent; BackColor = UI.A0; ForeColor = UI.T; Font = UI.F(9.5f);
            UI.Dark(this);
            Controls.Add(new Label { Text = title, Location = new Point(16, 12), Size = new Size(388, 22), ForeColor = UI.T2 });
            box.SetBounds(16, 40, 388, 28); box.Text = value; box.MaxLength = 40;
            box.BackColor = UI.A2; box.ForeColor = UI.T; box.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(box);
            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = UI.Pri, ForeColor = UI.PriText };
            ok.SetBounds(284, 84, 120, 32); ok.FlatAppearance.BorderSize = 0;
            Controls.Add(ok); AcceptButton = ok;
        }
    }

    // Journal inside the app: newest first, read-only; the file itself stays in %LOCALAPPDATA%\FreeDrop\log.txt
    class LogForm : Form
    {
        readonly TextBox box = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, WordWrap = true };

        public LogForm()
        {
            Text = "FreeDrop — " + L.S("q_log").ToLower();
            ClientSize = new Size(760, 520); StartPosition = FormStartPosition.CenterScreen;
            BackColor = UI.A0; ForeColor = UI.T; Icon = UI.AppIcon(32, false);
            UI.Dark(this);
            box.BackColor = UI.A0; box.ForeColor = UI.T; box.Font = new Font("Consolas", 9.5f);
            var bar = new Canvas { Dock = DockStyle.Bottom, Height = 44 };
            bar.Draw = g =>
            {
                bar.Button(g, new Rectangle(12, 6, 150, 32), L.S("s_folder"), false, () => Process.Start("explorer.exe", "/select,\"" + Log.FilePath + "\""));
                bar.Button(g, new Rectangle(170, 6, 120, 32), "⟳", false, Reload);
            };
            Controls.Add(box); Controls.Add(bar);
        }

        public void Reload()
        {
            try { box.Text = File.Exists(Log.FilePath) ? string.Join(Environment.NewLine, File.ReadAllLines(Log.FilePath).Reverse().Take(1000)) : "—"; }
            catch (Exception e) { box.Text = e.Message; }
            box.SelectionStart = 0; box.SelectionLength = 0;
        }
    }
}
