// FreeDrop.exe --selftest <fixture.json>: checks parsing, validation and safety rules without network or UI.
// Writes selftest.txt into %LOCALAPPDATA%\FreeDrop and exits with the number of failures.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FreeDrop
{
    static class Tests
    {
        static readonly List<string> log = new List<string>();
        static int fails;

        static void Ok(bool cond, string name) { log.Add((cond ? "ok   " : "FAIL ") + name); if (!cond) fails++; }

        const string Id1 = "0123456789abcdef0123456789abcdef", Ns1 = "fedcba9876543210fedcba9876543210";

        static string El(string id, string type, int pct, string start, string end, string img, string slug = "some-game", bool mystery = false, int price = 0)
        {
            return "{\"title\":\"Game " + id.Substring(0, 4) + "\",\"id\":\"" + id + "\",\"namespace\":\"" + Ns1 + "\",\"offerType\":\"" + type + "\"," +
                "\"isCodeRedemptionOnly\":" + (mystery ? "true" : "false") + ",\"productSlug\":\"" + slug + "\"," +
                "\"keyImages\":[{\"type\":\"OfferImageWide\",\"url\":\"" + img + "\"}],\"price\":{\"totalPrice\":{\"discountPrice\":" + price + "}}," +
                "\"promotions\":{\"promotionalOffers\":[{\"promotionalOffers\":[{\"startDate\":\"" + start + "\",\"endDate\":\"" + end + "\",\"discountSetting\":{\"discountPercentage\":" + pct + "}}]}],\"upcomingPromotionalOffers\":[]}}";
        }

        public static int Run(string fixture)
        {
            L.Lang = "ru";
            try
            {
                // 1. real answer saved on 2026-12-20 (holiday mystery games)
                if (fixture != null && File.Exists(fixture))
                {
                    var offers = Epic.Parse(File.ReadAllText(fixture));
                    var t = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
                    Ok(offers.Count == 2, "fixture: 2 free offers");
                    var act = offers.Where(o => o.ActiveAt(t)).ToList();
                    Ok(act.Count == 1 && act[0].Title == "1000xRESIST", "fixture: 1000xRESIST is active at 12:00 UTC");
                    Ok(act.Count == 1 && act[0].Mystery, "fixture: holiday offer is a placeholder");
                    Ok(act.Count == 1 && act[0].ClaimUrl == "https://store.epicgames.com/p/1000xresist-fd0537", "fixture: placeholder opens the game page, not checkout");
                    Ok(act.Count == 1 && act[0].EndUtc == new DateTime(2026, 12, 20, 16, 0, 0, DateTimeKind.Utc), "fixture: end 16:00 UTC");
                    var up = offers.Where(o => o.StartUtc > t).ToList();
                    Ok(up.Count == 1 && up[0].Slug == null && up[0].PageUrl == "https://store.epicgames.com/free-games", "fixture: unrevealed game -> free-games page");
                    Ok(act.Count == 1 && act[0].ImageWide != null && act[0].ImageWide.StartsWith("https://cdn1.epicgames.com/"), "fixture: wide cover from Epic CDN");
                }
                else Ok(false, "fixture file missing: " + fixture);

                // 2. synthetic: validation of untrusted data
                string s = "2026-12-18T16:00:00.000Z", e = "2026-12-25T16:00:00.000Z";
                string json = "{\"data\":{\"Catalog\":{\"searchStore\":{\"elements\":[" + string.Join(",", new[]
                {
                    El(Id1, "BASE_GAME", 0, s, e, "https://cdn1.epicgames.com/a.jpg"),
                    El("1111111111111111111111111111111x", "BASE_GAME", 0, s, e, "https://cdn1.epicgames.com/b.jpg"),   // bad id
                    El("22222222222222222222222222222222", "BASE_GAME", 50, s, e, "https://cdn1.epicgames.com/c.jpg"),  // half price, not free
                    El("33333333333333333333333333333333", "DLC", 0, s, e, "https://evil.example.com/x.jpg", "Bad Slug/../x"),
                    El("44444444444444444444444444444444", "BASE_GAME", 0, e, s, "https://cdn1.epicgames.com/d.jpg"),   // end before start
                }) + "]}}}}";
                var list = Epic.Parse(json);
                Ok(list.Count == 2, "synthetic: only valid free offers kept (got " + list.Count + ")");
                var g = list.FirstOrDefault(o => o.Id == Id1);
                Ok(g != null && g.ClaimUrl == "https://www.epicgames.com/store/purchase?offers=1-" + Ns1 + "-" + Id1, "synthetic: checkout link format");
                var d = list.FirstOrDefault(o => o.Id.StartsWith("3333"));
                Ok(d != null && d.Dlc, "synthetic: DLC detected");
                Ok(d != null && d.ImageWide == null, "synthetic: image from a foreign host rejected");
                Ok(d != null && d.Slug == null, "synthetic: bad slug rejected");
                bool threw = false; try { Epic.Parse("{\"data\":{}}"); } catch (FormatException) { threw = true; }
                Ok(threw, "synthetic: broken answer is an error, not 'no giveaways'");

                // 3. navigation allow-list
                Ok(Epic.AllowedTop("https://store.epicgames.com/p/x"), "nav: Epic store allowed");
                Ok(Epic.AllowedTop("https://www.epicgames.com/id/login"), "nav: Epic login allowed");
                Ok(!Epic.AllowedTop("http://store.epicgames.com/"), "nav: http blocked");
                Ok(Epic.AllowedTop("https://accounts.youtube.com/accounts/SetSID") && Epic.AllowedTop("https://accounts.google.com/v3/signin/challenge/dp"), "nav: Google sign-in hops allowed");
                Ok(Epic.AllowedTop("https://accounts.google.com.ua/x") && Epic.AllowedTop("https://accounts.google.de/") && !Epic.AllowedTop("https://accounts.google.com.ua.evil.example/") && !Epic.AllowedTop("https://www.google.com.ua/"), "nav: Google country sign-in domains only");
                Ok(!Epic.AllowedTop("https://epicgames.com.evil.example/"), "nav: look-alike host blocked");
                Ok(!Epic.AllowedTop("https://example.com/"), "nav: other sites blocked");
                Ok(Epic.IsLoginPage("https://www.epicgames.com/id/login?x=1") && !Epic.IsLoginPage("https://store.epicgames.com/"), "nav: login page detection");

                // 4. thank-you detection uses only address and title
                Ok(Epic.LooksLikeThanks("https://store.epicgames.com/purchase", "Thank you for buying"), "thanks: title");
                Ok(!Epic.LooksLikeThanks("https://store.epicgames.com/purchase", "Checkout"), "thanks: checkout is not thanks");

                // 5. updates: an unsigned or tampered manifest is refused
                Ok(!Updater.Verify("{\"version\":\"9.9.9\"}", Convert.ToBase64String(new byte[384])), "update: fake signature refused");
                Ok(!Updater.Verify("{}", "not base64"), "update: garbage signature refused");

                // 6. state
                var st = new State();
                var a1 = st.AddAccount("A"); var a2 = st.AddAccount("B");
                st.SetStatus(Id1, a1.id, "got");
                Ok(st.Received(Id1, a1.id) && !st.Received(Id1, a2.id), "state: received per account");
                Ok(st.Pending(Id1).Count == 1 && st.Pending(Id1)[0] == a2, "state: pending list");
                a2.on = false;
                Ok(st.Pending(Id1).Count == 0 && st.ReceivedCount(Id1) == 1, "state: paused account is not counted");
                Ok(State.Account_IdOk(a1.id) && !State.Account_IdOk("../../x"), "state: account id format");

                // the side panel's "hide until a new giveaway" in the "always" mode
                Ok(!st.PanelStillHidden(new[] { "a" }), "panel: shown until hidden");
                st.HidePanel(new[] { "a" });
                Ok(st.PanelStillHidden(new[] { "a" }) && st.PanelStillHidden(new string[0]), "panel: stays hidden for the same offer and after it ends");
                Ok(!st.PanelStillHidden(new[] { "a", "b" }) && !st.PanelStillHidden(new string[0]), "panel: a new offer ends the hiding");
                st.HidePanel(new string[0]);
                Ok(st.PanelStillHidden(new string[0]) && !st.PanelStillHidden(new[] { "b" }), "panel: hidden with no offers, back with the first one");

                // update from 1.1.0: an old mark is dropped once in "always", kept in "when there is something to claim"
                var u1 = new State(); u1.HidePanel(new[] { "a" });
                Ok(u1.DropOldHide(true) && !u1.PanelStillHidden(new[] { "a" }), "panel: old mark dropped in always");
                u1.HidePanel(new[] { "a" });
                Ok(!u1.DropOldHide(true) && u1.PanelStillHidden(new[] { "a" }), "panel: a new mark survives the next start");
                var u2 = new State(); u2.HidePanel(new[] { "a" });
                Ok(u2.DropOldHide(false) && u2.panelHidden.Contains("a"), "panel: old mark kept in the default mode");

                // 7. time text
                Ok(L.Span(TimeSpan.FromMinutes(98)) == "1 ч 38 мин", "text: 1 h 38 min");
                Ok(L.Span(TimeSpan.FromHours(27)) == "1 дн 3 ч", "text: 1 d 3 h");
            }
            catch (Exception ex) { Ok(false, "exception: " + ex); }
            log.Add(fails == 0 ? "ALL OK" : fails + " FAILED");
            Directory.CreateDirectory(Settings.Dir);
            File.WriteAllLines(Path.Combine(Settings.Dir, "selftest.txt"), log);
            return fails;
        }
    }
}
