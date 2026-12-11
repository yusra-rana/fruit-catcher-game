using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace WindowsFormsApplication4
{
    // =====================================================
    //  PAGE 1: START SCREEN
    //  Buttons (sound, X, PLAY) are detected by mouse position
    //  on the background picture, so no Labels are needed.
    // =====================================================
    public partial class Form1 : Form
    {
        // Size of the picture used as background (Figma export)
        const int IW = 1536;
        const int IH = 720;

        // Click areas inside the picture (x, y, width, height)
        Rectangle rcSound = new Rectangle(0, 50, 138, 140);
        Rectangle rcClose = new Rectangle(1405, 58, 126, 124);
        Rectangle rcPlay = new Rectangle(570, 462, 352, 136);

        // ---- Music ----
        public static bool SoundOn = true;     // sound on or off
        static SoundPlayer music;

        // Plays or stops the music. Put a file named music.wav next to the .exe
        // (bin\Debug). If the file is missing nothing happens.
        public static void PlayMusic()
        {
            try
            {
                if (SoundOn)
                {
                    if (music == null)
                    {
                        string path = Path.Combine(Application.StartupPath, "music.wav");
                        if (!File.Exists(path)) return;
                        music = new SoundPlayer(path);
                    }
                    music.PlayLooping();
                }
                else if (music != null)
                {
                    music.Stop();
                }
            }
            catch { }
        }

        public Form1()
        {
            InitializeComponent();

            Ui.FitToScreen(this, IW, IH);
            this.FormClosed += delegate { Application.Exit(); };

            this.MouseMove += Form1_MouseMove;
            this.MouseClick += Form1_MouseClick;
            this.Paint += Form1_Paint;

            PlayMusic();
        }

        private void Form1_MouseMove(object sender, MouseEventArgs e)
        {
            Point p = Ui.ToImage(this, e.Location, IW, IH);
            bool hot = rcSound.Contains(p) || rcClose.Contains(p) || rcPlay.Contains(p);
            Cursor c = hot ? Cursors.Hand : Cursors.Default;
            if (this.Cursor != c) this.Cursor = c;
        }

        private void Form1_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Point p = Ui.ToImage(this, e.Location, IW, IH);

            if (rcPlay.Contains(p))
            {
                // PLAY -> open the game page
                Form2 game = new Form2();
                game.Show();
                this.Hide();
            }
            else if (rcSound.Contains(p))
            {
                // Speaker -> music on / off
                SoundOn = !SoundOn;
                PlayMusic();
                this.Invalidate();
            }
            else if (rcClose.Contains(p))
            {
                // X -> ask, then quit
                DialogResult r = MessageBox.Show("Do you want to quit the game?", "Exit",
                                                 MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.Yes)
                {
                    Application.Exit();
                }
            }
        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            // red slash over the speaker when sound is off
            if (!SoundOn)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Ui.ImageSpace(g, this, IW, IH);
                Ui.MuteSlash(g, rcSound);
            }
        }
    }

    // =====================================================
    //  Small helper functions shared by all pages
    // =====================================================
    static class Ui
    {
        static string fontName;

        // Uses "Lilita One" if it is installed, otherwise "Arial Black"
        public static string FontName
        {
            get
            {
                if (fontName == null)
                {
                    fontName = "Arial Black";
                    try
                    {
                        foreach (FontFamily f in FontFamily.Families)
                        {
                            if (f.Name == "Lilita One") { fontName = "Lilita One"; break; }
                        }
                    }
                    catch { }
                }
                return fontName;
            }
        }

        // Make the form as big as the screen allows, keeping the picture's shape
        public static void FitToScreen(Form f, int imgW, int imgH)
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            double s = Math.Min((wa.Width * 0.94) / imgW, (wa.Height * 0.86) / imgH);
            if (s > 1500.0 / imgW) s = 1500.0 / imgW;
            f.ClientSize = new Size((int)(imgW * s), (int)(imgH * s));
        }

        // Mouse position (form pixels) -> position inside the picture
        public static Point ToImage(Form f, Point p, int imgW, int imgH)
        {
            return new Point(p.X * imgW / f.ClientSize.Width, p.Y * imgH / f.ClientSize.Height);
        }

        // After this call, drawing coordinates = picture coordinates
        public static void ImageSpace(Graphics g, Form f, int imgW, int imgH)
        {
            g.ScaleTransform(f.ClientSize.Width / (float)imgW, f.ClientSize.Height / (float)imgH);
        }

        // Text with outline, centered inside rect. pen = 0 means no outline.
        public static void Text(Graphics g, string text, RectangleF rect, float size,
                                Color fill, Color edge, float pen)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = new GraphicsPath())
            using (FontFamily ff = new FontFamily(FontName))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                p.AddString(text, ff, (int)FontStyle.Regular, size, rect, sf);
                if (pen > 0)
                {
                    using (Pen pn = new Pen(edge, pen))
                    {
                        pn.LineJoin = LineJoin.Round;
                        g.DrawPath(pn, p);
                    }
                }
                using (Brush b = new SolidBrush(fill)) g.FillPath(b, p);
            }
        }

        // Scale a path so it fits exactly inside rect (leaving room for the pen)
        static void Fit(GraphicsPath p, Rectangle r, float pen)
        {
            RectangleF b = p.GetBounds();
            RectangleF t = new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2);
            float sx = (t.Width - pen) / b.Width;
            float sy = (t.Height - pen) / b.Height;
            using (Matrix m = new Matrix())
            {
                m.Translate(t.X + pen / 2f, t.Y + pen / 2f);
                m.Scale(sx, sy);
                m.Translate(-b.X, -b.Y);
                p.Transform(m);
            }
        }

        // Heart that covers the heart in the picture (red = life left, grey = life lost)
        public static void Heart(Graphics g, Rectangle r, bool red)
        {
            float pen = 4f;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddBezier(32, 56, 2, 36, -2, 10, 16, 4);
                p.AddBezier(16, 4, 26, 0, 32, 8, 32, 12);
                p.AddBezier(32, 12, 32, 8, 38, 0, 48, 4);
                p.AddBezier(48, 4, 66, 10, 62, 36, 32, 56);
                p.CloseFigure();
                Fit(p, r, pen);
                Color fill = red ? Color.FromArgb(255, 45, 61) : Color.FromArgb(185, 165, 138);
                Color edge = red ? Color.FromArgb(138, 15, 26) : Color.FromArgb(107, 90, 68);
                using (Brush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pn = new Pen(edge, pen)) { pn.LineJoin = LineJoin.Round; g.DrawPath(pn, p); }
            }
        }

        // Star that covers the star in the picture (gold = earned, grey = not earned)
        public static void Star(Graphics g, Rectangle r, bool gold)
        {
            float pen = 6f;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddPolygon(new PointF[] {
                    new PointF(50, 4), new PointF(62, 36), new PointF(96, 38), new PointF(70, 60),
                    new PointF(79, 94), new PointF(50, 75), new PointF(21, 94), new PointF(30, 60),
                    new PointF(4, 38), new PointF(38, 36) });
                Fit(p, r, pen);
                Color fill = gold ? Color.FromArgb(255, 210, 31) : Color.FromArgb(201, 183, 154);
                Color edge = gold ? Color.FromArgb(179, 122, 0) : Color.FromArgb(138, 118, 86);
                using (Brush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pn = new Pen(edge, pen)) { pn.LineJoin = LineJoin.Round; g.DrawPath(pn, p); }
            }
        }

        // Red diagonal line over a round sound button
        public static void MuteSlash(Graphics g, Rectangle r)
        {
            using (Pen pn = new Pen(Color.FromArgb(232, 53, 46), 9))
            {
                pn.StartCap = LineCap.Round;
                pn.EndCap = LineCap.Round;
                g.DrawLine(pn, r.X + r.Width * 0.22f, r.Bottom - r.Height * 0.2f,
                               r.Right - r.Width * 0.22f, r.Y + r.Height * 0.2f);
            }
        }
    }
}
