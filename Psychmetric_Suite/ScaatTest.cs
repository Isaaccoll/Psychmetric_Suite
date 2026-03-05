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
    /// SCAAT — Safe Concentration and Attention Test
    /// Used for Train Drivers, Conductors, and safety-critical occupational roles.
    ///
    /// Three timed tasks per round, repeated across multiple rounds:
    ///
    ///   Task 1 — Count a SINGLE target letter in a grid of random letters
    ///   Task 2 — Count TWO different target letters separately in the same grid
    ///   Task 3 — Look only at the FIRST letter of each row; count how many times
    ///              a fixed target letter appears as the first letter
    ///
    /// Each task is timed (15 seconds per task, standard).
    /// Score = correct answers across all rounds.
    /// </summary>
    public class ScaatTest : Form
    {
        // ─────────────────────────────────────────────────────────────
        //  CONFIG
        // ─────────────────────────────────────────────────────────────
        const int ROWS = 10;
        const int COLS = 20;
        const int TASK_TIME_SEC = 15;
        const int TOTAL_ROUNDS = 4;

        // Letter pool — uppercase, visually distinct
        static readonly char[] LETTER_POOL = "ABCDEFGHJKLMNPQRSTVWXYZ".ToCharArray();

        // ─────────────────────────────────────────────────────────────
        //  STATE
        // ─────────────────────────────────────────────────────────────
        enum Phase { Welcome, TaskInstruction, TaskRunning, TaskAnswer, RoundSummary, FinalReport }
        Phase phase = Phase.Welcome;

        int currentRound = 0;  // 0-based
        int currentTask = 0;  // 1, 2, or 3
        int timeLeft = TASK_TIME_SEC;

        char[,] grid = new char[ROWS, COLS];
        char targetA = ' ';   // Task 1 & 2 & 3
        char targetB = ' ';   // Task 2 only

        int correctA = 0;   // ground truth count of targetA
        int correctB = 0;   // ground truth count of targetB (task 2)
        int correctFirstLetterA = 0;  // task 3: first-letter matches

        // Per-round scores
        List<(int task, char tA, char tB, int ansA, int ansB, int correctA, int correctB, bool passA, bool passB)>
            allResults = new();

        // Current answer input
        int userAnswerA = -1;
        int userAnswerB = -1;

        // UI
        System.Windows.Forms.Timer taskTimer = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer animTimer = new System.Windows.Forms.Timer();
        int animTick = 0;

        Panel mainPanel;
        TextBox inputA, inputB;
        Button submitBtn;
        Label timerLabel, promptLabel;
        Random rng = new Random();

        // ─────────────────────────────────────────────────────────────
        //  CONSTRUCTOR
        // ─────────────────────────────────────────────────────────────
        public ScaatTest()
        {
            InitForm();
            InitTimers();
            ShowWelcome();
        }

        void InitForm()
        {
            Text = "SCAAT — Safe Concentration and Attention Test";
            Size = new Size(980, 720);
            MinimumSize = new Size(860, 620);
            BackColor = Color.FromArgb(248, 246, 240);
            DoubleBuffered = true;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            Font = new Font("Georgia", 10f);
            Resize += (s, e) => RebuildUI();
        }

        void InitTimers()
        {
            taskTimer.Interval = 1000;
            taskTimer.Tick += (s, e) =>
            {
                timeLeft--;
                if (timerLabel != null && !timerLabel.IsDisposed)
                {
                    timerLabel.Text = timeLeft.ToString();
                    timerLabel.ForeColor = timeLeft <= 5
                        ? Color.FromArgb(200, 60, 50)
                        : Color.FromArgb(38, 50, 70);
                }
                if (timeLeft <= 0) TimeUp();
                Invalidate();
            };

            animTimer.Interval = 60;
            animTimer.Tick += (s, e) => { animTick++; if (phase == Phase.Welcome || phase == Phase.FinalReport) Invalidate(); };
            animTimer.Start();
        }

        // ─────────────────────────────────────────────────────────────
        //  GRID GENERATION
        // ─────────────────────────────────────────────────────────────
        void GenerateGrid(char tA, char tB = '\0', int targetCountA = -1, int targetCountB = -1)
        {
            // Fill with random letters (excluding targets initially)
            var pool = LETTER_POOL.Where(c => c != tA && c != tB).ToArray();
            for (int r = 0; r < ROWS; r++)
                for (int c = 0; c < COLS; c++)
                    grid[r, c] = pool[rng.Next(pool.Length)];

            // Place targetA
            int countA = targetCountA > 0 ? targetCountA : rng.Next(6, 18);
            var posAll = Enumerable.Range(0, ROWS * COLS).OrderBy(_ => rng.Next()).ToList();
            for (int i = 0; i < countA && i < posAll.Count; i++)
                grid[posAll[i] / COLS, posAll[i] % COLS] = tA;
            correctA = countA;

            // Place targetB if task 2
            if (tB != '\0')
            {
                int countB = targetCountB > 0 ? targetCountB : rng.Next(6, 18);
                var remaining = posAll.Skip(countA).ToList();
                for (int i = 0; i < countB && i < remaining.Count; i++)
                    grid[remaining[i] / COLS, remaining[i] % COLS] = tB;
                correctB = countB;
            }
            else correctB = 0;
        }

        void GenerateGridTask3(char tA, char fixedTarget)
        {
            // Fill grid randomly
            var pool = LETTER_POOL.ToArray();
            for (int r = 0; r < ROWS; r++)
                for (int c = 0; c < COLS; c++)
                    grid[r, c] = pool[rng.Next(pool.Length)];

            // Place tA (fixedTarget) randomly throughout the whole grid
            int totalA = rng.Next(8, 20);
            var posAll = Enumerable.Range(0, ROWS * COLS).OrderBy(_ => rng.Next()).ToList();
            for (int i = 0; i < totalA; i++)
                grid[posAll[i] / COLS, posAll[i] % COLS] = tA;

            // Now force some rows to start with fixedTarget, some not
            int firstLetterMatches = rng.Next(3, 8);
            var rowOrder = Enumerable.Range(0, ROWS).OrderBy(_ => rng.Next()).ToList();
            for (int r = 0; r < ROWS; r++)
            {
                if (rowOrder.IndexOf(r) < firstLetterMatches)
                    grid[r, 0] = fixedTarget;
                else
                {
                    // Ensure first letter is NOT fixedTarget
                    char replacement;
                    do { replacement = pool[rng.Next(pool.Length)]; } while (replacement == fixedTarget);
                    grid[r, 0] = replacement;
                }
            }

            correctFirstLetterA = firstLetterMatches;
            correctA = firstLetterMatches; // what user must count
        }

        // ─────────────────────────────────────────────────────────────
        //  PHASE CONTROL
        // ─────────────────────────────────────────────────────────────
        void ShowWelcome()
        {
            phase = Phase.Welcome;
            taskTimer.Stop();
            ClearUI();
            Invalidate();

            var startBtn = MakeButton("START TEST", ClientSize.Width / 2 - 110,
                ClientSize.Height - 110, 220, 48);
            startBtn.Click += (s, e) => StartNextTask();
            Controls.Add(startBtn);
        }

        void StartNextTask()
        {
            // Determine task number (1, 2, 3 cycling per round)
            currentTask = (allResults.Count % 3) + 1;
            if (allResults.Count > 0 && currentTask == 1) currentRound++;
            if (currentRound >= TOTAL_ROUNDS) { ShowFinalReport(); return; }

            // Pick target letters
            var shuffled = LETTER_POOL.OrderBy(_ => rng.Next()).ToArray();
            targetA = shuffled[0];
            targetB = currentTask == 2 ? shuffled[1] : '\0';

            // Generate grid
            if (currentTask == 3)
                GenerateGridTask3(targetA, targetA);
            else
                GenerateGrid(targetA, targetB);

            // Show instruction screen briefly
            phase = Phase.TaskInstruction;
            taskTimer.Stop();
            timeLeft = TASK_TIME_SEC;
            ClearUI();
            BuildInstructionUI();
            Invalidate();
        }

        void BeginTaskRunning()
        {
            phase = Phase.TaskRunning;
            timeLeft = TASK_TIME_SEC;
            taskTimer.Stop();
            ClearUI();
            BuildRunningUI();
            taskTimer.Start();
            Invalidate();
        }

        void TimeUp()
        {
            taskTimer.Stop();
            phase = Phase.TaskAnswer;
            ClearUI();
            BuildAnswerUI();
            Invalidate();
        }

        void SubmitAnswers()
        {
            if (inputA == null || !int.TryParse(inputA.Text.Trim(), out userAnswerA)) userAnswerA = 0;
            if (currentTask == 2)
            {
                if (inputB == null || !int.TryParse(inputB.Text.Trim(), out userAnswerB)) userAnswerB = 0;
            }
            else userAnswerB = 0;

            bool passA = userAnswerA == correctA;
            bool passB = currentTask != 2 || userAnswerB == correctB;

            allResults.Add((currentTask, targetA, targetB, userAnswerA, userAnswerB,
                            correctA, correctB, passA, passB));

            // After every 3 tasks = 1 round
            if (allResults.Count % 3 == 0)
            {
                phase = Phase.RoundSummary;
                ClearUI();
                BuildRoundSummaryUI();
            }
            else
            {
                StartNextTask();
            }
            Invalidate();
        }

        void ShowFinalReport()
        {
            phase = Phase.FinalReport;
            taskTimer.Stop();
            ClearUI();
            Invalidate();

            var restartBtn = MakeButton("RESTART TEST", ClientSize.Width / 2 - 110,
                ClientSize.Height - 80, 220, 44);
            restartBtn.Click += (s, e) => {
                allResults.Clear();
                currentRound = 0;
                ShowWelcome();
            };
            Controls.Add(restartBtn);
        }

        // ─────────────────────────────────────────────────────────────
        //  UI BUILDERS
        // ─────────────────────────────────────────────────────────────
        void BuildInstructionUI()
        {
            int W = ClientSize.Width, H = ClientSize.Height;

            // Continue button
            var goBtn = MakeButton("▶  BEGIN TASK", W / 2 - 100, H - 90, 200, 44);
            goBtn.Click += (s, e) => BeginTaskRunning();
            Controls.Add(goBtn);
        }

        void BuildRunningUI()
        {
            int W = ClientSize.Width;

            // Timer label — large, top right
            timerLabel = new Label
            {
                Text = TASK_TIME_SEC.ToString(),
                Font = new Font("Consolas", 36f, FontStyle.Bold),
                ForeColor = Color.FromArgb(38, 50, 70),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(W - 100, 14)
            };
            Controls.Add(timerLabel);
        }

        void BuildAnswerUI()
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            int cx = W / 2;

            // Input for answer A
            inputA = new TextBox
            {
                Font = new Font("Consolas", 22f),
                Size = new Size(90, 46),
                Location = new Point(cx - (currentTask == 2 ? 100 : 45), H - 160),
                TextAlign = HorizontalAlignment.Center,
                MaxLength = 3,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(38, 50, 70)
            };
            Controls.Add(inputA);
            inputA.Focus();

            if (currentTask == 2)
            {
                inputB = new TextBox
                {
                    Font = new Font("Consolas", 22f),
                    Size = new Size(90, 46),
                    Location = new Point(cx + 10, H - 160),
                    TextAlign = HorizontalAlignment.Center,
                    MaxLength = 3,
                    BackColor = Color.White,
                    ForeColor = Color.FromArgb(38, 50, 70)
                };
                Controls.Add(inputB);
            }

            submitBtn = MakeButton("SUBMIT", cx - 80, H - 96, 160, 42);
            submitBtn.Click += (s, e) => SubmitAnswers();
            Controls.Add(submitBtn);

            // Allow Enter to submit
            inputA.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) SubmitAnswers(); };
            if (inputB != null)
                inputB.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) SubmitAnswers(); };
        }

        void BuildRoundSummaryUI()
        {
            int W = ClientSize.Width, H = ClientSize.Height;

            bool lastRound = currentRound >= TOTAL_ROUNDS - 1;
            string btnText = lastRound ? "VIEW FINAL REPORT" : "NEXT ROUND  ▶";
            var nextBtn = MakeButton(btnText, W / 2 - 120, H - 80, 240, 44);
            nextBtn.Click += (s, e) =>
            {
                currentRound++;
                if (currentRound >= TOTAL_ROUNDS) ShowFinalReport();
                else StartNextTask();
            };
            Controls.Add(nextBtn);
            Invalidate();
        }

        void RebuildUI()
        {
            ClearUI();
            switch (phase)
            {
                case Phase.Welcome: ShowWelcome(); break;
                case Phase.TaskInstruction: BuildInstructionUI(); break;
                case Phase.TaskRunning: BuildRunningUI(); break;
                case Phase.TaskAnswer: BuildAnswerUI(); break;
                case Phase.RoundSummary: BuildRoundSummaryUI(); break;
                case Phase.FinalReport: ShowFinalReport(); break;
            }
            Invalidate();
        }

        void ClearUI()
        {
            var toRemove = Controls.OfType<Control>()
                .Where(c => c is Button || c is TextBox || c is Label)
                .ToList();
            foreach (var c in toRemove) { Controls.Remove(c); c.Dispose(); }
            timerLabel = null; inputA = null; inputB = null; submitBtn = null;
        }

        Button MakeButton(string text, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Size = new Size(w, h),
                Location = new Point(x, y),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(38, 50, 70),
                ForeColor = Color.White,
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        // ─────────────────────────────────────────────────────────────
        //  PAINTING
        // ─────────────────────────────────────────────────────────────
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            switch (phase)
            {
                case Phase.Welcome: DrawWelcome(g); break;
                case Phase.TaskInstruction: DrawInstruction(g); break;
                case Phase.TaskRunning: DrawRunning(g); break;
                case Phase.TaskAnswer: DrawAnswer(g); break;
                case Phase.RoundSummary: DrawRoundSummary(g); break;
                case Phase.FinalReport: DrawFinalReport(g); break;
            }
        }

        // ── Welcome ───────────────────────────────────────────────────
        void DrawWelcome(Graphics g)
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            g.FillRectangle(new SolidBrush(Color.FromArgb(248, 246, 240)), 0, 0, W, H);

            // Header bar
            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), 0, 0, W, 100);
            g.FillRectangle(new SolidBrush(Color.FromArgb(200, 160, 60)), 0, 98, W, 4);

            C(g, "SCAAT", new Font("Georgia", 42f, FontStyle.Bold),
                Color.FromArgb(245, 240, 220), W, 8);
            C(g, "Safe Concentration and Attention Test",
                new Font("Georgia", 13f, FontStyle.Italic), Color.FromArgb(190, 183, 160), W, 62);

            // Decorative letter scatter in background
            var bgFont = new Font("Consolas", 13f);
            var bgLetters = "ABCDEFGHJKLMNPQRSTVWXYZ";
            var bgRng = new Random(99);
            for (int i = 0; i < 80; i++)
            {
                float bx = bgRng.Next(20, W - 20);
                float by = bgRng.Next(115, H - 130);
                float alpha = 18 + (float)(Math.Sin(animTick * 0.05 + i) * 8);
                g.DrawString(bgLetters[bgRng.Next(bgLetters.Length)].ToString(),
                    bgFont, new SolidBrush(Color.FromArgb((int)alpha, 38, 50, 70)), bx, by);
            }

            // Instructions box
            int bx2 = W / 2 - 320, by2 = 120, bw = 640, bh = 300;
            g.FillRectangle(new SolidBrush(Color.White), bx2, by2, bw, bh);
            g.DrawRectangle(new Pen(Color.FromArgb(210, 204, 188)), bx2, by2, bw, bh);
            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), bx2, by2, 5, bh);

            int ty = by2 + 20;
            L(g, "HOW THE TEST WORKS", new Font("Georgia", 12f, FontStyle.Bold),
                Color.FromArgb(38, 50, 70), bx2 + 24, ty); ty += 30;

            var instrLines = new[]
            {
            ("Task 1", $"You will see a grid of {ROWS}×{COLS} letters. Count how many times"),
            ("",       "a single target letter appears. Work left to right, top to bottom."),
            ("Task 2", "Same grid format — count TWO different target letters separately."),
            ("Task 3", "Look ONLY at the FIRST letter of each row."),
            ("",       "Count how many rows start with the target letter."),
            ("",       ""),
            ("Timing", $"You have {TASK_TIME_SEC} seconds per task. Enter your answer when time is up."),
            ("Rounds", $"{TOTAL_ROUNDS} rounds × 3 tasks = {TOTAL_ROUNDS * 3} tasks total."),
        };

            foreach (var (label, text) in instrLines)
            {
                if (!string.IsNullOrEmpty(label))
                {
                    g.FillRectangle(new SolidBrush(Color.FromArgb(200, 160, 60)), bx2 + 24, ty + 2, 52, 18);
                    L(g, label, new Font("Georgia", 9f, FontStyle.Bold), Color.White, bx2 + 26, ty + 3);
                    L(g, text, new Font("Georgia", 10.5f), Color.FromArgb(50, 45, 38), bx2 + 86, ty);
                }
                else if (!string.IsNullOrEmpty(text))
                    L(g, text, new Font("Georgia", 10.5f), Color.FromArgb(50, 45, 38), bx2 + 86, ty);
                ty += string.IsNullOrEmpty(text) ? 8 : 24;
            }

            C(g, "Press START TEST to begin",
                new Font("Georgia", 10f, FontStyle.Italic), Color.FromArgb(130, 120, 100), W, H - 125);
        }

        // ── Instruction ───────────────────────────────────────────────
        void DrawInstruction(Graphics g)
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            g.FillRectangle(new SolidBrush(Color.FromArgb(248, 246, 240)), 0, 0, W, H);

            // Header
            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), 0, 0, W, 70);
            g.FillRectangle(new SolidBrush(Color.FromArgb(200, 160, 60)), 0, 68, W, 3);
            C(g, $"Round {currentRound + 1} of {TOTAL_ROUNDS}  —  Task {currentTask}",
                new Font("Georgia", 15f, FontStyle.Bold), Color.FromArgb(245, 240, 220), W, 20);

            // Big task badge
            int bx = W / 2 - 260, by = 90;
            g.FillRectangle(new SolidBrush(Color.White), bx, by, 520, 260);
            g.DrawRectangle(new Pen(Color.FromArgb(200, 195, 180)), bx, by, 520, 260);
            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), bx, by, 5, 260);

            int ty = by + 22;
            C(g, $"TASK {currentTask}", new Font("Georgia", 16f, FontStyle.Bold),
                Color.FromArgb(38, 50, 70), W, ty); ty += 36;

            // Divider
            g.DrawLine(new Pen(Color.FromArgb(200, 160, 60), 2), bx + 30, ty, bx + 490, ty); ty += 16;

            switch (currentTask)
            {
                case 1:
                    C(g, $"Count every  [ {targetA} ]  in the letter grid.",
                        new Font("Georgia", 14f), Color.FromArgb(50, 45, 38), W, ty); ty += 30;
                    C(g, "Work left to right, top to bottom.",
                        new Font("Georgia", 11f, FontStyle.Italic), Color.FromArgb(110, 100, 85), W, ty); ty += 30;
                    DrawTargetBadge(g, W / 2 - 30, ty, targetA, Color.FromArgb(200, 160, 60));
                    break;

                case 2:
                    C(g, "Count each target letter SEPARATELY.",
                        new Font("Georgia", 13f), Color.FromArgb(50, 45, 38), W, ty); ty += 30;
                    int badgeCx = W / 2 - 70;
                    DrawTargetBadge(g, badgeCx, ty, targetA, Color.FromArgb(60, 120, 190));
                    L(g, "= Letter A", new Font("Georgia", 11f), Color.FromArgb(60, 120, 190), badgeCx + 66, ty + 12);
                    DrawTargetBadge(g, badgeCx, ty + 56, targetB, Color.FromArgb(180, 80, 60));
                    L(g, "= Letter B", new Font("Georgia", 11f), Color.FromArgb(180, 80, 60), badgeCx + 66, ty + 68);
                    break;

                case 3:
                    C(g, $"Look ONLY at the FIRST letter of each row.",
                        new Font("Georgia", 13f), Color.FromArgb(50, 45, 38), W, ty); ty += 28;
                    C(g, $"Count how many rows begin with  [ {targetA} ]",
                        new Font("Georgia", 13f), Color.FromArgb(50, 45, 38), W, ty); ty += 30;
                    C(g, "Ignore all other letters in each row.",
                        new Font("Georgia", 11f, FontStyle.Italic), Color.FromArgb(110, 100, 85), W, ty); ty += 28;
                    DrawTargetBadge(g, W / 2 - 30, ty, targetA, Color.FromArgb(100, 150, 80));
                    break;
            }

            C(g, "Memorise the target(s), then press BEGIN TASK",
                new Font("Georgia", 10f, FontStyle.Italic), Color.FromArgb(130, 120, 100), W, H - 115);
        }

        void DrawTargetBadge(Graphics g, int x, int y, char letter, Color color)
        {
            g.FillRectangle(new SolidBrush(color), x, y, 56, 44);
            var f = new Font("Consolas", 22f, FontStyle.Bold);
            var s = g.MeasureString(letter.ToString(), f);
            g.DrawString(letter.ToString(), f, Brushes.White,
                x + 28 - s.Width / 2, y + 22 - s.Height / 2);
        }

        // ── Running ───────────────────────────────────────────────────
        void DrawRunning(Graphics g)
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            g.FillRectangle(new SolidBrush(Color.FromArgb(248, 246, 240)), 0, 0, W, H);

            // Top bar
            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), 0, 0, W, 58);
            g.FillRectangle(new SolidBrush(Color.FromArgb(200, 160, 60)), 0, 56, W, 3);

            // Round / task label
            L(g, $"Round {currentRound + 1} / {TOTAL_ROUNDS}   Task {currentTask} / 3",
                new Font("Georgia", 12f), Color.FromArgb(190, 183, 160), 18, 18);

            // Target reminder (compact, top centre)
            string reminder = currentTask == 1
                ? $"Count:  [ {targetA} ]"
                : currentTask == 2
                    ? $"Count:  [ {targetA} ] (A)    [ {targetB} ] (B)"
                    : $"First letter of each row containing:  [ {targetA} ]";
            C(g, reminder, new Font("Georgia", 11f, FontStyle.Bold),
                Color.FromArgb(245, 240, 220), W, 18);

            // Grid
            DrawGrid(g, W, H);

            // Task 3: shade all columns except column 0
            if (phase == Phase.TaskRunning && currentTask == 3)
                DrawTask3Overlay(g, W, H);
        }

        void DrawGrid(Graphics g, int W, int H)
        {
            int gridTop = 68;
            int gridBot = H - 30;
            int gridH = gridBot - gridTop;
            int gridW = W - 40;
            int cellW = gridW / COLS;
            int cellH = gridH / ROWS;
            int startX = 20;

            var cellFont = new Font("Consolas", Math.Max(10, Math.Min(18, cellH - 6)), FontStyle.Bold);
            var targetAClr = currentTask == 1 ? Color.FromArgb(200, 140, 20) :
                             currentTask == 2 ? Color.FromArgb(50, 110, 180) :
                                                Color.FromArgb(80, 140, 60);
            var targetBClr = Color.FromArgb(170, 70, 50);

            for (int r = 0; r < ROWS; r++)
            {
                for (int c = 0; c < COLS; c++)
                {
                    int cx = startX + c * cellW;
                    int cy = gridTop + r * cellH;
                    char ch = grid[r, c];

                    // Background
                    Color bgCol = (r % 2 == 0) ? Color.FromArgb(248, 246, 240)
                                                : Color.FromArgb(242, 239, 230);
                    g.FillRectangle(new SolidBrush(bgCol), cx, cy, cellW, cellH);

                    // Cell text colour
                    Color textCol;
                    if (ch == targetA)
                        textCol = targetAClr;
                    else if (currentTask == 2 && ch == targetB)
                        textCol = targetBClr;
                    else
                        textCol = Color.FromArgb(80, 75, 65);

                    var cs = g.MeasureString(ch.ToString(), cellFont);
                    g.DrawString(ch.ToString(), cellFont, new SolidBrush(textCol),
                        cx + cellW / 2f - cs.Width / 2f,
                        cy + cellH / 2f - cs.Height / 2f);
                }

                // Row number (faint, left margin)
                var rnf = new Font("Consolas", 7.5f);
                g.DrawString($"{r + 1:D2}", rnf, new SolidBrush(Color.FromArgb(180, 170, 150)),
                    2, gridTop + r * cellH + cellH / 2 - 6);
            }

            // Grid border
            g.DrawRectangle(new Pen(Color.FromArgb(190, 183, 160), 1),
                startX, gridTop, gridW, gridH);
        }

        void DrawTask3Overlay(Graphics g, int W, int H)
        {
            int gridTop = 68, gridBot = H - 30;
            int cellW = (W - 40) / COLS;
            int startX = 20 + cellW; // start shading from column 1

            // Semi-transparent overlay on columns 1-19
            using var ovBrush = new SolidBrush(Color.FromArgb(110, 248, 246, 240));
            g.FillRectangle(ovBrush, startX, gridTop, (W - 40) - cellW, gridBot - gridTop);

            // Vertical separator line after col 0
            g.DrawLine(new Pen(Color.FromArgb(200, 160, 60), 2),
                startX, gridTop, startX, gridBot);

            // "FIRST LETTER" label along left column
            var f = new Font("Georgia", 7.5f, FontStyle.Italic);
            var s = g.MeasureString("FIRST LETTER ONLY", f);
            // Rotate and draw
            g.TranslateTransform(startX - 6, gridTop + (gridBot - gridTop) / 2 + s.Width / 2);
            g.RotateTransform(-90);
            g.DrawString("FIRST LETTER ONLY", f,
                new SolidBrush(Color.FromArgb(160, 140, 90)), 0, 0);
            g.ResetTransform();
        }

        // ── Answer ────────────────────────────────────────────────────
        void DrawAnswer(Graphics g)
        {
            int W = ClientSize.Width, H = ClientSize.Height;

            // Slightly dim the grid as background
            DrawRunningPhaseGrid(g, W, H);
            g.FillRectangle(new SolidBrush(Color.FromArgb(160, 248, 246, 240)), 0, 0, W, H);

            // Answer box
            int bw = currentTask == 2 ? 440 : 320;
            int bx = W / 2 - bw / 2, by = H / 2 - 110;
            g.FillRectangle(new SolidBrush(Color.White), bx, by, bw, 220);
            g.DrawRectangle(new Pen(Color.FromArgb(200, 195, 180), 2), bx, by, bw, 220);
            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), bx, by, bw, 42);

            C(g, "TIME UP — ENTER YOUR ANSWER",
                new Font("Georgia", 12f, FontStyle.Bold), Color.FromArgb(245, 240, 220), W, by + 12);

            int qy = by + 58;
            if (currentTask == 1)
            {
                C(g, $"How many  [ {targetA} ]  did you count?",
                    new Font("Georgia", 12f), Color.FromArgb(50, 45, 38), W, qy);
            }
            else if (currentTask == 2)
            {
                C(g, $"How many  [ {targetA} ]  (A)  and  [ {targetB} ]  (B)?",
                    new Font("Georgia", 12f), Color.FromArgb(50, 45, 38), W, qy);
                C(g, "(Enter A count on left, B count on right)",
                    new Font("Georgia", 9.5f, FontStyle.Italic), Color.FromArgb(130, 120, 100), W, qy + 22);
            }
            else
            {
                C(g, $"How many rows started with  [ {targetA} ]?",
                    new Font("Georgia", 12f), Color.FromArgb(50, 45, 38), W, qy);
            }
        }

        void DrawRunningPhaseGrid(Graphics g, int W, int H)
        {
            // Draw grid faintly in the background during answer phase
            int gridTop = 68, gridH = H - 30 - gridTop;
            int gridW = W - 40, cellW = gridW / COLS, cellH = gridH / ROWS;
            int startX = 20;
            var cellFont = new Font("Consolas", Math.Max(10, Math.Min(18, cellH - 6)), FontStyle.Bold);

            for (int r = 0; r < ROWS; r++)
                for (int c = 0; c < COLS; c++)
                {
                    char ch = grid[r, c];
                    var cs = g.MeasureString(ch.ToString(), cellFont);
                    g.DrawString(ch.ToString(), cellFont,
                        new SolidBrush(Color.FromArgb(60, 80, 75, 65)),
                        startX + c * cellW + cellW / 2f - cs.Width / 2f,
                        gridTop + r * cellH + cellH / 2f - cs.Height / 2f);
                }
        }

        // ── Round Summary ─────────────────────────────────────────────
        void DrawRoundSummary(Graphics g)
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            g.FillRectangle(new SolidBrush(Color.FromArgb(248, 246, 240)), 0, 0, W, H);

            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), 0, 0, W, 70);
            g.FillRectangle(new SolidBrush(Color.FromArgb(200, 160, 60)), 0, 68, W, 3);
            C(g, $"Round {currentRound + 1} Complete", new Font("Georgia", 16f, FontStyle.Bold),
                Color.FromArgb(245, 240, 220), W, 20);

            // Show last 3 results (this round)
            var roundResults = allResults.TakeLast(3).ToList();
            int bx = W / 2 - 280, by = 90, bw = 560;

            for (int i = 0; i < roundResults.Count; i++)
            {
                var r = roundResults[i];
                int ry = by + i * 110;
                bool passed = r.passA && r.passB;

                Color cardBg = passed ? Color.FromArgb(240, 252, 240) : Color.FromArgb(255, 245, 242);
                Color cardBdr = passed ? Color.FromArgb(140, 190, 140) : Color.FromArgb(210, 160, 140);
                Color headerBg = passed ? Color.FromArgb(80, 150, 80) : Color.FromArgb(180, 80, 60);

                g.FillRectangle(new SolidBrush(cardBg), bx, ry, bw, 96);
                g.DrawRectangle(new Pen(cardBdr), bx, ry, bw, 96);
                g.FillRectangle(new SolidBrush(headerBg), bx, ry, bw, 28);

                C(g, $"Task {r.task}  —  {(passed ? "✓ CORRECT" : "✗ INCORRECT")}",
                    new Font("Georgia", 11f, FontStyle.Bold), Color.White, W, ry + 6);

                // Details
                int dy = ry + 36;
                if (r.task == 2)
                {
                    string lineA = $"[{r.tA}]  You said: {r.ansA}   Correct: {r.correctA}  {(r.passA ? "✓" : "✗")}";
                    string lineB = $"[{r.tB}]  You said: {r.ansB}   Correct: {r.correctB}  {(r.passB ? "✓" : "✗")}";
                    C(g, lineA, new Font("Consolas", 11f),
                        r.passA ? Color.FromArgb(40, 120, 40) : Color.FromArgb(160, 50, 40), W, dy); dy += 24;
                    C(g, lineB, new Font("Consolas", 11f),
                        r.passB ? Color.FromArgb(40, 120, 40) : Color.FromArgb(160, 50, 40), W, dy);
                }
                else
                {
                    string taskDesc = r.task == 3 ? $"First-letter [{r.tA}] rows" : $"Letter [{r.tA}]";
                    string line = $"{taskDesc}  —  You said: {r.ansA}   Correct: {r.correctA}  {(r.passA ? "✓" : "✗")}";
                    C(g, line, new Font("Consolas", 12f),
                        r.passA ? Color.FromArgb(40, 120, 40) : Color.FromArgb(160, 50, 40), W, dy + 12);
                }
            }

            // Round score tally
            int roundCorrect = roundResults.Count(r => r.passA && r.passB);
            int sby = by + 340;
            C(g, $"Round score:  {roundCorrect} / 3  tasks correct",
                new Font("Georgia", 13f, FontStyle.Bold),
                roundCorrect == 3 ? Color.FromArgb(40, 120, 40) :
                roundCorrect >= 2 ? Color.FromArgb(160, 130, 30) : Color.FromArgb(160, 50, 40),
                W, sby);
        }

        // ── Final Report ──────────────────────────────────────────────
        void DrawFinalReport(Graphics g)
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            g.FillRectangle(new SolidBrush(Color.FromArgb(248, 246, 240)), 0, 0, W, H);

            g.FillRectangle(new SolidBrush(Color.FromArgb(38, 50, 70)), 0, 0, W, 80);
            g.FillRectangle(new SolidBrush(Color.FromArgb(200, 160, 60)), 0, 78, W, 4);
            C(g, "SCAAT  —  Final Report", new Font("Georgia", 18f, FontStyle.Bold),
                Color.FromArgb(245, 240, 220), W, 14);
            C(g, $"{TOTAL_ROUNDS} rounds  ·  {TOTAL_ROUNDS * 3} tasks",
                new Font("Georgia", 10f, FontStyle.Italic), Color.FromArgb(180, 173, 155), W, 52);

            // Overall score ring
            int totalTasks = allResults.Count;
            int totalCorrect = allResults.Count(r => r.passA && r.passB);
            double pct = totalTasks > 0 ? (double)totalCorrect / totalTasks * 100 : 0;
            DrawScoreRing(g, W / 2 - 60, 92, 120, (float)pct);

            // Per-task breakdown
            int[] taskTotals = new int[3];
            int[] taskCorrects = new int[3];
            foreach (var r in allResults)
            {
                taskTotals[r.task - 1]++;
                if (r.passA && r.passB) taskCorrects[r.task - 1]++;
            }

            string[] taskNames = { "Task 1 — Single letter count",
                                "Task 2 — Dual letter count",
                                "Task 3 — First-letter scan" };
            int barX = W / 2 - 240, barY = 230, barW2 = 480, barH = 32, barGap = 12;

            for (int t = 0; t < 3; t++)
            {
                int by2 = barY + t * (barH + barGap);
                double tPct = taskTotals[t] > 0 ? (double)taskCorrects[t] / taskTotals[t] * 100 : 0;

                g.FillRectangle(new SolidBrush(Color.White), barX, by2, barW2, barH);
                g.DrawRectangle(new Pen(Color.FromArgb(210, 204, 188)), barX, by2, barW2, barH);

                int fill = (int)(barW2 * tPct / 100.0);
                if (fill > 0)
                {
                    var grad = new LinearGradientBrush(new Point(barX, 0), new Point(barX + fill, 0),
                        Color.FromArgb(200, 160, 60), ScoreColor((float)tPct));
                    g.FillRectangle(grad, barX, by2, fill, barH);
                }

                L(g, taskNames[t], new Font("Georgia", 9.5f, FontStyle.Bold),
                    Color.FromArgb(38, 50, 70), barX + 8, by2 + 8);
                var scoreStr = $"{taskCorrects[t]}/{taskTotals[t]}  ({tPct:F0}%)";
                var ss = g.MeasureString(scoreStr, new Font("Georgia", 9.5f, FontStyle.Bold));
                L(g, scoreStr, new Font("Georgia", 9.5f, FontStyle.Bold),
                    tPct >= 60 ? Color.White : ScoreColor((float)tPct),
                    barX + barW2 - (int)ss.Width - 8, by2 + 8);
            }

            // Overall grade
            string grade =
                pct >= 90 ? "EXCELLENT" :
                pct >= 75 ? "GOOD" :
                pct >= 55 ? "AVERAGE" :
                pct >= 35 ? "BELOW AVERAGE" : "POOR";
            Color gradeCol = ScoreColor((float)pct);

            int gy = barY + 3 * (barH + barGap) + 20;
            g.DrawLine(new Pen(Color.FromArgb(200, 160, 60), 2), barX, gy, barX + barW2, gy); gy += 16;
            C(g, $"Overall:  {totalCorrect} / {totalTasks} correct  ({pct:F0}%)  —  {grade}",
                new Font("Georgia", 13f, FontStyle.Bold), gradeCol, W, gy); gy += 34;

            string interp =
                pct >= 90 ? "Excellent sustained concentration and attention to detail." :
                pct >= 75 ? "Good concentration. Minor lapses under sustained demand." :
                pct >= 55 ? "Average performance. Some difficulty maintaining accuracy." :
                pct >= 35 ? "Below average. Notable difficulties with concentration tasks." :
                            "Poor performance. Significant concentration difficulties detected.";
            C(g, interp, new Font("Georgia", 10.5f, FontStyle.Italic),
                Color.FromArgb(80, 70, 55), W, gy);

            // Detailed per-round results
            int tableY = gy + 40;
            if (tableY + 20 + allResults.Count * 20 < H - 100)
            {
                C(g, "— Detailed Results —", new Font("Georgia", 9.5f, FontStyle.Italic),
                    Color.FromArgb(150, 140, 120), W, tableY); tableY += 18;
                foreach (var r in allResults)
                {
                    bool ok = r.passA && r.passB;
                    string detail = r.task == 2
                        ? $"T{r.task}  [{r.tA}]: {r.ansA}/{r.correctA}  [{r.tB}]: {r.ansB}/{r.correctB}  {(ok ? "✓" : "✗")}"
                        : $"T{r.task}  [{r.tA}]: {r.ansA}/{r.correctA}  {(ok ? "✓" : "✗")}";
                    C(g, detail, new Font("Consolas", 8.5f),
                        ok ? Color.FromArgb(60, 130, 60) : Color.FromArgb(160, 60, 50), W, tableY);
                    tableY += 18;
                }
            }
        }

        void DrawScoreRing(Graphics g, int x, int y, int size, float score)
        {
            g.DrawEllipse(new Pen(Color.FromArgb(220, 215, 200), 10), x + 5, y + 5, size - 10, size - 10);
            g.DrawArc(new Pen(ScoreColor(score), 10), x + 5, y + 5, size - 10, size - 10,
                      -90, 360f * score / 100f);
            var f = new Font("Georgia", 20f, FontStyle.Bold);
            var s = g.MeasureString($"{score:F0}", f);
            g.DrawString($"{score:F0}", f, new SolidBrush(ScoreColor(score)),
                x + size / 2 - s.Width / 2, y + size / 2 - s.Height / 2);
            var f2 = new Font("Georgia", 8f);
            var s2 = g.MeasureString("%", f2);
            g.DrawString("%", f2, new SolidBrush(Color.FromArgb(130, 120, 100)),
                x + size / 2 - s2.Width / 2, y + size / 2 + 14);
        }

        Color ScoreColor(float score) =>
            score >= 75 ? Color.FromArgb(60, 150, 80) :
            score >= 55 ? Color.FromArgb(160, 130, 30) :
            Color.FromArgb(180, 60, 50);

        // ─────────────────────────────────────────────────────────────
        //  DRAW HELPERS
        // ─────────────────────────────────────────────────────────────
        void C(Graphics g, string text, Font font, Color color, int W, float y)
        {
            if (string.IsNullOrEmpty(text)) return;
            var s = g.MeasureString(text, font);
            g.DrawString(text, font, new SolidBrush(color), W / 2f - s.Width / 2f, y);
        }

        void L(Graphics g, string text, Font font, Color color, float x, float y)
        {
            if (!string.IsNullOrEmpty(text))
                g.DrawString(text, font, new SolidBrush(color), x, y);
        }

        // ─────────────────────────────────────────────────────────────
        //  ENTRY POINT
        // ─────────────────────────────────────────────────────────────
        //[STAThread]
        //static void Main()
        //{
        //    Application.EnableVisualStyles();
        //    Application.SetCompatibleTextRenderingDefault(false);
        //    Application.Run(new ScaatTest());
        //}
    }

}
