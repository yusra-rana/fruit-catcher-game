using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApplication4
{
    // =====================================================
    //  PAGE 2: GAME SCREEN
    //  - basket follows the mouse
    //  - fruits fall from the top
    //  - catch = +10 score, miss = lose a heart
    //  - 0 hearts = Game Over page
    // =====================================================
    public partial class Form2 : Form
    {
        // Size of the background picture (Figma export)
        const int IW = 1548;
        const int IH = 673;

        // Click areas inside the picture (x, y, width, height)
        Rectangle rcSound = new Rectangle(38, 24, 110, 102);
        Rectangle rcPause = new Rectangle(1387, 24, 117, 109);

        // Hearts that are drawn in the picture
        Rectangle[] rcHeart = new Rectangle[] {
            new Rectangle(1040, 38, 57, 53),
            new Rectangle(1110, 39, 58, 52),
            new Rectangle(1181, 39, 57, 52)
        };

        // ---- Game variables ----
        Timer gameTimer = new Timer();
        Random rnd = new Random();
        List<PictureBox> fruits = new List<PictureBox>();   // falling fruits
        Image[] fruitImages;

        int score = 0;
        int lives = 3;
        int speed = 6;          // how fast fruits fall
        int spawnCounter = 0;   // when to create the next fruit
        int spawnDelay = 40;    // smaller = more fruits
        bool paused = false;
        bool finished = false;

        public Form2()
        {
            InitializeComponent();

            Ui.FitToScreen(this, IW, IH);
            this.FormClosed += delegate { Application.Exit(); };

            this.Paint += Form2_Paint;
            this.MouseMove += Form2_MouseMove;
            this.MouseClick += Form2_MouseClick;

            // Basket size and place depend on the window size
            picBasket.SizeMode = PictureBoxSizeMode.Zoom;
            picBasket.Width = this.ClientSize.Width * 14 / 100;
            picBasket.Height = picBasket.Width * 75 / 100;
            picBasket.Left = (this.ClientSize.Width - picBasket.Width) / 2;
            picBasket.Top = this.ClientSize.Height - picBasket.Height - this.ClientSize.Height * 3 / 100;

            // Fruit pictures from Resources (names must match the Resources tab)
            fruitImages = new Image[]
            {
                Properties.Resources.apple,
                Properties.Resources.orange,
                Properties.Resources.banana,
                Properties.Resources.strawberry,
                Properties.Resources.grapes
            };

            gameTimer.Interval = 20;     // GameTick runs every 20 milliseconds
            gameTimer.Tick += GameTick;
            gameTimer.Start();
        }

        // ---------------------------------------------------------
        //  Game loop
        // ---------------------------------------------------------
        private void GameTick(object sender, EventArgs e)
        {
            if (paused || finished) return;

            // 1) Basket follows the mouse
            Point p = this.PointToClient(Cursor.Position);
            int x = p.X - picBasket.Width / 2;
            if (x < 0) x = 0;
            if (x > this.ClientSize.Width - picBasket.Width) x = this.ClientSize.Width - picBasket.Width;
            picBasket.Left = x;

            // 2) Create a new fruit now and then
            spawnCounter++;
            if (spawnCounter >= spawnDelay)
            {
                SpawnFruit();
                spawnCounter = 0;
            }

            // 3) Move every fruit down and check it
            //    (the catching area is the rim of the basket)
            Rectangle catchZone = new Rectangle(
                picBasket.Left + picBasket.Width * 8 / 100,
                picBasket.Top + picBasket.Height * 28 / 100,
                picBasket.Width * 84 / 100,
                picBasket.Height * 25 / 100);

            for (int i = fruits.Count - 1; i >= 0; i--)
            {
                PictureBox f = fruits[i];
                f.Top += speed;

                if (f.Bounds.IntersectsWith(catchZone))
                {
                    // Basket caught it
                    score += 10;
                    speed = 6 + score / 100;      // faster as the score grows
                    RemoveFruit(i);
                    this.Invalidate();
                }
                else if (f.Top > this.ClientSize.Height)
                {
                    // Fruit fell down
                    lives--;
                    RemoveFruit(i);
                    this.Invalidate();
                    if (lives <= 0)
                    {
                        GameOver();
                        return;
                    }
                }
            }
        }

        private void SpawnFruit()
        {
            int size = this.ClientSize.Width * 45 / 1000;

            PictureBox f = new PictureBox();
            f.Image = fruitImages[rnd.Next(fruitImages.Length)];
            f.SizeMode = PictureBoxSizeMode.Zoom;
            f.Size = new Size(size, size);
            f.BackColor = Color.Transparent;
            f.Left = rnd.Next(0, this.ClientSize.Width - f.Width);
            f.Top = -f.Height;
            this.Controls.Add(f);
            picBasket.BringToFront();
            fruits.Add(f);
        }

        private void RemoveFruit(int index)
        {
            PictureBox f = fruits[index];
            this.Controls.Remove(f);
            f.Dispose();
            fruits.RemoveAt(index);
        }

        private void GameOver()
        {
            if (finished) return;
            finished = true;
            gameTimer.Stop();

            foreach (PictureBox f in fruits)
            {
                this.Controls.Remove(f);
                f.Dispose();
            }
            fruits.Clear();

            Form3.RegisterScore(score);
            this.Cursor = Cursors.Default;

            Form3 over = new Form3();
            over.Show();
            this.Hide();
        }

        // ---------------------------------------------------------
        //  Drawing: score number, hearts, pause text, mute slash
        // ---------------------------------------------------------
        private void Form2_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Ui.ImageSpace(g, this, IW, IH);

            // Score number (inside the SCORE box)
            Ui.Text(g, score.ToString(), new RectangleF(760, 30, 205, 76), 46,
                    Color.White, Color.FromArgb(138, 74, 16), 8);

            // Hearts: the picture shows red, red, grey. Draw over them to match 'lives'.
            if (lives >= 3) Ui.Heart(g, rcHeart[2], true);
            if (lives < 2) Ui.Heart(g, rcHeart[1], false);
            if (lives < 1) Ui.Heart(g, rcHeart[0], false);

            if (!Form1.SoundOn) Ui.MuteSlash(g, rcSound);

            if (paused)
            {
                using (Brush dim = new SolidBrush(Color.FromArgb(120, 11, 42, 63)))
                    g.FillRectangle(dim, 0, 0, IW, IH);
                Ui.Text(g, "PAUSED", new RectangleF(0, 230, IW, 150), 100,
                        Color.FromArgb(255, 235, 0), Color.FromArgb(201, 138, 0), 12);
            }
        }

        // ---------------------------------------------------------
        //  Mouse: pause button and sound button
        // ---------------------------------------------------------
        private void Form2_MouseMove(object sender, MouseEventArgs e)
        {
            Point p = Ui.ToImage(this, e.Location, IW, IH);
            bool hot = rcPause.Contains(p) || rcSound.Contains(p);
            Cursor c = hot ? Cursors.Hand : Cursors.Default;
            if (this.Cursor != c) this.Cursor = c;
        }

        private void Form2_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Point p = Ui.ToImage(this, e.Location, IW, IH);

            if (rcPause.Contains(p))
            {
                // Pause / resume
                paused = !paused;
                this.Invalidate();
            }
            else if (rcSound.Contains(p))
            {
                Form1.SoundOn = !Form1.SoundOn;
                Form1.PlayMusic();
                this.Invalidate();
            }
        }
    }
}