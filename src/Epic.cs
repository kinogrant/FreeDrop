// Epic's public giveaway list (no sign-in): the same endpoint the qame.ru sidebar uses (qh_epic()).
// Everything from the network is treated as untrusted: ids, slugs, dates and image hosts are validated.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace FreeDrop
{
    class Offer
    {
        public string Id, Ns, Title, Slug, ImageWide, ImageTall;
        public bool Dlc, Mystery;            // Mystery: holiday placeholder, its ids are not the real product
        public DateTime StartUtc, EndUtc;
        public bool PriceAboveZero;          // an active "free" offer that Epic prices above 0: warn, never mark received

        public bool ActiveAt(DateTime nowUtc) { return StartUtc <= nowUtc && nowUtc < EndUtc; }

        // Real offers open straight on checkout; placeholders and offers without ids open the game page
        public string ClaimUrl
        {
            get
            {
                if (!Mystery) return "https://www.epicgames.com/store/purchase?offers=1-" + Ns + "-" + Id;
                return PageUrl;
            }
        }
        public bool OpensCheckout { get { return !Mystery; } }
        public string PageUrl { get { return Slug != null ? "https://store.epicgames.com/p/" + Slug : "https://store.epicgames.com/free-games"; } }
    }

    class FetchResult { public bool Ok; public string Json; public List<Offer> Offers = new List<Offer>(); }

    static class Epic
    {
        static readonly Regex Hex32 = new Regex("^[0-9a-f]{32}$");
        static readonly Regex SlugRx = new Regex("^[a-z0-9][a-z0-9-]{0,119}$");

        public static string Country
        {
            get
            {
                try { string c = RegionInfo.CurrentRegion.TwoLetterISORegionName.ToUpperInvariant(); return Regex.IsMatch(c, "^[A-Z]{2}$") ? c : "US"; }
                catch { return "US"; }
            }
        }

        public static FetchResult Fetch()
        {
            var r = new FetchResult();
            try
            {
                string c = Country;
                string url = "https://store-site-backend-static-ipv4.ak.epicgames.com/freeGamesPromotions?locale=" + (L.Lang == "ru" ? "ru" : "en-US") + "&country=" + c + "&allowCountries=" + c;
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "FreeDrop/" + Program.Version; req.Timeout = 15000; req.ReadWriteTimeout = 15000; req.AllowAutoRedirect = false;
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    if (resp.StatusCode != HttpStatusCode.OK) return r;
                    using (var s = resp.GetResponseStream()) r.Json = ReadLimited(s, 5 * 1024 * 1024);
                }
                r.Offers = Parse(r.Json);
                r.Ok = true;
            }
            catch (Exception e) { Log.Write("fetch failed: " + e.GetType().Name + " " + e.Message); }
            return r;
        }

        static string ReadLimited(Stream s, int max)
        {
            using (var ms = new MemoryStream())
            {
                var buf = new byte[16384]; int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0) { ms.Write(buf, 0, n); if (ms.Length > max) throw new IOException("response too large"); }
                return System.Text.Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        // Free offers (discount price 0 during a promotion) that are active now or start later
        public static List<Offer> Parse(string json)
        {
            var list = new List<Offer>();
            var root = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 }.DeserializeObject(json) as Dictionary<string, object>;
            var els = Get(root, "data", "Catalog", "searchStore", "elements") as object[];
            if (els == null) throw new FormatException("no elements");
            foreach (var o in els.OfType<Dictionary<string, object>>())
            {
                var promos = Get(o, "promotions") as Dictionary<string, object>;
                if (promos == null) continue;
                foreach (var key in new[] { "promotionalOffers", "upcomingPromotionalOffers" })
                    foreach (var grp in (Get(promos, key) as object[] ?? new object[0]).OfType<Dictionary<string, object>>())
                        foreach (var p in (Get(grp, "promotionalOffers") as object[] ?? new object[0]).OfType<Dictionary<string, object>>())
                        {
                            if (Convert.ToInt32(Get(p, "discountSetting", "discountPercentage") ?? -1) != 0) continue; // 0 % of the price = free
                            DateTime st, en;
                            if (!Utc(Get(p, "startDate"), out st) || !Utc(Get(p, "endDate"), out en) || en <= st) continue;
                            var of = Build(o, st, en);
                            if (of != null && !list.Any(x => x.Id == of.Id && x.StartUtc == of.StartUtc)) list.Add(of);
                        }
            }
            return list.OrderBy(x => x.StartUtc).ToList();
        }

        static Offer Build(Dictionary<string, object> o, DateTime st, DateTime en)
        {
            string id = (Get(o, "id") as string ?? "").ToLowerInvariant(), ns = (Get(o, "namespace") as string ?? "").ToLowerInvariant();
            string title = (Get(o, "title") as string ?? "").Trim();
            if (!Hex32.IsMatch(id) || !Hex32.IsMatch(ns) || title.Length == 0) return null;
            if (title.Length > 120) title = title.Substring(0, 120);
            string type = Get(o, "offerType") as string ?? "";
            var of = new Offer
            {
                Id = id, Ns = ns, Title = title, StartUtc = st, EndUtc = en,
                Mystery = Get(o, "isCodeRedemptionOnly") as bool? == true,
                Dlc = type == "DLC" || type == "ADD_ON",
            };
            foreach (var cand in new[] { Get(o, "productSlug"), First(Get(o, "catalogNs", "mappings"), "pageSlug"), First(Get(o, "offerMappings"), "pageSlug") })
            {
                string s = (cand as string ?? "").Trim().ToLowerInvariant();
                if (SlugRx.IsMatch(s)) { of.Slug = s; break; }
            }
            foreach (var ki in (Get(o, "keyImages") as object[] ?? new object[0]).OfType<Dictionary<string, object>>())
            {
                string t = Get(ki, "type") as string, u = Get(ki, "url") as string;
                if (!SafeImage(u)) continue;
                if (of.ImageWide == null && (t == "OfferImageWide" || t == "DieselStoreFrontWide")) of.ImageWide = u;
                if (of.ImageTall == null && t == "OfferImageTall") of.ImageTall = u;
            }
            if (of.ImageWide == null) of.ImageWide = of.ImageTall;
            var price = Get(o, "price", "totalPrice", "discountPrice");
            of.PriceAboveZero = price != null && Convert.ToInt64(price) > 0 && st <= DateTime.UtcNow;
            return of;
        }

        public static bool SafeImage(string u)
        {
            Uri uri;
            return u != null && Uri.TryCreate(u, UriKind.Absolute, out uri) && uri.Scheme == "https" && uri.Host.EndsWith(".epicgames.com", StringComparison.OrdinalIgnoreCase);
        }

        static object First(object arr, string key)
        {
            var a = arr as object[];
            return a != null && a.Length > 0 ? Get(a[0] as Dictionary<string, object>, key) : null;
        }

        static object Get(Dictionary<string, object> d, params string[] path)
        {
            object cur = d;
            foreach (var k in path)
            {
                var m = cur as Dictionary<string, object>;
                if (m == null || !m.TryGetValue(k, out cur)) return null;
            }
            return cur;
        }

        static bool Utc(object v, out DateTime t)
        {
            return DateTime.TryParse(v as string ?? "", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t)
                && t.Year > 2000 && t.Year < 2100;
        }

        // Pages FreeDrop's browser window may open at the top level: Epic itself and the sign-in providers Epic offers
        // Google signs in through accounts.youtube.com (shared session), Apple through idmsa.apple.com
        static readonly string[] Hosts = { "epicgames.com", "unrealengine.com", "accounts.google.com", "accounts.youtube.com", "appleid.apple.com", "idmsa.apple.com",
            "login.live.com", "account.live.com", "login.microsoftonline.com", "login.xbox.com", "facebook.com", "steamcommunity.com", "steampowered.com",
            "my.account.sony.com", "ca.account.sony.com", "accounts.nintendo.com", "id.twitch.tv", "lego.com" };

        static readonly Regex GoogleCc = new Regex(@"^accounts\.google\.(com|[a-z]{2}|com\.[a-z]{2}|co\.[a-z]{2})$", RegexOptions.IgnoreCase);

        public static bool AllowedTop(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            if (u.Scheme == "about") return true;
            if (u.Scheme != "https") return false;
            if (GoogleCc.IsMatch(u.Host)) return true; // Google sets its session on the country domain too: accounts.google.com.ua, .de, .co.uk
            return Hosts.Any(h => u.Host.Equals(h, StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith("." + h, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsLoginPage(string url) { return url != null && Regex.IsMatch(url, @"^https://(www\.)?epicgames\.com/id/", RegexOptions.IgnoreCase); }

        // Epic shows its own thank-you page after an order; we only look at the address and the page title, never inside the page
        public static bool LooksLikeThanks(string url, string title)
        {
            string s = ((url ?? "") + " " + (title ?? "")).ToLowerInvariant();
            return s.Contains("thank") || s.Contains("order-confirmation") || s.Contains("purchase/success") || s.Contains("спасибо") || s.Contains("дякуємо");
        }
    }

    // Covers downloaded once, only from Epic's own CDN hosts, max 4 MB each
    static class Covers
    {
        static readonly string Dir = Path.Combine(Settings.Dir, "cache");
        static readonly Dictionary<string, System.Drawing.Image> Mem = new Dictionary<string, System.Drawing.Image>();

        public static string PathFor(string url)
        {
            using (var h = System.Security.Cryptography.SHA1.Create())
                return Path.Combine(Dir, BitConverter.ToString(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(url))).Replace("-", "").ToLowerInvariant() + ".img");
        }

        // Background thread only
        public static string Download(string url)
        {
            if (!Epic.SafeImage(url)) return null;
            string p = PathFor(url);
            if (File.Exists(p)) return p;
            try
            {
                Directory.CreateDirectory(Dir);
                // resized by Epic's CDN to keep the cache small
                var req = (HttpWebRequest)WebRequest.Create(url + (url.Contains("?") ? "&" : "?") + "h=360&quality=medium&resize=1");
                req.UserAgent = "FreeDrop/" + Program.Version; req.Timeout = 15000;
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    if (!(resp.ContentType ?? "").StartsWith("image/")) return null;
                    using (var s = resp.GetResponseStream()) using (var ms = new MemoryStream())
                    {
                        var buf = new byte[16384]; int n;
                        while ((n = s.Read(buf, 0, buf.Length)) > 0) { ms.Write(buf, 0, n); if (ms.Length > 4 * 1024 * 1024) return null; }
                        using (var img = System.Drawing.Image.FromStream(new MemoryStream(ms.ToArray()))) { } // must be a real picture
                        File.WriteAllBytes(p, ms.ToArray());
                    }
                }
                return p;
            }
            catch (Exception e) { Log.Write("cover failed: " + e.GetType().Name); return null; }
        }

        // UI thread: cached picture or null (not downloaded yet)
        public static System.Drawing.Image Get(string url)
        {
            if (url == null) return null;
            System.Drawing.Image img;
            if (Mem.TryGetValue(url, out img)) return img;
            string p = PathFor(url);
            if (!File.Exists(p)) return null;
            try { using (var fs = File.OpenRead(p)) img = new System.Drawing.Bitmap(System.Drawing.Image.FromStream(fs)); }
            catch { return null; }
            Mem[url] = img;
            return img;
        }
    }
}
