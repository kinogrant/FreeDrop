// Local data, all in %LOCALAPPDATA%\FreeDrop: settings.ini, state.json, log.txt, WebView2 profiles, image cache.
// Nothing here is ever sent anywhere.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;

namespace FreeDrop
{
    class Settings
    {
        public string Lang = "auto";
        public int CheckHours = 6;              // 3 / 6 / 12
        public bool CheckAtChange = true;       // also 1–5 min (random) after a giveaway starts or ends
        public bool ShowDlc = true;
        public bool NotifyNew = true;
        public int RemindHours = 6;             // 0 = off, 1 or 6 hours before the end
        public bool QuietInGames = true;
        public bool SidePanel = true;           // legacy switch, kept in step with PanelMode
        public int PanelMode = 0;               // 0 = only while something is left to claim, 1 = always, 2 = never
        public string PanelScreen = "";         // monitor device name, "" = main monitor
        public bool PanelRight = true;
        public bool PanelCollapsed = true;      // only the small tab at the edge until clicked
        public bool Autostart = true;
        public bool CheckUpdates = true;
        public bool TosAccepted = false;
        public bool AutoClick = false;          // the user's explicit choice in Settings (ToS warning shown there)

        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FreeDrop");
        static string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        public static Settings Load()
        {
            var s = new Settings();
            if (!File.Exists(FilePath)) return s;
            foreach (string line in File.ReadAllLines(FilePath))
            {
                int i = line.IndexOf('=');
                if (i <= 0) continue;
                FieldInfo f = typeof(Settings).GetField(line.Substring(0, i).Trim());
                if (f == null) continue;
                string v = line.Substring(i + 1).Trim();
                try
                {
                    if (f.FieldType == typeof(bool)) f.SetValue(s, v == "1" || v.ToLower() == "true");
                    else if (f.FieldType == typeof(int)) f.SetValue(s, int.Parse(v, CultureInfo.InvariantCulture));
                    else f.SetValue(s, v);
                }
                catch { /* bad value -> default stays */ }
            }
            if (s.CheckHours != 3 && s.CheckHours != 12) s.CheckHours = 6;
            if (s.PanelMode < 0 || s.PanelMode > 2) s.PanelMode = 0;
            if (s.PanelScreen.Length > 64) s.PanelScreen = "";
            if (s.RemindHours != 0 && s.RemindHours != 1) s.RemindHours = 6;
            if (s.Lang != "ru" && s.Lang != "uk" && s.Lang != "en") s.Lang = "auto";
            return s;
        }

