using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;


namespace Psychmetric_Suite
{
    public class BourdonTest : Form
    {
        const int ROWS = 20, COLS = 25, CELL_W = 56, CELL_H = 52, DOT_R = 4, TIME_SECONDS = 180;

        enum Screen { Welcome, Test, Results }
        Screen currentScreen = Screen.Welcome;

        DotGroup[,] grid = new DotGroup[ROWS, COLS];
        bool[,] clicked = new bool[ROWS, COLS];
        bool[,] revealed = new bool[ROWS, COLS];

        int timeLeft = TIME_SECONDS;
        System.Windows.Forms.Timer gameTimer = new System.Windows.Forms.Timer();
        DateTime testStartTime;
        int hits = 0, misses = 0, falseAlarms = 0, totalTargets = 0;

        Panel gridPanel, headerPanel;
        Label timerLabel, infoLabel, titleLabel;
        Button startBtn, restartBtn;
        Random rng = new Random();

        // ── Cached GDI objects — created once, reused on every paint ──
        readonly SolidBrush bgNormal = new SolidBrush(Color.FromArgb(24, 24, 36));
        readonly SolidBrush bgCorrect = new SolidBrush(Color.FromArgb(20, 60, 45));
        readonly SolidBrush bgWrong = new SolidBrush(Color.FromArgb(60, 20, 30));
        readonly SolidBrush bgMissed = new SolidBrush(Color.FromArgb(50, 45, 10));
        readonly SolidBrush dotNormal = new SolidBrush(Color.FromArgb(210, 210, 230));
        readonly SolidBrush dotHit = new SolidBrush(Color.FromArgb(79, 255, 176));
        readonly SolidBrush dotFalse = new SolidBrush(Color.FromArgb(255, 100, 120));
        readonly SolidBrush dotMissed = new SolidBrush(Color.FromArgb(255, 210, 80));
        readonly Pen gridPen = new Pen(Color.FromArgb(35, 35, 55));

        public BourdonTest()
        {
            InitializeForm();
            GenerateGrid();
            ShowWelcome();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                bgNormal.Dispose(); bgCorrect.Dispose(); bgWrong.Dispose(); bgMissed.Dispose();
                dotNormal.Dispose(); dotHit.Dispose(); dotFalse.Dispose(); dotMissed.Dispose();
                gridPen.Dispose();
            }
            base.Dispose(disposing);
        }

