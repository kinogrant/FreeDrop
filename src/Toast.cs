// Native Windows notifications (toasts) from a plain exe: a Start menu shortcut carries our AppUserModelID,
// buttons open freedrop: links (registered for the current user) that the running copy receives.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using Microsoft.Win32;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace FreeDrop
{
    static class Toast
    {
        public const string Aumid = "kinogrant.FreeDrop";

        [DllImport("shell32.dll")] static extern int SetCurrentProcessExplicitAppUserModelID([MarshalAs(UnmanagedType.LPWStr)] string id);
        public static void InitProcess() { try { SetCurrentProcessExplicitAppUserModelID(Aumid); } catch { } }

        public static bool Enabled
        {
            get
            {
                try { return ToastNotificationManager.CreateToastNotifier(Aumid).Setting == NotificationSetting.Enabled; }
                catch { return false; }
            }
        }

        // false = Windows refused (no shortcut, notifications off): the caller falls back to the tray balloon
        public static bool Show(string title, string line1, string line2, string imagePath, string offerId)
        {
            try
            {
                string img = imagePath != null && File.Exists(imagePath)
                    ? "<image placement=\"appLogoOverride\" src=\"" + E(new Uri(imagePath).AbsoluteUri) + "\"/>" : "";
                string xml =
                    "<toast launch=\"freedrop:open?o=" + offerId + "\" activationType=\"protocol\">" +
                    "<visual><binding template=\"ToastGeneric\">" +
                    "<text>" + E(title) + "</text><text>" + E(line1) + "</text>" + (line2 != null ? "<text>" + E(line2) + "</text>" : "") + img +
                    "</binding></visual><actions>" +
                    "<action content=\"" + E(L.S("toast_open")) + "\" activationType=\"protocol\" arguments=\"freedrop:open?o=" + offerId + "\"/>" +
                    "<action content=\"" + E(L.S("toast_later")) + "\" activationType=\"protocol\" arguments=\"freedrop:later?o=" + offerId + "\"/>" +
                    "</actions></toast>";
                var doc = new XmlDocument();
                doc.LoadXml(xml);
                var n = new ToastNotification(doc) { Tag = offerId.Substring(0, 16), Group = "offers" };
                var notifier = ToastNotificationManager.CreateToastNotifier(Aumid);
                if (notifier.Setting != NotificationSetting.Enabled) { Log.Write("toast refused by Windows: " + notifier.Setting); return false; }
                notifier.Show(n);
                return true;
            }
            catch (Exception e) { Log.Write("toast failed: " + e.GetType().Name + " 0x" + e.HResult.ToString("X8") + " " + e.Message); return false; }
        }

        static string E(string s) { return SecurityElement.Escape(s ?? ""); }

        // freedrop: links for toast buttons; only "open" and "later" with a 32-hex offer id are ever accepted
        public static void RegisterProtocol(string exe)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\freedrop"))
            {
                k.SetValue("", "URL:FreeDrop");
                k.SetValue("URL Protocol", "");
                using (var ic = k.CreateSubKey("DefaultIcon")) ic.SetValue("", "\"" + exe + "\",0");
                using (var c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\" \"%1\"");
            }
        }

        public static void UnregisterProtocol() { try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\freedrop", false); } catch { } }

        // ---- Start menu shortcut with System.AppUserModel.ID (required for toasts from a non-Store app) ----
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class CShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder f, int c, IntPtr fd, uint fl);
            void GetIDList(out IntPtr p); void SetIDList(IntPtr p);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int c);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int c);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int c);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetHotkey(out short h); void SetHotkey(short h);
            void GetShowCmd(out int c); void SetShowCmd(int c);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int c, out int i);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint r);
            void Resolve(IntPtr h, uint f);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
        interface IPropertyStore
        {
            void GetCount(out uint c); void GetAt(uint i, out PropertyKey k);
            void GetValue(ref PropertyKey k, out PropVariant v);
            void SetValue(ref PropertyKey k, ref PropVariant v);
            void Commit();
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct PropertyKey { public Guid fmtid; public uint pid; }

        [StructLayout(LayoutKind.Explicit)]
        struct PropVariant { [FieldOffset(0)] public ushort vt; [FieldOffset(8)] public IntPtr p; }

        public static void CreateShortcut(string lnk, string exe)
        {
            var link = (IShellLinkW)new CShellLink();
            link.SetPath(exe);
            link.SetWorkingDirectory(Path.GetDirectoryName(exe));
            link.SetIconLocation(exe, 0);
            link.SetDescription("FreeDrop");
            var store = (IPropertyStore)link;
            var key = new PropertyKey { fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 }; // System.AppUserModel.ID
            var v = new PropVariant { vt = 31, p = Marshal.StringToCoTaskMemUni(Aumid) };                   // VT_LPWSTR
            try { store.SetValue(ref key, ref v); store.Commit(); }
            finally { Marshal.FreeCoTaskMem(v.p); }
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)link).Save(lnk, true);
        }
    }
}
