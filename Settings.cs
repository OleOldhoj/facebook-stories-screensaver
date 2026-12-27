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

        public bool HasFeed => Token.Trim().Length > 0;

        static int Clamp(object v, int min, int max, int def)
        {
            if (v is int i) return Math.Max(min, Math.Min(max, i));
            return def;
        }
    }
}
