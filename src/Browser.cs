// Sign-in and claim windows: Microsoft Edge WebView2 showing Epic's own pages.
// Hardening: no scripts injected, no host objects, no web messages, password saving and autofill off,
// top-level navigation only to Epic and the sign-in providers Epic offers, downloads and permissions denied.
// FreeDrop only looks at the page address and title — never inside pages, never at cookies.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace FreeDrop
{
    // The three Microsoft DLLs ship inside FreeDrop.exe and are unpacked next to the data on first use
    static class WvLoader
    {
        public const string SdkVersion = "1.0.4370.26";
        public static readonly string BinDir = Path.Combine(Settings.Dir, "bin", SdkVersion);
        static readonly string[] Files = { "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.WinForms.dll", "WebView2Loader.dll" };

        public static void Init()
        {
            AppDomain.CurrentDomain.AssemblyResolve += (o, e) =>
            {
                string n = new AssemblyName(e.Name).Name + ".dll";
                string p = Path.Combine(BinDir, n);
                if (!Files.Contains(n)) return null;
                Unpack();
                return File.Exists(p) ? Assembly.LoadFrom(p) : null;
            };
        }

        static bool unpacked;
        static void Unpack()
        {
            if (unpacked) return;
            Directory.CreateDirectory(BinDir);
            var asm = Assembly.GetExecutingAssembly();
            foreach (var f in Files)
                using (var s = asm.GetManifestResourceStream(f))
                {
                    if (s == null) continue;
                    string p = Path.Combine(BinDir, f);
                    if (File.Exists(p) && new FileInfo(p).Length == s.Length) continue;
                    using (var o = File.Create(p)) s.CopyTo(o);
                }
            unpacked = true;
        }

        public static void PrepareNative() { Unpack(); }
    }

    static class Wv
    {
        public static readonly string DataDir = Path.Combine(Settings.Dir, "WebView2");
        static Task<CoreWebView2Environment> env;

        public static string RuntimeVersion()
        {
            try { WvLoader.PrepareNative(); CoreWebView2Environment.SetLoaderDllFolderPath(WvLoader.BinDir); } catch { }
            try { return CoreWebView2Environment.GetAvailableBrowserVersionString(); } catch { return null; }
        }

        public static Task<CoreWebView2Environment> Env()
        {
            if (env == null)
            {
                WvLoader.PrepareNative();
                try { CoreWebView2Environment.SetLoaderDllFolderPath(WvLoader.BinDir); } catch { /* already set */ }
                env = CoreWebView2Environment.CreateAsync(null, DataDir, new CoreWebView2EnvironmentOptions { AllowSingleSignOnUsingOSPrimaryAccount = false });
            }
            return env;
        }

        public static bool AskRuntime()
        {
            if (RuntimeVersion() != null) return true;
            if (MessageBox.Show(L.S("no_webview"), "FreeDrop", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                System.Diagnostics.Process.Start("https://developer.microsoft.com/microsoft-edge/webview2/");
            return false;
        }

        // A browser view for one account: its own profile, hardened
        public static async Task<WebView2> Create(Control parent, Account acc, Action<string> blocked)
        {
            var e = await Env();
            var w = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(18, 18, 20) };
            parent.Controls.Add(w);
            await w.EnsureCoreWebView2Async(e, Opts(e, acc));
            Harden(w.CoreWebView2, e, acc, blocked, parent.FindForm());
            return w;
        }

        static CoreWebView2ControllerOptions Opts(CoreWebView2Environment e, Account acc)
        {
            var o = e.CreateCoreWebView2ControllerOptions();
            o.ProfileName = "a" + acc.id;
            return o;
        }

        static void Harden(CoreWebView2 c, CoreWebView2Environment env, Account acc, Action<string> blocked, Form owner)
        {
            var s = c.Settings;
            s.IsPasswordAutosaveEnabled = false;
            s.IsGeneralAutofillEnabled = false;
            s.AreDevToolsEnabled = false;
            s.AreHostObjectsAllowed = false;
            s.IsWebMessageEnabled = false;
            s.IsStatusBarEnabled = false;
            s.AreDefaultScriptDialogsEnabled = true;
            // Sign-in providers hop through hosts we cannot list in advance (country domains, cookie setters),
            // so any https page that Epic or a provider leads to may open; plain http and other schemes are refused.
            // FreeDrop's own scripts run only on Epic store pages (see ClickJs). Unknown hosts are logged (host only).
            c.NavigationStarting += (o, a) =>
            {
                Uri u;
                if (!Uri.TryCreate(a.Uri, UriKind.Absolute, out u) || (u.Scheme != "https" && u.Scheme != "about"))
                { a.Cancel = true; Log.Write("blocked navigation: " + (u != null ? u.Scheme + "://" + u.Host : "?")); blocked(L.S("blocked_nav")); return; }
                if (!Epic.AllowedTop(a.Uri)) Log.Write("navigation outside the known list: " + u.Host);
            };
            // Sign-in popups (Google, Apple, …) need a real child window with window.opener, in the same profile
            c.NewWindowRequested += async (o, a) =>
            {
                Uri pu; if (!Uri.TryCreate(a.Uri, UriKind.Absolute, out pu) || pu.Scheme != "https") { a.Handled = true; blocked(L.S("blocked_nav")); return; }
                var def = a.GetDeferral();
                try
                {
                    var f = new Form { Text = "Epic", Size = new Size(560, 720), StartPosition = FormStartPosition.CenterParent, BackColor = UI.A0, Icon = UI.AppIcon(32, false), ShowInTaskbar = false };
                    UI.Dark(f);
                    var pw = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(18, 18, 20) };
                    f.Controls.Add(pw);
                    if (owner != null) f.Show(owner); else f.Show();
                    await pw.EnsureCoreWebView2Async(env, Opts(env, acc));
                    Harden(pw.CoreWebView2, env, acc, blocked, f);
                    pw.CoreWebView2.WindowCloseRequested += (x, y) => f.Close();
                    f.FormClosed += (x, y) => pw.Dispose();
                    a.NewWindow = pw.CoreWebView2;
                    a.Handled = true;
                }
                catch (Exception ex) { Log.Write("popup failed: " + ex.GetType().Name); a.Handled = true; }
                finally { def.Complete(); }
            };
            c.DownloadStarting += (o, a) => { a.Cancel = true; };
            c.PermissionRequested += (o, a) => { a.State = CoreWebView2PermissionState.Deny; };
            c.ServerCertificateErrorDetected += (o, a) => { a.Action = CoreWebView2ServerCertificateErrorAction.Cancel; blocked(L.S("cert_err")); };
        }

        // Sign out = erase this account's browser data on this PC (sessions on Epic's servers are not revoked by this)
        public static async Task Erase(Control host, Account acc)
        {
            if (RuntimeVersion() == null) return;
            var holder = new Panel { Size = new Size(1, 1), Visible = false };
            host.Controls.Add(holder);
            try
            {
                var w = await Create(holder, acc, x => { });
                await w.CoreWebView2.Profile.ClearBrowsingDataAsync();
                w.CoreWebView2.Profile.Delete();
                w.Dispose();
            }
            catch (Exception e) { Log.Write("erase profile failed: " + e.GetType().Name); }
            finally { holder.Dispose(); }
        }
    }

    // Shared frame: title, account chips, read-only address, a hint line with our buttons, the Epic page below
    class BrowserForm : Form
    {
        protected readonly Canvas head = new Canvas { Dock = DockStyle.Top, Height = 92 };
        protected readonly Panel host = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(18, 18, 20) };
        protected WebView2 web;
        protected string url = "", notice;

        public BrowserForm()
        {
            Size = new Size(1100, 800); MinimumSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterScreen; BackColor = UI.A0; ForeColor = UI.T; Font = UI.F(9.5f);
            Icon = UI.AppIcon(32, false);
            UI.Dark(this);
            Controls.Add(host); Controls.Add(head);
            head.Draw = DrawHead;
        }

        protected virtual void DrawHead(Graphics g) { }

        protected void DrawAddress(Graphics g, int y)
        {
            UI.Fill(g, new Rectangle(0, y, head.Width, 34), UI.A1, 0);
            UI.Text(g, "Epic", UI.F(8.5f), UI.T2, new Rectangle(12, y, 40, 34));
            var r = new Rectangle(52, y + 5, head.Width - 64, 24);
            UI.Fill(g, r, UI.A0, 5); UI.Stroke(g, r, UI.Ln, 5);
            UI.Text(g, url, UI.F(9), UI.T, Rectangle.Inflate(r, -8, 0));
        }

        protected async Task Open(Account acc, string address, Action<string, string> onPage)
        {
            if (web != null) { host.Controls.Remove(web); web.Dispose(); web = null; } // one browser view at a time
            web = await Wv.Create(host, acc, msg => { notice = msg; head.Invalidate(); });
            var c = web.CoreWebView2;
            c.SourceChanged += (o, e) => { url = c.Source; head.Invalidate(); onPage(c.Source, c.DocumentTitle); };
            c.DocumentTitleChanged += (o, e) => onPage(c.Source, c.DocumentTitle);
            c.NavigationCompleted += (o, e) => onPage(c.Source, c.DocumentTitle);
            c.Navigate(address);
        }

        protected override void OnFormClosed(FormClosedEventArgs e) { if (web != null) web.Dispose(); base.OnFormClosed(e); }
    }

    class LoginForm : BrowserForm
    {
        readonly Account acc;
        public bool SignedIn;
        bool sawLogin;

        public LoginForm(Account acc)
        {
            this.acc = acc;
            Text = L.S("login_title", acc.name);
            head.Height = 100;
            Shown += async (o, e) =>
            {
                try { await Open(acc, "https://www.epicgames.com/id/login?redirectUrl=" + Uri.EscapeDataString("https://store.epicgames.com/"), OnPage); }
                catch (Exception ex) { Log.Write("login window: " + ex.GetType().Name); Close(); }
            };
        }

        void OnPage(string u, string title)
        {
            if (Epic.IsLoginPage(u)) { sawLogin = true; return; }
            // Epic let this profile through to the store: signed in (also when it was signed in already)
            bool store = u.StartsWith("https://store.epicgames.com/", StringComparison.OrdinalIgnoreCase)
                || sawLogin && System.Text.RegularExpressions.Regex.IsMatch(u, @"^https://(www\.)?epicgames\.com/(?!id/)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!SignedIn && store)
            {
                SignedIn = true; acc.signedIn = true;
                Log.Write("signed in: " + acc.id + (sawLogin ? "" : " (session was valid)"));
                var t = new Timer { Interval = 1200 };
                t.Tick += (o, e) => { t.Stop(); Close(); };
                t.Start();
            }
        }

        protected override void DrawHead(Graphics g)
        {
            UI.Text(g, L.S("login_hint"), UI.F(9), UI.T, new Rectangle(14, 8, head.Width - 140, 54), wrap: true);
            head.Button(g, new Rectangle(head.Width - 112, 16, 98, 32), L.S("close"), false, Close);
            if (notice != null) UI.Text(g, notice, UI.F(8.5f), UI.Att, new Rectangle(14, 48, head.Width - 140, 18));
            DrawAddress(g, 66);
        }
    }

    // Claims one offer for the accounts that have not received it, one account at a time
    class ClaimForm : Form
    {
        readonly Offer offer;
        readonly State st;
        readonly List<Account> queue;
        readonly Dictionary<string, string> result = new Dictionary<string, string>(); // accId -> got | manual | skip | login
        int idx;
        bool sawThanks, onLogin, showSummary, refreshing;
        readonly Canvas head = new Canvas { Dock = DockStyle.Top, Height = 132 };
        readonly Canvas summary = new Canvas { Dock = DockStyle.Fill, Visible = false };
        readonly Panel host = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(18, 18, 20) };
        readonly Timer endCheck = new Timer { Interval = 30000 };
        WebView2 web;
        string url = "", notice;
        public event Action Changed;
        // Auto mode (the user's choice in Settings): FreeDrop presses Epic's own "Get", "I accept" and "Place order" buttons.
        // Never on sign-in pages, never captchas: if a captcha shows up, the user solves it.
        readonly bool auto;
        readonly Timer autoTimer = new Timer { Interval = 1800 };
        readonly List<CoreWebView2Frame> frames = new List<CoreWebView2Frame>();
        DateTime stepStartUtc;
        bool autoBusy, ordered;
        string lastAuto;
        static readonly Random rnd = new Random();
        const string ClickJs = "(function(){var h=location.host,p=location.pathname;if(!/(^|\\.)epicgames\\.com$/.test(h)||/^\\/id\\//.test(p))return 'skip';var t=((document.body&&document.body.innerText)||'').toLowerCase();if(/thank(s| you) for (your order|buying|your purchase)|order (is )?complete|спасибо за (заказ|покупку)|заказ (выполнен|оформлен)|дякуємо за (замовлення|покупку)|замовлення (виконано|оформлено)/.test(t))return 'thanks';if(/you already own|already in your library|уже есть в (вашей )?библиотеке|уже в (вашей )?библиотеке|вже є у (вашій )?бібліотеці/.test(t))return 'owned';if(/последний шаг|установлена ли программа запуска|last step|launcher installed|останній крок|встановлено програму запуску/.test(t)){var d=document.querySelector('[role=\"dialog\"]')||document;var cb=[].slice.call(d.querySelectorAll('button')).filter(function(x){return /^(close|закрыть|закрити)$/i.test(x.getAttribute('aria-label')||'');})[0];if(cb&&!window.__fdCls){window.__fdCls=1;cb.click();}return 'done';}function ok(b){var r=b.getBoundingClientRect();return r.width>0&&r.height>0&&!b.disabled&&b.getAttribute('aria-disabled')!='true';}function tx(b){return (b.innerText||'').trim().toLowerCase();}var bs=[].slice.call(document.querySelectorAll('button')).filter(ok);var cta=document.querySelector('[data-testid=\"purchase-cta-button\"],button[class*=\"sidebarBuyButton\"]');var all=cta&&ok(cta)?[cta].concat(bs):bs;for(var i=0;i<all.length;i++){var b=all[i],x=tx(b);if(/^(in library|owned|в библиотеке|у бібліотеці)$/.test(x))return 'owned';if(/^(get|получить|отримати)$/.test(x)){if(!window.__fdGet){window.__fdGet=1;b.click();return 'get';}return 'wait';}if(/^(i accept|i agree|принимаю|я принимаю|приймаю)$/.test(x)){if(!window.__fdAcc){window.__fdAcc=1;b.click();return 'accept';}return 'wait';}if(/^(place order|add to library|разместить заказ|оформить заказ|добавить в библиотеку|розмістити замовлення|додати до бібліотеки|додати в бібліотеку)$/.test(x)){if(b.querySelector('[class*=\"loading--loading\"]'))return 'wait';if(!window.__fdOrd){window.__fdOrd=1;b.click();return 'order';}return 'wait';}}return 'none:'+bs.map(tx).filter(function(x){return x&&x.length<40;}).slice(0,15).join('|');})()";

        public ClaimForm(Offer offer, State st, List<Account> accounts, bool auto)
        {
            this.offer = offer; this.st = st; queue = accounts; this.auto = auto;
            autoTimer.Tick += async (o, e) => await AutoTick();
            Size = new Size(1100, 820); MinimumSize = new Size(760, 600);
            StartPosition = FormStartPosition.CenterScreen; BackColor = UI.A0; ForeColor = UI.T; Font = UI.F(9.5f);
            Icon = UI.AppIcon(32, false);
            UI.Dark(this);
            Controls.Add(host); Controls.Add(summary); Controls.Add(head);
            head.Draw = DrawHead; summary.Draw = DrawSummary;
            Shown += (o, e) => Step();
            endCheck.Tick += (o, e) => { if (DateTime.UtcNow >= offer.EndUtc && !showSummary) { notice = L.S("ended"); Finish(); } };
            endCheck.Start();
            UpdateTitle();
        }

        Account Cur { get { return idx < queue.Count ? queue[idx] : null; } }

        void UpdateTitle() { Text = L.S("claim_title", offer.Title, Math.Min(idx + 1, queue.Count), queue.Count); }

        async void Step()
        {
            sawThanks = false; onLogin = false; refreshing = true; ordered = false; notice = null; url = ""; frames.Clear(); stepStartUtc = DateTime.UtcNow;
            if (Cur == null) { Finish(); return; }
            UpdateTitle(); head.Invalidate();
            if (web != null) { host.Controls.Remove(web); web.Dispose(); web = null; }
            try
            {
                var acc = Cur;
                web = await Wv.Create(host, acc, m => { notice = m; head.Invalidate(); });
                var c = web.CoreWebView2;
                EventHandler<object> page = (o, e) => OnPage(c.Source, c.DocumentTitle);
                c.SourceChanged += (o, e) => { url = c.Source; OnPage(c.Source, c.DocumentTitle); };
                c.DocumentTitleChanged += page;
                c.NavigationCompleted += (o, e) => OnPage(c.Source, c.DocumentTitle);
                c.FrameCreated += (o, e) => { var f = e.Frame; frames.Add(f); f.Destroyed += (x, y) => frames.Remove(f); };
                // Through Epic's sign-in page: a valid session passes straight on, an expired one (Epic's sign-in lasts 8 h)
                // is renewed by Epic's "remember me" cookie without a password; only with neither does Epic ask to sign in
                c.Navigate("https://www.epicgames.com/id/login?redirectUrl=" + Uri.EscapeDataString(offer.ClaimUrl));
                autoTimer.Start(); // auto: presses Epic's buttons; manual: only watches for Epic's success page
            }
            catch (Exception ex) { Log.Write("claim window: " + ex.GetType().Name); notice = ex.Message; head.Invalidate(); }
        }

        void OnPage(string u, string title)
        {
            var acc = Cur;
            if (acc == null) return;
            bool login = Epic.IsLoginPage(u);
            if (login != onLogin) { onLogin = login; if (login) { acc.signedIn = false; if (!refreshing) Log.Event(L.S("log_login", acc.name)); } else acc.signedIn = true; }
            if (!login && u != null && u.StartsWith("http")) refreshing = false;
            if (!sawThanks && !login && Epic.LooksLikeThanks(u, title) && !offer.PriceAboveZero)
            {
                sawThanks = true;
                st.SetStatus(offer.Id, acc.id, "got"); result[acc.id] = "got";
                Save();
            }
            head.Invalidate();
        }

        async System.Threading.Tasks.Task AutoTick()
        {
            if (autoBusy || showSummary || web == null || web.CoreWebView2 == null || Cur == null) return;
            autoBusy = true;
            try
            {
                var acc = Cur;
                if (onLogin)
                {
                    // the session expired: wait a little for the user, then go on with the next account
                    if (auto && DateTime.UtcNow - stepStartUtc > TimeSpan.FromSeconds(45)) { autoTimer.Stop(); Skip(); }
                    return;
                }
                if (sawThanks) return;
                string js = auto ? ClickJs : "window.__fdGet=window.__fdAcc=window.__fdOrd=window.__fdCls=1;" + ClickJs;
                var res = new List<string> { await web.CoreWebView2.ExecuteScriptAsync(js) };
                foreach (var f in frames.ToList()) { try { res.Add(await f.ExecuteScriptAsync(js)); } catch { } }
                if (Cur != acc) return;
                // what the page showed: logged once per change, only button captions of Epic store pages, no personal data
                string sum = string.Join(" ; ", res.Where(r => r != "\"skip\"" && r != "null").Distinct());
                Uri pu; string path = Uri.TryCreate(url, UriKind.Absolute, out pu) ? pu.Host + pu.AbsolutePath : "?";
                if (sum != lastAuto) { lastAuto = sum; Log.Write("auto: " + path + " -> " + (sum.Length > 300 ? sum.Substring(0, 300) : sum)); }
                // "done": Epic's "last step — is the launcher installed?" dialog that follows a successful claim (only counted after our click)
                if (res.Any(r => r.Contains("thanks") || r.Contains("owned") || ((ordered || !auto) && r.Contains("\"done\""))) && !offer.PriceAboveZero)
                {
                    sawThanks = true;
                    st.SetStatus(offer.Id, acc.id, "got"); result[acc.id] = "got"; Save();
                    Log.Write("auto: received on " + acc.id + (res.Any(r => r.Contains("owned")) ? " (already owned)" : ""));
                    autoTimer.Stop();
                    // a short random pause between accounts: no burst of orders from one PC
                    var t = new Timer { Interval = 3000 + rnd.Next(3000) };
                    t.Tick += (o, e) => { t.Stop(); t.Dispose(); if (Cur == acc) { idx++; Step(); } };
                    t.Start();
                }
                else if (res.Any(r => r.Contains("order"))) ordered = true;
                if (auto && !sawThanks && DateTime.UtcNow - stepStartUtc > TimeSpan.FromMinutes(3)) { autoTimer.Stop(); notice = App.Current != null && App.Current.Upd != null ? L.S("stuck_upd", App.Current.Upd.Version) : L.S("auto_stuck") + " " + L.S("report_bug"); }
                head.Invalidate();
            }
            catch (Exception e) { Log.Write("auto: " + e.GetType().Name); }
            finally { autoBusy = false; }
        }

        void Save() { try { st.Save(); } catch (Exception e) { Log.Write("state save: " + e.Message); } if (Changed != null) Changed(); }

        void MarkAndNext()
        {
            var acc = Cur;
            if (acc == null) return;
            if (!sawThanks && !offer.PriceAboveZero) { st.SetStatus(offer.Id, acc.id, "manual"); result[acc.id] = "manual"; Save(); }
            idx++; Step();
        }

        void Skip()
        {
            var acc = Cur;
            if (acc == null) return;
            result[acc.id] = onLogin ? "login" : "skip";
            idx++; Step();
        }

        void Finish()
        {
            showSummary = true; endCheck.Stop(); autoTimer.Stop();
            if (web != null) { host.Controls.Remove(web); web.Dispose(); web = null; }
            host.Visible = false; summary.Visible = true; head.Height = 44;
            int got = st.ReceivedCount(offer.Id);
            Log.Event(L.S("log_got", offer.Title, got, st.Active.Count()));
            Text = offer.Title + " · " + L.S("summary");
            head.Invalidate(); summary.Invalidate();
        }

        void DrawHead(Graphics g)
        {
            if (showSummary) { UI.Text(g, L.S("summary") + " · " + offer.Title, UI.F(12, true), UI.T, new Rectangle(14, 0, head.Width - 28, 44)); return; }
            // account chips
            int x = 12;
            for (int i = 0; i < queue.Count; i++)
            {
                string s = queue[i].name + (i == idx ? "" : result.ContainsKey(queue[i].id) ? " ✓" : "");
                int w = UI.W(s, UI.F(9)) + 44;
                var r = new Rectangle(x, 8, w, 28);
                if (i == idx) UI.Fill(g, r, UI.A3, 14); else UI.Stroke(g, r, UI.Ln, 14);
                UI.Avatar(g, (i + 1).ToString(), x + 5, 12, 20);
                UI.Text(g, s, UI.F(9), i == idx ? UI.T : UI.T2, new Rectangle(x + 30, 8, w - 32, 28));
                x += w + 6;
            }
            // hint line + our two buttons
            UI.Fill(g, new Rectangle(0, 44, head.Width, 54), UI.A2, 0);
            string hint = offer.PriceAboveZero ? L.S("price_warn", offer.Title) : notice ?? (onLogin ? L.S("login_hint") : auto ? L.S(ordered ? "auto_wait" : "auto_hint") : L.S(offer.OpensCheckout ? "claim_hint" : "claim_hint_page"));
            Color hc = offer.PriceAboveZero || notice != null ? UI.Att : UI.T;
            int bw1 = UI.W(L.S("mark_next"), UI.F(9, true)) + 32, bw2 = UI.W(L.S("skip"), UI.F(9, true)) + 32;
            UI.Text(g, hint, UI.F(9), hc, new Rectangle(14, 46, head.Width - bw1 - bw2 - 46, 50), wrap: true);
            var r2 = new Rectangle(head.Width - 12 - bw2, 55, bw2, 32);
            var r1 = new Rectangle(r2.X - 8 - bw1, 55, bw1, 32);
            if (!offer.PriceAboveZero && !auto) head.Button(g, r1, sawThanks ? L.S("next") : L.S("mark_next"), true, MarkAndNext);
            head.Button(g, r2, L.S("skip"), false, Skip);
            // read-only address
            UI.Fill(g, new Rectangle(0, 98, head.Width, 34), UI.A1, 0);
            var ar = new Rectangle(52, 103, head.Width - 64, 24);
            UI.Text(g, "Epic", UI.F(8.5f), UI.T2, new Rectangle(12, 98, 40, 34));
            UI.Fill(g, ar, UI.A0, 5); UI.Stroke(g, ar, UI.Ln, 5);
            UI.Text(g, url, UI.F(9), UI.T, Rectangle.Inflate(ar, -8, 0));
        }

        void DrawSummary(Graphics g)
        {
            int y = 16;
            foreach (var a in queue)
            {
                var r = new Rectangle(16, y, summary.Width - 32, 44);
                UI.Fill(g, r, UI.A1, 8);
                UI.Avatar(g, (queue.IndexOf(a) + 1).ToString(), 26, y + 9);
                UI.Text(g, a.name, UI.F(10), UI.T, new Rectangle(62, y, 300, 44));
                string res; result.TryGetValue(a.id, out res);
                string k = res == "got" ? "sum_got" : res == "manual" ? "sum_manual" : res == "login" ? "sum_login" : "sum_skip";
                int right = r.Right - 12;
                if (res == "login" || res == null || res == "skip")
                {
                    var acc = a; int bw = UI.W(L.S("signin"), UI.F(9, true)) + 28;
                    summary.Button(g, new Rectangle(right - bw, y + 7, bw, 30), L.S("signin"), false, () => Retry(acc));
                    right -= bw + 10;
                }
                UI.Pill(g, L.S(k), res == "got" ? "ok" : res == "manual" ? "okm" : "att", right, y + 11, true);
                y += 52;
            }
            if (notice != null) { UI.Text(g, notice, UI.F(9.5f), UI.Att, new Rectangle(16, y + 4, summary.Width - 32, 24)); y += 30; }
            summary.Button(g, new Rectangle(16, y + 8, 140, 34), L.S("close"), false, Close);
        }

        void Retry(Account a)
        {
            if (DateTime.UtcNow >= offer.EndUtc) return;
            queue.Clear(); queue.Add(a); idx = 0; result.Remove(a.id);
            showSummary = false; summary.Visible = false; host.Visible = true; head.Height = 132; endCheck.Start();
            Step();
        }

        protected override void OnFormClosed(FormClosedEventArgs e) { endCheck.Stop(); autoTimer.Stop(); if (web != null) web.Dispose(); base.OnFormClosed(e); Program.Trim(); }
    }
}
