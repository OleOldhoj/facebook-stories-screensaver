using System;
using Microsoft.Win32;

namespace FacebookStories
{
    class Settings
    {
        const string KeyPath = @"Software\FacebookStoriesScreensaver";

        public string Token = "";
        /// <summary>Page IDs or usernames, comma/newline separated. "me" = your own posts.</summary>
        public string Sources = "";
        public int SecondsPerStory = 12;
        public int RefreshMinutes = 15;
        public bool ShowClock = true;
        public string Email = "";
        public string FbName = "";
        /// <summary>Pages from "Log in with Facebook", one per line: id TAB name TAB page token.</summary>
        public string Pages = "";
        public bool SetupSkipped;
        public bool SendLog = true;
        public string Server = "https://groupdash.fullstackpartner.com";

        public static Settings Load()
        {
            var s = new Settings();
            using (var k = Registry.CurrentUser.OpenSubKey(KeyPath))
            {
                if (k == null) return s;
                s.Token = (k.GetValue("Token") as string) ?? "";
                s.Sources = (k.GetValue("Sources") as string) ?? "";
                s.SecondsPerStory = Clamp(k.GetValue("SecondsPerStory"), 4, 120, 12);
                s.RefreshMinutes = Clamp(k.GetValue("RefreshMinutes"), 1, 240, 15);
                s.ShowClock = Clamp(k.GetValue("ShowClock"), 0, 1, 1) == 1;
                s.Email = (k.GetValue("Email") as string) ?? "";
                s.FbName = (k.GetValue("FbName") as string) ?? "";
                s.Pages = (k.GetValue("Pages") as string) ?? "";
                s.SetupSkipped = Clamp(k.GetValue("SetupSkipped"), 0, 1, 0) == 1;
                s.SendLog = Clamp(k.GetValue("SendLog"), 0, 1, 1) == 1;
                if (k.GetValue("Server") is string server && server.StartsWith("https://")) s.Server = server.TrimEnd('/');
            }
            return s;
        }

        public void Save()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(KeyPath))
            {
                k.SetValue("Token", Token ?? "");
                k.SetValue("Sources", Sources ?? "");
                k.SetValue("SecondsPerStory", SecondsPerStory, RegistryValueKind.DWord);
                k.SetValue("RefreshMinutes", RefreshMinutes, RegistryValueKind.DWord);
                k.SetValue("ShowClock", ShowClock ? 1 : 0, RegistryValueKind.DWord);
                k.SetValue("Email", Email ?? "");
                k.SetValue("FbName", FbName ?? "");
                k.SetValue("Pages", Pages ?? "");
                k.SetValue("SetupSkipped", SetupSkipped ? 1 : 0, RegistryValueKind.DWord);
                k.SetValue("SendLog", SendLog ? 1 : 0, RegistryValueKind.DWord);
            }
        }

        /// <summary>Random number that tells computers apart in the log. sendlog.ps1 uses the same one.</summary>
        public static string LogId()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(KeyPath))
            {
                if (k.GetValue("LogId") is string id && id.Length == 32) return id;
                id = Guid.NewGuid().ToString("N");
                k.SetValue("LogId", id);
                return id;
            }
        }

        public string[] SourceList()
        {
            var parts = (Sources ?? "").Split(new[] { ',', ';', '\n', '\r', ' ', '\t' },
                StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                // Accept pasted links like https://www.facebook.com/SomePage/
                string p = parts[i].Trim();
                int fb = p.IndexOf("facebook.com/", StringComparison.OrdinalIgnoreCase);
                if (fb >= 0) p = p.Substring(fb + "facebook.com/".Length);
                p = p.Split('?', '/')[0];
                parts[i] = p;
            }
            return Array.FindAll(parts, p => p.Length > 0);
        }

        public bool HasFeed => Token.Trim().Length > 0 || PageList().Length > 0;

        /// <summary>Asked for e-mail and Facebook yet (or said "not now")?</summary>
        public bool NeedsSetup => !SetupSkipped && (Email.Length == 0 || !HasFeed);

        public (string Id, string Name, string Token)[] PageList()
        {
            var list = new System.Collections.Generic.List<(string, string, string)>();
            foreach (var line in (Pages ?? "").Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var f = line.Split('\t');
                if (f.Length == 3 && f[0].Length > 0 && f[2].Length > 0) list.Add((f[0], f[1], f[2]));
            }
            return list.ToArray();
        }

        public static bool EmailOk(string e) =>
            e != null && e.Length <= 200 && System.Text.RegularExpressions.Regex.IsMatch(e.Trim(), @"^[^@\s<>]+@[^@\s<>]+\.[^@\s<>]+$");

        static int Clamp(object v, int min, int max, int def)
        {
            if (v is int i) return Math.Max(min, Math.Min(max, i));
            return def;
        }
    }
}
