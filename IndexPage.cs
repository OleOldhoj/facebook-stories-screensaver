using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace FacebookStories
{
    /// <summary>Writes index.html: every Page with its followers and newest posts. One file, works offline.</summary>
    static class IndexPage
    {
        const string Info = "name,category,link,fan_count,followers_count";
        const string Posts = ",posts.limit(5){message,story,created_time,permalink_url}";

        /// <summary>Returns null when the file was written, otherwise why not. An existing file is kept when nothing could be read.</summary>
        public static string Write(Settings s, string file)
        {
            string error = Build(s, file);
            Log.Write(error == null ? "Wrote " + file : "ERROR index.html not written: " + error);
            return error;
        }

        static string Build(Settings s, string file)
        {
            var pages = new List<object>();
            var errors = new List<string>();
            var sources = s.PageList().ToList();
            string token = s.Token.Trim();
            if (token.Length > 0)
            {
                var extra = s.SourceList();
                if (extra.Length == 0 && sources.Count == 0) extra = new[] { "me" };   // a Page token's "me" is the Page itself
                sources.AddRange(extra.Select(x => (x, x, token)));
            }
            foreach (var (id, name, tok) in sources)
            {
                try { pages.Add(Read(id, tok)); }
                catch (Exception ex) { errors.Add(name + ": " + ex.Message); Log.Write("ERROR reading Page " + name + ": " + ex.Message); }
            }
            if (pages.Count == 0) return errors.Count > 0 ? errors[0] : "Log in with Facebook first.";

            // The serializer escapes < and >, so post text can't close the script tag
            var json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(new Dictionary<string, object>
            {
                ["time"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), ["pages"] = pages, ["errors"] = errors,
            });
            try
            {
                string html = Resource("index.template.html")
                    .Replace("__LIBS__", Resource("jquery.min.js") + "\n" + Resource("dataTables.min.js"))
                    .Replace("__DATA__", json);
                File.WriteAllText(file, html, new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return ex.Message; }
            return null;
        }

        static object Read(string id, string token)
        {
            Dictionary<string, object> p;
            object posts = null;   // null = not allowed to read them
            try
            {
                p = Get(id, Info + Posts, token);
                posts = !(p.TryGetValue("posts", out var po) && po is Dictionary<string, object> pd && pd["data"] is object[] data)
                    ? new object[0]
                    : data.OfType<Dictionary<string, object>>().Select(x => (object)new Dictionary<string, object>
                    {
                        ["text"] = Str(x, "message").Length > 0 ? Str(x, "message") : Str(x, "story"),
                        ["time"] = Num(x, "created_time"), ["url"] = Str(x, "permalink_url"),
                    }).ToArray();
            }
            catch (Exception ex) { Log.Write("No posts for the overview from " + id + ": " + ex.Message); p = Get(id, Info, token); }
            return new Dictionary<string, object>
            {
                ["id"] = Str(p, "id"), ["name"] = Str(p, "name"), ["category"] = Str(p, "category"), ["url"] = Str(p, "link"),
                ["followers"] = Num(p, p.ContainsKey("followers_count") ? "followers_count" : "fan_count"), ["posts"] = posts,
            };
        }

        static Dictionary<string, object> Get(string id, string fields, string token) =>
            (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(FeedClient.Get(
                "https://graph.facebook.com/" + Uri.EscapeDataString(id) + "?date_format=U&fields=" + fields +
                "&access_token=" + Uri.EscapeDataString(token)));

        static string Str(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v != null ? Convert.ToString(v) : "";
        static long Num(Dictionary<string, object> o, string k) => long.TryParse(Str(o, k), out var n) ? n : 0;

        static string Resource(string name)
        {
            using (var r = new StreamReader(typeof(IndexPage).Assembly.GetManifestResourceStream(name), Encoding.UTF8)) return r.ReadToEnd();
        }
    }
}