        public void Save()
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllLines(FilePath, typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f =>
            {
                object v = f.GetValue(this);
                return f.Name + "=" + (v is bool ? ((bool)v ? "1" : "0") : Convert.ToString(v, CultureInfo.InvariantCulture));
            }));
        }
    }

    class Account
    {
        public string id;          // random, names the WebView2 profile folder
        public string name;        // the user's own label, never the Epic login
        public bool on = true;     // takes part in claiming
        public bool signedIn;      // last seen: Epic let this profile past the sign-in page
    }

    class HistItem
    {
        public string id, title, endUtc, slug;
        // the game's Epic page; older entries have no slug: Epic's store search by title
        public string Url { get { return slug != null ? "https://store.epicgames.com/p/" + slug : "https://store.epicgames.com/browse?q=" + Uri.EscapeDataString(title); } }
    }

    // Per offer and account: got = the Epic "thank you" page was seen; manual = the user marked it; skip = skipped
    class State
    {
        public List<Account> accounts = new List<Account>();
        public List<HistItem> history = new List<HistItem>();   // past giveaways, newest last, max 60
        public Dictionary<string, Dictionary<string, string>> claims = new Dictionary<string, Dictionary<string, string>>();
        public List<string> notified = new List<string>();
        public List<string> reminded = new List<string>();
        public List<string> panelHidden = new List<string>();   // "hide until a new giveaway": offers active when hidden

        // Up to 1.1.0 the "always" mode ignored panelHidden, so an old mark there must not hide the panel after an update.
        // Runs once per state file; true = the state changed and has to be saved.
        public bool oldHideDropped;
        public bool DropOldHide(bool always)
        {
            if (oldHideDropped) return false;
            oldHideDropped = true;
            if (always) panelHidden.Clear();
            return true;
        }

        // "none" marks "hidden while no giveaway was active": an empty list means "not hidden"
        public void HidePanel(IEnumerable<string> activeIds)
        {
            panelHidden = activeIds.ToList();
            if (panelHidden.Count == 0) panelHidden.Add("none");
        }

        // Mode "always": hidden until an offer shows up that was not active when the user hid the panel; that offer ends the hiding
        public bool PanelStillHidden(IEnumerable<string> activeIds)
        {
            if (panelHidden.Count > 0 && activeIds.Any(id => !panelHidden.Contains(id))) panelHidden.Clear();
            return panelHidden.Count > 0;
        }
        public string lastCheckUtc = "";
        public bool lastCheckOk;
        public string offersJson = "";   // last good answer from Epic: shown when offline

        static string FilePath { get { return Path.Combine(Settings.Dir, "state.json"); } }
        static readonly JavaScriptSerializer Js = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };

        public static State Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var s = Js.Deserialize<State>(File.ReadAllText(FilePath));
                    if (s != null)
                    {
                        if (s.accounts == null) s.accounts = new List<Account>();
                        s.accounts.RemoveAll(a => a == null || !Account_IdOk(a.id));
                        if (s.claims == null) s.claims = new Dictionary<string, Dictionary<string, string>>();
                        if (s.notified == null) s.notified = new List<string>();
                        if (s.reminded == null) s.reminded = new List<string>();
                        if (s.history == null) s.history = new List<HistItem>();
                        if (s.panelHidden == null) s.panelHidden = new List<string>();
                        s.history.RemoveAll(h => h == null || h.id == null || h.title == null);
                        return s;
                    }
                }
            }
            catch (Exception e) { Log.Write("state.json unreadable, starting fresh: " + e.GetType().Name); }
            return new State();
        }

        public static bool Account_IdOk(string id) { return id != null && id.Length == 12 && id.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')); }

        public void Save()
        {
            Directory.CreateDirectory(Settings.Dir);
            // keep marks only for the last 200 offers: the file stays small
            if (claims.Count > 200) foreach (var k in claims.Keys.Take(claims.Count - 200).ToList()) claims.Remove(k);
            if (notified.Count > 200) notified.RemoveRange(0, notified.Count - 200);
            if (reminded.Count > 200) reminded.RemoveRange(0, reminded.Count - 200);
            if (history.Count > 60) history.RemoveRange(0, history.Count - 60);
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, Js.Serialize(this));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
        }

        public string Status(string offerId, string accId)
        {
            Dictionary<string, string> m;
            string v;
            return claims.TryGetValue(offerId, out m) && m.TryGetValue(accId, out v) ? v : "";
        }

        public void SetStatus(string offerId, string accId, string v)
        {
            Dictionary<string, string> m;
            if (!claims.TryGetValue(offerId, out m)) claims[offerId] = m = new Dictionary<string, string>();
            m[accId] = v;
        }

        public bool Received(string offerId, string accId) { var s = Status(offerId, accId); return s == "got" || s == "manual"; }

        public IEnumerable<Account> Active { get { return accounts.Where(a => a.on); } }
        public int ReceivedCount(string offerId) { return Active.Count(a => Received(offerId, a.id)); }
        public List<Account> Pending(string offerId) { return Active.Where(a => !Received(offerId, a.id)).ToList(); }

        public Account AddAccount(string name)
        {
            var a = new Account { id = Guid.NewGuid().ToString("N").Substring(0, 12), name = name };
            accounts.Add(a);
            return a;
        }
    }

    static class Log
    {
        public static string FilePath { get { return Path.Combine(Settings.Dir, "log.txt"); } }

        public static void Write(string text)
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " | " + text + Environment.NewLine);
                var fi = new FileInfo(FilePath);
                if (fi.Length > 512 * 1024) { var lines = File.ReadAllLines(FilePath); File.WriteAllLines(FilePath, lines.Skip(lines.Length / 2)); }
            }
            catch { }
        }

        // Last N user-facing entries: lines that start with "* " are shown on the home tab
        public static List<KeyValuePair<DateTime, string>> Recent(int n)
        {
            var r = new List<KeyValuePair<DateTime, string>>();
            try
            {
                if (!File.Exists(FilePath)) return r;
                foreach (var line in File.ReadAllLines(FilePath).Reverse())
                {
                    int i = line.IndexOf(" | * ");
                    DateTime t;
                    if (i > 0 && DateTime.TryParseExact(line.Substring(0, i), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out t))
                        r.Add(new KeyValuePair<DateTime, string>(t, line.Substring(i + 5)));
                    if (r.Count >= n) break;
                }
            }
            catch { }
            return r;
        }

        public static void Event(string text) { Write("* " + text); }
    }
}
