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
    /// WAFV Vigilance Test (Wiener Alarmfahrt-Vigilanztest)
    /// Simulates sustained attention demands of driving:
    /// - Continuous stream of visual stimuli (symbols/letters)
    /// - Rare target stimuli require immediate response (SPACEBAR)
    /// - Measures reaction time, hits, misses, false alarms
    /// Duration: 10 minutes standard (configurable)
    /// </summary>
    public class WafvVigilanceTest : Form
    {
        // ─────────────────────────────────────────────────────────────
        //  CONFIGURATION
        // ─────────────────────────────────────────────────────────────
        const int TEST_DURATION_SEC = 600;   // 10 minutes
        const int STIMULUS_INTERVAL_MS = 1500; // new symbol every 1.5s
        const double TARGET_PROBABILITY = 0.12; // ~12% are targets
        const int RESPONSE_WINDOW_MS = 1200; // valid reaction window after target appears
        const int SYMBOL_DISPLAY_MS = 900;  // how long symbol is shown

        // The TARGET symbol — user must press SPACE only when this appears
        const string TARGET_SYMBOL = "X";

        // Non-target distractor symbols
        static readonly string[] DISTRACTORS = {
        "A","B","C","D","E","F","G","H","I","J","K","L","M",
        "N","O","P","Q","R","S","T","U","V","W","Y","Z",
        "1","2","3","4","5","6","7","8","9",
        "+","=","#","@","&","%","$","?"
    };

        // ─────────────────────────────────────────────────────────────
        //  STATE
        // ─────────────────────────────────────────────────────────────
        enum Phase { Welcome, Countdown, Running, Results }
        Phase phase = Phase.Welcome;

        Random rng = new Random();

        // Stimulus stream
        string currentSymbol = "";
        bool currentIsTarget = false;
        bool symbolVisible = false;
        DateTime symbolShownAt;
        bool respondedToCurrentTarget = false;

        // Timers
        System.Windows.Forms.Timer stimulusTimer = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer displayTimer = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer countdownTimer = new System.Windows.Forms.Timer();
        System.Windows.Forms.Timer testClockTimer = new System.Windows.Forms.Timer();

        int timeLeft = TEST_DURATION_SEC;
        int countdownVal = 3;

        // Scores
        int hits = 0;
        int misses = 0;
        int falseAlarms = 0;
        int totalTargets = 0;
        int totalStimuli = 0;
        List<double> reactionTimes = new List<double>();

        // Road animation
        int roadOffset = 0;
        System.Windows.Forms.Timer roadAnimTimer = new System.Windows.Forms.Timer();

        // Flash feedback
        Color feedbackColor = Color.Transparent;
        string feedbackText = "";
        System.Windows.Forms.Timer feedbackTimer = new System.Windows.Forms.Timer();

        // Stimulus history strip
        List<(string sym, bool isTarget, bool wasHit)> history = new List<(string, bool, bool)>();
        const int HISTORY_MAX = 20;

        // ─────────────────────────────────────────────────────────────
        //  CONSTRUCTOR
        // ─────────────────────────────────────────────────────────────
        public WafvVigilanceTest()
        {
            SetupForm();
            SetupTimers();
            Invalidate();
        }

        // ─────────────────────────────────────────────────────────────
        //  FORM SETUP
        // ─────────────────────────────────────────────────────────────
        void SetupForm()
        {
            Text = "WAFV — Vigilance Test";
            Size = new Size(900, 680);
            MinimumSize = new Size(820, 600);
            BackColor = Color.FromArgb(8, 10, 14);
            DoubleBuffered = true;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            Font = new Font("Consolas", 10f);

            Paint += OnPaint;
            KeyDown += OnKeyDown;
            Resize += (s, e) => Invalidate();
        }

        void SetupTimers()
        {
            // Stimulus: show new symbol
            stimulusTimer.Interval = STIMULUS_INTERVAL_MS;
            stimulusTimer.Tick += StimulusTick;

            // Hide symbol after display duration
            displayTimer.Interval = SYMBOL_DISPLAY_MS;
            displayTimer.Tick += (s, e) => {
                displayTimer.Stop();
                // If target was shown and no response — it's a MISS
                if (currentIsTarget && !respondedToCurrentTarget)
                {
                    misses++;
                    history.Add((currentSymbol, true, false));
                    ShowFeedback("MISS", Color.FromArgb(255, 80, 80));
                }
                symbolVisible = false;
                Invalidate();
            };

            // Countdown before test
            countdownTimer.Interval = 1000;
            countdownTimer.Tick += CountdownTick;

            // Main test clock
            testClockTimer.Interval = 1000;
            testClockTimer.Tick += (s, e) => {
                timeLeft--;
                if (timeLeft <= 0) EndTest();
                Invalidate();
            };

            // Road animation
            roadAnimTimer.Interval = 30;
            roadAnimTimer.Tick += (s, e) => {
                roadOffset = (roadOffset + 8) % 80;
                Invalidate();
            };

            // Feedback flash
            feedbackTimer.Interval = 500;
            feedbackTimer.Tick += (s, e) => {
                feedbackTimer.Stop();
                feedbackColor = Color.Transparent;
                feedbackText = "";
                Invalidate();
            };
        }

        // ─────────────────────────────────────────────────────────────
        //  PHASE CONTROL
        // ─────────────────────────────────────────────────────────────
        void BeginCountdown()
        {
            phase = Phase.Countdown;
            countdownVal = 3;
            countdownTimer.Start();
            roadAnimTimer.Start();
            Invalidate();
        }

        void StartTest()
        {
            phase = Phase.Running;
            timeLeft = TEST_DURATION_SEC;
            hits = misses = falseAlarms = totalTargets = totalStimuli = 0;
            reactionTimes.Clear();
            history.Clear();
            symbolVisible = false;
            currentSymbol = "";

            stimulusTimer.Start();
            testClockTimer.Start();
            Invalidate();
        }

        void EndTest()
        {
            phase = Phase.Results;
            stimulusTimer.Stop();
            displayTimer.Stop();
            testClockTimer.Stop();
            roadAnimTimer.Stop();
            symbolVisible = false;
            Invalidate();
        }

        void RestartTest()
        {
            phase = Phase.Welcome;
            roadAnimTimer.Stop();
            Invalidate();
        }

        // ─────────────────────────────────────────────────────────────
        //  TIMER CALLBACKS
        // ─────────────────────────────────────────────────────────────
        void CountdownTick(object sender, EventArgs e)
        {
            countdownVal--;
            if (countdownVal <= 0)
            {
                countdownTimer.Stop();
                StartTest();
            }
            Invalidate();
        }

        void StimulusTick(object sender, EventArgs e)
        {
            totalStimuli++;
            currentIsTarget = rng.NextDouble() < TARGET_PROBABILITY;
            respondedToCurrentTarget = false;

            if (currentIsTarget)
            {
                currentSymbol = TARGET_SYMBOL;
                totalTargets++;
            }
            else
            {
                currentSymbol = DISTRACTORS[rng.Next(DISTRACTORS.Length)];
                // Ensure distractor is never the target symbol
                while (currentSymbol == TARGET_SYMBOL)
                    currentSymbol = DISTRACTORS[rng.Next(DISTRACTORS.Length)];
            }

            symbolShownAt = DateTime.Now;
            symbolVisible = true;

            displayTimer.Stop();
            displayTimer.Start();
            Invalidate();
        }

        // ─────────────────────────────────────────────────────────────
        //  INPUT
        // ─────────────────────────────────────────────────────────────
        void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                e.Handled = true;

                if (phase == Phase.Welcome) { BeginCountdown(); return; }
                if (phase == Phase.Results) { RestartTest(); return; }
                if (phase != Phase.Running) return;

                double rt = (DateTime.Now - symbolShownAt).TotalMilliseconds;

                if (symbolVisible && currentIsTarget && !respondedToCurrentTarget
                    && rt <= RESPONSE_WINDOW_MS)
                {
                    // ✅ HIT
                    hits++;
                    respondedToCurrentTarget = true;
                    reactionTimes.Add(rt);
                    history.Add((currentSymbol, true, true));
                    ShowFeedback($"HIT  {rt:F0}ms", Color.FromArgb(60, 220, 140));
                }
                else if (!currentIsTarget || respondedToCurrentTarget
                         || !symbolVisible || rt > RESPONSE_WINDOW_MS)
                {
                    // ❌ FALSE ALARM
                    falseAlarms++;
                    ShowFeedback("FALSE ALARM", Color.FromArgb(255, 160, 40));
                }
                Invalidate();
            }

            if (e.KeyCode == Keys.Escape && phase == Phase.Running)
                EndTest();
        }

        void ShowFeedback(string text, Color color)
        {
            feedbackText = text;
            feedbackColor = color;
            feedbackTimer.Stop();
            feedbackTimer.Start();
        }

        // ─────────────────────────────────────────────────────────────
        //  DRAWING
        // ─────────────────────────────────────────────────────────────
        void OnPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            int W = ClientSize.Width, H = ClientSize.Height;

            // Background
            g.FillRectangle(new SolidBrush(Color.FromArgb(8, 10, 14)), 0, 0, W, H);

            // Draw train track strip at bottom
            DrawTrainTrack(g, W, H);

            switch (phase)
            {
                case Phase.Welcome: DrawWelcome(g, W, H); break;
                case Phase.Countdown: DrawCountdown(g, W, H); break;
                case Phase.Running: DrawRunning(g, W, H); break;
                case Phase.Results: DrawResults(g, W, H); break;
            }
        }

        // ── Train Track Animation ─────────────────────────────────────
        void DrawTrainTrack(Graphics g, int W, int H)
        {
            int trackH = 120;
            int trackTop = H - trackH;
            int railLeft = W / 2 - 54;   // left rail x
            int railRight = W / 2 + 54;   // right rail x
            int railW = 6;             // rail thickness
            int tieSpacing = 40;           // sleeper spacing
            int tieW = 130;           // sleeper width (extends beyond rails)
            int tieH = 10;            // sleeper height

            // Ballast / gravel bed
            var ballastBrush = new SolidBrush(Color.FromArgb(22, 24, 30));
            g.FillRectangle(ballastBrush, W / 2 - tieW / 2 - 10, trackTop, tieW + 20, trackH);

            // Subtle ballast texture — small scattered dots
            var gravelPen = new Pen(Color.FromArgb(35, 38, 48), 1);
            var ballastRng = new Random(42); // fixed seed for stable texture
            for (int i = 0; i < 120; i++)
            {
                int gx = W / 2 - tieW / 2 - 8 + ballastRng.Next(tieW + 16);
                int gy = trackTop + ballastRng.Next(trackH);
                g.DrawEllipse(gravelPen, gx, gy, 2, 2);
            }

            // Animated sleepers (ties) — scroll downward
            var tieBrush = new SolidBrush(Color.FromArgb(55, 40, 28));   // dark wood
            var tieEdge = new Pen(Color.FromArgb(75, 55, 38), 1);
            int tieX = W / 2 - tieW / 2;

            for (int y = trackTop + (roadOffset % tieSpacing); y < H + tieH; y += tieSpacing)
            {
                // Sleeper body
                g.FillRectangle(tieBrush, tieX, y, tieW, tieH);
                // Sleeper highlight top edge
                g.DrawLine(new Pen(Color.FromArgb(85, 65, 45), 1), tieX, y, tieX + tieW, y);
                // Sleeper shadow bottom edge
                g.DrawLine(new Pen(Color.FromArgb(30, 22, 14), 1), tieX, y + tieH, tieX + tieW, y + tieH);
                // Bolt marks
                g.FillEllipse(new SolidBrush(Color.FromArgb(100, 90, 70)),
                    railLeft - 4, y + tieH / 2 - 3, 6, 6);
                g.FillEllipse(new SolidBrush(Color.FromArgb(100, 90, 70)),
                    railRight - 2, y + tieH / 2 - 3, 6, 6);
            }

            // Left rail
            var railBrush = new LinearGradientBrush(
                new Point(railLeft, 0), new Point(railLeft + railW, 0),
                Color.FromArgb(160, 165, 175), Color.FromArgb(90, 95, 105));
            g.FillRectangle(railBrush, railLeft, trackTop, railW, trackH);
            // Rail highlight
            g.DrawLine(new Pen(Color.FromArgb(210, 215, 225), 1), railLeft + 1, trackTop, railLeft + 1, H);

            // Right rail
            var railBrush2 = new LinearGradientBrush(
                new Point(railRight, 0), new Point(railRight + railW, 0),
                Color.FromArgb(160, 165, 175), Color.FromArgb(90, 95, 105));
            g.FillRectangle(railBrush2, railRight, trackTop, railW, trackH);
            g.DrawLine(new Pen(Color.FromArgb(210, 215, 225), 1), railRight + 1, trackTop, railRight + 1, H);

            // Horizon fade
            var horizBrush = new LinearGradientBrush(
                new Point(0, trackTop - 28), new Point(0, trackTop),
                Color.FromArgb(0, 8, 10, 14), Color.FromArgb(100, 22, 24, 30));
            g.FillRectangle(horizBrush, W / 2 - tieW / 2 - 10, trackTop - 28, tieW + 20, 30);

            // Label
            if (phase == Phase.Running || phase == Phase.Countdown)
            {
                var lbl = new Font("Consolas", 8f);
                var s = g.MeasureString("SIMULATED TRAIN TRACK — MAINTAIN FOCUS", lbl);
                g.DrawString("SIMULATED TRAIN TRACK — MAINTAIN FOCUS", lbl,
                    new SolidBrush(Color.FromArgb(55, 130, 120, 100)),
                    W / 2 - s.Width / 2, trackTop + 2);
            }
        }

        // ── Welcome Screen ────────────────────────────────────────────
        void DrawWelcome(Graphics g, int W, int H)
        {
            int cy = (H - 120) / 2;

            // Title
            DrawCentered(g, "WAFV", new Font("Consolas", 52f, FontStyle.Bold),
                Color.FromArgb(220, 200, 80), W, cy - 60);

            DrawCentered(g, "VIGILANCE TEST", new Font("Consolas", 16f, FontStyle.Bold),
                Color.FromArgb(140, 180, 200), W, cy + 10);

            // Divider
            int dw = 360;
            g.DrawLine(new Pen(Color.FromArgb(60, 140, 180, 200), 1),
                W / 2 - dw / 2, cy + 42, W / 2 + dw / 2, cy + 42);

            // Instructions
            string[] lines = {
            "A continuous stream of symbols will appear on screen.",
            $"Press  SPACEBAR  only when you see:  [ {TARGET_SYMBOL} ]",
            "Ignore all other symbols.",
            "",
            $"Test duration: {TEST_DURATION_SEC / 60} minutes  ·  Respond within {RESPONSE_WINDOW_MS}ms",
            "",
            "Stay focused. Targets are rare.",
        };

            var bodyFont = new Font("Consolas", 10.5f);
            int ly = cy + 60;
            foreach (var line in lines)
            {
                var color = line.Contains(TARGET_SYMBOL) ? Color.FromArgb(255, 220, 60)
                          : line.StartsWith("Test") ? Color.FromArgb(120, 160, 180)
                          : Color.FromArgb(160, 170, 185);
                DrawCentered(g, line, bodyFont, color, W, ly);
                ly += 24;
            }

            // CTA
            DrawCentered(g, "▶  PRESS SPACEBAR TO BEGIN", new Font("Consolas", 13f, FontStyle.Bold),
                Color.FromArgb(220, 200, 80), W, ly + 20);

            // Pulse ring around CTA
            float pulse = (float)(Math.Sin(DateTime.Now.Millisecond / 200.0) * 0.5 + 0.5);
            var pPen = new Pen(Color.FromArgb((int)(80 * pulse), 220, 200, 80), 1);
            g.DrawEllipse(pPen, W / 2 - 160, ly + 14, 320, 30);
        }

        // ── Countdown ─────────────────────────────────────────────────
        void DrawCountdown(Graphics g, int W, int H)
        {
            int cy = (H - 120) / 2;
            DrawCentered(g, "READY", new Font("Consolas", 18f, FontStyle.Bold),
                Color.FromArgb(140, 180, 200), W, cy - 60);

            string num = countdownVal > 0 ? countdownVal.ToString() : "GO!";
            Color nc = countdownVal > 0 ? Color.FromArgb(220, 200, 80) : Color.FromArgb(60, 220, 140);
            DrawCentered(g, num, new Font("Consolas", 80f, FontStyle.Bold), nc, W, cy - 30);

            DrawCentered(g, $"Watch for:  [ {TARGET_SYMBOL} ]",
                new Font("Consolas", 12f), Color.FromArgb(160, 170, 185), W, cy + 80);
        }

        // ── Running ───────────────────────────────────────────────────
        void DrawRunning(Graphics g, int W, int H)
        {
            int roadTop = H - 120;
            int areaH = roadTop;

            // ── Header bar ──
            DrawHeader(g, W);

            // ── Main stimulus display ──
            int stimY = 100;
            int stimH = areaH - stimY - 60;

            // Stimulus box
            int bw = 220, bh = 180;
            int bx = W / 2 - bw / 2;
            int by = stimY + stimH / 2 - bh / 2;

            // Box background glow
            if (symbolVisible && currentIsTarget)
            {
                var glow = new SolidBrush(Color.FromArgb(18, 220, 200, 60));
                g.FillRectangle(glow, bx - 20, by - 20, bw + 40, bh + 40);
            }

            // Box border
            Color borderColor = symbolVisible && currentIsTarget
                ? Color.FromArgb(180, 220, 180, 60)
                : Color.FromArgb(50, 100, 130, 160);
            g.DrawRectangle(new Pen(borderColor, symbolVisible && currentIsTarget ? 2 : 1),
                bx, by, bw, bh);

            // Symbol
            if (symbolVisible)
            {
                bool isTarget = currentIsTarget;
                // We show the symbol the same size whether target or not — no visual hint
                var symFont = new Font("Consolas", 72f, FontStyle.Bold);
                var symColor = Color.FromArgb(230, 230, 240);
                var symSize = g.MeasureString(currentSymbol, symFont);
                g.DrawString(currentSymbol, symFont, new SolidBrush(symColor),
                    W / 2 - symSize.Width / 2, by + bh / 2 - symSize.Height / 2);
            }
            else
            {
                // Blank / fixation cross
                var crossPen = new Pen(Color.FromArgb(40, 80, 100), 1);
                g.DrawLine(crossPen, W / 2 - 10, by + bh / 2, W / 2 + 10, by + bh / 2);
                g.DrawLine(crossPen, W / 2, by + bh / 2 - 10, W / 2, by + bh / 2 + 10);
            }

            // ── Feedback flash ──
            if (feedbackColor != Color.Transparent)
            {
                var ff = new Font("Consolas", 14f, FontStyle.Bold);
                var fs = g.MeasureString(feedbackText, ff);
                g.DrawString(feedbackText, ff, new SolidBrush(feedbackColor),
                    W / 2 - fs.Width / 2, by + bh + 16);
            }

            // ── History strip ──
            DrawHistoryStrip(g, W, areaH - 44);

            // ── Bottom prompt ──
            DrawCentered(g, "SPACEBAR = respond  ·  ESC = end early",
                new Font("Consolas", 8.5f), Color.FromArgb(55, 120, 150), W, areaH - 20);
        }

        void DrawHeader(Graphics g, int W)
        {
            // Background
            g.FillRectangle(new SolidBrush(Color.FromArgb(12, 16, 22)), 0, 0, W, 56);
            g.DrawLine(new Pen(Color.FromArgb(30, 60, 80), 1), 0, 56, W, 56);

            // Time
            string timeStr = $"{timeLeft / 60:D2}:{timeLeft % 60:D2}";
            Color timeCol = timeLeft <= 60 ? Color.FromArgb(255, 80, 80)
                           : timeLeft <= 120 ? Color.FromArgb(255, 180, 40)
                           : Color.FromArgb(60, 220, 140);
            g.DrawString(timeStr, new Font("Consolas", 22f, FontStyle.Bold),
                new SolidBrush(timeCol), 20, 14);

            // Target reminder
            DrawCentered(g, $"TARGET: [ {TARGET_SYMBOL} ]",
                new Font("Consolas", 11f, FontStyle.Bold),
                Color.FromArgb(200, 180, 50), W, 18);

            // Stats on right
            var sf = new Font("Consolas", 9f);
            int rx = W - 200;
            g.DrawString($"HITS: {hits}", sf, new SolidBrush(Color.FromArgb(60, 200, 130)), rx, 8);
            g.DrawString($"MISS: {misses}", sf, new SolidBrush(Color.FromArgb(200, 80, 80)), rx, 22);
            g.DrawString($"FALSE: {falseAlarms}", sf, new SolidBrush(Color.FromArgb(200, 140, 40)), rx, 36);

            // Progress bar
            float progress = 1f - (float)timeLeft / TEST_DURATION_SEC;
            g.FillRectangle(new SolidBrush(Color.FromArgb(20, 30, 40)), 0, 54, W, 3);
            g.FillRectangle(new SolidBrush(timeCol), 0, 54, (int)(W * progress), 3);
        }

        void DrawHistoryStrip(Graphics g, int W, int y)
        {
            if (history.Count == 0) return;
            var recent = history.TakeLast(HISTORY_MAX).ToList();
            int sw = 24, gap = 4;
            int totalW = recent.Count * (sw + gap);
            int startX = W / 2 - totalW / 2;

            for (int i = 0; i < recent.Count; i++)
            {
                var item = recent[i];
                int x = startX + i * (sw + gap);
                Color c = item.isTarget && item.wasHit ? Color.FromArgb(60, 180, 120)   // hit
                        : item.isTarget && !item.wasHit ? Color.FromArgb(180, 60, 60)    // miss
                        : Color.FromArgb(35, 50, 65);                                     // non-target
                g.FillRectangle(new SolidBrush(c), x, y, sw, 16);
                var sf = new Font("Consolas", 7f);
                var ss = g.MeasureString(item.sym, sf);
                g.DrawString(item.sym, sf, new SolidBrush(Color.FromArgb(180, 190, 200)),
                    x + sw / 2 - ss.Width / 2, y + 2);
            }
        }

        // ── Results ───────────────────────────────────────────────────
        void DrawResults(Graphics g, int W, int H)
        {
            int cy = 40;

            DrawCentered(g, "TEST COMPLETE", new Font("Consolas", 22f, FontStyle.Bold),
                Color.FromArgb(220, 200, 80), W, cy);
            cy += 46;

            // ── Score box ──
            int bw = 560, bh = 380;
            int bx = W / 2 - bw / 2;
            g.FillRectangle(new SolidBrush(Color.FromArgb(14, 18, 26)), bx, cy, bw, bh);
            g.DrawRectangle(new Pen(Color.FromArgb(40, 80, 110), 1), bx, cy, bw, bh);

            double hitRate = totalTargets > 0 ? (double)hits / totalTargets * 100 : 0;
            double faRate = totalStimuli > 0 ? (double)falseAlarms / totalStimuli * 100 : 0;
            double meanRT = reactionTimes.Count > 0 ? reactionTimes.Average() : 0;
            double sdRT = reactionTimes.Count > 1
                ? Math.Sqrt(reactionTimes.Select(r => Math.Pow(r - meanRT, 2)).Average())
                : 0;
            double dprime = CalcDPrime(hitRate / 100.0, faRate / 100.0);

            string grade =
                hitRate >= 90 && falseAlarms <= 2 && meanRT < 500 ? "EXCELLENT" :
                hitRate >= 75 && falseAlarms <= 6 ? "GOOD" :
                hitRate >= 55 ? "AVERAGE" :
                hitRate >= 35 ? "BELOW AVERAGE" : "POOR";

            Color gradeColor =
                grade == "EXCELLENT" ? Color.FromArgb(60, 220, 140) :
                grade == "GOOD" ? Color.FromArgb(100, 180, 255) :
                grade == "AVERAGE" ? Color.FromArgb(220, 200, 80) :
                grade == "BELOW AVERAGE" ? Color.FromArgb(255, 160, 60) :
                                           Color.FromArgb(255, 80, 80);

            int ry = cy + 22;
            DrawCentered(g, grade, new Font("Consolas", 20f, FontStyle.Bold), gradeColor, W, ry);
            ry += 40;

            // Divider
            g.DrawLine(new Pen(Color.FromArgb(35, 60, 80)), bx + 40, ry, bx + bw - 40, ry);
            ry += 16;

            DrawResultRow(g, bx, ry, bw, "Total stimuli presented", totalStimuli.ToString(), Color.FromArgb(140, 160, 180)); ry += 28;
            DrawResultRow(g, bx, ry, bw, "Target stimuli", totalTargets.ToString(), Color.FromArgb(140, 160, 180)); ry += 28;
            DrawResultRow(g, bx, ry, bw, "Hits (correct detections)", $"{hits}  ({hitRate:F1}%)", Color.FromArgb(60, 200, 130)); ry += 28;
            DrawResultRow(g, bx, ry, bw, "Misses (undetected targets)", misses.ToString(), misses > 3 ? Color.FromArgb(220, 80, 80) : Color.FromArgb(180, 180, 200)); ry += 28;
            DrawResultRow(g, bx, ry, bw, "False alarms", $"{falseAlarms}  ({faRate:F1}%)", falseAlarms > 4 ? Color.FromArgb(220, 140, 40) : Color.FromArgb(180, 180, 200)); ry += 28;
            DrawResultRow(g, bx, ry, bw, "Mean reaction time", meanRT > 0 ? $"{meanRT:F0} ms" : "—", Color.FromArgb(140, 200, 255)); ry += 28;
            DrawResultRow(g, bx, ry, bw, "RT std deviation", sdRT > 0 ? $"{sdRT:F0} ms" : "—", Color.FromArgb(140, 200, 255)); ry += 28;
            DrawResultRow(g, bx, ry, bw, "Sensitivity (d')", dprime > 0 ? $"{dprime:F2}" : "—", Color.FromArgb(200, 180, 255)); ry += 28;

            g.DrawLine(new Pen(Color.FromArgb(35, 60, 80)), bx + 40, ry + 4, bx + bw - 40, ry + 4);
            ry += 20;

            DrawCentered(g,
                "d' > 2.5: excellent sensitivity  ·  d' < 1.0: impaired vigilance",
                new Font("Consolas", 8f), Color.FromArgb(70, 100, 120), W, ry);

            // RT histogram
            if (reactionTimes.Count > 2)
                DrawRTHistogram(g, bx + 40, cy + bh + 16, bw - 80, 80);

            // Restart
            DrawCentered(g, "PRESS SPACEBAR to take the test again",
                new Font("Consolas", 10f, FontStyle.Bold),
                Color.FromArgb(160, 140, 50), W, cy + bh + (reactionTimes.Count > 2 ? 116 : 20));
        }

        void DrawResultRow(Graphics g, int bx, int y, int bw, string label, string value, Color valColor)
        {
            g.DrawString(label, new Font("Consolas", 9.5f),
                new SolidBrush(Color.FromArgb(120, 140, 160)), bx + 40, y);
            var vs = g.MeasureString(value, new Font("Consolas", 9.5f, FontStyle.Bold));
            g.DrawString(value, new Font("Consolas", 9.5f, FontStyle.Bold),
                new SolidBrush(valColor), bx + bw - 40 - vs.Width, y);
        }

        void DrawRTHistogram(Graphics g, int x, int y, int w, int h)
        {
            if (reactionTimes.Count < 2) return;

            g.DrawString("REACTION TIME DISTRIBUTION", new Font("Consolas", 8f),
                new SolidBrush(Color.FromArgb(70, 100, 120)), x, y - 14);

            double min = 0, max = RESPONSE_WINDOW_MS;
            int bins = 12;
            int[] counts = new int[bins];
            foreach (var rt in reactionTimes)
            {
                int b = Math.Min((int)((rt - min) / (max - min) * bins), bins - 1);
                counts[b]++;
            }
            int maxCount = counts.Max();
            if (maxCount == 0) return;

            int barW = w / bins - 2;
            for (int i = 0; i < bins; i++)
            {
                int barH = maxCount > 0 ? (int)((double)counts[i] / maxCount * (h - 16)) : 0;
                Color bc = counts[i] > 0 ? Color.FromArgb(60, 160, 220) : Color.FromArgb(20, 35, 50);
                g.FillRectangle(new SolidBrush(bc),
                    x + i * (barW + 2), y + h - barH - 16, barW, barH);
            }
            g.DrawLine(new Pen(Color.FromArgb(40, 60, 80)), x, y + h - 16, x + w, y + h - 16);

            // X axis labels
            var sf = new Font("Consolas", 7f);
            g.DrawString("0ms", sf, new SolidBrush(Color.FromArgb(60, 90, 110)), x, y + h - 12);
            string maxLabel = $"{RESPONSE_WINDOW_MS}ms";
            var ms = g.MeasureString(maxLabel, sf);
            g.DrawString(maxLabel, sf, new SolidBrush(Color.FromArgb(60, 90, 110)),
                x + w - ms.Width, y + h - 12);
        }

        // ── d' (sensitivity) ─────────────────────────────────────────
        double CalcDPrime(double hitRate, double faRate)
        {
            hitRate = Math.Max(0.01, Math.Min(0.99, hitRate));
            faRate = Math.Max(0.01, Math.Min(0.99, faRate));
            return InverseNormal(hitRate) - InverseNormal(faRate);
        }

        // Approximation of inverse normal (probit)
        double InverseNormal(double p)
        {
            double[] a = { -3.969683028665376e+01, 2.209460984245205e+02,
                        -2.759285104469687e+02, 1.383577518672690e+02,
                        -3.066479806614716e+01, 2.506628277459239e+00 };
            double[] b = { -5.447609879822406e+01, 1.615858368580409e+02,
                        -1.556989798598866e+02, 6.680131188771972e+01,
                        -1.328068155288572e+01 };
            double[] c = { -7.784894002430293e-03, -3.223964580411365e-01,
                        -2.400758277161838e+00, -2.549732539343734e+00,
                         4.374664141464968e+00, 2.938163982698783e+00 };
            double[] d = { 7.784695709041462e-03, 3.224671290700398e-01,
                        2.445134137142996e+00, 3.754408661907416e+00 };
            double pLow = 0.02425, pHigh = 1 - pLow;
            double q, r;
            if (p < pLow)
            {
                q = Math.Sqrt(-2 * Math.Log(p));
                return (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) /
                       ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
            }
            if (p <= pHigh)
            {
                q = p - 0.5; r = q * q;
                return (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * q /
                       (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
            }
            q = Math.Sqrt(-2 * Math.Log(1 - p));
            return -(((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) /
                    ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
        }

        // ── Utility ───────────────────────────────────────────────────
        void DrawCentered(Graphics g, string text, Font font, Color color, int W, int y)
        {
            if (string.IsNullOrEmpty(text)) return;
            var size = g.MeasureString(text, font);
            g.DrawString(text, font, new SolidBrush(color), W / 2 - size.Width / 2, y);
        }

        // ─────────────────────────────────────────────────────────────
        //  ENTRY POINT
        // ─────────────────────────────────────────────────────────────
        //[STAThread]
        //static void Main()
        //{
        //    Application.EnableVisualStyles();
        //    Application.SetCompatibleTextRenderingDefault(false);
        //    Application.Run(new WafvVigilanceTest());
        //}
    }
}