        void InitializeForm()
        {
            Text = "Group Bourdon Concentration Test";
            Size = new Size(COLS * CELL_W + 40, ROWS * CELL_H + 180);
            MinimumSize = Size;
            BackColor = Color.FromArgb(18, 18, 28);
            Font = new Font("Segoe UI", 10f);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Space && currentScreen == Screen.Welcome) StartTest(); };

            headerPanel = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Color.FromArgb(25, 25, 40) };
            Controls.Add(headerPanel);

            titleLabel = new Label
            {
                Text = "GROUP BOURDON TEST",
                ForeColor = Color.FromArgb(140, 120, 255),
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 18)
            };
            headerPanel.Controls.Add(titleLabel);

            timerLabel = new Label
            {
                Text = FormatTime(TIME_SECONDS),
                ForeColor = Color.FromArgb(79, 255, 176),
                Font = new Font("Consolas", 18f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(COLS * CELL_W - 120, 14)
            };
            headerPanel.Controls.Add(timerLabel);

            infoLabel = new Label
            {
                Text = "",
                ForeColor = Color.FromArgb(180, 180, 200),
                Font = new Font("Segoe UI", 9f),
                AutoSize = true,
                Location = new Point(300, 42)
            };
            headerPanel.Controls.Add(infoLabel);

            gridPanel = new Panel
            {
                Location = new Point(20, 70),
                Size = new Size(COLS * CELL_W, ROWS * CELL_H),
                BackColor = Color.FromArgb(18, 18, 28)
            };
            gridPanel.Paint += GridPanel_Paint;
            gridPanel.MouseClick += GridPanel_MouseClick;
            gridPanel.Cursor = Cursors.Hand;
            Controls.Add(gridPanel);

            gameTimer.Interval = 1000;
            gameTimer.Tick += GameTimer_Tick;

            Resize += (s, e) => timerLabel.Location = new Point(ClientSize.Width - timerLabel.Width - 30, 14);
        }

        void GenerateGrid()
        {
            int[] options = { 2, 3, 3, 4, 4, 4, 5, 5 };
            totalTargets = 0;
            for (int r = 0; r < ROWS; r++)
                for (int c = 0; c < COLS; c++)
                {
                    int count = options[rng.Next(options.Length)];
                    grid[r, c] = new DotGroup(count, CELL_W, CELL_H, DOT_R, rng);
                    clicked[r, c] = false;
                    revealed[r, c] = false;
                    if (count == 4) totalTargets++;
                }
        }

        void ShowWelcome()
        {
            currentScreen = Screen.Welcome;
            gridPanel.Visible = false;

            var welcome = new Panel
            {
                Name = "WelcomePanel",
                Location = gridPanel.Location,
                Size = new Size(COLS * CELL_W, ROWS * CELL_H),
                BackColor = Color.FromArgb(22, 22, 35)
            };

            welcome.Controls.Add(new Label
            {
                Text =
                    "HOW TO TAKE THE TEST\r\n\r\n" +
                    "You will see a grid of dot groups.\r\n" +
                    "Each group contains 2, 3, 4, or 5 dots arranged randomly.\r\n\r\n" +
                    "YOUR TASK:\r\n" +
                    "Click every group that contains exactly 4 dots.\r\n" +
                    "Work as quickly and accurately as possible.\r\n\r\n" +
                    "You have 3 minutes to complete as many rows as possible.\r\n\r\n" +
                    "Clicks on wrong groups are counted as errors.\r\n" +
                    "Press SPACEBAR or click START TEST to begin.",
                ForeColor = Color.FromArgb(200, 200, 220),
                Font = new Font("Segoe UI", 11f),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            });

            startBtn = new Button
            {
                Text = "START TEST",
                Size = new Size(180, 46),
                BackColor = Color.FromArgb(100, 80, 220),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Location = new Point(welcome.Width / 2 - 90, welcome.Height - 100)
            };
            startBtn.FlatAppearance.BorderSize = 0;
            startBtn.Click += (s, e) => StartTest();
            welcome.Controls.Add(startBtn);

            Controls.Add(welcome);
            welcome.BringToFront();
            timerLabel.Text = FormatTime(TIME_SECONDS);
            infoLabel.Text = "";
        }

        void StartTest()
        {
            currentScreen = Screen.Test;
            var wp = Controls.Find("WelcomePanel", false).FirstOrDefault();
            if (wp != null) { Controls.Remove(wp); wp.Dispose(); }

            GenerateGrid();
            hits = misses = falseAlarms = 0;
            timeLeft = TIME_SECONDS;
            timerLabel.ForeColor = Color.FromArgb(79, 255, 176);
            timerLabel.Text = FormatTime(timeLeft);
            infoLabel.Text = "Click all groups with exactly 4 dots";

            gridPanel.Visible = true;
            gridPanel.Invalidate();
            testStartTime = DateTime.Now;
            gameTimer.Start();
        }

        void EndTest()
        {
            gameTimer.Stop();
            currentScreen = Screen.Results;
            misses = 0;
            for (int r = 0; r < ROWS; r++)
                for (int c = 0; c < COLS; c++)
                {
                    revealed[r, c] = true;
                    if (grid[r, c].DotCount == 4 && !clicked[r, c]) misses++;
                }
            gridPanel.Invalidate();
            ShowResults();
        }

        void ShowResults()
        {
            double accuracy = totalTargets > 0 ? Math.Round((double)hits / totalTargets * 100, 1) : 0;
            double errorRate = (hits + falseAlarms) > 0 ? Math.Round((double)falseAlarms / (hits + falseAlarms) * 100, 1) : 0;
            int elapsed = (int)(DateTime.Now - testStartTime).TotalSeconds;
            double speed = elapsed > 0 ? Math.Round(hits / (elapsed / 60.0), 1) : 0;

            string grade = accuracy >= 90 && falseAlarms <= 3 ? "Excellent" :
                           accuracy >= 75 && falseAlarms <= 8 ? "Good" :
                           accuracy >= 60 ? "Average" : "Below Average";
            Color gradeColor = grade == "Excellent" ? Color.FromArgb(79, 255, 176) :
                               grade == "Good" ? Color.FromArgb(140, 200, 255) :
                               grade == "Average" ? Color.FromArgb(255, 210, 80) :
                                                       Color.FromArgb(255, 100, 120);

            var overlay = new Panel
            {
                Name = "ResultsOverlay",
                Location = new Point(gridPanel.Left + gridPanel.Width / 2 - 280, gridPanel.Top + 60),
                Size = new Size(560, 440),
                BackColor = Color.FromArgb(22, 22, 38)
            };
            overlay.Paint += (s, e) =>
                e.Graphics.DrawRectangle(new Pen(Color.FromArgb(80, 70, 180), 2), 0, 0, overlay.Width - 1, overlay.Height - 1);

            int y = 30;
            AddResultLabel(overlay, "TEST COMPLETE", ref y, 20f, Color.FromArgb(140, 120, 255), bold: true);
            y += 10;
            AddResultLabel(overlay, $"Performance: {grade}", ref y, 15f, gradeColor, bold: true);
            y += 20;
            AddResultStat(overlay, "Targets found (Hits)", $"{hits} / {totalTargets}", ref y, Color.FromArgb(79, 255, 176));
            AddResultStat(overlay, "Missed targets", $"{misses}", ref y, misses > 5 ? Color.FromArgb(255, 150, 80) : Color.FromArgb(200, 200, 220));
            AddResultStat(overlay, "False alarms (wrong clicks)", $"{falseAlarms}", ref y, falseAlarms > 5 ? Color.FromArgb(255, 100, 120) : Color.FromArgb(200, 200, 220));
            AddResultStat(overlay, "Detection accuracy", $"{accuracy}%", ref y, Color.FromArgb(140, 200, 255));
            AddResultStat(overlay, "False alarm rate", $"{errorRate}%", ref y, Color.FromArgb(200, 200, 220));
            AddResultStat(overlay, "Speed (hits/min)", $"{speed}", ref y, Color.FromArgb(200, 200, 220));
            AddResultStat(overlay, "Time elapsed", $"{FormatTime(elapsed)}", ref y, Color.FromArgb(200, 200, 220));
            y += 16;
            overlay.Controls.Add(new Panel { Location = new Point(30, y), Size = new Size(500, 1), BackColor = Color.FromArgb(50, 50, 70) });
            y += 14;
            overlay.Controls.Add(new Label
            {
                Text = "Yellow = missed  |  Red = wrong click  |  Green = correct",
                ForeColor = Color.FromArgb(120, 120, 150),
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(500, 20),
                Location = new Point(30, y)
            });
            y += 36;

            restartBtn = new Button
            {
                Text = "TAKE TEST AGAIN",
                Size = new Size(200, 44),
                BackColor = Color.FromArgb(100, 80, 220),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(overlay.Width / 2 - 100, y),
                Cursor = Cursors.Hand
            };
            restartBtn.FlatAppearance.BorderSize = 0;
            restartBtn.Click += (s, e) => { Controls.Remove(overlay); overlay.Dispose(); ShowWelcome(); };
            overlay.Controls.Add(restartBtn);

            Controls.Add(overlay);
            overlay.BringToFront();
        }

        void AddResultLabel(Panel p, string text, ref int y, float size, Color color, bool bold = false)
        {
            var lbl = new Label
            {
                Text = text,
                ForeColor = color,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(500, (int)(size * 2.8f)),
                Location = new Point(30, y)
            };
            p.Controls.Add(lbl);
            y += lbl.Height + 4;
        }

        void AddResultStat(Panel p, string label, string value, ref int y, Color valueColor)
        {
            p.Controls.Add(new Label
            {
                Text = label,
                ForeColor = Color.FromArgb(160, 160, 180),
                Font = new Font("Segoe UI", 10f),
                AutoSize = false,
                Size = new Size(320, 26),
                Location = new Point(40, y),
                TextAlign = ContentAlignment.MiddleLeft
            });
            p.Controls.Add(new Label
            {
                Text = value,
                ForeColor = valueColor,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(160, 26),
                Location = new Point(360, y),
                TextAlign = ContentAlignment.MiddleRight
            });
            y += 28;
        }

        void GameTimer_Tick(object sender, EventArgs e)
        {
            timeLeft--;
            timerLabel.Text = FormatTime(timeLeft);
            if (timeLeft <= 10) timerLabel.ForeColor = Color.FromArgb(255, 100, 100);
            else if (timeLeft <= 30) timerLabel.ForeColor = Color.FromArgb(255, 210, 80);
            if (timeLeft <= 0) EndTest();
        }

        string FormatTime(int s) => $"{s / 60}:{s % 60:D2}";

        // ── Paint — only redraws cells inside the clip rectangle ──────
        void GridPanel_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var clip = e.ClipRectangle;
            int cStart = Math.Max(0, clip.Left / CELL_W);
            int cEnd = Math.Min(COLS - 1, clip.Right / CELL_W);
            int rStart = Math.Max(0, clip.Top / CELL_H);
            int rEnd = Math.Min(ROWS - 1, clip.Bottom / CELL_H);

            for (int r = rStart; r <= rEnd; r++)
            {
                for (int c = cStart; c <= cEnd; c++)
                {
                    int x = c * CELL_W, y = r * CELL_H;
                    bool isCl = clicked[r, c], isTgt = grid[r, c].DotCount == 4, isRev = revealed[r, c];

                    // Select cached brushes — zero allocation per frame
                    SolidBrush bg = isCl && isTgt ? bgCorrect :
                                     isCl && !isTgt ? bgWrong :
                                     isRev && isTgt ? bgMissed : bgNormal;
                    SolidBrush dot = isCl && isTgt ? dotHit :
                                     isCl && !isTgt ? dotFalse :
                                     isRev && isTgt ? dotMissed : dotNormal;

                    g.FillRectangle(bg, x + 1, y + 1, CELL_W - 2, CELL_H - 2);
                    g.DrawRectangle(gridPen, x, y, CELL_W, CELL_H);
                    grid[r, c].Draw(g, x, y, dot);
                }
            }
        }

        // ── Click — invalidates ONE cell only, no layout reflow ───────
        void GridPanel_MouseClick(object sender, MouseEventArgs e)
        {
            if (currentScreen != Screen.Test) return;
            int c = e.X / CELL_W, r = e.Y / CELL_H;
            if (r < 0 || r >= ROWS || c < 0 || c >= COLS || clicked[r, c]) return;

            clicked[r, c] = true;
            if (grid[r, c].DotCount == 4) hits++; else falseAlarms++;

            // Update counter text — no LayoutControls() call
            infoLabel.Text = $"Hits: {hits}  |  Errors: {falseAlarms}  |  Targets: {totalTargets}";

            // Repaint exactly one cell
            gridPanel.Invalidate(new Rectangle(c * CELL_W, r * CELL_H, CELL_W, CELL_H));
        }

        //[STAThread]
        //static void Main()
        //{
        //    Application.EnableVisualStyles();
        //    Application.SetCompatibleTextRenderingDefault(false);
        //    Application.Run(new BourdonTest());
        //}
    }

    public class DotGroup
    {
        public int DotCount { get; }
        readonly List<PointF> dots = new List<PointF>();
        readonly int dotR;

        public DotGroup(int count, int cellW, int cellH, int radius, Random rng)
        {
            DotCount = count; dotR = radius;
            int margin = radius + 5, attempts = 0;
            while (dots.Count < count && attempts++ < 500)
            {
                float x = rng.Next(margin, cellW - margin), y = rng.Next(margin, cellH - margin);
                if (!dots.Any(d => Dist(d, new PointF(x, y)) < radius * 3.2f))
                    dots.Add(new PointF(x, y));
            }
        }

        // Accepts pre-created brush — zero allocation per draw call
        public void Draw(Graphics g, int ox, int oy, SolidBrush brush)
        {
            foreach (var d in dots)
                g.FillEllipse(brush, ox + d.X - dotR, oy + d.Y - dotR, dotR * 2, dotR * 2);
        }

        static float Dist(PointF a, PointF b)
            => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }
}
