using System;
using System.Collections.Generic;
using System.Net;
using System.Windows.Forms;

namespace FacebookStories
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            try { return Run(args); }
            finally { Log.Flush(); }
        }

        static int Run(string[] args)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            // Crashes go to the log instead of a dialog on top of the show
            AppDomain.CurrentDomain.UnhandledException += (o, e) => { Log.Write("CRASH: " + e.ExceptionObject); Log.Flush(); };
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Windows calls a screensaver with /s (show), /c (settings) or /p <hwnd> (preview).
            // Our own: /i [file] writes index.html and opens it.
            // Forms seen in the wild: "/c:1234", "/P 1234", "-s".
            // No arguments (started by hand, or from a shortcut): start the screensaver.
            string mode = "s";
            string arg2 = null;
            if (args.Length > 0)
            {
                string a = args[0].Trim().ToLowerInvariant().TrimStart('/', '-');
                if (a.Length > 0) mode = a.Substring(0, 1);
                int colon = a.IndexOf(':');
                if (colon >= 0) arg2 = a.Substring(colon + 1);
                else if (args.Length > 1) arg2 = args[1];
            }

            Log.Write("Started, version " + Application.ProductVersion + ", mode " + mode + ", " + Environment.OSVersion);

            switch (mode)
            {
                case "s":
                    // First start: ask for e-mail and Facebook login, then go straight into the screensaver
                    if (Settings.Load().NeedsSetup)
                    {
                        using (var setup = new ConfigForm(firstRun: true))
                            if (setup.ShowDialog() != DialogResult.OK && !Settings.Load().SetupSkipped)   // closed with X: do nothing
                                return 0;
                    }
                    ShowSaver();
                    break;
                case "i":
                    return WriteIndex(args.Length > 1 ? args[1] : IndexFile);
                case "c":
                    Application.Run(new ConfigForm());
                    break;
                case "p":
                    if (arg2 != null && long.TryParse(arg2, out long hwnd))
                        Application.Run(new SaverForm(new Slideshow(), new IntPtr(hwnd)));
                    break;
                default:
                    ShowSaver();
                    break;
            }
            return 0;
        }

        /// <summary>index.html next to the screensaver.</summary>
        public static string IndexFile => System.IO.Path.Combine(Application.StartupPath, "index.html");

        static int WriteIndex(string file)
        {
            if (!Settings.Load().HasFeed)
                using (var setup = new ConfigForm(firstRun: true)) setup.ShowDialog();
            string error = IndexPage.Write(Settings.Load(), file);
            if (error != null)
            {
                MessageBox.Show("index.html was not updated.\n\n" + error, "Facebook Stories screensaver", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
            System.Diagnostics.Process.Start(file);
            return 0;
        }

        static void ShowSaver()
        {
            var show = new Slideshow();
            var forms = new List<SaverForm>();
            foreach (var screen in Screen.AllScreens)
            {
                var f = new SaverForm(show, screen.Bounds, forms.Count);
                forms.Add(f);
                f.Show();
            }
            show.Start();
            Application.Run();
        }
    }
}
