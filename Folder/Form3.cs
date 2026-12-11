using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace WindowsFormsApplication4
{
    // =====================================================
    //  PAGE 3: GAME OVER SCREEN
    //  Shows the real score, best score and stars.
    //  PLAY AGAIN -> game page, HOME -> start page.
    // =====================================================
    public partial class Form3 : Form
    {
        // Size of the background picture (Figma export)
        const int IW = 1548;
        const int IH = 673;

        // Click areas inside the picture (x, y, width, height)
        Rectangle rcAgain = new Rectangle(500, 481, 316, 85);
        Rectangle rcHome = new Rectangle(822, 483, 176, 83);

        // Stars in the picture: gold, gold, grey
        Rectangle[] rcStar = new Rectangle[] {
            new Rectangle(557, 162, 120, 102),
            new Rectangle(680, 137, 157, 134),
            new Rectangle(843, 162, 119, 102)
        };

        // ---- Scores (set by Form2 when the game ends) ----
        public static int LastScore = 0;
        public static int BestScore = 0;

        static string BestPath
        {
            get { return Path.Combine(Application.StartupPath, "best.txt"); }
        }

        public static void RegisterScore(int score)
        {
            LastScore = score;
            try
            {
                if (File.Exists(BestPath))
                {
                    int saved;
                    if (int.TryParse(File.ReadAllText(BestPath), out saved) && saved > BestScore)
                        BestScore = saved;
                }
            }
            catch { }

            if (score > BestScore)
            {
                BestScore = score;
                try { File.WriteAllText(BestPath, BestScore.ToString()); }
                catch { }
            }
        }

        int starCount;

        public Form3()
        {
            InitializeComponent();

            Ui.FitToScreen(this, IW, IH);
            this.FormClosed += delegate { Application.Exit(); };

            starCount = LastScore >= 200 ? 3 : (LastScore >= 100 ? 2 : (LastScore >= 30 ? 1 : 0));

            this.Paint += Form3_Paint;
            this.MouseMove += Form3_MouseMove;
            this.MouseClick += Form3_MouseClick;
        }

        private void Form3_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Ui.ImageSpace(g, this, IW, IH);

            Color brown = Color.FromArgb(138, 74, 16);

            // Cover the old "YOUR SCORE / 0" in the picture with the same panel colour,
            // then write the real values.
            using (LinearGradientBrush patch = new LinearGradientBrush(new Rectangle(520, 286, 480, 112),
                   Color.FromArgb(240, 204, 139), Color.FromArgb(238, 199, 129), LinearGradientMode.Vertical))
            {
                g.FillRectangle(patch, 520, 286, 480, 112);
            }
            Ui.Text(g, "YOUR SCORE", new RectangleF(535, 286, 400, 46), 42, brown, brown, 0);
            Ui.Text(g, LastScore.ToString(), new RectangleF(535, 326, 400, 74), 78,
                    Color.White, brown, 10);

            // Best score (after the word BEST: in the picture)
            Ui.Text(g, BestScore.ToString(), new RectangleF(730, 408, 120, 44), 26,
                    Color.FromArgb(255, 235, 0), brown, 0);

            // Stars: the picture shows gold, gold, grey. Draw over them if needed.
            if (starCount < 1) Ui.Star(g, rcStar[0], false);
            if (starCount < 2) Ui.Star(g, rcStar[1], false);
            if (starCount >= 3) Ui.Star(g, rcStar[2], true);
        }

        private void Form3_MouseMove(object sender, MouseEventArgs e)
        {
            Point p = Ui.ToImage(this, e.Location, IW, IH);
            bool hot = rcAgain.Contains(p) || rcHome.Contains(p);
            Cursor c = hot ? Cursors.Hand : Cursors.Default;
            if (this.Cursor != c) this.Cursor = c;
        }

        private void Form3_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Point p = Ui.ToImage(this, e.Location, IW, IH);

            if (rcAgain.Contains(p))
            {
                // PLAY AGAIN -> new game
                Form2 game = new Form2();
                game.Show();
                this.Hide();
            }
            else if (rcHome.Contains(p))
            {
                // HOME -> start page (reuse the hidden one if it exists)
                Form home = null;
                foreach (Form f in Application.OpenForms)
                {
                    if (f is Form1) { home = f; break; }
                }
                if (home == null) home = new Form1();
                home.Show();
                this.Hide();
            }
        }
    }
}