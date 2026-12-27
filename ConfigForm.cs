using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace FacebookStories
{
    class ConfigForm : Form
    {
        readonly TextBox token = new TextBox();
        readonly TextBox sources = new TextBox();
        readonly NumericUpDown seconds = new NumericUpDown { Minimum = 4, Maximum = 120 };
        readonly NumericUpDown refresh = new NumericUpDown { Minimum = 1, Maximum = 240 };
        readonly CheckBox clock = new CheckBox { Text = "Show the clock", AutoSize = true };
        readonly Label result = new Label { AutoSize = false, ForeColor = Color.DimGray };

        public ConfigForm()
        {
            Text = "Facebook Stories screensaver";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 600);

            var s = Settings.Load();
            int y = 16;
            int L = 18, W = 524;

            Add(new Label { Text = "Facebook access token", Font = new Font(Font, FontStyle.Bold), AutoSize = true }, L, y); y += 24;
            token.SetBounds(L, y, W, 24); token.UseSystemPasswordChar = true; token.Text = s.Token; Controls.Add(token); y += 30;
            var show = new CheckBox { Text = "Show token", AutoSize = true };
            show.CheckedChanged += (o, e) => token.UseSystemPasswordChar = !show.Checked;
            Add(show, L, y);
            var help = new LinkLabel { Text = "Get a token (Graph API Explorer)", AutoSize = true };
            help.LinkClicked += (o, e) => Open("https://developers.facebook.com/tools/explorer/");
            Add(help, L + 300, y); y += 32;

            Add(new Label { Text = "Pages to show (one per line: Page name from its URL, Page ID, or a pasted facebook.com link)",
                Font = new Font(Font, FontStyle.Bold), AutoSize = false, Size = new Size(W, 40) }, L, y); y += 42;
            sources.SetBounds(L, y, W, 110);
            sources.Multiline = true; sources.ScrollBars = ScrollBars.Vertical; sources.AcceptsReturn = true;
            sources.Text = (s.Sources ?? "").Replace(",", Environment.NewLine);
            Controls.Add(sources); y += 116;
            Add(new Label { Text = "Leave empty to show the posts of the Page or person the token belongs to (\"me\").",
                ForeColor = Color.DimGray, AutoSize = false, Size = new Size(W, 20) }, L, y); y += 30;

            Add(new Label { Text = "Seconds per story", AutoSize = true }, L, y + 3);
            seconds.Value = s.SecondsPerStory; seconds.SetBounds(L + 150, y, 70, 24); Controls.Add(seconds);
            Add(new Label { Text = "Check for new posts every (min)", AutoSize = true }, L + 240, y + 3);
            refresh.Value = s.RefreshMinutes; refresh.SetBounds(L + 454, y, 70, 24); Controls.Add(refresh); y += 34;
            clock.Checked = s.ShowClock; Add(clock, L, y); y += 34;

            var test = new Button { Text = "Test connection", Size = new Size(130, 30) };
            test.Click += (o, e) => Test();
            Add(test, L, y);
            var clear = new Button { Text = "Clear saved stories", Size = new Size(150, 30) };
            clear.Click += (o, e) => { FeedClient.ClearCache(); result.Text = "Saved stories and pictures deleted."; };
            Add(clear, L + 140, y); y += 38;

            result.SetBounds(L, y, W, 60); Controls.Add(result); y += 64;

            Add(new Label
            {
                Text = "Facebook only lets apps read posts from Pages (and your own posts). Friends' posts and the news feed are not available to any app.\n" +
                       "Tokens from the Explorer expire after about an hour; use a long-lived Page token so the screensaver keeps working.",
                ForeColor = Color.DimGray, AutoSize = false, Size = new Size(W, 56)
            }, L, y);

            var ok = new Button { Text = "Save", Size = new Size(90, 30), DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Cancel", Size = new Size(90, 30), DialogResult = DialogResult.Cancel };
            ok.Click += (o, e) => { Collect().Save(); Close(); };
            cancel.Click += (o, e) => Close();
            Add(ok, ClientSize.Width - 2 * 98 - 12, ClientSize.Height - 44);
            Add(cancel, ClientSize.Width - 98 - 12, ClientSize.Height - 44);
            AcceptButton = ok; CancelButton = cancel;
        }

        void Add(Control c, int x, int y) { c.Location = new Point(x, y); Controls.Add(c); }

        Settings Collect() => new Settings
        {
            Token = token.Text.Trim(),
            Sources = string.Join(",", new Settings { Sources = sources.Text }.SourceList()),
            SecondsPerStory = (int)seconds.Value,
            RefreshMinutes = (int)refresh.Value,
            ShowClock = clock.Checked,
        };

        void Test()
        {
            var s = Collect();
            if (!s.HasFeed) { result.Text = "Paste an access token first."; return; }
            result.Text = "Asking Facebook…";
            UseWaitCursor = true;
            var ui = SynchronizationContext.Current;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string msg;
                try
                {
                    var list = FeedClient.Fetch(s, out var errors);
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
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }
    }
}
