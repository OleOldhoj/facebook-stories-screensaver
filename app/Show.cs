using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace FacebookStories
{
    /// <summary>Shared state for every screen: the story list, which one is showing, and the refresh loop.</summary>
    class Slideshow
    {
        public readonly Settings Settings = Settings.Load();
        public List<Story> Stories = new List<Story>();
        public int Index;
        public int PrevIndex = -1;
        public string Status;
        public bool Started;
        public event Action Tick;

        public const double FadeSeconds = 1.4;
        readonly Stopwatch slideClock = new Stopwatch();
        readonly System.Windows.Forms.Timer frame = new System.Windows.Forms.Timer { Interval = 33 };
        readonly System.Windows.Forms.Timer refresh = new System.Windows.Forms.Timer();
        SynchronizationContext ui;
        List<Story> pending;
        bool fetching, indexed;

        public double SlideSeconds => slideClock.Elapsed.TotalSeconds;
        public double Duration => Settings.SecondsPerStory;

        public void Start()
        {
            if (Started) return;
            Started = true;
            ui = SynchronizationContext.Current;

            Stories = FeedClient.LoadCache();
            if (!Settings.HasFeed) { Stories = FeedClient.DemoStories(); Log.Write("Not logged in to Facebook, showing sample posts"); }
            else if (Stories.Count == 0) Status = "Loading the newest stories from Facebook…";

            slideClock.Start();
            frame.Tick += (s, e) => OnFrame();
            frame.Start();

            if (Settings.HasFeed)
            {
                refresh.Interval = Settings.RefreshMinutes * 60 * 1000;
                refresh.Tick += (s, e) => BeginFetch();
                refresh.Start();
                BeginFetch();
            }
        }

        void OnFrame()
        {
            if (SlideSeconds >= Duration && Stories.Count > 0) Advance();
            if (pending != null && Stories.Count == 0) Advance();
            Tick?.Invoke();
        }

        void Advance()
        {
            if (pending != null)
            {
                // A fresh fetch arrived: start again from the newest story
                Stories = pending;
                pending = null;
                PrevIndex = -1;
                Index = 0;
            }
            else
            {
                PrevIndex = Index;
                Index = Stories.Count == 0 ? 0 : (Index + 1) % Stories.Count;
            }
            slideClock.Restart();
            TrimImages();
        }

        void BeginFetch()
        {
            if (fetching) return;
            fetching = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                List<Story> list = null;
                string status = null;
                try
                {
                    list = FeedClient.Fetch(Settings, out var errors);
                    if (list.Count == 0)
                        status = errors.Count > 0 ? "Facebook said: " + errors[0] : "No posts found for these Pages.";
                    else if (errors.Count > 0)
                        status = errors.Count + " source(s) failed: " + errors[0];
                }
                catch (Exception ex) { status = "Couldn't reach Facebook: " + ex.Message; Log.Write("ERROR fetching posts: " + ex); }

                ui.Post(__ =>
                {
                    fetching = false;
                    Status = status;
                    if (list != null && list.Count > 0)
                    {
                        bool changed = Stories.Count == 0 || Stories[0].Demo ||
                                       !list.Select(x => x.Id).SequenceEqual(Stories.Select(x => x.Id));
                        if (changed) pending = list;
                    }
                }, null);
                if (!indexed) { indexed = true; try { IndexPage.Write(Settings, Program.IndexFile); } catch (Exception ex) { Log.Write("ERROR writing index.html: " + ex); } }   // once per start, never in the way
            });
        }

        public Story StoryAt(int i, int screenOffset)
        {
            if (Stories.Count == 0 || i < 0) return null;
            return Stories[(i + screenOffset) % Stories.Count];
        }

        // ---------- images: keep only what is on screen or about to be ----------

        readonly Dictionary<string, Bitmap> images = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> failed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public Bitmap ImageFor(Story st)
        {
            if (st == null || string.IsNullOrEmpty(st.ImageFile) || failed.Contains(st.ImageFile)) return null;
            if (images.TryGetValue(st.ImageFile, out var bmp)) return bmp;
            try
            {
                using (var src = Image.FromFile(st.ImageFile))
                    bmp = Prepare(src);
                images[st.ImageFile] = bmp;
                return bmp;
            }
            catch (Exception ex) { failed.Add(st.ImageFile); Log.Write("ERROR showing a picture from " + st.Source + ": " + ex.Message); return null; }
        }

        /// <summary>Scale once to roughly the largest screen so drawing each frame stays cheap.</summary>
        static Bitmap Prepare(Image src)
        {
            var max = Screen.AllScreens.Aggregate(Size.Empty, (a, s) =>
                new Size(Math.Max(a.Width, s.Bounds.Width), Math.Max(a.Height, s.Bounds.Height)));
            double scale = Math.Max(max.Width * 1.15 / src.Width, max.Height * 1.15 / src.Height);
            scale = Math.Min(scale, 1.0);                 // never upscale here; drawing does that
            if (src.Width * src.Height * scale * scale > 9_000_000) scale = Math.Sqrt(9_000_000.0 / (src.Width * src.Height));
            int w = Math.Max(1, (int)(src.Width * scale)), h = Math.Max(1, (int)(src.Height * scale));
            var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, 0, 0, w, h);
            }
            return bmp;
        }

        void TrimImages()
        {
            int screens = Math.Max(1, Screen.AllScreens.Length);
            var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int s = 0; s < screens; s++)
                foreach (int i in new[] { Index, PrevIndex, Index + 1 })
                {
                    var st = StoryAt(i, s);
                    if (st != null && !string.IsNullOrEmpty(st.ImageFile)) keep.Add(st.ImageFile);
                }
            foreach (var k in images.Keys.Where(k => !keep.Contains(k)).ToList())
            {
                images[k].Dispose();
                images.Remove(k);
            }
        }
    }
}
