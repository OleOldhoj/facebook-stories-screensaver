using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FacebookStories
{
    class SaverForm : Form
    {
        readonly Slideshow show;
        readonly int screenOffset;
        readonly bool preview;
        readonly IntPtr previewParent;
        Point? firstMouse;

        // Full-screen on one monitor
        public SaverForm(Slideshow show, Rectangle bounds, int screenOffset)
        {
            this.show = show;
            this.screenOffset = screenOffset;
            Common();
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            TopMost = true;
            Cursor.Hide();
            MouseMove += (s, e) =>
            {
                if (firstMouse == null) { firstMouse = e.Location; return; }
                if (Math.Abs(e.X - firstMouse.Value.X) > 8 || Math.Abs(e.Y - firstMouse.Value.Y) > 8) Quit();
            };
            MouseDown += (s, e) => Quit();
            KeyDown += (s, e) => Quit();
            Deactivate += (s, e) => { /* other monitors' forms take focus; ignore */ };
        }

        // Small live preview inside the Windows screensaver settings dialog
        public SaverForm(Slideshow show, IntPtr parent)
        {
            this.show = show;
            preview = true;
            previewParent = parent;
            Common();
            Load += (s, e) =>
            {
                SetParent(Handle, parent);
                SetWindowLong(Handle, GWL_STYLE, GetWindowLong(Handle, GWL_STYLE) | WS_CHILD);
                GetClientRect(parent, out RECT r);
                Location = Point.Empty;
                Size = new Size(r.Right - r.Left, r.Bottom - r.Top);
                show.Start();
            };
        }

        void Common()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            show.Tick += OnTick;
        }

        void OnTick()
        {
            if (preview && !IsWindowVisible(previewParent)) { Application.Exit(); return; }
            Invalidate();
        }

        void Quit()
        {
            Cursor.Show();
            Application.Exit();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            show.Tick -= OnTick;
            base.OnFormClosed(e);
        }

        // ------------------------------------------------------------------ drawing

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int W = ClientSize.Width, H = ClientSize.Height;
            if (W < 2 || H < 2) return;
            g.Clear(Color.Black);

            double t = show.SlideSeconds;
            var cur = show.StoryAt(show.Index, screenOffset);
            var prev = show.StoryAt(show.PrevIndex, screenOffset);

            if (cur == null)
            {
                DrawEmpty(g, W, H);
                return;
            }

            if (prev != null && t < Slideshow.FadeSeconds && !ReferenceEquals(prev, cur))
            {
                float a = (float)Ease(t / Slideshow.FadeSeconds);
                DrawSlide(g, W, H, prev, show.Duration + t, show.PrevIndex);
                using (var layer = new Bitmap(W, H, PixelFormat.Format32bppPArgb))
                {
                    using (var lg = Graphics.FromImage(layer)) DrawSlide(lg, W, H, cur, t, show.Index);
                    var cm = new ColorMatrix { Matrix33 = a };
                    using (var ia = new ImageAttributes())
                    {
                        ia.SetColorMatrix(cm);
                        g.DrawImage(layer, new Rectangle(0, 0, W, H), 0, 0, W, H, GraphicsUnit.Pixel, ia);
                    }
                }
            }
            else
            {
                DrawSlide(g, W, H, cur, t, show.Index);
            }

            DrawChrome(g, W, H, cur);
        }

        static double Ease(double x) => x <= 0 ? 0 : x >= 1 ? 1 : x * x * (3 - 2 * x);

        void DrawSlide(Graphics g, int W, int H, Story st, double t, int index)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = preview ? TextRenderingHint.AntiAlias : TextRenderingHint.AntiAliasGridFit;
            var img = show.ImageFor(st);
            if (img != null) DrawPhotoSlide(g, W, H, st, img, t, index);
            else DrawTextSlide(g, W, H, st, index);
        }

        // A photo post: slow drift across the picture, words set over a dark fade.
        void DrawPhotoSlide(Graphics g, int W, int H, Story st, Bitmap img, double t, int index)
        {
            double p = Math.Max(0, Math.Min(1, t / (show.Duration + Slideshow.FadeSeconds)));
            int seed = Seed(st);
            double zoom = 1.04 + 0.10 * ((seed & 1) == 0 ? p : 1 - p);
            double cover = Math.Max((double)W / img.Width, (double)H / img.Height) * zoom;
            double dw = img.Width * cover, dh = img.Height * cover;
            double dirX = ((seed >> 1) % 3 - 1), dirY = ((seed >> 3) % 3 - 1);
            double x = (W - dw) / 2 + dirX * (dw - W) / 2 * (p - 0.5);
            double y = (H - dh) / 2 + dirY * (dh - H) / 2 * (p - 0.5);

            g.InterpolationMode = InterpolationMode.Bilinear;
            g.PixelOffsetMode = PixelOffsetMode.HighSpeed;
            g.DrawImage(img, (float)x, (float)y, (float)dw, (float)dh);

            using (var shade = new LinearGradientBrush(new Rectangle(0, (int)(H * 0.30), W, (int)(H * 0.70) + 1),
                       Color.FromArgb(0, 0, 0, 0), Color.FromArgb(225, 6, 6, 8), LinearGradientMode.Vertical))
                g.FillRectangle(shade, 0, (int)(H * 0.30) + 1, W, H);
            using (var top = new LinearGradientBrush(new Rectangle(0, 0, W, (int)(H * 0.18) + 1),
                       Color.FromArgb(120, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), LinearGradientMode.Vertical))
                g.FillRectangle(top, 0, 0, W, (int)(H * 0.18));

            float m = W * 0.06f;
            float maxW = Math.Min(W - 2 * m, Math.Max(W * 0.62f, H * 1.0f));
            float bottom = H - H * 0.11f;
            DrawWords(g, st, m, bottom, maxW, H * 0.40f, H, Color.White, Color.FromArgb(200, 255, 255, 255), AccentFor(st, true));
        }

        // A post with no picture: set like a page in a magazine.
        void DrawTextSlide(Graphics g, int W, int H, Story st, int index)
        {
            var paper = Color.FromArgb(242, 237, 228);
            var ink = Color.FromArgb(27, 26, 23);
            var accent = AccentFor(st, false);
            g.Clear(paper);

            // Giant faint quotation mark
            using (var qf = new Font("Georgia", Math.Max(8, H * 0.55f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var qb = new SolidBrush(Color.FromArgb(28, accent)))
                g.DrawString("“", qf, qb, W * 0.02f, -H * 0.12f);

            float m = W * 0.08f;
            float maxW = Math.Min(W - 2 * m, Math.Max(W * 0.70f, H * 1.1f));
            float bottom = H * 0.72f;
            DrawWords(g, st, m, bottom, maxW, H * 0.52f, H, ink, Color.FromArgb(150, ink), accent, bigger: true);

            using (var rule = new Pen(Color.FromArgb(70, ink), Math.Max(1, H / 900f)))
                g.DrawLine(rule, m, H * 0.84f, W - m, H * 0.84f);
        }

        // Source line, message, all anchored to a bottom edge so short and long posts both sit right.
        void DrawWords(Graphics g, Story st, float left, float bottom, float maxW, float maxH, int H,
                       Color text, Color soft, Color accent, bool bigger = false)
        {
            string msg = string.IsNullOrWhiteSpace(st.Text) ? "" : st.Text.Trim();
            float size = msg.Length < 70 ? 0.062f : msg.Length < 140 ? 0.050f : msg.Length < 260 ? 0.040f : msg.Length < 500 ? 0.032f : 0.027f;
            if (bigger) size *= 1.12f;
            float px = Math.Max(6, H * size);

            using (var mf = new Font("Georgia", px, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisWord })
            {
                SizeF sz = msg.Length == 0 ? SizeF.Empty : g.MeasureString(msg, mf, new SizeF(maxW, maxH), sf);
                float msgH = Math.Min(maxH, sz.Height);
                float msgTop = bottom - msgH;

                // Source + time, above the message
                float metaPx = Math.Max(5, H * 0.021f);
                using (var nf = new Font("Segoe UI Semibold", metaPx, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var tf = new Font("Segoe UI", metaPx, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var ab = new SolidBrush(accent))
                using (var sb = new SolidBrush(soft))
                {
                    float metaY = msgTop - metaPx * 2.1f;
                    float barW = Math.Max(2, H * 0.006f);
                    g.FillRectangle(ab, left, metaY + metaPx * 0.15f, barW, metaPx * 1.15f);
                    string name = st.Source.ToUpperInvariant();
                    float nx = left + barW + metaPx * 0.6f;
                    using (var tb = new SolidBrush(text)) g.DrawString(name, nf, tb, nx, metaY);
                    float nw = g.MeasureString(name, nf).Width;
                    g.DrawString("·  " + Ago(st), tf, sb, nx + nw + metaPx * 0.3f, metaY);
                }

                if (msg.Length > 0)
                    using (var mb = new SolidBrush(text))
                        g.DrawString(msg, mf, mb, new RectangleF(left - px * 0.06f, msgTop, maxW, msgH + 2), sf);
            }
        }

        // Clock, counter, progress line, status. Drawn once, over both slides during a fade.
        void DrawChrome(Graphics g, int W, int H, Story cur)
        {
            bool onPaper = show.ImageFor(cur) == null;
            var fg = onPaper ? Color.FromArgb(27, 26, 23) : Color.White;
            float m = W * (onPaper ? 0.08f : 0.06f);
            float px = Math.Max(5, H * 0.018f);
            g.TextRenderingHint = preview ? TextRenderingHint.AntiAlias : TextRenderingHint.AntiAliasGridFit;

            using (var f = new Font("Segoe UI", px, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var soft = new SolidBrush(Color.FromArgb(onPaper ? 150 : 190, fg)))
            {
                // Counter "03 / 24"
                int n = show.Stories.Count;
                int i = n == 0 ? 0 : (show.Index + screenOffset) % n + 1;
                string count = i.ToString("00") + " / " + n.ToString("00");
                float y = H - H * 0.065f;
                g.DrawString(count, f, soft, m, y);

                // Progress line
                float x0 = m + g.MeasureString(count + "  ", f).Width;
                float x1 = W - m;
                float ly = y + px * 0.62f;
                float lw = Math.Max(1, H / 700f);
                double p = Math.Min(1, show.SlideSeconds / show.Duration);
                using (var track = new Pen(Color.FromArgb(onPaper ? 40 : 60, fg), lw))
                using (var done = new Pen(Color.FromArgb(onPaper ? 170 : 230, fg), lw))
                {
                    g.DrawLine(track, x0, ly, x1, ly);
                    g.DrawLine(done, x0, ly, x0 + (float)((x1 - x0) * p), ly);
                }

                // Clock
                if (show.Settings.ShowClock && !preview)
                    using (var cf = new Font("Segoe UI Light", Math.Max(6, H * 0.045f), FontStyle.Regular, GraphicsUnit.Pixel))
                    using (var cb = new SolidBrush(Color.FromArgb(onPaper ? 200 : 235, fg)))
                    {
                        string clock = DateTime.Now.ToString("HH:mm");
                        var cs = g.MeasureString(clock, cf);
                        g.DrawString(clock, cf, cb, W - m - cs.Width, H * 0.05f);
                    }

                // Demo tag / status
                string note = cur.Demo ? "DEMO  ·  right-click the .scr file and choose Configure to connect Facebook" : show.Status;
                if (!string.IsNullOrEmpty(note) && !preview)
                    g.DrawString(note, f, soft, new RectangleF(m, H * 0.06f, W * 0.6f, px * 3));
            }
        }

        void DrawEmpty(Graphics g, int W, int H)
        {
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (var f = new Font("Georgia", Math.Max(6, H * 0.03f), GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Color.FromArgb(200, 255, 255, 255)))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(show.Status ?? "No stories yet.", f, b, new RectangleF(W * 0.1f, 0, W * 0.8f, H), sf);
        }

        static int Seed(Story st)
        {
            unchecked
            {
                int h = 17;
                foreach (char c in st.Id + st.Source) h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }

        // Each source gets its own colour, so you can tell pages apart at a glance.
        static Color AccentFor(Story st, bool onDark)
        {
            Color[] dark = { Color.FromArgb(255, 196, 92), Color.FromArgb(120, 214, 190), Color.FromArgb(255, 132, 112),
                             Color.FromArgb(160, 180, 255), Color.FromArgb(232, 150, 220), Color.FromArgb(190, 225, 110) };
            Color[] light = { Color.FromArgb(176, 92, 20), Color.FromArgb(22, 110, 96), Color.FromArgb(178, 52, 40),
                              Color.FromArgb(52, 72, 170), Color.FromArgb(140, 40, 120), Color.FromArgb(78, 110, 20) };
            int h = 0;
            foreach (char c in st.Source) h = unchecked(h * 31 + c);
            var set = onDark ? dark : light;
            return set[(h & 0x7fffffff) % set.Length];
        }

        static string Ago(Story st)
        {
            var span = DateTime.Now - st.CreatedLocal();
            if (span.TotalMinutes < 2) return "just now";
            if (span.TotalMinutes < 60) return (int)span.TotalMinutes + " min ago";
            if (span.TotalHours < 24) return (int)span.TotalHours + " h ago";
            if (span.TotalDays < 2) return "yesterday";
            if (span.TotalDays < 7) return (int)span.TotalDays + " days ago";
            return st.CreatedLocal().ToString("d MMM");
        }

        // ------------------------------------------------------------------ Win32 for preview mode

        const int GWL_STYLE = -16;
        const int WS_CHILD = 0x40000000;
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hWnd, int index, int value);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hWnd, int index);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
    }
}
