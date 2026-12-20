// Updates from GitHub Releases, verified before anything runs:
// update.json is signed with the author's key (RSA-SHA256, public key built into the exe),
// then FreeDrop.exe must match the signed SHA-256 and size, and the version must be newer (no downgrade).
// Swapping the exe and a checksum in a release is not enough: the signature would not match.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace FreeDrop
{
    class UpdateInfo { public string Version, ExeUrl, Sha256; public long Size; }

    static class Updater
    {
        public const string Repo = "kinogrant/FreeDrop";
        static string Prefix { get { return "https://github.com/" + Repo + "/releases/download/"; } }

        static string Get(string url, int max)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "FreeDrop/" + Program.Version; req.Accept = "application/vnd.github+json"; req.Timeout = 15000;
            using (var resp = req.GetResponse()) using (var s = resp.GetResponseStream()) using (var ms = new MemoryStream())
            {
                var buf = new byte[16384]; int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0) { ms.Write(buf, 0, n); if (ms.Length > max) throw new IOException("too large"); }
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        static string Asset(string json, string name)
        {
            return Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"(" + Regex.Escape(Prefix) + "[^\"/]+/" + Regex.Escape(name) + ")\"").Groups[1].Value;
        }

        // null = offline, no release, or nothing verifiable. Throws InvalidDataException when a release fails the signature.
        public static UpdateInfo Latest()
        {
            string json;
            try { json = Get("https://api.github.com/repos/" + Repo + "/releases/latest", 1024 * 1024); }
            catch { return null; }
            string man = Asset(json, "update.json"), sig = Asset(json, "update.json.sig"), exe = Asset(json, "FreeDrop.exe");
            if (man.Length == 0 || sig.Length == 0 || exe.Length == 0) return null;
            string manText = Get(man, 64 * 1024), sigText = Get(sig, 8 * 1024).Trim();
            if (!Verify(manText, sigText)) throw new InvalidDataException("bad signature");
            var m = new JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string, object>>(manText);
            var u = new UpdateInfo
            {
                Version = Convert.ToString(m["version"]), Sha256 = Convert.ToString(m["sha256"]).ToLowerInvariant(),
                Size = Convert.ToInt64(m["size"]), ExeUrl = exe
            };
            if (!Regex.IsMatch(u.Sha256, "^[0-9a-f]{64}$") || u.Size <= 0) throw new InvalidDataException("bad manifest");
            return u;
        }

        public static bool Verify(string manifest, string sigBase64)
        {
            try
            {
                using (var rsa = new RSACryptoServiceProvider())
                {
                    rsa.PersistKeyInCsp = false;
                    rsa.FromXmlString(UpdateKey.PublicXml);
                    return rsa.VerifyData(Encoding.UTF8.GetBytes(manifest), CryptoConfig.MapNameToOID("SHA256"), Convert.FromBase64String(sigBase64));
                }
            }
            catch { return false; }
        }

        public static bool IsNewer(string v)
        {
            Version a, b;
            return Version.TryParse(v, out a) && Version.TryParse(Program.Version, out b) && a > b;
        }

        // Download into the app's own folder, check size + signed SHA-256, then run it with --update
        public static void DownloadAndInstall(UpdateInfo u)
        {
            if (!IsNewer(u.Version)) throw new InvalidDataException("not newer");
            string dir = Path.Combine(Settings.Dir, "update");
            Directory.CreateDirectory(dir);
            string tmp = Path.Combine(dir, "FreeDrop-" + Guid.NewGuid().ToString("N") + ".exe");
            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "FreeDrop/" + Program.Version);
                wc.DownloadFile(u.ExeUrl, tmp);
            }
            string actual;
            using (var f = new FileStream(tmp, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var h = SHA256.Create())
                actual = BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
            if (new FileInfo(tmp).Length != u.Size || actual != u.Sha256) { File.Delete(tmp); throw new InvalidDataException("checksum mismatch"); }
            Process.Start(tmp, "--update");
        }
    }
}
