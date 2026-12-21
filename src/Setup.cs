// Per-user install (no admin), uninstall from Settings → Apps, and the 3-step setup window.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FreeDrop
{
    static class Setup
    {
        const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\FreeDrop";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\FreeDrop");
        public static readonly string Exe = Path.Combine(Dir, "FreeDrop.exe");
        public static string StartMenuLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "FreeDrop.lnk"); } }

        public static bool IsInstalled { get { return string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase); } }

        public static void Install(Settings s)
        {
            foreach (var p in Process.GetProcessesByName("FreeDrop"))
                if (p.Id != Process.GetCurrentProcess().Id) { try { p.Kill(); p.WaitForExit(3000); } catch { } }
            Directory.CreateDirectory(Dir);
            if (!IsInstalled) File.Copy(Application.ExecutablePath, Exe, true);
            Register(s);
        }

        // Uninstall entry, Start menu shortcut, freedrop: links, autostart. Also run on every start of the installed app:
        // these may be missing (a cleaner removed them, or the setup ran inside another app's private registry view).
        public static void Register(Settings s)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(UninstKey))
            {
                k.SetValue("DisplayName", "FreeDrop");
                k.SetValue("DisplayVersion", Program.Version);
                k.SetValue("Publisher", "kinogrant");
                k.SetValue("DisplayIcon", Exe);
                k.SetValue("InstallLocation", Dir);
                k.SetValue("UninstallString", "\"" + Exe + "\" --uninstall");
                k.SetValue("QuietUninstallString", "\"" + Exe + "\" --uninstall --silent");
                k.SetValue("URLInfoAbout", "https://github.com/kinogrant/FreeDrop");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024), RegistryValueKind.DWord);
            }
            try { Toast.CreateShortcut(StartMenuLnk, Exe); } catch (Exception e) { Log.Write("shortcut: " + e.Message); }
            Toast.RegisterProtocol(Exe);
            ApplyAutostart(s);
            s.Save();
        }

        public static void ApplyAutostart(Settings s)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                // File.Exists, not IsInstalled: the setup runs from Downloads, so IsInstalled is false there
                if (s.Autostart && File.Exists(Exe)) k.SetValue("FreeDrop", "\"" + Exe + "\"");
                else if (!s.Autostart) k.DeleteValue("FreeDrop", false);
            }
        }

        // silent: for package managers (winget) — no questions, no message boxes
        public static void Uninstall(bool silent = false)
        {
            L.Apply(Settings.Load());
            if (!silent && MessageBox.Show(L.S("uninstall_q"), "FreeDrop", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            foreach (var p in Process.GetProcessesByName("FreeDrop"))
                if (p.Id != Process.GetCurrentProcess().Id) { try { p.Kill(); p.WaitForExit(3000); } catch { } }
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) k.DeleteValue("FreeDrop", false);
            Registry.CurrentUser.DeleteSubKeyTree(UninstKey, false);
            Toast.UnregisterProtocol();
            try { File.Delete(StartMenuLnk); } catch { }
            if (!silent) MessageBox.Show(L.S("uninstalled"), "FreeDrop");
            // a running exe cannot delete itself; WebView2 may hold its folder a few seconds after the app exits
            Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 4 /nobreak >nul & rmdir /s /q \"" + Settings.Dir + "\" & rmdir /s /q \"" + Dir + "\"")
                { CreateNoWindow = true, UseShellExecute = false });
        }
    }

    class SetupForm : Form
    {
        readonly Settings s;
        int step;
        public bool Done;
        readonly Canvas cv = new Canvas { Dock = DockStyle.Fill };
        readonly Toggle tAuto = new Toggle(), tPanel = new Toggle(), tNotify = new Toggle(), tTos = new Toggle();
        readonly Segmented lang, mode;
        static readonly string[] Langs = { "auto", "ru", "uk", "en" };

        public SetupForm(Settings s)
        {
            this.s = s;
            Text = L.S("setup_title");
            ClientSize = new Size(760, 470);
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen; BackColor = UI.A0; ForeColor = UI.T; Font = UI.F(9.5f);
            Icon = UI.AppIcon(32, false);
            UI.Dark(this);
            Controls.Add(cv);
            cv.Draw = Draw;
            lang = new Segmented(new[] { L.S("s_auto"), "RU", "UA", "EN" }, Math.Max(0, Array.IndexOf(Langs, s.Lang)));
            lang.Changed += () => { s.Lang = Langs[lang.Selected]; L.Apply(s); Text = L.S("setup_title"); cv.Invalidate(); };
            tAuto.Checked = s.Autostart; tPanel.Checked = s.PanelMode != 2; tNotify.Checked = s.NotifyNew; tTos.Checked = s.TosAccepted;
            tTos.Changed += () => cv.Invalidate();
            mode = new Segmented(new[] { L.S("cm_manual"), L.S("cm_auto") }, s.AutoClick ? 1 : 0);
            mode.Changed += () => { if (mode.Selected == 1 && !App.ConfirmAuto()) mode.Selected = 0; };
            foreach (Control c in new Control[] { lang, tAuto, tPanel, tNotify, tTos, mode }) { cv.Controls.Add(c); c.BackColor = UI.A0; }
            Layout();
        }

        new void Layout()
        {
            lang.Visible = step == 0; lang.Location = new Point(cv.Width - 24 - lang.Width, 116);
            int x = ClientSize.Width - 24 - tAuto.Width;
            tAuto.Visible = tPanel.Visible = tNotify.Visible = step == 1;
            tAuto.Location = new Point(x, 98); tPanel.Location = new Point(x, 150); tNotify.Location = new Point(x, 202);
            mode.Visible = step == 1; mode.Location = new Point(ClientSize.Width - 24 - mode.Width, 300);
            tTos.Visible = step == 2; tTos.Location = new Point(220, 214);
            cv.Invalidate();
        }

        void Draw(Graphics g)
        {
            // steps column
            UI.Fill(g, new Rectangle(0, 0, 196, cv.Height), UI.A1, 0);
            string[] names = { L.S("w1"), L.S("w2"), L.S("w3") };
            for (int i = 0; i < 3; i++)
            {
                var r = new Rectangle(10, 14 + i * 40, 176, 34);
                if (i == step) UI.Fill(g, r, UI.A3, 6);
                using (var b = new SolidBrush(i < step ? UI.Sw : Color.FromArgb(40, 255, 255, 255))) g.FillEllipse(b, 20, r.Y + 7, 20, 20);
                UI.Text(g, i < step ? "✓" : (i + 1).ToString(), UI.F(8, true), UI.T, new Rectangle(20, r.Y + 7, 20, 20), center: true);
                UI.Text(g, names[i], UI.F(9.5f), i == step ? UI.T : UI.T2, new Rectangle(48, r.Y, 130, 34));
                int k = i; cv.Hot(r, () => { if (k <= step || k == step + 1) { step = k; Layout(); } });
            }
            int x0 = 220, w = cv.Width - x0 - 24;
            if (step == 0)
            {
                UI.Text(g, "FreeDrop", UI.F(16, true), UI.T, new Rectangle(x0, 18, w, 34));
                UI.Text(g, L.S("app_sub"), UI.F(10), UI.T2, new Rectangle(x0, 56, w, 44), wrap: true);
                UI.Text(g, L.S("s_lang"), UI.F(10), UI.T, new Rectangle(x0, 116, 200, 30));
                int cw = (w - 12) / 2;
                Col(g, new Rectangle(x0, 164, cw, 170), L.S("does"), new[] { "does_1", "does_2", "does_3" });
                Col(g, new Rectangle(x0 + cw + 12, 164, cw, 170), L.S("doesnt"), new[] { "dont_1", "dont_2", "dont_3" });
                UI.Text(g, L.S("not_epic"), UI.F(8.5f), UI.T2, new Rectangle(x0, 344, w, 20));
            }
            else if (step == 1)
            {
                UI.Text(g, L.S("w2"), UI.F(14, true), UI.T, new Rectangle(x0, 18, w, 34));
                Row(g, x0, 90, w, L.S("s_autostart"), null);
                Row(g, x0, 142, w, L.S("s_panel") + " — " + L.S("pm_need").ToLower(), null);
                Row(g, x0, 194, w, L.S("s_new"), null);
                bool wv = Wv.RuntimeVersion() != null;
                Row(g, x0, 246, w, L.S("w_webview"), null);
                UI.Pill(g, wv ? L.S("found") : L.S("missing"), wv ? "ok" : "att", cv.Width - 24, 251, true);
                UI.Text(g, L.S("s_claim_mode"), UI.F(10), UI.T, new Rectangle(x0, 298, w - mode.Width - 16, 34));
                UI.Text(g, L.S("cm_manual_note"), UI.F(8.5f), UI.T2, new Rectangle(x0, 336, w, 54), wrap: true);
            }
            else
            {
                UI.Text(g, L.S("w3"), UI.F(14, true), UI.T, new Rectangle(x0, 18, w, 34));
                UI.Text(g, L.S("w_acc_hint"), UI.F(10), UI.T2, new Rectangle(x0, 60, w, 44), wrap: true);
                UI.Text(g, L.S("tos_note"), UI.F(10), UI.T, new Rectangle(x0, 120, w, 70), wrap: true);
                UI.Text(g, L.S("tos_ok"), UI.F(10), UI.T, new Rectangle(x0 + 52, 210, w - 52, 30));
            }
            // footer
            var back = new Rectangle(x0, cv.Height - 56, 110, 36);
            var next = new Rectangle(cv.Width - 24 - 150, cv.Height - 56, 150, 36);
            cv.Button(g, back, L.S("back"), false, () => { step--; Layout(); }, step > 0);
            cv.Button(g, next, step == 2 ? L.S("install") : L.S("further"), true, Next, step < 2 || tTos.Checked);
        }

        void Col(Graphics g, Rectangle r, string head, string[] keys)
        {
            UI.Fill(g, r, UI.A1, 8); UI.Stroke(g, r, UI.Ln, 8);
            UI.Text(g, head, UI.F(10, true), UI.T, new Rectangle(r.X + 14, r.Y + 8, r.Width - 28, 24));
            for (int i = 0; i < keys.Length; i++)
                UI.Text(g, "•  " + L.S(keys[i]), UI.F(9.5f), UI.T, new Rectangle(r.X + 14, r.Y + 40 + i * 40, r.Width - 28, 38), wrap: true);
        }

        void Row(Graphics g, int x, int y, int w, string text, string sub)
        {
            UI.Text(g, text, UI.F(10), UI.T, new Rectangle(x, y, w - 70, 36));
            using (var p = new Pen(Color.FromArgb(14, 255, 255, 255))) g.DrawLine(p, x, y + 44, x + w, y + 44);
        }

        void Next()
        {
            if (step < 2) { step++; Layout(); return; }
            s.Autostart = tAuto.Checked; s.PanelMode = tPanel.Checked ? 0 : 2; s.SidePanel = tPanel.Checked; s.NotifyNew = tNotify.Checked; s.TosAccepted = tTos.Checked; s.AutoClick = mode.Selected == 1;
            try { Setup.Install(s); Done = true; Close(); }
            catch (Exception e) { MessageBox.Show(e.Message, "FreeDrop", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
