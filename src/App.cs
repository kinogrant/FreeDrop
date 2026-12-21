// FreeDrop — free Epic Games Store giveaways on all your own accounts, without bots.
// Tray app: checks Epic's public giveaway list, shows a Windows notification and a side panel,
// opens Epic's own checkout page per account; the user places the order. Single exe, .NET Framework 4.8.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("FreeDrop")]
[assembly: AssemblyProduct("FreeDrop")]
[assembly: AssemblyDescription("Free Epic Games Store giveaways on all your accounts")]
[assembly: AssemblyCompany("kinogrant")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyFileVersion("1.1.1.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace FreeDrop
{
    class App : ApplicationContext
    {
        public Settings S;
        public State St;
        public List<Offer> Offers = new List<Offer>();
        public bool Online = true, Checking;
        public DateTime LastOkLocal = DateTime.MinValue, LastCheckLocal = DateTime.MinValue, NextCheckLocal = DateTime.MinValue;
        public UpdateInfo Upd;
        public string UpdMsg;                // last result of a manual check, shown in the footer
        public static App Current;
        public string WebViewVersion;
        readonly NotifyIcon icon = new NotifyIcon();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 60000 };
        readonly Control ui = new Control();     // marshals background results to the UI thread
        readonly Random rnd = new Random();
        MainForm main;
        SidePanel panel;
        DateTime nextCheckUtc = DateTime.UtcNow.AddSeconds(4), nextUpdUtc = DateTime.UtcNow.AddSeconds(40);
        int failStreak, lastPending = -1;
        string lastOffersSig;

        public App(Settings s, bool show, string arg)
        {
            Current = this;
            S = s; St = State.Load();
            if (St.DropOldHide(S.PanelMode == 1)) try { St.Save(); } catch (Exception e) { Log.Write("state save: " + e.Message); }
            ui.CreateControl();
            var h = ui.Handle;
            if (!string.IsNullOrEmpty(St.offersJson)) { try { Offers = Epic.Parse(St.offersJson); } catch { } }
            DateTime lc;
            if (DateTime.TryParse(St.lastCheckUtc, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out lc) && St.lastCheckOk)
                LastOkLocal = LastCheckLocal = lc.ToLocalTime();
            WebViewVersion = Wv.RuntimeVersion();
            icon.Icon = UI.AppIcon(32, false); icon.Text = "FreeDrop"; icon.Visible = true;
            icon.MouseClick += (o, e) => { if (e.Button == MouseButtons.Left) ShowMain(0); };
            BuildMenu();
            ApplyPanel();
            timer.Tick += (o, e) => Tick();
            timer.Start();
            PipeServer.Start(a => ui.BeginInvoke((Action)(() => HandleArg(a))));
            if (show) ShowMain(0);
            if (UI.ForcePanel) { ShowSidePanel(); if (UI.ForceTab) panel.SetOpen(false, false); } // --panel: open the side panel for a look; --tab: the collapsed tab
            if (arg != null) HandleArg(arg);
            var first = new System.Windows.Forms.Timer { Interval = 4000 };
            first.Tick += (o, e) => { first.Stop(); PromoteTrayIcon(); Tick(); };
            first.Start();
        }

        // Windows 11 puts a new tray icon under "^". Show ours next to the clock once; the user can hide it again
        // (we only set the flag while it has never been set, so a manual choice is kept).
        void PromoteTrayIcon()
        {
            try
            {
                using (var root = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings"))
                {
                    if (root == null) return;
                    foreach (string n in root.GetSubKeyNames())
                        using (var k = root.OpenSubKey(n, true))
                        {
                            string p = k == null ? null : k.GetValue("ExecutablePath") as string;
                            if (p != null && string.Equals(Path.GetFullPath(p), Path.GetFullPath(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase)
                                && k.GetValue("IsPromoted") == null)
                                k.SetValue("IsPromoted", 1, Microsoft.Win32.RegistryValueKind.DWord);
                        }
                }
            }
            catch { }
        }

        void BuildMenu()
        {
            var m = new ContextMenuStrip();
            m.Items.Add(L.S("m_open"), null, (o, e) => ShowMain(0));
            m.Items.Add(L.S("q_check"), null, (o, e) => CheckNow());
            m.Items.Add(L.S("q_panel"), null, (o, e) => ShowSidePanel());
            m.Items.Add(L.S("tab_settings"), null, (o, e) => ShowMain(3));
            m.Items.Add(L.S("q_log"), null, (o, e) => OpenLog());
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(L.S("m_exit"), null, (o, e) => Quit());
            icon.ContextMenuStrip = m;
        }

        void Quit() { icon.Visible = false; if (panel != null) panel.Close(); if (main != null) main.Dispose(); ExitThread(); }

        public void ShowMain(int tab, string offerId = null)
        {
            if (main == null || main.IsDisposed) main = new MainForm(this);
            main.ShowTab(tab, offerId);
            if (!main.Visible) main.Show();
            if (main.WindowState == FormWindowState.Minimized) main.WindowState = FormWindowState.Normal;
            main.Activate();
        }

        public void Refresh()
        {
            if (main != null && !main.IsDisposed && main.Visible) main.RefreshAll();
            if (panel != null) panel.Redraw();
            int p = UI.ForcePend ? 3 : PendingTotal(); // --pending: show the badge in a screenshot
            if (p != lastPending) { lastPending = p; var old = icon.Icon; icon.Icon = UI.AppIcon(32, p); if (old != null) old.Dispose(); }
            string tip = "FreeDrop" + (p > 0 ? " · " + L.S("toast_not", p) : "");
            icon.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
        }

        public void Save() { try { St.Save(); } catch (Exception e) { Log.Write("state save: " + e.Message); } Refresh(); }

        public int PendingTotal()
        {
            if (St.Active.Count() == 0) return 0;
            var now = DateTime.UtcNow;
            return Offers.Where(o => o.ActiveAt(now) && !o.PriceAboveZero && (S.ShowDlc || !o.Dlc)).Sum(o => St.Pending(o.Id).Count);
        }

        bool Quiet { get { return S.QuietInGames && SidePanel.GameRunning(); } }

        // ---------------- schedule ----------------
        void Tick()
        {
            var now = DateTime.UtcNow;
            UpdatePanelVisibility();
            if (now >= nextCheckUtc && !Checking) Check();
            if (S.CheckUpdates && now >= nextUpdUtc) { nextUpdUtc = now.AddHours(6); CheckUpdate(null); }
            Remind();
            Refresh();
        }

        public void CheckNow() { nextCheckUtc = DateTime.UtcNow; Check(); }

        void Check()
        {
            if (Checking) return;
            Checking = true; Refresh();
            Task.Run(() => Epic.Fetch()).ContinueWith(t => ui.BeginInvoke((Action)(() =>
            {
                Checking = false;
                var r = t.Result;
                LastCheckLocal = DateTime.Now;
                Online = r.Ok;
                St.lastCheckUtc = DateTime.UtcNow.ToString("o"); St.lastCheckOk = r.Ok;
                if (r.Ok)
                {
                    failStreak = 0;
                    Offers = r.Offers; St.offersJson = r.Json; LastOkLocal = DateTime.Now;
                    var now = DateTime.UtcNow;
                    foreach (var o in Offers.Where(x => x.ActiveAt(now)))
                        {
                        var h = St.history.FirstOrDefault(x => x.id == o.Id);
                        if (h == null) St.history.Add(new HistItem { id = o.Id, title = o.Title, endUtc = o.EndUtc.ToString("o"), slug = o.Slug });
                        else if (h.slug == null) h.slug = o.Slug;
                    }
                    // "Recent activity" shows changes, not every routine check
                    string sig = string.Join(",", Offers.Where(x => x.ActiveAt(now)).Select(x => x.Id));
                    if (sig != lastOffersSig) { if (lastOffersSig != null || Log.Recent(1).Count == 0) Log.Event(L.S("log_check", Offers.Count(x => x.ActiveAt(now)))); lastOffersSig = sig; }
                    else Log.Write("check: no changes");
                    var urls = Offers.Select(x => x.ImageWide).Where(u => u != null).Distinct().ToList();
                    Task.Run(() => { foreach (var u in urls) Covers.Download(u); }).ContinueWith(_ => ui.BeginInvoke((Action)Refresh));
                    NotifyNew();
                    UpdatePanelVisibility();
                }
                else { failStreak++; if (failStreak == 1) Log.Event(L.S("log_fail")); else Log.Write("check failed again"); }
                nextCheckUtc = ComputeNext(r.Ok);
                NextCheckLocal = nextCheckUtc.ToLocalTime();
                Save();
            })));
        }

        // Regular period, or soon after the next start/end of a giveaway (random 1–5 min, so not everyone hits Epic at once)
        DateTime ComputeNext(bool ok)
        {
            var now = DateTime.UtcNow;
            if (!ok) return now.AddMinutes(Math.Min(60, 15 * failStreak));
            var next = now.AddHours(S.CheckHours);
            if (S.CheckAtChange)
                foreach (var t in Offers.SelectMany(o => new[] { o.StartUtc, o.EndUtc }).Where(x => x > now))
                {
                    var c = t.AddMinutes(1 + rnd.Next(5));
                    if (c < next) next = c;
                }
            return next;
        }

        void NotifyNew()
        {
            if (!S.NotifyNew || Quiet) return; // during a game: try again on the next tick
            var now = DateTime.UtcNow;
            foreach (var o in Offers.Where(x => x.ActiveAt(now) && (S.ShowDlc || !x.Dlc) && !St.notified.Contains(x.Id)))
            {
                int p = St.Pending(o.Id).Count;
                St.notified.Add(o.Id);
                if (St.Active.Any() && p == 0) continue;
                ShowToast(o, L.S("toast_title", o.Title), L.S("toast_left", L.Span(o.EndUtc - now)), St.Active.Any() ? L.S("toast_not", p) : null);
            }
        }

        void Remind()
        {
            if (S.RemindHours == 0 || !St.Active.Any() || Quiet) return;
            var now = DateTime.UtcNow;
            foreach (var o in Offers.Where(x => x.ActiveAt(now) && !x.PriceAboveZero && !St.reminded.Contains(x.Id)))
            {
                int p = St.Pending(o.Id).Count;
                if (p == 0 || o.EndUtc - now > TimeSpan.FromHours(S.RemindHours)) continue;
                St.reminded.Add(o.Id); Save();
                ShowToast(o, L.S("remind_title", o.Title, L.Span(o.EndUtc - now)), L.S("toast_not", p), null);
            }
        }

        void ShowToast(Offer o, string title, string l1, string l2)
        {
            string img = o.ImageWide != null ? Covers.Download(o.ImageWide) : null; // usually cached already
            if (!Toast.Show(title, l1, l2, img, o.Id))
                icon.ShowBalloonTip(8000, title, l1 + (l2 != null ? "\n" + l2 : ""), ToolTipIcon.Info);
        }

        // freedrop:open?o=<32 hex> | freedrop:later?o=<32 hex> — anything else is ignored
        static readonly Regex ArgRx = new Regex(@"^freedrop:(open|later)(\?o=([0-9a-f]{32}))?/?$");
        public void HandleArg(string a)
        {
            var m = ArgRx.Match((a ?? "").Trim().ToLowerInvariant());
            if (!m.Success) { if (a == "--show") ShowMain(0); return; }
            if (m.Groups[1].Value == "open") ShowMain(0, m.Groups[3].Success ? m.Groups[3].Value : null);
            // "later": nothing now; the reminder before the end comes by itself
        }

        // ---------------- side panel ----------------
        // Shown only when it helps: mode "when there is something to claim" (default) hides it once everything is claimed,
        // "hide until a new giveaway" hides it until an offer appears that was not active then; never during games
        bool PanelWanted()
        {
            if (S.PanelMode == 2 || Quiet) return false;
            var now = DateTime.UtcNow;
            if (S.PanelMode == 1)
                return !St.PanelStillHidden(Offers.Where(o => o.ActiveAt(now) && !o.PriceAboveZero && (S.ShowDlc || !o.Dlc)).Select(o => o.Id));
            return Offers.Any(o => o.ActiveAt(now) && !o.PriceAboveZero && (S.ShowDlc || !o.Dlc) && !St.panelHidden.Contains(o.Id)
                && (St.Pending(o.Id).Count > 0 || !St.Active.Any()));
        }

        void UpdatePanelVisibility()
        {
            bool want = PanelWanted() || forcePanel;
            if (want && panel == null) { panel = new SidePanel(this); panel.Show(); if (!S.PanelCollapsed) panel.SetOpen(true, false); }
            else if (!want && panel != null) { panel.Close(); panel = null; }
            if (panel != null) panel.Place();
        }

        bool forcePanel; // "show side panel" from the menu: until the user closes or hides it

        public void ApplyPanel() { S.SidePanel = S.PanelMode != 2; UpdatePanelVisibility(); }

        public void HidePanelUntilNew()
        {
            var now = DateTime.UtcNow;
            St.HidePanel(Offers.Where(o => o.ActiveAt(now)).Select(o => o.Id));
            forcePanel = false; Save(); UpdatePanelVisibility();
        }

        public void ShowSidePanel()
        {
            forcePanel = true; UpdatePanelVisibility();
            panel.Show(); panel.SetOpen(true);
        }

        public void SettingsChanged()
        {
            BuildMenu(); ApplyPanel();
            var n = ComputeNext(true);
            if (n < nextCheckUtc) { nextCheckUtc = n; NextCheckLocal = n.ToLocalTime(); }
            Refresh();
        }

        // ---------------- accounts ----------------
        public void AddAccount()
        {
            if (!Wv.AskRuntime()) return;
            if (St.accounts.Count >= 1 && !S.TosAccepted)
            {
                if (MessageBox.Show(L.S("tos_note") + "\n\n" + L.S("tos_ok"), "FreeDrop", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;
                S.TosAccepted = true; S.Save();
            }
            string name;
            using (var f = new AskForm(L.S("acc_name"), L.S("acc_default", St.accounts.Count + 1)))
            {
                if (f.ShowDialog(main) != DialogResult.OK) return;
                name = f.Value.Length > 0 ? f.Value : L.S("acc_default", St.accounts.Count + 1);
            }
            var a = St.AddAccount(name);
            Save();
            SignIn(a);
        }

        public void SignIn(Account a)
        {
            if (!Wv.AskRuntime()) return;
            var f = new LoginForm(a);
            f.FormClosed += (o, e) => { Save(); };
            f.Show();
        }

        public void Rename(Account a)
        {
            using (var f = new AskForm(L.S("acc_name"), a.name))
                if (f.ShowDialog(main) == DialogResult.OK && f.Value.Length > 0) { a.name = f.Value; Save(); }
        }

        public async void SignOut(Account a)
        {
            await Wv.Erase(main ?? (Control)ui, a);
            a.signedIn = false; Save();
        }

        public async void RemoveAccount(Account a)
        {
            if (MessageBox.Show(L.S("remove_q", a.name), "FreeDrop", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            await Wv.Erase(main ?? (Control)ui, a);
            St.accounts.Remove(a);
            foreach (var m in St.claims.Values) m.Remove(a.id);
            Save();
        }

        public void StartClaim(Offer o)
        {
            if (!Wv.AskRuntime()) return;
            if (DateTime.UtcNow >= o.EndUtc) { MessageBox.Show(L.S("ended"), "FreeDrop"); return; }
            var q = St.Pending(o.Id);
            if (q.Count == 0) return;
            var f = new ClaimForm(o, St, q, S.AutoClick);
            f.Changed += Refresh;
            f.FormClosed += (s, e) => Save();
            f.Show();
        }

        // The automatic mode is the user's own choice, always after this warning
        public static bool ConfirmAuto()
        {
            return MessageBox.Show(L.S("s_auto_warn") + "\n\n" + L.S("cm_confirm"), "FreeDrop", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        public void OpenLog()
        {
            if (logForm == null || logForm.IsDisposed) logForm = new LogForm();
            logForm.Reload(); logForm.Show(); logForm.Activate();
        }
        LogForm logForm;

        public void WipeAll()
        {
            if (MessageBox.Show(L.S("wipe_q"), "FreeDrop", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            Log.Write("wipe requested by the user");
            // WebView2 can hold its folder for a few seconds after the last window closes: cmd deletes after we exit
            Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 4 /nobreak >nul & rmdir /s /q \"" + Settings.Dir + "\"") { CreateNoWindow = true, UseShellExecute = false });
            Quit();
        }

        // ---------------- updates ----------------
        public void CheckUpdateNow(Action<string> result) { CheckUpdate(result); }

        void CheckUpdate(Action<string> result)
        {
            Log.Write("update check: start");
            Task.Run(() =>
            {
                try { return Tuple.Create(Updater.Latest(), ""); }
                catch (InvalidDataException) { return Tuple.Create((UpdateInfo)null, "bad"); }
                catch (Exception e) { Log.Write("update check failed: " + e.GetType().Name + " " + e.Message); return Tuple.Create((UpdateInfo)null, "fail"); }
            })
                .ContinueWith(t => ui.BeginInvoke((Action)(() =>
                {
                    var u = t.Result.Item1;
                    Log.Write("update check: " + (u != null ? "release " + u.Version : t.Result.Item2 == "" ? "no release" : t.Result.Item2));
                    if (t.Result.Item2 == "bad") { Log.Write("update rejected: signature"); if (result != null) result(L.S("upd_bad")); return; }
                    if (u != null && Updater.IsNewer(u.Version))
                    {
                        bool first = Upd == null;
                        Upd = u; Refresh();
                        if (result != null) result(L.S("upd_install", u.Version));
                        else if (first && !Quiet) icon.ShowBalloonTip(8000, "FreeDrop", L.S("upd_banner", u.Version), ToolTipIcon.Info);
                    }
                    else if (result != null) result(u == null && !Online ? L.S("upd_fail") : L.S("upd_latest"));
                })));
        }

        public async void InstallUpdate()
        {
            if (Upd == null) return;
            icon.ShowBalloonTip(3000, "FreeDrop", L.S("upd_loading", Upd.Version), ToolTipIcon.Info);
            try { var u = Upd; await Task.Run(() => Updater.DownloadAndInstall(u)); Quit(); }
            catch (Exception e) { Log.Write("update failed: " + e.Message); icon.ShowBalloonTip(5000, "FreeDrop", L.S("upd_bad"), ToolTipIcon.Warning); Upd = null; Refresh(); }
        }
    }

    // A second copy (a toast button, a second start) hands its argument to the running one and exits.
    // The pipe is open to the current Windows user only.
    static class PipeServer
    {
        static string Name { get { return "FreeDrop-" + WindowsIdentity.GetCurrent().User.Value; } }

        public static void Start(Action<string> onArg)
        {
            var th = new Thread(() =>
            {
                while (true)
                {
                    try
                    {
                        var sec = new PipeSecurity();
                        sec.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.ReadWrite, AccessControlType.Allow));
                        using (var p = new NamedPipeServerStream(Name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None, 1024, 1024, sec))
                        {
                            p.WaitForConnection();
                            var buf = new byte[512];
                            int n = p.Read(buf, 0, buf.Length);
                            if (n > 0) onArg(System.Text.Encoding.UTF8.GetString(buf, 0, n));
                        }
                    }
                    catch { Thread.Sleep(1000); }
                }
            }) { IsBackground = true, Name = "pipe" };
            th.Start();
        }

        public static bool Send(string arg)
        {
            try
            {
                using (var c = new NamedPipeClientStream(".", Name, PipeDirection.Out))
                {
                    c.Connect(2000);
                    var b = System.Text.Encoding.UTF8.GetBytes(arg.Length > 300 ? arg.Substring(0, 300) : arg);
                    c.Write(b, 0, b.Length);
                    return true;
                }
            }
            catch { return false; }
        }
    }

    static class Program
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);

        // Back in the tray: give unused memory back to Windows (the weak-PC rule)
        public static void Trim()
        {
            GC.Collect(); GC.WaitForPendingFinalizers();
            try { SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1)); } catch { }
        }

        public const string Version = "1.1.1";

        [STAThread]
        static void Main(string[] args)
        {
            WvLoader.Init();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var a = args.Select(x => x.Trim()).ToList();
            var low = new HashSet<string>(a.Select(x => x.ToLowerInvariant()));
            string link = a.FirstOrDefault(x => x.StartsWith("freedrop:", StringComparison.OrdinalIgnoreCase));

            if (low.Contains("--selftest")) { Environment.Exit(Tests.Run(a.SkipWhile(x => x.ToLowerInvariant() != "--selftest").Skip(1).FirstOrDefault())); return; }
            if (!low.Contains("--test-toast") && RelaunchOutsidePackage()) return;
            if (low.Contains("--uninstall")) { Setup.Uninstall(low.Contains("--silent")); return; }
            // winget / scripted install: default settings, no wizard, no window; the app starts with Windows next time
            if (low.Contains("--install") && low.Contains("--silent"))
            {
                try { var ds = Settings.Load(); Setup.Install(ds); Environment.Exit(0); }
                catch (Exception e) { Log.Write("silent install failed: " + e.Message); Environment.Exit(1); }
                return;
            }
            if (low.Contains("--update"))
            {
                Settings us = Settings.Load();
                Thread.Sleep(1500); // let the old copy exit
                Setup.Install(us);
                Process.Start(Setup.Exe);
                return;
            }

            Settings s = Settings.Load();
            foreach (string arg in args) if (arg.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase)) s.Lang = arg.Substring(7).ToLowerInvariant(); // preview in another language (screenshots); not saved by itself
            L.Apply(s);
            Toast.InitProcess();
            UI.ForceSkel = low.Contains("--skel"); UI.ForcePanel = low.Contains("--panel"); UI.ForceDemo = low.Contains("--demo"); UI.ForceTab = low.Contains("--tab"); UI.ForcePend = low.Contains("--pending");
            if (low.Contains("--test-toast")) { TestToast(a); return; }

            if (!Setup.IsInstalled && !low.Contains("--portable") && link == null)
            {
                var f = new SetupForm(s);
                Application.Run(f);
                if (f.Done) Process.Start(Setup.Exe, "--show");
                return;
            }

            bool fresh;
            using (var mutex = new Mutex(true, @"Local\FreeDropTray", out fresh))
            {
                if (!fresh && !low.Contains("--preview")) { PipeServer.Send(link ?? "--show"); return; } // --preview: a second copy to look at the window
                try { foreach (var old in Directory.GetFiles(Path.Combine(Settings.Dir, "update"))) File.Delete(old); } catch { }
                if (Setup.IsInstalled) { try { Setup.Register(s); } catch (Exception e) { Log.Write("register: " + e.Message); } }
                try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                Application.Run(new App(s, low.Contains("--show"), link));
            }
        }

        // Started from a packaged (MSIX) app, e.g. its terminal: Windows may give the whole process tree a private copy
        // of AppData (and HKCU), even without package identity. Settings, accounts and autostart written there are
        // invisible to FreeDrop started from Windows. Start again via WMI: that process is created outside the package.
        static bool RelaunchOutsidePackage()
        {
            try
            {
                string apps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps") + "\\";
                var procs = new Dictionary<uint, KeyValuePair<uint, string>>();
                using (var q = new System.Management.ManagementObjectSearcher("SELECT ProcessId, ParentProcessId, ExecutablePath FROM Win32_Process"))
                    foreach (System.Management.ManagementObject o in q.Get())
                        using (o) procs[(uint)o["ProcessId"]] = new KeyValuePair<uint, string>((uint)o["ParentProcessId"], o["ExecutablePath"] as string ?? "");
                bool packaged = false;
                uint pid = (uint)Process.GetCurrentProcess().Id;
                // shortcut: a reused parent id can give a false positive; the only cost is one extra start via WMI
                for (int i = 0; i < 10 && procs.ContainsKey(pid) && !packaged; i++)
                {
                    pid = procs[pid].Key;
                    KeyValuePair<uint, string> p;
                    if (procs.TryGetValue(pid, out p)) packaged = p.Value.StartsWith(apps, StringComparison.OrdinalIgnoreCase);
                }
                if (!packaged) return false;
                using (var wmi = new System.Management.ManagementClass("Win32_Process"))
                    return Convert.ToInt32(wmi.InvokeMethod("Create", new object[] { Environment.CommandLine })) == 0;
            }
            catch { return false; }
        }

        // --test-toast <fixture.json>: shows the notification for the first offer of a saved Epic answer
        static void TestToast(List<string> a)
        {
            string path = a.SkipWhile(x => x.ToLowerInvariant() != "--test-toast").Skip(1).FirstOrDefault();
            var offers = Epic.Parse(File.ReadAllText(path));
            var o = offers.First();
            string img = o.ImageWide != null ? Covers.Download(o.ImageWide) : null;
            bool ok = Toast.Show(L.S("toast_title", o.Title), L.S("toast_left", L.Span(TimeSpan.FromMinutes(98))), L.S("toast_not", 2), img, o.Id);
            int inHistory = -1;
            try { inHistory = Windows.UI.Notifications.ToastNotificationManager.History.GetHistory(Toast.Aumid).Count; } catch (Exception e) { Log.Write("history: 0x" + e.HResult.ToString("X8")); }
            File.WriteAllText(Path.Combine(Settings.Dir, "test-toast.txt"), (ok ? "shown" : "refused") + "; in Action Center: " + inHistory);
        }
    }
}
