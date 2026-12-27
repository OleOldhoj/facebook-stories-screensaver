using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace FacebookStories
{
    /// <summary>Sends the log to the server (POST /api/log). Logging must never stop the show, so its own errors are ignored.</summary>
    static class Log
    {
        const int MaxLines = 1000, MaxChars = 30000;
        static readonly object gate = new object(), sending = new object();
        static readonly List<string> waiting = new List<string>();
        static readonly System.Threading.Timer timer = new System.Threading.Timer(_ => Send(20000), null, Timeout.Infinite, Timeout.Infinite);

        public static void Write(string text)
        {
            lock (gate)
            {
                // shortcut: lines wait in memory only, so what could not be sent before the program closes is lost
                if (waiting.Count >= MaxLines) waiting.RemoveAt(0);
                waiting.Add(DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss ", System.Globalization.CultureInfo.InvariantCulture) + Clean(text));
            }
            timer.Change(3000, Timeout.Infinite);
        }

        /// <summary>Last chance before the program closes. Short, so leaving the screensaver never feels slow.</summary>
        public static void Flush() => Send(3000);

        static void Send(int timeout)
        {
            if (!Monitor.TryEnter(sending, timeout)) return;
            try
            {
                var s = Settings.Load();
                if (!s.SendLog) { lock (gate) waiting.Clear(); return; }
                if (s.Email.Length == 0 && !s.SetupSkipped) return;   // has not seen the "Send the log" choice yet
                string url = s.Server + "/api/log?app=screensaver&pc=" + Settings.LogId() + "&version=" + Uri.EscapeDataString(Application.ProductVersion);
                while (true)
                {
                    int count = 0;
                    var body = new StringBuilder();
                    lock (gate)
                        while (count < waiting.Count && (count == 0 || body.Length + waiting[count].Length < MaxChars)) body.Append(waiting[count++]).Append('\n');
                    if (count == 0) return;
                    Post(url, Encoding.UTF8.GetBytes(body.ToString()), timeout);
                    lock (gate) waiting.RemoveRange(0, Math.Min(count, waiting.Count));
                }
            }
            catch { timer.Change(60000, Timeout.Infinite); }   // offline: the lines stay and are tried again
            finally { Monitor.Exit(sending); }
        }

        static void Post(string url, byte[] body, int timeout)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "text/plain; charset=utf-8";
            req.UserAgent = "FacebookStoriesScreensaver/1.0";
            req.Timeout = timeout;
            using (var to = req.GetRequestStream()) to.Write(body, 0, body.Length);
            req.GetResponse().Close();
        }

        /// <summary>One line, without Facebook logins (they start with EAA) and without the Windows user name.</summary>
        static string Clean(string s)
        {
            s = Regex.Replace(Regex.Replace(s ?? "", @"(access_token|session)=[^&\s""]+", "$1=[hidden]"), @"EAA[A-Za-z0-9]{10,}", "[hidden]");
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (home.Length > 3) s = s.Replace(home, "~");
            s = Regex.Replace(s, @"\s*[\r\n]+\s*", " ").Trim();
            return s.Length > 2000 ? s.Substring(0, 2000) : s;
        }
    }
}
