using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace FacebookStories
{
    /// <summary>log.txt next to the screensaver. Logging must never stop the show, so its own errors are ignored.</summary>
    static class Log
    {
        const long MaxBytes = 1000000;
        static readonly object gate = new object();

        /// <summary>update.bat runs a copy from the temp folder and points this back at the real one.</summary>
        public static string Dir = AppDomain.CurrentDomain.BaseDirectory;

        public static void Write(string text)
        {
            lock (gate)
                try
                {
                    string file = Path.Combine(Dir, "log.txt"), old = Path.Combine(Dir, "log.old.txt");
                    if (File.Exists(file) && new FileInfo(file).Length > MaxBytes)
                    {
                        File.Delete(old);
                        File.Move(file, old);
                    }
                    File.AppendAllText(file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + Clean(text) + Environment.NewLine, new UTF8Encoding(false));
                }
                catch { }
        }

        /// <summary>Facebook logins start with EAA. They must never reach a file people send around.</summary>
        static string Clean(string s) =>
            Regex.Replace(Regex.Replace(s ?? "", @"(access_token|session)=[^&\s""]+", "$1=[hidden]"), @"EAA[A-Za-z0-9]{10,}", "[hidden]");
    }
}
