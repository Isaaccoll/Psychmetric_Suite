using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Psychmetric_Suite
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Drawing.Text;
    using System.Linq;
    using System.Windows.Forms;

    /// <summary>
    /// TEA-Occ: Test of Everyday Attention – Occupational
    /// 
    /// Subtests implemented:
    ///   1. Phone Search       – Selective Attention (find target numbers in a phone directory)
    ///   2. Lottery            – Sustained Attention  (scan lottery tickets for winning numbers)
    ///   3. Elevator Counting  – Sustained Attention / Working Memory (count auditory-style tones)
    ///   4. Map Search         – Selective Attention  (find symbols on a map grid)
    ///   5. Dual Task          – Divided Attention    (respond to tones WHILE doing a visual task)
    /// 
    /// Scoring: raw score → percentile lookup → attention index
    /// </summary>
    public class TeaOccTest : Form
    {
        // ─────────────────────────────────────────────────────────────
        //  PROGRAM FLOW
        // ─────────────────────────────────────────────────────────────
        enum AppPhase
        {
            MainMenu,
            PhoneSearch, PhoneSearchResults,
            Lottery, LotteryResults,
            ElevatorCount, ElevatorResults,
            MapSearch, MapSearchResults,
            DualTask, DualTaskResults,
            FinalReport
        }
        AppPhase phase = AppPhase.MainMenu;

        Random rng = new Random();

        // ─────────────────────────────────────────────────────────────
        //  SHARED UI
        // ─────────────────────────────────────────────────────────────
        Panel mainPanel;
        System.Windows.Forms.Timer animTimer = new System.Windows.Forms.Timer();
        int animTick = 0;

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 1 – PHONE SEARCH (Selective Attention)
        // ─────────────────────────────────────────────────────────────
        // Find all entries with the target 2-digit code in a phone directory
        const int PS_ROWS = 25;
        const int PS_COLS = 5;
        const int PS_TIME_SEC = 60;
        int psTimeLeft;
        System.Windows.Forms.Timer psTimer = new System.Windows.Forms.Timer();
        string psTargetCode = "";
        List<(int row, int col, string entry, bool isTarget)> psGrid = new();
        HashSet<int> psClicked = new();
        int psHits, psMisses, psFalseAlarms, psTotalTargets;
        DateTime psStartTime;
        Panel psPanel;

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 2 – LOTTERY (Sustained Attention)
        // ─────────────────────────────────────────────────────────────
        // Scan lottery tickets — mark tickets containing ALL 3 winning numbers
        const int LOT_TICKETS = 40;
        const int LOT_TIME_SEC = 90;
        int lotTimeLeft;
        System.Windows.Forms.Timer lotTimer = new System.Windows.Forms.Timer();
        int[] lotWinningNums = new int[3];
        List<(int[] nums, bool isWinner)> lotTickets = new();
        HashSet<int> lotClicked = new();
        int lotHits, lotMisses, lotFalse;
        Panel lotPanel;

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 3 – ELEVATOR COUNTING (Working Memory / Sustained Attn)
        // ─────────────────────────────────────────────────────────────
        // Tones play (simulated visually); count how many floors elevator stops at
        const int EL_SEQUENCES = 6;
        int elCurrentSeq = 0;
        int elCurrentToneIdx = 0;
        int[] elSequenceLengths;         // how many tones per sequence
        int elUserAnswer = -1;
        bool elAwaitingAnswer = false;
        bool elPlaying = false;
        System.Windows.Forms.Timer elToneTimer = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer elPauseTimer = new System.Windows.Forms.Timer();
        List<(int correct, int given)> elAnswers = new();
        int elFlashOn = 0;               // visual tone flash
        Panel elPanel;
        TextBox elAnswerBox;
        Button elSubmitBtn;
        Label elPromptLabel;

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 4 – MAP SEARCH (Selective Attention / Speed)
        // ─────────────────────────────────────────────────────────────
        // Find target symbols (★) on a symbol-filled map grid
        const int MAP_ROWS = 14;
        const int MAP_COLS = 18;
        const int MAP_TIME_SEC = 120;
        int mapTimeLeft;
        System.Windows.Forms.Timer mapTimer = new System.Windows.Forms.Timer();
        char[,] mapGrid = new char[MAP_ROWS, MAP_COLS];
        HashSet<int> mapClicked = new();
        int mapHits, mapMisses, mapFalse, mapTotalTargets;
        Panel mapPanel;
        static readonly char[] MAP_DISTRACTORS = { '○', '□', '△', '◇', '⊕', '⊗', '≡', '∞', '∑', '∂' };
        const char MAP_TARGET = '★';

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 5 – DUAL TASK (Divided Attention)
        // ─────────────────────────────────────────────────────────────
        // Primary: track a moving dot and click it. Secondary: press SPACE on tone (visual flash)
        const int DT_DURATION_SEC = 60;
        int dtTimeLeft;
        System.Windows.Forms.Timer dtTimer = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer dtMoveTimer = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer dtToneTimer = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer dtToneFlash = new System.Windows.Forms.Timer();
        PointF dtDotPos;
        PointF dtDotVel;
        int dtDotHits, dtDotMisses;
        int dtToneHits, dtToneFalse, dtToneMisses, dtTotalTones;
        bool dtToneActive = false;
        bool dtToneResponded = false;
        DateTime dtToneShownAt;
        Panel dtPanel;

        // ─────────────────────────────────────────────────────────────
        //  SCORES
        // ─────────────────────────────────────────────────────────────
        Dictionary<string, double> scores = new Dictionary<string, double>();
        List<string> completedTests = new List<string>();

        // ─────────────────────────────────────────────────────────────
        //  CONSTRUCTOR
        // ─────────────────────────────────────────────────────────────
        public TeaOccTest()
        {
            InitForm();
            InitTimers();
            ShowMainMenu();
        }

        void InitForm()
        {
            Text = "TEA-Occ — Test of Everyday Attention (Occupational)";
            Size = new Size(1020, 740);
            MinimumSize = new Size(900, 660);
            BackColor = Color.FromArgb(245, 243, 238);
            DoubleBuffered = true;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            Font = new Font("Georgia", 10f);
            KeyDown += OnGlobalKey;
            Resize += (s, e) => SafeInvalidate();
        }

        void InitTimers()
        {
            animTimer.Interval = 50;
            animTimer.Tick += (s, e) => { animTick++; SafeInvalidate(); };
            animTimer.Start();

            psTimer.Interval = 1000;
            psTimer.Tick += (s, e) => { psTimeLeft--; if (psTimeLeft <= 0) EndPhoneSearch(); SafeInvalidate(); };

            lotTimer.Interval = 1000;
            lotTimer.Tick += (s, e) => { lotTimeLeft--; if (lotTimeLeft <= 0) EndLottery(); SafeInvalidate(); };

            mapTimer.Interval = 1000;
            mapTimer.Tick += (s, e) => { mapTimeLeft--; if (mapTimeLeft <= 0) EndMapSearch(); SafeInvalidate(); };

            dtTimer.Interval = 1000;
            dtTimer.Tick += (s, e) => { dtTimeLeft--; if (dtTimeLeft <= 0) EndDualTask(); };

            dtMoveTimer.Interval = 30;
            dtMoveTimer.Tick += DtMoveDot;

            dtToneTimer.Interval = 3000 + rng.Next(3000);
            dtToneTimer.Tick += DtToneTick;

            dtToneFlash.Interval = 600;
            dtToneFlash.Tick += (s, e) =>
            {
                if (dtToneActive && !dtToneResponded) dtToneMisses++;
                dtToneActive = false; dtToneFlash.Stop();
                dtToneTimer.Interval = 2500 + rng.Next(3500);
                dtToneTimer.Start();
            };

            elToneTimer.Interval = 700;
            elToneTimer.Tick += ElToneTick;

            elPauseTimer.Interval = 1800;
            elPauseTimer.Tick += (s, e) => { elPauseTimer.Stop(); StartNextElSequence(); };
        }

        void SafeInvalidate()
        {
            if (InvokeRequired) BeginInvoke(new Action(Invalidate));
            else Invalidate();
        }

        // ─────────────────────────────────────────────────────────────
        //  MAIN MENU
        // ─────────────────────────────────────────────────────────────
        void ShowMainMenu()
        {
            StopAllTimers();
            phase = AppPhase.MainMenu;
            ClearPanels();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            if (phase == AppPhase.MainMenu) DrawMainMenu(g);
            // FinalReport, subtest results are now all panel-based with real buttons
        }

        void DrawMainMenu(Graphics g)
        {
            int W = ClientSize.Width, H = ClientSize.Height;

            // Warm off-white background with paper texture
            g.FillRectangle(new SolidBrush(Color.FromArgb(245, 243, 238)), 0, 0, W, H);

            // Decorative header band
            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), 0, 0, W, 90);
            g.FillRectangle(new SolidBrush(Color.FromArgb(200, 160, 60)), 0, 88, W, 4);

            // Title
            DrawStr(g, "TEA-Occ", new Font("Georgia", 34f, FontStyle.Bold),
                Color.FromArgb(245, 240, 220), W / 2, 16, center: true);
            DrawStr(g, "Test of Everyday Attention  —  Occupational",
                new Font("Georgia", 12f, FontStyle.Italic),
                Color.FromArgb(190, 185, 165), W / 2, 58, center: true);

            // Subtitle
            DrawStr(g, "Select a subtest to begin",
                new Font("Georgia", 11f), Color.FromArgb(90, 80, 65), W / 2, 108, center: true);

            // Subtest buttons
            var tests = new[] {
            ("1", "Phone Search",       "Selective Attention",  "Find target codes in a phone directory",         AppPhase.PhoneSearch),
            ("2", "Lottery Task",       "Sustained Attention",  "Identify winning lottery tickets",               AppPhase.Lottery),
            ("3", "Elevator Counting",  "Working Memory",       "Count the number of floor stops from tones",     AppPhase.ElevatorCount),
            ("4", "Map Search",         "Selective Attention",  "Locate target symbols on a symbol map",          AppPhase.MapSearch),
            ("5", "Dual Task",          "Divided Attention",    "Track a moving target while monitoring tones",   AppPhase.DualTask),
        };

            int cardW = 380, cardH = 86, gap = 12;
            int totalH = tests.Length * (cardH + gap);
            int startY = (H - totalH) / 2 + 30;

            for (int i = 0; i < tests.Length; i++)
            {
                var t = tests[i];
                int cx = W / 2, cy = startY + i * (cardH + gap);
                DrawMenuCard(g, cx - cardW / 2, cy, cardW, cardH, t.Item1, t.Item2, t.Item3, t.Item4,
                    completedTests.Contains(t.Item2), t.Item5);
            }

            // Run all / Final report
            if (completedTests.Count >= 2)
            {
                int btnY = startY + tests.Length * (cardH + gap) + 16;
                DrawButton(g, W / 2 - 130, btnY, 260, 40,
                    "VIEW FINAL REPORT", Color.FromArgb(38, 50, 70), Color.White, 11f);
            }

            // Footer
            DrawStr(g, "Click a subtest card to begin  ·  Keyboard shortcuts: 1–5",
                new Font("Georgia", 8.5f), Color.FromArgb(160, 150, 130), W / 2, H - 24, center: true);
        }

        void DrawMenuCard(Graphics g, int x, int y, int w, int h,
            string num, string name, string domain, string desc, bool done, AppPhase target)
        {
            Color bg = done ? Color.FromArgb(235, 248, 235) : Color.White;
            Color border = done ? Color.FromArgb(100, 160, 100) : Color.FromArgb(200, 195, 185);
            Color accent = Color.FromArgb(38, 50, 70);

            g.FillRectangle(new SolidBrush(bg), x, y, w, h);
            g.DrawRectangle(new Pen(border, 1), x, y, w, h);
            g.FillRectangle(new SolidBrush(accent), x, y, 6, h);

            // Number badge
            g.FillEllipse(new SolidBrush(Color.FromArgb(200, 160, 60)), x + 18, y + h / 2 - 16, 32, 32);
            DrawStr(g, num, new Font("Georgia", 13f, FontStyle.Bold), Color.White, x + 34, y + h / 2 - 10, center: true);

            // Name + domain
            DrawStr(g, name, new Font("Georgia", 13f, FontStyle.Bold),
                Color.FromArgb(38, 50, 70), x + 64, y + 14);
            DrawStr(g, domain, new Font("Georgia", 9.5f, FontStyle.Italic),
                Color.FromArgb(130, 110, 80), x + 64, y + 34);
            DrawStr(g, desc, new Font("Georgia", 9f),
                Color.FromArgb(100, 95, 85), x + 64, y + 54);

            if (done)
            {
                DrawStr(g, "✓ Complete", new Font("Georgia", 9f, FontStyle.Bold),
                    Color.FromArgb(80, 140, 80), x + w - 90, y + h / 2 - 8);
            }
            else
            {
                DrawStr(g, "▶ Start", new Font("Georgia", 9f),
                    Color.FromArgb(160, 140, 100), x + w - 70, y + h / 2 - 8);
            }

            // Click handler via mouse
            RegisterClickZone(x, y, w, h, () => LaunchSubtest(target));
        }

        // ─────────────────────────────────────────────────────────────
        //  CLICK ZONE REGISTRY
        // ─────────────────────────────────────────────────────────────
        List<(Rectangle rect, Action action)> clickZones = new();

        void RegisterClickZone(int x, int y, int w, int h, Action action)
        {
            clickZones.Add((new Rectangle(x, y, w, h), action));
        }

        void ClearClickZones() => clickZones.Clear();

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            foreach (var z in clickZones)
                if (z.rect.Contains(e.Location)) { z.action(); return; }
        }

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST LAUNCHER
        // ─────────────────────────────────────────────────────────────
        void LaunchSubtest(AppPhase p)
        {
            ClearClickZones();
            StopAllTimers();
            ClearPanels();
            switch (p)
            {
                case AppPhase.PhoneSearch: StartPhoneSearch(); break;
                case AppPhase.Lottery: StartLottery(); break;
                case AppPhase.ElevatorCount: StartElevator(); break;
                case AppPhase.MapSearch: StartMapSearch(); break;
                case AppPhase.DualTask: StartDualTask(); break;
                case AppPhase.FinalReport: DrawFinalReportScreen(); break;
            }
        }

        void OnGlobalKey(object sender, KeyEventArgs e)
        {
            if (phase == AppPhase.MainMenu)
            {
                if (e.KeyCode == Keys.D1) LaunchSubtest(AppPhase.PhoneSearch);
                if (e.KeyCode == Keys.D2) LaunchSubtest(AppPhase.Lottery);
                if (e.KeyCode == Keys.D3) LaunchSubtest(AppPhase.ElevatorCount);
                if (e.KeyCode == Keys.D4) LaunchSubtest(AppPhase.MapSearch);
                if (e.KeyCode == Keys.D5) LaunchSubtest(AppPhase.DualTask);
                if (e.KeyCode == Keys.R && completedTests.Count >= 2) DrawFinalReportScreen();
            }
            if (e.KeyCode == Keys.Escape && phase != AppPhase.MainMenu) ShowMainMenu();
            if (phase == AppPhase.DualTask && e.KeyCode == Keys.Space) DtHandleSpacebar();
        }

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 1: PHONE SEARCH
        // ─────────────────────────────────────────────────────────────
        void StartPhoneSearch()
        {
            phase = AppPhase.PhoneSearch;
            psHits = psMisses = psFalseAlarms = psTotalTargets = 0;
            psClicked.Clear();
            psTimeLeft = PS_TIME_SEC;

            // Generate target code (2 digits)
            psTargetCode = rng.Next(10, 100).ToString();

            // Build grid of phone entries "Name  XX-XXXX"
            psGrid.Clear();
            for (int r = 0; r < PS_ROWS; r++)
                for (int c = 0; c < PS_COLS; c++)
                {
                    bool isTarget = rng.NextDouble() < 0.20;
                    string code = isTarget ? psTargetCode : GenerateDistractorCode();
                    string name = RandomName();
                    string entry = $"{name}  {code}-{rng.Next(1000, 9999)}";
                    psGrid.Add((r, c, entry, isTarget));
                    if (isTarget) psTotalTargets++;
                }

            // Build UI panel
            psPanel = new Panel
            {
                BackColor = Color.FromArgb(252, 250, 245),
                Bounds = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height)
            };
            Controls.Add(psPanel);
            psPanel.BringToFront();
            BuildPhoneSearchUI();
            psTimer.Start();
            psStartTime = DateTime.Now;
        }

        string GenerateDistractorCode()
        {
            string code;
            do { code = rng.Next(10, 100).ToString(); } while (code == psTargetCode);
            return code;
        }

        string RandomName()
        {
            string[] first = { "Adams","Baker","Clark","Davis","Evans","Fox","Grant",
                           "Hill","Irwin","Jones","King","Lane","Moore","Nash",
                           "Owen","Park","Quinn","Reed","Shaw","Todd","Upton",
                           "Vale","Ward","York","Zane","Hart","Bond","Cole" };
            string[] init = { "A", "B", "C", "D", "E", "F", "G", "H", "J", "K", "L", "M", "N", "P", "R", "S", "T", "W" };
            return $"{first[rng.Next(first.Length)]} {init[rng.Next(init.Length)]}.";
        }

        void BuildPhoneSearchUI()
        {
            psPanel.Controls.Clear();

            // Header
            var hdr = new Panel { BackColor = Color.FromArgb(38, 50, 70), Dock = DockStyle.Top, Height = 56 };
            psPanel.Controls.Add(hdr);

            var titleLbl = new Label
            {
                Text = "Phone Search  —  Selective Attention",
                ForeColor = Color.FromArgb(245, 240, 220),
                Font = new Font("Georgia", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 14)
            };
            hdr.Controls.Add(titleLbl);

            var timerLbl = new Label
            {
                Name = "psTimerLbl",
                Text = FormatTime(psTimeLeft),
                ForeColor = Color.FromArgb(200, 160, 60),
                Font = new Font("Consolas", 18f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(psPanel.Width - 120, 12)
            };
            hdr.Controls.Add(timerLbl);
            psTimer.Tick += (s, e) => { if (timerLbl != null && !timerLbl.IsDisposed) timerLbl.Text = FormatTime(psTimeLeft); };

            // Target indicator
            var targetBar = new Panel { BackColor = Color.FromArgb(255, 248, 220), Height = 38, Dock = DockStyle.None };
            targetBar.Location = new Point(0, 56); targetBar.Width = psPanel.Width;
            psPanel.Controls.Add(targetBar);
            var targetLbl = new Label
            {
                Text = $"Find all entries with code:   {psTargetCode}   — click each one you find",
                ForeColor = Color.FromArgb(38, 50, 70),
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 10)
            };
            targetBar.Controls.Add(targetLbl);

            // Scrollable grid
            var scroll = new Panel
            {
                AutoScroll = true,
                Location = new Point(0, 94),
                Size = new Size(psPanel.Width, psPanel.Height - 94),
                BackColor = Color.FromArgb(252, 250, 245)
            };
            psPanel.Controls.Add(scroll);

            int cellW = (psPanel.Width - 40) / PS_COLS;
            int cellH = 28;

            foreach (var item in psGrid)
            {
                int idx = item.row * PS_COLS + item.col;
                var btn = new Button
                {
                    Text = item.entry,
                    Tag = idx,
                    Size = new Size(cellW - 4, cellH - 2),
                    Location = new Point(item.col * cellW + 20, item.row * cellH + 4),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.White,
                    ForeColor = Color.FromArgb(40, 40, 40),
                    Font = new Font("Consolas", 8.5f),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Cursor = Cursors.Hand
                };
                btn.FlatAppearance.BorderColor = Color.FromArgb(210, 205, 195);
                btn.FlatAppearance.BorderSize = 1;
                btn.Click += PsButtonClick;
                scroll.Controls.Add(btn);
            }
            scroll.AutoScrollMinSize = new Size(psPanel.Width - 20, PS_ROWS * cellH + 20);
        }

        void PsButtonClick(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            int idx = (int)btn.Tag;
            if (psClicked.Contains(idx)) return;
            psClicked.Add(idx);

            var item = psGrid[idx];
            if (item.isTarget)
            {
                psHits++;
                btn.BackColor = Color.FromArgb(200, 240, 200);
                btn.ForeColor = Color.FromArgb(30, 100, 30);
            }
            else
            {
                psFalseAlarms++;
                btn.BackColor = Color.FromArgb(250, 200, 200);
                btn.ForeColor = Color.FromArgb(160, 30, 30);
            }
        }

        void EndPhoneSearch()
        {
            psTimer.Stop();
            psMisses = psTotalTargets - psHits;
            double score = psTotalTargets > 0 ? (double)psHits / psTotalTargets * 100 : 0;
            score = Math.Max(0, score - psFalseAlarms * 3);
            scores["Phone Search"] = score;
            if (!completedTests.Contains("Phone Search")) completedTests.Add("Phone Search");
            phase = AppPhase.PhoneSearchResults;
            ClearPanels();
            ShowSubtestResults("Phone Search", "Selective Attention",
                new[] {
                ($"Targets found", $"{psHits} / {psTotalTargets}"),
                ($"Missed", $"{psMisses}"),
                ($"False alarms", $"{psFalseAlarms}"),
                ($"Score", $"{score:F0} / 100"),
                }, score);
        }

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 2: LOTTERY
        // ─────────────────────────────────────────────────────────────
        void StartLottery()
        {
            phase = AppPhase.Lottery;
            lotHits = lotMisses = lotFalse = 0;
            lotClicked.Clear();
            lotTimeLeft = LOT_TIME_SEC;

            // 3 winning numbers 1-50
            lotWinningNums = Enumerable.Range(1, 50).OrderBy(_ => rng.Next()).Take(3).ToArray();

            // Generate tickets — guarantee 5–8 winners seeded at random positions
            lotTickets.Clear();
            int guaranteedWinners = rng.Next(5, 9);
            var winnerSlots = Enumerable.Range(0, LOT_TICKETS)
                                        .OrderBy(_ => rng.Next())
                                        .Take(guaranteedWinners)
                                        .ToHashSet();

            for (int i = 0; i < LOT_TICKETS; i++)
            {
                int[] nums;
                if (winnerSlots.Contains(i))
                {
                    // Build a winning ticket: include all 3 winning numbers + 3 random others
                    var others = Enumerable.Range(1, 50)
                                           .Where(n => !lotWinningNums.Contains(n))
                                           .OrderBy(_ => rng.Next())
                                           .Take(3)
                                           .ToArray();
                    nums = lotWinningNums.Concat(others).OrderBy(_ => rng.Next()).ToArray();
                }
                else
                {
                    // Non-winning ticket: pick 6 numbers ensuring NOT all 3 winners present
                    do
                    {
                        nums = Enumerable.Range(1, 50).OrderBy(_ => rng.Next()).Take(6).ToArray();
                    } while (lotWinningNums.All(w => nums.Contains(w)));
                }

                bool isWinner = lotWinningNums.All(w => nums.Contains(w));
                lotTickets.Add((nums, isWinner));
            }

            BuildLotteryUI();
            lotTimer.Start();
        }

        void BuildLotteryUI()
        {
            lotPanel = new Panel
            {
                BackColor = Color.FromArgb(252, 250, 245),
                Bounds = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height)
            };
            Controls.Add(lotPanel);
            lotPanel.BringToFront();

            var hdr = new Panel { BackColor = Color.FromArgb(38, 50, 70), Dock = DockStyle.Top, Height = 56 };
            lotPanel.Controls.Add(hdr);
            hdr.Controls.Add(new Label
            {
                Text = "Lottery Task  —  Sustained Attention",
                ForeColor = Color.FromArgb(245, 240, 220),
                Font = new Font("Georgia", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 14)
            });

            var timerLbl = new Label
            {
                Text = FormatTime(lotTimeLeft),
                ForeColor = Color.FromArgb(200, 160, 60),
                Font = new Font("Consolas", 18f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(ClientSize.Width - 120, 12)
            };
            hdr.Controls.Add(timerLbl);
            lotTimer.Tick += (s, e) => { if (!timerLbl.IsDisposed) timerLbl.Text = FormatTime(lotTimeLeft); };

            // Winning numbers bar
            var winBar = new Panel { BackColor = Color.FromArgb(255, 248, 220), Height = 44, Dock = DockStyle.None };
            winBar.Location = new Point(0, 56); winBar.Width = lotPanel.Width;
            lotPanel.Controls.Add(winBar);

            string wn = string.Join("   ", lotWinningNums.Select(n => $"[{n:D2}]"));
            winBar.Controls.Add(new Label
            {
                Text = $"Winning numbers:  {wn}    —  Click every ticket that contains ALL three",
                ForeColor = Color.FromArgb(38, 50, 70),
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 12)
            });

            var scroll = new Panel
            {
                AutoScroll = true,
                Location = new Point(0, 100),
                Size = new Size(lotPanel.Width, lotPanel.Height - 100),
                BackColor = Color.FromArgb(252, 250, 245)
            };
            lotPanel.Controls.Add(scroll);

            int cols = 4;
            int gap = 10;
            int cardW = (scroll.Width - (cols + 1) * gap) / cols;
            int cardH = 90;

            for (int i = 0; i < lotTickets.Count; i++)
            {
                var ticket = lotTickets[i];
                int col = i % cols;
                int row = i / cols;
                int cx = gap + col * (cardW + gap);
                int cy = gap + row * (cardH + gap);

                int capturedIdx = i;
                var capturedTicket = ticket;


                var card = new Panel
                {
                    Tag = capturedIdx,
                    Size = new Size(cardW, cardH),
                    Location = new Point(cx, cy),
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    Cursor = Cursors.Hand
                };

                // Draw everything via Paint for reliable rendering
                card.Paint += (s, pe) =>
                {
                    var g = pe.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    int cw = card.Width, ch = card.Height;

                    // Background (may have been changed on click)
                    g.FillRectangle(new SolidBrush(card.BackColor), 0, 0, cw, ch);

                    // Ticket header
                    var hdrFont = new Font("Consolas", 8f, FontStyle.Bold);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), 0, 0, cw, 18);
                    var ht = g.MeasureString($"TICKET {capturedIdx + 1:D2}", hdrFont);
                    g.DrawString($"TICKET {capturedIdx + 1:D2}", hdrFont,
                        Brushes.White, cw / 2f - ht.Width / 2f, 2f);

                    // Draw 6 number bubbles in 2 rows of 3
                    int[] nums = capturedTicket.nums;
                    int bubbleW = (cw - 16) / 3;
                    int bubbleH = 28;
                    int startX = 8;

                    for (int n = 0; n < 6; n++)
                    {
                        int bCol = n % 3;
                        int bRow = n / 3;
                        int bx = startX + bCol * bubbleW;
                        int by = 22 + bRow * (bubbleH + 4);

                        Color bgCol = Color.FromArgb(235, 232, 225);
                        Color fgCol = Color.FromArgb(40, 40, 40);

                        g.FillRectangle(new SolidBrush(bgCol), bx + 1, by + 1, bubbleW - 6, bubbleH - 4);

                        var nf = new Font("Consolas", 9.5f, FontStyle.Regular);
                        var ns = g.MeasureString($"{nums[n]:D2}", nf);
                        g.DrawString($"{nums[n]:D2}", nf, new SolidBrush(fgCol),
                            bx + (bubbleW - 4) / 2f - ns.Width / 2f,
                            by + bubbleH / 2f - ns.Height / 2f);
                    }
                };

                card.MouseClick += (s2, e2) => LotCardClick(capturedIdx, card);
                scroll.Controls.Add(card);
            }

            int totalRows = (int)Math.Ceiling((double)LOT_TICKETS / cols);
            scroll.AutoScrollMinSize = new Size(scroll.Width - 20, totalRows * (cardH + gap) + gap);
        }

        void LotCardClick(int idx, Panel card)
        {
            if (lotClicked.Contains(idx)) return;
            lotClicked.Add(idx);
            var t = lotTickets[idx];
            if (t.isWinner)
            {
                lotHits++;
                card.BackColor = Color.FromArgb(210, 245, 210);
            }
            else
            {
                lotFalse++;
                card.BackColor = Color.FromArgb(250, 210, 210);
            }
            card.Invalidate(); // trigger repaint with new BackColor
        }

        void EndLottery()
        {
            lotTimer.Stop();
            int totalWinners = lotTickets.Count(t => t.isWinner);
            lotMisses = totalWinners - lotHits;
            double score = totalWinners > 0 ? (double)lotHits / totalWinners * 100 : 0;
            score = Math.Max(0, score - lotFalse * 5);
            scores["Lottery"] = score;
            if (!completedTests.Contains("Lottery")) completedTests.Add("Lottery");
            phase = AppPhase.LotteryResults;
            ClearPanels();
            ShowSubtestResults("Lottery Task", "Sustained Attention",
                new[] {
                ("Total winning tickets", $"{totalWinners}"),
                ("Correctly identified", $"{lotHits}"),
                ("Missed", $"{lotMisses}"),
                ("False alarms", $"{lotFalse}"),
                ("Score", $"{score:F0} / 100"),
                }, score);
        }

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 3: ELEVATOR COUNTING
        // ─────────────────────────────────────────────────────────────
        void StartElevator()
        {
            phase = AppPhase.ElevatorCount;
            elCurrentSeq = 0;
            elAnswers.Clear();
            elSequenceLengths = Enumerable.Range(0, EL_SEQUENCES)
                .Select(_ => rng.Next(3, 9)).ToArray();

            elPanel = new Panel
            {
                BackColor = Color.FromArgb(245, 243, 238),
                Bounds = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height)
            };
            Controls.Add(elPanel);
            elPanel.BringToFront();
            BuildElevatorUI();

            // Slight delay before first sequence
            var startDelay = new System.Windows.Forms.Timer { Interval = 1200 };
            startDelay.Tick += (s, e) => { startDelay.Stop(); StartNextElSequence(); };
            startDelay.Start();
        }

        void BuildElevatorUI()
        {
            elPanel.Controls.Clear();

            var hdr = new Panel { BackColor = Color.FromArgb(38, 50, 70), Dock = DockStyle.Top, Height = 56 };
            elPanel.Controls.Add(hdr);
            hdr.Controls.Add(new Label
            {
                Text = "Elevator Counting  —  Working Memory",
                ForeColor = Color.FromArgb(245, 240, 220),
                Font = new Font("Georgia", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 14)
            });

            int W = elPanel.Width, H = elPanel.Height;

            elPromptLabel = new Label
            {
                Text = $"Listen to the tones.\nCount how many times the elevator stops.\nSequence 1 of {EL_SEQUENCES}",
                ForeColor = Color.FromArgb(38, 50, 70),
                Font = new Font("Georgia", 14f),
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(W - 80, 120),
                Location = new Point(40, 80)
            };
            elPanel.Controls.Add(elPromptLabel);

            // Visual tone indicator (flash box)
            var toneBox = new Panel
            {
                Name = "ToneBox",
                Size = new Size(120, 120),
                Location = new Point(W / 2 - 60, 220),
                BackColor = Color.FromArgb(210, 205, 195)
            };
            elPanel.Controls.Add(toneBox);

            var toneLbl = new Label
            {
                Name = "ToneLbl",
                Text = "●",
                ForeColor = Color.FromArgb(130, 125, 115),
                Font = new Font("Georgia", 48f),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            toneBox.Controls.Add(toneLbl);

            // Answer input (hidden initially)
            elAnswerBox = new TextBox
            {
                Font = new Font("Georgia", 22f),
                Size = new Size(100, 50),
                Location = new Point(W / 2 - 50, 380),
                TextAlign = HorizontalAlignment.Center,
                Visible = false,
                MaxLength = 2
            };
            elPanel.Controls.Add(elAnswerBox);

            elSubmitBtn = new Button
            {
                Text = "Confirm",
                Size = new Size(110, 38),
                Location = new Point(W / 2 - 55, 440),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(38, 50, 70),
                ForeColor = Color.White,
                Font = new Font("Georgia", 11f),
                Visible = false,
                Cursor = Cursors.Hand
            };
            elSubmitBtn.FlatAppearance.BorderSize = 0;
            elSubmitBtn.Click += ElSubmit;
            elPanel.Controls.Add(elSubmitBtn);

            var progressLbl = new Label
            {
                Name = "ElProgress",
                Text = $"0 / {EL_SEQUENCES} sequences complete",
                ForeColor = Color.FromArgb(120, 110, 90),
                Font = new Font("Georgia", 9.5f),
                AutoSize = true,
                Location = new Point(W / 2 - 100, H - 50)
            };
            elPanel.Controls.Add(progressLbl);
        }

        void StartNextElSequence()
        {
            if (elCurrentSeq >= EL_SEQUENCES) { EndElevator(); return; }

            elCurrentToneIdx = 0;
            elAwaitingAnswer = false;
            elPlaying = true;

            UpdateElPrompt($"Sequence {elCurrentSeq + 1} of {EL_SEQUENCES}\nListen carefully…", playing: true);
            HideElInput();
            elToneTimer.Start();
        }

        void ElToneTick(object sender, EventArgs e)
        {
            if (elCurrentToneIdx >= elSequenceLengths[elCurrentSeq])
            {
                elToneTimer.Stop();
                elPlaying = false;
                FlashToneBox(false);
                elPauseTimer.Start(); // wait then ask
                                      // Actually ask immediately after short pause
                var askTimer = new System.Windows.Forms.Timer { Interval = 800 };
                askTimer.Tick += (s2, e2) => { askTimer.Stop(); AskElAnswer(); };
                askTimer.Start();
                return;
            }

            FlashToneBox(true);
            // Play a distinct elevator "ding" tone
            System.Threading.Tasks.Task.Run(() =>
            {
                try { Console.Beep(880, 180); } catch { }
            });
            elCurrentToneIdx++;

            var offTimer = new System.Windows.Forms.Timer { Interval = 300 };
            offTimer.Tick += (s2, e2) => { offTimer.Stop(); FlashToneBox(false); };
            offTimer.Start();
        }

        void FlashToneBox(bool on)
        {
            if (elPanel == null || elPanel.IsDisposed) return;
            var toneBox = elPanel.Controls.Find("ToneBox", true).FirstOrDefault() as Panel;
            var toneLbl = elPanel.Controls.Find("ToneLbl", true).FirstOrDefault() as Label;
            if (toneBox == null) return;
            toneBox.BackColor = on ? Color.FromArgb(200, 160, 60) : Color.FromArgb(210, 205, 195);
            if (toneLbl != null) toneLbl.ForeColor = on ? Color.White : Color.FromArgb(130, 125, 115);
        }

        void AskElAnswer()
        {
            elAwaitingAnswer = true;
            UpdateElPrompt($"How many stops did the elevator make?\n(Sequence {elCurrentSeq + 1} of {EL_SEQUENCES})", playing: false);
            ShowElInput();
        }

        void ElSubmit(object sender, EventArgs e)
        {
            if (!int.TryParse(elAnswerBox.Text.Trim(), out int ans)) return;
            elAnswers.Add((elSequenceLengths[elCurrentSeq], ans));
            elCurrentSeq++;

            var prog = elPanel.Controls.Find("ElProgress", true).FirstOrDefault() as Label;
            if (prog != null) prog.Text = $"{elCurrentSeq} / {EL_SEQUENCES} sequences complete";

            elAnswerBox.Text = "";
            HideElInput();
            elPauseTimer.Stop();

            if (elCurrentSeq >= EL_SEQUENCES) EndElevator();
            else
            {
                UpdateElPrompt($"Good. Get ready for sequence {elCurrentSeq + 1}…", playing: false);
                var d = new System.Windows.Forms.Timer { Interval = 1500 };
                d.Tick += (s2, e2) => { d.Stop(); StartNextElSequence(); };
                d.Start();
            }
        }

        void UpdateElPrompt(string text, bool playing)
        {
            if (elPromptLabel != null && !elPromptLabel.IsDisposed)
                elPromptLabel.Text = text;
        }

        void ShowElInput()
        {
            if (elAnswerBox != null) { elAnswerBox.Visible = true; elAnswerBox.Focus(); }
            if (elSubmitBtn != null) elSubmitBtn.Visible = true;
        }

        void HideElInput()
        {
            if (elAnswerBox != null) elAnswerBox.Visible = false;
            if (elSubmitBtn != null) elSubmitBtn.Visible = false;
        }

        void EndElevator()
        {
            elToneTimer.Stop(); elPauseTimer.Stop();
            int correct = elAnswers.Count(a => a.correct == a.given);
            double score = elAnswers.Count > 0 ? (double)correct / elAnswers.Count * 100 : 0;

            // Mean absolute error
            double mae = elAnswers.Count > 0
                ? elAnswers.Average(a => Math.Abs(a.correct - a.given)) : 0;

            scores["Elevator"] = score;
            if (!completedTests.Contains("Elevator Counting")) completedTests.Add("Elevator Counting");
            phase = AppPhase.ElevatorResults;
            ClearPanels();

            var details = elAnswers.Select((a, i) =>
                ($"Sequence {i + 1}", $"Correct: {a.correct}  |  You said: {a.given}  {(a.correct == a.given ? "✓" : "✗")}")).ToArray();

            ShowSubtestResults("Elevator Counting", "Working Memory",
                new[] {
                ("Sequences correct", $"{correct} / {EL_SEQUENCES}"),
                ("Mean error", $"{mae:F1} floors"),
                ("Score", $"{score:F0} / 100"),
                }.Concat(details).ToArray(), score);
        }

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 4: MAP SEARCH
        // ─────────────────────────────────────────────────────────────
        void StartMapSearch()
        {
            phase = AppPhase.MapSearch;
            mapHits = mapMisses = mapFalse = mapTotalTargets = 0;
            mapClicked.Clear();
            mapTimeLeft = MAP_TIME_SEC;

            // Fill grid
            for (int r = 0; r < MAP_ROWS; r++)
                for (int c = 0; c < MAP_COLS; c++)
                {
                    bool isTarget = rng.NextDouble() < 0.18;
                    mapGrid[r, c] = isTarget ? MAP_TARGET : MAP_DISTRACTORS[rng.Next(MAP_DISTRACTORS.Length)];
                    if (isTarget) mapTotalTargets++;
                }

            mapPanel = new Panel
            {
                BackColor = Color.FromArgb(240, 238, 228),
                Bounds = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height)
            };
            Controls.Add(mapPanel);
            mapPanel.BringToFront();
            BuildMapUI();
            mapTimer.Start();
        }

        void BuildMapUI()
        {
            mapPanel.Controls.Clear();

            var hdr = new Panel { BackColor = Color.FromArgb(38, 50, 70), Dock = DockStyle.Top, Height = 56 };
            mapPanel.Controls.Add(hdr);
            hdr.Controls.Add(new Label
            {
                Text = "Map Search  —  Selective Attention",
                ForeColor = Color.FromArgb(245, 240, 220),
                Font = new Font("Georgia", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 14)
            });

            var timerLbl = new Label
            {
                Text = FormatTime(mapTimeLeft),
                ForeColor = Color.FromArgb(200, 160, 60),
                Font = new Font("Consolas", 18f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(ClientSize.Width - 120, 12)
            };
            hdr.Controls.Add(timerLbl);
            mapTimer.Tick += (s, e) => { if (!timerLbl.IsDisposed) timerLbl.Text = FormatTime(mapTimeLeft); };

            var instrBar = new Panel { BackColor = Color.FromArgb(255, 248, 220), Height = 38, Location = new Point(0, 56), Width = mapPanel.Width };
            mapPanel.Controls.Add(instrBar);
            instrBar.Controls.Add(new Label
            {
                Text = $"Find all  {MAP_TARGET}  (star) symbols and click them. Ignore all other symbols.",
                ForeColor = Color.FromArgb(38, 50, 70),
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 10)
            });

            // Map grid panel
            int cellW = (mapPanel.Width - 40) / MAP_COLS;
            int cellH = (mapPanel.Height - 100) / MAP_ROWS;
            cellW = Math.Max(cellW, 38); cellH = Math.Max(cellH, 34);

            var gridArea = new Panel
            {
                BackColor = Color.FromArgb(235, 228, 210),
                Location = new Point(20, 98),
                Size = new Size(MAP_COLS * cellW, MAP_ROWS * cellH),
                BorderStyle = BorderStyle.FixedSingle
            };
            mapPanel.Controls.Add(gridArea);

            for (int r = 0; r < MAP_ROWS; r++)
                for (int c = 0; c < MAP_COLS; c++)
                {
                    int idx = r * MAP_COLS + c;
                    char sym = mapGrid[r, c];
                    bool isTarget = sym == MAP_TARGET;

                    var btn = new Button
                    {
                        Text = sym.ToString(),
                        Tag = idx,
                        Size = new Size(cellW - 1, cellH - 1),
                        Location = new Point(c * cellW, r * cellH),
                        FlatStyle = FlatStyle.Flat,
                        BackColor = Color.FromArgb(242, 236, 218),
                        ForeColor = Color.FromArgb(50, 45, 38),
                        Font = new Font("Arial Unicode MS", isTarget ? 13f : 11f),
                        Cursor = Cursors.Hand
                    };
                    btn.FlatAppearance.BorderColor = Color.FromArgb(200, 193, 175);
                    btn.FlatAppearance.BorderSize = 1;
                    btn.Click += MapButtonClick;
                    gridArea.Controls.Add(btn);
                }
        }

        void MapButtonClick(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            int idx = (int)btn.Tag;
            if (mapClicked.Contains(idx)) return;
            mapClicked.Add(idx);
            int r = idx / MAP_COLS, c = idx % MAP_COLS;
            bool isTarget = mapGrid[r, c] == MAP_TARGET;
            if (isTarget) { mapHits++; btn.BackColor = Color.FromArgb(180, 230, 180); btn.ForeColor = Color.FromArgb(20, 90, 20); }
            else { mapFalse++; btn.BackColor = Color.FromArgb(240, 190, 190); btn.ForeColor = Color.FromArgb(140, 20, 20); }
        }

        void EndMapSearch()
        {
            mapTimer.Stop();
            mapMisses = mapTotalTargets - mapHits;
            double score = mapTotalTargets > 0 ? (double)mapHits / mapTotalTargets * 100 : 0;
            score = Math.Max(0, score - mapFalse * 3);
            scores["Map Search"] = score;
            if (!completedTests.Contains("Map Search")) completedTests.Add("Map Search");
            phase = AppPhase.MapSearchResults;
            ClearPanels();
            ShowSubtestResults("Map Search", "Selective Attention",
                new[] {
                ("Targets found", $"{mapHits} / {mapTotalTargets}"),
                ("Missed", $"{mapMisses}"),
                ("False alarms", $"{mapFalse}"),
                ("Score", $"{score:F0} / 100"),
                }, score);
        }

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST 5: DUAL TASK
        // ─────────────────────────────────────────────────────────────
        void StartDualTask()
        {
            phase = AppPhase.DualTask;
            dtTimeLeft = DT_DURATION_SEC;
            dtDotHits = dtDotMisses = dtToneHits = dtToneFalse = dtToneMisses = dtTotalTones = 0;
            dtToneActive = dtToneResponded = false;

            dtDotPos = new PointF(ClientSize.Width / 2f, ClientSize.Height / 2f);
            float speed = 2.8f;
            double angle = rng.NextDouble() * Math.PI * 2;
            dtDotVel = new PointF((float)(Math.Cos(angle) * speed), (float)(Math.Sin(angle) * speed));

            dtPanel = new Panel
            {
                BackColor = Color.FromArgb(20, 24, 32),
                Bounds = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height)
            };
            dtPanel.Paint += DtPanel_Paint;
            dtPanel.MouseClick += DtPanel_Click;
            Controls.Add(dtPanel);
            dtPanel.BringToFront();

            dtTimer.Start();
            dtMoveTimer.Start();
            dtToneTimer.Start();
        }

        void DtPanel_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int W = dtPanel.Width, H = dtPanel.Height;

            // Header
            g.FillRectangle(new SolidBrush(Color.FromArgb(28, 34, 46)), 0, 0, W, 52);
            DrawStr(g, "Dual Task  —  Divided Attention",
                new Font("Georgia", 13f, FontStyle.Bold), Color.FromArgb(245, 240, 220), 20, 14);
            DrawStr(g, $"{FormatTime(dtTimeLeft)}",
                new Font("Consolas", 18f, FontStyle.Bold), Color.FromArgb(200, 160, 60), W - 110, 12);

            // Instructions at top
            DrawStr(g, "CLICK the white dot  ·  Press SPACEBAR when yellow flash appears",
                new Font("Georgia", 9.5f), Color.FromArgb(140, 150, 170), W / 2, 58, center: true);

            // Tone indicator
            if (dtToneActive)
            {
                g.FillRectangle(new SolidBrush(Color.FromArgb(220, 180, 30)), W / 2 - 70, 74, 140, 28);
                DrawStr(g, "▶ TONE! Press SPACE ◀",
                    new Font("Georgia", 10f, FontStyle.Bold), Color.FromArgb(20, 18, 10), W / 2, 78, center: true);
            }

            // Moving dot
            float dotR = 18;
            g.FillEllipse(new SolidBrush(Color.White), dtDotPos.X - dotR, dtDotPos.Y - dotR, dotR * 2, dotR * 2);
            g.DrawEllipse(new Pen(Color.FromArgb(200, 195, 185), 2), dtDotPos.X - dotR, dtDotPos.Y - dotR, dotR * 2, dotR * 2);

            // Score overlay
            int sy = H - 50;
            DrawStr(g, $"Dot hits: {dtDotHits}   Tone hits: {dtToneHits}   Tone misses: {dtToneMisses}   False: {dtToneFalse}",
                new Font("Consolas", 9f), Color.FromArgb(80, 100, 120), W / 2, sy, center: true);

            // ESC hint
            DrawStr(g, "ESC = end early", new Font("Georgia", 8f),
                Color.FromArgb(50, 60, 80), W - 110, H - 22);
        }

        void DtMoveDot(object sender, EventArgs e)
        {
            if (dtPanel == null || dtPanel.IsDisposed) return;
            int W = dtPanel.Width, H = dtPanel.Height;
            float dotR = 18;

            dtDotPos.X += dtDotVel.X;
            dtDotPos.Y += dtDotVel.Y;

            if (dtDotPos.X - dotR < 0 || dtDotPos.X + dotR > W) dtDotVel.X = -dtDotVel.X;
            if (dtDotPos.Y - dotR < 52 || dtDotPos.Y + dotR > H) dtDotVel.Y = -dtDotVel.Y;

            dtDotPos = new PointF(
                Math.Max(dotR, Math.Min(W - dotR, dtDotPos.X)),
                Math.Max(52 + dotR, Math.Min(H - dotR, dtDotPos.Y)));

            dtPanel.Invalidate();
        }

        void DtToneTick(object sender, EventArgs e)
        {
            dtToneTimer.Stop();
            dtTotalTones++;
            dtToneActive = true;
            dtToneResponded = false;
            dtToneShownAt = DateTime.Now;
            // Play audible tone on a background thread so UI doesn't block
            System.Threading.Tasks.Task.Run(() =>
            {
                try { Console.Beep(660, 400); } catch { }
            });
            dtToneFlash.Start();
            dtPanel.Invalidate();
        }

        void DtHandleSpacebar()
        {
            if (!dtToneActive || dtToneResponded) { dtToneFalse++; return; }
            dtToneHits++;
            dtToneResponded = true;
            System.Threading.Tasks.Task.Run(() =>
            {
                try { Console.Beep(1047, 100); } catch { }  // short high confirm beep
            });
            dtToneFlash.Stop();
            dtToneActive = false;
            dtToneTimer.Interval = 2500 + rng.Next(3500);
            dtToneTimer.Start();
            dtPanel.Invalidate();
        }

        void DtPanel_Click(object sender, MouseEventArgs e)
        {
            float dotR = 18;
            float dx = e.X - dtDotPos.X, dy = e.Y - dtDotPos.Y;
            if (Math.Sqrt(dx * dx + dy * dy) <= dotR + 12)
            {
                dtDotHits++;
                // Slight speed bump and direction change as reward
                double a = rng.NextDouble() * Math.PI * 2;
                float speed = 2.5f + (float)(rng.NextDouble() * 1.5);
                dtDotVel = new PointF((float)(Math.Cos(a) * speed), (float)(Math.Sin(a) * speed));
            }
            else dtDotMisses++;
            dtPanel.Invalidate();
        }

        void EndDualTask()
        {
            dtTimer.Stop(); dtMoveTimer.Stop(); dtToneTimer.Stop(); dtToneFlash.Stop();
            int toneTotal = dtToneHits + dtToneMisses;
            double toneScore = toneTotal > 0 ? (double)dtToneHits / toneTotal * 100 : 0;
            double dotScore = (dtDotHits + dtDotMisses) > 0
                ? (double)dtDotHits / (dtDotHits + dtDotMisses) * 100 : 0;
            double combined = (toneScore + dotScore) / 2.0;

            scores["Dual Task"] = combined;
            if (!completedTests.Contains("Dual Task")) completedTests.Add("Dual Task");
            phase = AppPhase.DualTaskResults;
            ClearPanels();
            ShowSubtestResults("Dual Task", "Divided Attention",
                new[] {
                ("Dot hits", $"{dtDotHits}"),
                ("Dot misses (missed clicks)", $"{dtDotMisses}"),
                ("Dot accuracy", $"{dotScore:F1}%"),
                ("Tone detections", $"{dtToneHits} / {dtTotalTones}"),
                ("Tone false alarms", $"{dtToneFalse}"),
                ("Tone accuracy", $"{toneScore:F1}%"),
                ("Combined score", $"{combined:F0} / 100"),
                }, combined);
        }

        // ─────────────────────────────────────────────────────────────
        //  SUBTEST RESULTS PANEL (shared)
        // ─────────────────────────────────────────────────────────────
        void ShowSubtestResults(string name, string domain,
            (string label, string value)[] rows, double score)
        {
            ClearPanels();
            ClearClickZones();

            int W = ClientSize.Width, H = ClientSize.Height;
            int bx = W / 2 - 220, by = 280, bw = 440;
            int backBtnY = by + rows.Length * 30 + 44;

            var p = new Panel
            {
                BackColor = Color.FromArgb(245, 243, 238),
                Bounds = new Rectangle(0, 0, W, H)
            };

            p.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int pw = p.Width, ph = p.Height;

                // Header
                g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), 0, 0, pw, 80);
                g.FillRectangle(new SolidBrush(Color.FromArgb(200, 160, 60)), 0, 78, pw, 3);
                DrawStr(g, $"{name}  —  Results", new Font("Georgia", 16f, FontStyle.Bold),
                    Color.FromArgb(245, 240, 220), pw / 2, 16, center: true);
                DrawStr(g, domain, new Font("Georgia", 11f, FontStyle.Italic),
                    Color.FromArgb(180, 175, 155), pw / 2, 48, center: true);

                // Score ring
                DrawScoreRing(g, pw / 2 - 70, 100, 140, (float)score);

                // Stats box
                int lbx = pw / 2 - 220;
                g.FillRectangle(new SolidBrush(Color.White), lbx, by, bw, rows.Length * 30 + 20);
                g.DrawRectangle(new Pen(Color.FromArgb(210, 205, 195)), lbx, by, bw, rows.Length * 30 + 20);

                for (int i = 0; i < rows.Length; i++)
                {
                    int ry = by + 14 + i * 30;
                    bool isScore = rows[i].label.ToLower().Contains("score") || rows[i].label.ToLower().Contains("combined");
                    Color vc = isScore ? ScoreColor((float)score) : Color.FromArgb(40, 40, 40);
                    DrawStr(g, rows[i].label, new Font("Georgia", 10f),
                        Color.FromArgb(90, 80, 65), lbx + 20, ry);
                    DrawStr(g, rows[i].value, new Font("Georgia", 10f, FontStyle.Bold),
                        vc, lbx + bw - 20 - g.MeasureString(rows[i].value, new Font("Georgia", 10f)).Width, ry);
                    if (i < rows.Length - 1)
                        g.DrawLine(new Pen(Color.FromArgb(230, 225, 215)), lbx + 10, ry + 24, lbx + bw - 10, ry + 24);
                }
            };

            // Back button as real WinForms Button (not painted)
            var backBtn = new Button
            {
                Text = "← BACK TO MENU",
                Size = new Size(260, 44),
                Location = new Point(W / 2 - 130, backBtnY),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(38, 50, 70),
                ForeColor = Color.White,
                Font = new Font("Georgia", 12f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            backBtn.FlatAppearance.BorderSize = 0;
            backBtn.Click += (s, e) => ShowMainMenu();
            p.Controls.Add(backBtn);

            Controls.Add(p);
            p.BringToFront();
            p.Invalidate();
        }

        void DrawScoreRing(Graphics g, int x, int y, int size, float score)
        {
            // Background ring
            g.DrawEllipse(new Pen(Color.FromArgb(220, 215, 205), 12), x + 6, y + 6, size - 12, size - 12);
            // Score arc
            float sweep = 360f * score / 100f;
            g.DrawArc(new Pen(ScoreColor(score), 12), x + 6, y + 6, size - 12, size - 12, -90, sweep);
            // Score text
            string pct = $"{score:F0}";
            var bf = new Font("Georgia", 26f, FontStyle.Bold);
            var bs = g.MeasureString(pct, bf);
            g.DrawString(pct, bf, new SolidBrush(ScoreColor(score)),
                x + size / 2 - bs.Width / 2, y + size / 2 - bs.Height / 2);
            var sf2 = new Font("Georgia", 9f);
            var ss2 = g.MeasureString("/ 100", sf2);
            g.DrawString("/ 100", sf2, new SolidBrush(Color.FromArgb(130, 120, 100)),
                x + size / 2 - ss2.Width / 2, y + size / 2 + 18);
        }

        Color ScoreColor(float score) =>
            score >= 80 ? Color.FromArgb(60, 150, 80) :
            score >= 60 ? Color.FromArgb(160, 130, 30) :
            Color.FromArgb(180, 60, 50);

        // ─────────────────────────────────────────────────────────────
        //  FINAL REPORT
        // ─────────────────────────────────────────────────────────────
        void DrawFinalReportScreen()
        {
            phase = AppPhase.FinalReport;
            ClearPanels();
            ClearClickZones();

            int W = ClientSize.Width, H = ClientSize.Height;

            var p = new Panel
            {
                BackColor = Color.FromArgb(245, 243, 238),
                Bounds = new Rectangle(0, 0, W, H)
            };

            p.Paint += (s, e) => DrawFinalReport(e.Graphics, p.Width, p.Height);

            var backBtn = new Button
            {
                Text = "← BACK TO MENU",
                Size = new Size(240, 40),
                Location = new Point(W / 2 - 120, H - 60),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(38, 50, 70),
                ForeColor = Color.White,
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            backBtn.FlatAppearance.BorderSize = 0;
            backBtn.Click += (s, e) => ShowMainMenu();
            p.Controls.Add(backBtn);

            Controls.Add(p);
            p.BringToFront();
            p.Invalidate();
        }

        void DrawFinalReport(Graphics g, int W, int H)
        {
            g.FillRectangle(new SolidBrush(Color.FromArgb(245, 243, 238)), 0, 0, W, H);

            // Header
            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), 0, 0, W, 80);
            g.FillRectangle(new SolidBrush(Color.FromArgb(200, 160, 60)), 0, 78, W, 3);
            DrawStr(g, "TEA-Occ  —  Attention Profile Report",
                new Font("Georgia", 16f, FontStyle.Bold), Color.FromArgb(245, 240, 220), W / 2, 16, center: true);
            DrawStr(g, $"Completed: {completedTests.Count} / 5 subtests",
                new Font("Georgia", 10f, FontStyle.Italic), Color.FromArgb(180, 175, 155), W / 2, 52, center: true);

            // Radar / bar chart of scores
            var allTests = new[] {
            ("Phone Search",      "Selective Attention"),
            ("Lottery",           "Sustained Attention"),
            ("Elevator Counting", "Working Memory"),
            ("Map Search",        "Selective Attention"),
            ("Dual Task",         "Divided Attention"),
        };

            int barAreaX = 80, barAreaY = 110, barW = W - 260, barH = 38, gap = 14;

            for (int i = 0; i < allTests.Length; i++)
            {
                var t = allTests[i];
                int by = barAreaY + i * (barH + gap);
                bool done = scores.ContainsKey(t.Item1);
                float sc = done ? (float)scores[t.Item1] : 0;

                // Label
                DrawStr(g, $"{i + 1}. {t.Item1}", new Font("Georgia", 10f, FontStyle.Bold),
                    Color.FromArgb(38, 50, 70), barAreaX, by + 10);
                DrawStr(g, t.Item2, new Font("Georgia", 8.5f, FontStyle.Italic),
                    Color.FromArgb(120, 110, 90), barAreaX, by + 26);

                // Bar background
                int bx = barAreaX + 160;
                g.FillRectangle(new SolidBrush(Color.FromArgb(220, 215, 205)), bx, by + 8, barW, 20);

                if (done)
                {
                    // Score bar
                    int fillW = (int)(barW * sc / 100f);
                    var grad = new LinearGradientBrush(
                        new Point(bx, 0), new Point(bx + fillW + 1, 0),
                        Color.FromArgb(200, 160, 60), ScoreColor(sc));
                    g.FillRectangle(grad, bx, by + 8, fillW, 20);
                    DrawStr(g, $"{sc:F0}%", new Font("Georgia", 9.5f, FontStyle.Bold),
                        ScoreColor(sc), bx + fillW + 6, by + 11);
                }
                else
                {
                    DrawStr(g, "Not attempted", new Font("Georgia", 9f, FontStyle.Italic),
                        Color.FromArgb(170, 160, 145), bx + 8, by + 11);
                }
            }

            // Overall score
            if (scores.Count > 0)
            {
                double overall = scores.Values.Average();
                int oy = barAreaY + allTests.Length * (barH + gap) + 20;
                g.DrawLine(new Pen(Color.FromArgb(200, 160, 60), 2), barAreaX, oy, W - barAreaX, oy);
                oy += 14;

                string interpretation =
                    overall >= 80 ? "Attention functioning appears strong across domains." :
                    overall >= 60 ? "Mild difficulties noted in some attention domains." :
                    overall >= 40 ? "Moderate attention difficulties across multiple domains." :
                                    "Significant attention difficulties — consider clinical follow-up.";

                DrawStr(g, $"Overall Attention Index: {overall:F0} / 100",
                    new Font("Georgia", 14f, FontStyle.Bold), ScoreColor((float)overall), W / 2, oy, center: true);
                DrawStr(g, interpretation, new Font("Georgia", 10.5f, FontStyle.Italic),
                    Color.FromArgb(80, 70, 55), W / 2, oy + 32, center: true);
            }

            // Back button is a real WinForms Button added in DrawFinalReportScreen()
        }

        // ─────────────────────────────────────────────────────────────
        //  HELPERS
        // ─────────────────────────────────────────────────────────────
        void DrawStr(Graphics g, string text, Font font, Color color, float x, float y, bool center = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (center) { var s = g.MeasureString(text, font); x -= s.Width / 2; }
            g.DrawString(text, font, new SolidBrush(color), x, y);
        }

        void DrawButton(Graphics g, int x, int y, int w, int h, string text, Color bg, Color fg, float fontSize)
        {
            g.FillRectangle(new SolidBrush(bg), x, y, w, h);
            var f = new Font("Georgia", fontSize, FontStyle.Bold);
            var s = g.MeasureString(text, f);
            g.DrawString(text, f, new SolidBrush(fg), x + w / 2 - s.Width / 2, y + h / 2 - s.Height / 2);
        }

        void StopAllTimers()
        {
            psTimer.Stop(); lotTimer.Stop(); mapTimer.Stop();
            dtTimer.Stop(); dtMoveTimer.Stop(); dtToneTimer.Stop(); dtToneFlash.Stop();
            elToneTimer.Stop(); elPauseTimer.Stop();
        }

        void ClearPanels()
        {
            ClearClickZones();
            var panels = Controls.OfType<Panel>().ToList();
            foreach (var p in panels) { Controls.Remove(p); p.Dispose(); }
            psPanel = lotPanel = elPanel = mapPanel = dtPanel = null;
        }

        string FormatTime(int s) => $"{s / 60}:{s % 60:D2}";

        // ─────────────────────────────────────────────────────────────
        //  ENTRY POINT
        //// ─────────────────────────────────────────────────────────────
        //[STAThread]
        //static void Main()
        //{
        //    Application.EnableVisualStyles();
        //    Application.SetCompatibleTextRenderingDefault(false);
        //    Application.Run(new TeaOccTest());
        //}
    }
}
