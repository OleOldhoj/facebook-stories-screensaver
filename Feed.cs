using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace FacebookStories
{
    class Story
    {
        public string Id = "";
        public string Source = "";
        public string Text = "";
        public string ImageUrl = "";
        public string ImageFile = "";   // local cached copy
        public long Created;            // unix seconds
        public string Link = "";
        public bool Demo;

        public DateTime CreatedLocal() => DateTimeOffset.FromUnixTimeSeconds(Created).LocalDateTime;
    }

    static class FeedClient
    {
        public const int MaxStories = 40;

        public static string CacheDir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "FacebookStoriesScreensaver");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        static string CacheFile => Path.Combine(CacheDir, "stories.json");

        /// <summary>Fetch newest posts from every source, newest first. Returns per-source errors in <paramref name="errors"/>.</summary>
        public static List<Story> Fetch(Settings s, out List<string> errors)
        {
            errors = new List<string>();
            var all = new List<Story>();
            // Pages from "Log in with Facebook", each read with its own Page token
            var pages = s.PageList();
            foreach (var p in pages)
            {
                try { all.AddRange(FetchSource(p.Id, p.Token)); }
                catch (Exception ex) { errors.Add(p.Name + ": " + ex.Message); }
            }

            // Extra Pages typed in by hand, read with the user (or pasted) token
            string token = s.Token.Trim();
            var sources = s.SourceList();
            if (sources.Length == 0 && pages.Length == 0) sources = new[] { "me" };   // a Page token's "me" is the Page itself
            if (token.Length > 0)
                foreach (var src in sources)
                {
                    try { all.AddRange(FetchSource(src, token)); }
                    catch (Exception ex) { errors.Add(src + ": " + ex.Message); }
                }

            var list = all
                .GroupBy(x => x.Id).Select(g => g.First())
                .Where(x => x.Text.Length > 0 || x.ImageUrl.Length > 0)
                .OrderByDescending(x => x.Created)
                .Take(MaxStories)
                .ToList();

            foreach (var e in errors) Log.Write("ERROR reading posts from " + e);
            Log.Write("Fetched " + list.Count + " posts, " + errors.Count + " source(s) failed");
            foreach (var st in list) DownloadImage(st);
            if (list.Count > 0) SaveCache(list);
            return list;
        }

        static IEnumerable<Story> FetchSource(string src, string token)
        {
            string url = "https://graph.facebook.com/" + Uri.EscapeDataString(src) +
                         "/posts?fields=id,message,story,full_picture,created_time,permalink_url,from" +
                         "&limit=12&access_token=" + Uri.EscapeDataString(token);
            var json = Get(url);
            var root = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json);
            if (!root.TryGetValue("data", out var dataObj) || !(dataObj is object[] data)) yield break;

            foreach (var o in data.OfType<Dictionary<string, object>>())
            {
                string from = src;
                if (o.TryGetValue("from", out var f) && f is Dictionary<string, object> fd && fd.TryGetValue("name", out var n))
                    from = Convert.ToString(n);
                string text = Str(o, "message");
                if (text.Length == 0) text = Str(o, "story");
                yield return new Story
                {
                    Id = Str(o, "id"),
                    Source = from,
                    Text = text.Trim(),
                    ImageUrl = Str(o, "full_picture"),
                    Created = Time(o, "created_time"),
                    Link = Str(o, "permalink_url"),
                };
            }
        }

        static string Str(Dictionary<string, object> o, string k) =>
            o.TryGetValue(k, out var v) && v != null ? Convert.ToString(v) : "";

        /// <summary>Facebook's "2026-12-27T07:12:24+0000" as unix seconds, 0 when missing.</summary>
        public static long Time(Dictionary<string, object> o, string k) =>
            DateTimeOffset.TryParseExact(Str(o, k), "yyyy-MM-dd'T'HH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var t) ? t.ToUnixTimeSeconds() : 0;

        public static string Get(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = 20000;
            req.UserAgent = "FacebookStoriesScreensaver/1.0";
            try
            {
                using (var resp = req.GetResponse())
                using (var r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    return r.ReadToEnd();
            }
            catch (WebException ex) when (ex.Response != null)
            {
                // Graph API puts the useful reason in the JSON body
                string body;
                using (var r = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8)) body = r.ReadToEnd();
                try
                {
                    var root = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(body);
                    var err = (Dictionary<string, object>)root["error"];
                    throw new Exception(Convert.ToString(err["message"]));
                }
                catch (KeyNotFoundException) { throw new Exception(ex.Message); }
                catch (InvalidCastException) { throw new Exception(ex.Message); }
                catch (ArgumentException) { throw new Exception(ex.Message); }
            }
        }

        static void DownloadImage(Story st)
        {
            if (st.ImageUrl.Length == 0) return;
            string file = Path.Combine(CacheDir, "img_" + Hash(st.Id + st.ImageUrl) + ".jpg");
            st.ImageFile = file;
            if (File.Exists(file)) return;
            try
            {
                using (var wc = new WebClient())
                {
                    wc.Headers[HttpRequestHeader.UserAgent] = "FacebookStoriesScreensaver/1.0";
                    wc.DownloadFile(st.ImageUrl, file + ".part");
                }
                if (File.Exists(file)) File.Delete(file);
                File.Move(file + ".part", file);
            }
            catch (Exception ex) { st.ImageFile = ""; Log.Write("ERROR downloading a picture from " + st.Source + ": " + ex.Message); }
        }

        static string Hash(string s)
        {
            using (var sha = SHA1.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(s)).Take(10).Select(b => b.ToString("x2")));
        }

        static void SaveCache(List<Story> list)
        {
            try
            {
                File.WriteAllText(CacheFile, new JavaScriptSerializer().Serialize(list), Encoding.UTF8);
                // Drop images no story points at any more
                var keep = new HashSet<string>(list.Select(x => x.ImageFile), StringComparer.OrdinalIgnoreCase);
                foreach (var f in Directory.GetFiles(CacheDir, "img_*.jpg"))
                    if (!keep.Contains(f)) try { File.Delete(f); } catch { }
            }
            catch { }
        }

        public static List<Story> LoadCache()
        {
            try
            {
                if (!File.Exists(CacheFile)) return new List<Story>();
                var list = new JavaScriptSerializer().Deserialize<List<Story>>(File.ReadAllText(CacheFile, Encoding.UTF8));
                foreach (var st in list)
                    if (st.ImageFile.Length > 0 && !File.Exists(st.ImageFile)) st.ImageFile = "";
                return list;
            }
            catch { return new List<Story>(); }
        }

        public static void ClearCache()
        {
            try { Directory.Delete(CacheDir, true); } catch { }
        }

        public static List<Story> DemoStories()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Story D(string src, string text, int minutesAgo) => new Story
            { Id = "demo" + minutesAgo, Source = src, Text = text, Created = now - minutesAgo * 60, Demo = true };
            return new List<Story>
            {
                D("Demo mode", "This is a preview. Open the screensaver settings, paste a Facebook access token and the Pages you follow, and their newest posts will show here.", 1),
                D("Harbour Street Bakery", "The cardamom buns are out of the oven. First tray is gone already, second one lands at 10.", 14),
                D("Northside Running Club", "Sunday long run moves to 8:00 because of the frost. Meet at the bridge, bring gloves.", 52),
                D("City Library", "New this week: a seed library. Borrow a packet of tomato seeds, bring back seeds from your own plants in autumn.", 180),
                D("Lakeside Football", "What a finish. 2-2 in the 94th minute and the whole stand was singing on the way home.", 420),
                D("Grandma's Recipes", "Rule one of a good soup: it is always better on day two. Make too much on purpose.", 1500),
            };
        }
    }
}
