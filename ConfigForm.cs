using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace FacebookStories
{
    /// <summary>
    /// Settings window. With firstRun it is the welcome window: e-mail, Log in with Facebook, then the screensaver starts.
    /// </summary>
    class ConfigForm : Form
    {
        readonly bool firstRun;
        readonly Settings s = Settings.Load();

        readonly TextBox email = new TextBox();
        readonly Button login = new Button { Text = "Log in with Facebook", Size = new Size(200, 36) };
        readonly Label who = new Label { AutoSize = false, ForeColor = Color.DimGray };
        readonly TextBox sources = new TextBox();
        readonly TextBox token = new TextBox();
        readonly NumericUpDown seconds = new NumericUpDown { Minimum = 4, Maximum = 120 };
        readonly NumericUpDown refresh = new NumericUpDown { Minimum = 1, Maximum = 240 };
        readonly CheckBox clock = new CheckBox { Text = "Show the clock", AutoSize = true };
        readonly CheckBox sendLog = new CheckBox { Text = "Send the log so problems can be fixed (errors, Page names)", AutoSize = true };
        readonly Label result = new Label { AutoSize = false, ForeColor = Color.DimGray };
        readonly Button ok = new Button { Size = new Size(150, 32) };

        readonly System.Windows.Forms.Timer pollTimer = new System.Windows.Forms.Timer { Interval = 2000 };
        string session;
        DateTime loginStarted;
        bool polling;

        public ConfigForm(bool firstRun = false)
        {
            this.firstRun = firstRun;
            Text = firstRun ? "Welcome to the Facebook Stories screensaver" : "Facebook Stories screensaver";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, firstRun ? 330 : 700);
            TopMost = firstRun;

            int y = 16, L = 18, W = 524;
            var bold = new Font(Font, FontStyle.Bold);

            if (firstRun)
            {
                Add(new Label { Text = "Show the newest posts from your Facebook Pages when your PC is idle. Enter your e-mail and log in with Facebook to start.",
                    AutoSize = false, Size = new Size(W, 42) }, L, y);
                y += 50;
            }

            Add(new Label { Text = "Your e-mail", Font = bold, AutoSize = true }, L, y); y += 24;
            email.SetBounds(L, y, W, 26); email.Text = s.Email; Controls.Add(email); y += 36;
            email.TextChanged += (o, e) => UpdateButtons();

            login.BackColor = Color.FromArgb(24, 119, 242); login.ForeColor = Color.White;
            login.FlatStyle = FlatStyle.Flat; login.FlatAppearance.BorderSize = 0;
            login.Font = new Font(Font, FontStyle.Bold);
            login.Click += (o, e) => StartLogin();
            Add(login, L, y);
            who.SetBounds(L + 212, y, W - 212, 40); Controls.Add(who); y += 48;
            ShowWho();

            if (!firstRun)
            {
                Add(new Label { Text = "Extra Pages to show (optional, one per line: name from the Page's URL, Page ID or a facebook.com link)",
                    Font = bold, AutoSize = false, Size = new Size(W, 40) }, L, y); y += 42;
                sources.SetBounds(L, y, W, 80);
                sources.Multiline = true; sources.ScrollBars = ScrollBars.Vertical; sources.AcceptsReturn = true;
                sources.Text = (s.Sources ?? "").Replace(",", Environment.NewLine);
                Controls.Add(sources); y += 90;

                Add(new Label { Text = "Seconds per story", AutoSize = true }, L, y + 3);
                seconds.Value = s.SecondsPerStory; seconds.SetBounds(L + 150, y, 70, 24); Controls.Add(seconds);
                Add(new Label { Text = "Check for new posts every (min)", AutoSize = true }, L + 240, y + 3);
                refresh.Value = s.RefreshMinutes; refresh.SetBounds(L + 454, y, 70, 24); Controls.Add(refresh); y += 34;
                clock.Checked = s.ShowClock; Add(clock, L, y); y += 34;

                Add(new Label { Text = "Advanced: paste an access token instead of logging in", Font = bold, AutoSize = true }, L, y); y += 24;
                token.SetBounds(L, y, W, 24); token.UseSystemPasswordChar = true; token.Text = s.Token; Controls.Add(token); y += 30;
                var show = new CheckBox { Text = "Show token", AutoSize = true };
                show.CheckedChanged += (o, e) => token.UseSystemPasswordChar = !show.Checked;
                Add(show, L, y);
                var help = new LinkLabel { Text = "Graph API Explorer", AutoSize = true };
                help.LinkClicked += (o, e) => Open("https://developers.facebook.com/tools/explorer/");
                Add(help, L + 300, y); y += 34;

                var test = new Button { Text = "Test connection", Size = new Size(130, 30) };
                test.Click += (o, e) => Test();
                Add(test, L, y);
                var clear = new Button { Text = "Clear saved stories", Size = new Size(150, 30) };
                clear.Click += (o, e) => { FeedClient.ClearCache(); result.Text = "Saved stories and pictures deleted."; };
                Add(clear, L + 140, y);
                var logout = new Button { Text = "Log out of Facebook", Size = new Size(150, 30) };
                logout.Click += (o, e) => { s.Pages = ""; s.FbName = ""; s.Token = ""; token.Text = ""; FeedClient.ClearCache(); ShowWho(); UpdateButtons(); result.Text = "Logged out. Press Save to keep it."; };
                Add(logout, L + 300, y); y += 38;

                Add(new Label
                {
                    Text = "Facebook only lets apps read posts from Pages (and your own posts), not friends' posts or the news feed.",
                    ForeColor = Color.DimGray, AutoSize = false, Size = new Size(W, 36)
                }, L, y); y += 38;
            }

            sendLog.Checked = s.SendLog; sendLog.CheckedChanged += (o, e) => s.SendLog = sendLog.Checked;
            Add(sendLog, L, y); y += 30;
            result.SetBounds(L, y, W, firstRun ? 44 : 56); Controls.Add(result);

            ok.Text = firstRun ? "Start screensaver" : "Save";
            var cancel = new Button { Text = firstRun ? "Not now" : "Cancel", Size = new Size(100, 32) };
            ok.Click += (o, e) => { Collect().Save(); DialogResult = DialogResult.OK; Close(); };
            cancel.Click += (o, e) =>
            {
                if (firstRun) { var k = Settings.Load(); k.SetupSkipped = true; k.SendLog = sendLog.Checked; k.Save(); }
                DialogResult = DialogResult.Cancel; Close();
            };
            Add(ok, ClientSize.Width - 150 - 100 - 26, ClientSize.Height - 46);
            Add(cancel, ClientSize.Width - 100 - 18, ClientSize.Height - 46);
            AcceptButton = ok; CancelButton = cancel;

            pollTimer.Tick += (o, e) => Poll();
            FormClosed += (o, e) => pollTimer.Stop();
            UpdateButtons();
        }

        void Add(Control c, int x, int y) { c.Location = new Point(x, y); Controls.Add(c); }

        void UpdateButtons()
        {
            bool mail = Settings.EmailOk(email.Text);
            login.Enabled = mail && !polling;
            ok.Enabled = !firstRun || (mail && s.HasFeed);
        }

        void ShowWho()
        {
            var pages = s.PageList();
            if (pages.Length > 0)
                who.Text = "Connected as " + s.FbName + ": " + string.Join(", ", pages.Select(p => p.Name).Take(4)) + (pages.Length > 4 ? " and " + (pages.Length - 4) + " more" : "");
            else if (s.FbName.Length > 0)
                who.Text = "Connected as " + s.FbName + " (no Pages found)";
            else
                who.Text = "Not connected yet.";
        }

        Settings Collect()
        {
            s.Email = email.Text.Trim();
            if (!firstRun)
            {
                s.Token = token.Text.Trim();
                s.Sources = string.Join(",", new Settings { Sources = sources.Text }.SourceList());
                s.SecondsPerStory = (int)seconds.Value;
                s.RefreshMinutes = (int)refresh.Value;
                s.ShowClock = clock.Checked;
            }
            s.SetupSkipped = false;
            return s;
        }

        // ---------- Log in with Facebook: the browser does the login, we pick up the tokens from the server ----------

        void StartLogin()
        {
            if (!Settings.EmailOk(email.Text)) { result.Text = "Type your e-mail first."; return; }
            var bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            session = string.Concat(bytes.Select(b => b.ToString("x2")));
            s.Email = email.Text.Trim(); s.Save();   // from here a failed login can reach the log
            loginStarted = DateTime.UtcNow;
            polling = true;
            UpdateButtons();
            Open(s.Server + "/screensaver/login?session=" + session + "&email=" + Uri.EscapeDataString(email.Text.Trim()));
            result.Text = "Finish the login in your browser. This window updates by itself.";
            pollTimer.Start();
        }

        bool asking;
        void Poll()
        {
            if (asking) return;
            if ((DateTime.UtcNow - loginStarted).TotalMinutes > 15) { StopPolling("The login took too long. Press Log in with Facebook again."); return; }
            asking = true;
            string url = s.Server + "/screensaver/poll?session=" + session;
            var ui = SynchronizationContext.Current;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                Dictionary<string, object> v = null;
                string err = null;
                try { v = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(FeedClient.Get(url)); }
                catch (Exception ex) { err = ex.Message; }
                ui.Post(__ => { asking = false; if (!IsDisposed) OnPollResult(v, err); }, null);
            });
        }

        void OnPollResult(Dictionary<string, object> v, string err)
        {
            if (!polling) return;
            if (v == null) return;   // network hiccup or not opened yet: keep asking
            string status = v.TryGetValue("status", out var st) ? Convert.ToString(st) : "";
            if (status == "pending") return;
            if (status == "error") { StopPolling("Not connected: " + Convert.ToString(v.TryGetValue("message", out var m) ? m : "")); return; }
            if (status != "done") return;

            var lines = new List<string>();
            if (v.TryGetValue("pages", out var po) && po is object[] pages)
                foreach (var p in pages.OfType<Dictionary<string, object>>())
                {
                    string Clean(string k) => (p.TryGetValue(k, out var x) ? Convert.ToString(x) : "").Replace("\t", " ").Replace("\n", " ").Replace("\r", " ");
                    lines.Add(Clean("id") + "\t" + Clean("name") + "\t" + Clean("token"));
                }
            s.Pages = string.Join("\n", lines);
            s.FbName = v.TryGetValue("name", out var n) ? Convert.ToString(n) : "";
            if (v.TryGetValue("user_token", out var ut)) { s.Token = Convert.ToString(ut); token.Text = s.Token; }
            s.Email = email.Text.Trim();
            s.SetupSkipped = false;
            s.Save();
            FeedClient.ClearCache();
            ShowWho();
            StopPolling(lines.Count > 0 ? "Connected. " + lines.Count + " Page(s) will show." : "Connected, but Facebook gave no Pages. Your own posts will show if Facebook allows it.");

            if (firstRun)
            {
                // Straight into the screensaver
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        void StopPolling(string msg)
        {
            pollTimer.Stop();
            polling = false;
            result.Text = msg;
            Log.Write("Login: " + msg);
            UpdateButtons();
        }

        void Test()
        {
            var t = Collect();
            if (!t.HasFeed) { result.Text = "Log in with Facebook or paste an access token first."; return; }
            result.Text = "Asking Facebook…";
            UseWaitCursor = true;
            var ui = SynchronizationContext.Current;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string msg;
                try
                {
                    var list = FeedClient.Fetch(t, out var errors);
                    msg = list.Count > 0
                        ? "Found " + list.Count + " posts. Newest: " + list[0].Source + ", " + list[0].CreatedLocal().ToString("g") + "."
                        : "No posts found.";
                    if (errors.Count > 0) msg += "\n" + string.Join("\n", errors);
                }
                catch (Exception ex) { msg = "Failed: " + ex.Message; }
                ui.Post(__ => { result.Text = msg; UseWaitCursor = false; }, null);
            });
        }

        static void Open(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception ex) { Log.Write("ERROR opening the browser: " + ex.Message); }
        }
    }
}
