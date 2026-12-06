namespace AgentPad.Core
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public enum ShowKind
    {
        GiantCat,
        CatParade,
        ShootingStar,
        Confetti,
    }

    public sealed record Show(ShowKind Kind, Double Start, Double Duration, Int32 Seed)
    {
        public Boolean IsActive(Double now) => now >= this.Start && now < this.Start + this.Duration;
    }

    /// <summary>
    /// Decides when to play a show across all 9 keys without requiring any manual button press:
    ///  • While any job is running (and nobody is waiting): Giant George randomly visits across all 9 keys.
    ///  • Whenever a running job finishes into Done (and nobody is waiting): George &amp; Willow bound across the rows.
    ///  • When the computer is idle (if <c>idleShows</c> is enabled and nobody is waiting): George &amp; Willow visit
    ///    periodically and snap right back the instant you touch your keyboard or mouse.
    /// Never starts or continues a show while an agent needs your input.
    /// </summary>
    public sealed class Choreographer
    {
        public static readonly Double FirstRunningMin = 25;
        public static readonly Double FirstRunningMax = 55;
        public static readonly Double RunningMinGap = 75;
        public static readonly Double RunningMaxGap = 165;
        public static readonly Double IdleMinGap = 60;
        public static readonly Double IdleMaxGap = 140;

        // Backwards-compatible timing aliases for callers/tests.
        public static readonly Double FirstBusyShowAfter = FirstRunningMax;
        public static readonly Double MinGap = RunningMinGap;
        public static readonly Double MaxGap = RunningMaxGap;

        private readonly Random _rng;
        private readonly HashSet<String> _prevRunningKeys = new(StringComparer.Ordinal);
        private Boolean _primed;
        private Boolean _currentIsIdleShow;
        private Double _nextRunningShowAt;
        private Double _nextIdleShowAt;

        public Choreographer(Int32 seed = 0) => this._rng = seed == 0 ? new Random() : new Random(seed);

        public Show Current { get; private set; }

        public Boolean IsIdleShowActive => this.Current != null && this._currentIsIdleShow;

        public static Double DurationOf(ShowKind k) => k switch
        {
            ShowKind.GiantCat => 7.2,
            ShowKind.CatParade => 6.6,
            ShowKind.ShootingStar => 2.8,
            _ => 4.2,
        };

        public void Update(
            IReadOnlyList<Tile> tiles,
            Double now,
            Boolean idleShowsEnabled = false,
            Double systemIdleSeconds = 0,
            Double idleThresholdSeconds = 120)
        {
            if (this.Current != null && !this.Current.IsActive(now) && now >= this.Current.Start)
            {
                this.Current = null;
                this._currentIsIdleShow = false;
            }

            var agents = tiles.Where(t => t.Kind == TileKind.Agent).Select(t => t.Agent)
                .Concat(tiles.Where(t => t.Kind == TileKind.Overflow).SelectMany(t => t.Hidden))
                .Where(a => a != null)
                .ToList();

            var anyWaiting = agents.Any(a => a.State == AgentState.NeedsYou);
            var runningAgents = agents.Where(a => a.State == AgentState.Running).ToList();
            var justFinished = this._primed
                && agents.Any(a => a.State == AgentState.Done && this._prevRunningKeys.Contains(a.Key));

            this._prevRunningKeys.Clear();
            foreach (var r in runningAgents)
            {
                if (!String.IsNullOrEmpty(r.Key))
                {
                    this._prevRunningKeys.Add(r.Key);
                }
            }

            this._primed = true;

            // Never obscure a permission prompt or question; cancel even an in-progress show immediately.
            if (anyWaiting)
            {
                this.Current = null;
                this._currentIsIdleShow = false;
                this._nextRunningShowAt = 0;
                this._nextIdleShowAt = 0;
                return;
            }

            // Snap right back to normal keys if the user moves the mouse/keyboard during an idle-triggered show.
            if (this._currentIsIdleShow && systemIdleSeconds < 2.0)
            {
                this.Current = null;
                this._currentIsIdleShow = false;
                this._nextIdleShowAt = 0;
            }

            // 1. Small cats (George & Willow parade) run across the keys whenever a running job finishes!
            if (justFinished)
            {
                if (this.Current?.Kind != ShowKind.CatParade || !this.Current.IsActive(now))
                {
                    this.Play(ShowKind.CatParade, now, isIdleShow: false);
                }

                if (runningAgents.Count > 0)
                {
                    this._nextRunningShowAt = now + this.Between(RunningMinGap, RunningMaxGap);
                }

                return;
            }

            // 2. Giant George randomly appears across all 9 keys while one or more jobs are running.
            if (runningAgents.Count > 0)
            {
                this._nextIdleShowAt = 0;
                if (this._nextRunningShowAt == 0)
                {
                    this._nextRunningShowAt = now + this.Between(FirstRunningMin, FirstRunningMax);
                }
                else if (now >= this._nextRunningShowAt && this.Current == null)
                {
                    this.Play(ShowKind.GiantCat, now, isIdleShow: false);
                    this._nextRunningShowAt = now + this.Between(RunningMinGap, RunningMaxGap);
                }

                return;
            }

            this._nextRunningShowAt = 0;

            // 3. Computer-idle ambient mode: when no jobs are running and the computer has been idle >= threshold.
            var threshold = Math.Max(15.0, idleThresholdSeconds);
            if (idleShowsEnabled && systemIdleSeconds >= threshold)
            {
                if (this._nextIdleShowAt == 0)
                {
                    this.Play(ShowKind.GiantCat, now, isIdleShow: true);
                    this._nextIdleShowAt = now + DurationOf(ShowKind.GiantCat) + this.Between(IdleMinGap, IdleMaxGap);
                }
                else if (now >= this._nextIdleShowAt && this.Current == null)
                {
                    var pick = this._rng.Next(3) == 0 ? ShowKind.CatParade : ShowKind.GiantCat;
                    this.Play(pick, now, isIdleShow: true);
                    this._nextIdleShowAt = now + DurationOf(pick) + this.Between(IdleMinGap, IdleMaxGap);
                }
            }
            else
            {
                this._nextIdleShowAt = 0;
            }
        }

        /// <summary>Returns true if an idle-triggered show was cancelled because the user touched mouse/keyboard.</summary>
        public Boolean CancelIfUserActive(Double systemIdleSeconds)
        {
            if (this._currentIsIdleShow && this.Current != null && systemIdleSeconds < 2.0)
            {
                this.Current = null;
                this._currentIsIdleShow = false;
                this._nextIdleShowAt = 0;
                return true;
            }

            return false;
        }

        /// <summary>Starts a show now (also used by the test/preview action).</summary>
        public void Play(ShowKind kind, Double now, Boolean isIdleShow = false)
        {
            this._currentIsIdleShow = isIdleShow;
            this.Current = new Show(kind, now, DurationOf(kind), this._rng.Next(1, Int32.MaxValue));
        }

        private Double Between(Double min, Double max) =>
            min + (this._rng.NextDouble() * Math.Max(0, max - min));
    }

    /// <summary>
    /// Draws a show onto one key. The 3×3 keys are treated as one canvas with real gaps between
    /// them, so a sprite crossing from one key to the next briefly disappears in between, like a
    /// window.
    /// </summary>
    public static class ShowRenderer
    {
        /// <summary>Key size in show units, and the gap between keys (an estimate of the physical bezel).</summary>
        public const Double Key = 116;
        public const Double Gap = 29;
        public const Double Pitch = Key + Gap;
        public const Double GridSize = (3 * Key) + (2 * Gap);

        public static void Draw(Canvas c, Show show, Int32 keyIndex, Double now)
        {
            if (show == null || !show.IsActive(now) || keyIndex < 0 || keyIndex > 8)
            {
                return;
            }

            var s = Math.Min(c.Width, c.Height) / Key;
            var ox = (keyIndex % 3) * Pitch;
            var oy = (keyIndex / 3) * Pitch;
            var t = now - show.Start;

            switch (show.Kind)
            {
                case ShowKind.GiantCat:
                    Whimsy.GiantCatPad(c, s, ox, oy, t, show.Duration);
                    break;
                case ShowKind.CatParade:
                    CatParade(c, s, ox, oy, t, now);
                    break;
                case ShowKind.ShootingStar:
                    ShootingStar(c, s, ox, oy, t, show.Duration);
                    break;
                case ShowKind.Confetti:
                    Confetti(c, s, ox, oy, t, show.Seed);
                    break;
            }
        }

        // George (Scottish Straight) and his friend Willow (Scottish Fold) chase a rolling ball of yarn across all three rows.
        private static void CatParade(Canvas c, Double s, Double ox, Double oy, Double t, Double now)
        {
            const Double RowTime = 2.2;
            var row = (Int32)(t / RowTime);
            if (row > 2)
            {
                return;
            }

            var p = (t - (row * RowTime)) / RowTime;
            var dir = row % 2 == 0 ? 1.0 : -1.0;
            var span = GridSize + 210;
            var georgeX = dir > 0 ? -85 + (p * span) : GridSize + 85 - (p * span);
            var y = (row * Pitch) + 86;
            var ballX = georgeX + (dir * 38);
            var willowX = georgeX - (dir * 45);
            var hop = Math.Abs(Math.Sin(t * 7.5)) * 6.5;

            Whimsy.YarnBall(c, (ballX - ox) * s, (y + 4 - hop - oy) * s, s, dir * t * 9, dir, (y + 9 - oy) * s);
            Whimsy.RunningCat(c, (willowX - ox) * s, (y + 1.8 - oy) * s, s * 0.84, dir, (now * 1.18) + 0.7, Whimsy.WillowCoat);
            Whimsy.RunningCat(c, (georgeX - ox) * s, (y - oy) * s, s, dir, now, Whimsy.GeorgeCoat);
        }

        // A shooting star sweeps from top-left to bottom-right, leaving sparkles.
        private static void ShootingStar(Canvas c, Double s, Double ox, Double oy, Double t, Double duration)
        {
            var travel = 1.6;
            (Double x, Double y) At(Double tt)
            {
                var p = tt / travel;
                return (-60 + (p * (GridSize + 120)), -30 + (p * (GridSize + 40)) + (Math.Sin(p * Math.PI) * -40));
            }

            for (var i = 0; i < 18; i++)
            {
                var born = i * travel / 18;
                var age = t - born;
                if (age < 0 || age > 1.2)
                {
                    continue;
                }

                var (px, py) = At(born);
                px += ((i * 37) % 17) - 8;
                py += ((i * 53) % 15) - 7 + (age * 10);
                var tw = 0.6 + (0.4 * Math.Sin(age * 20));
                Whimsy.Star(c, (px - ox) * s, (py - oy) * s, (3.2 * (1 - (age / 1.2)) + 0.6) * s, Rgba.Hex("#FFE9A8").WithAlpha(tw * (1 - (age / 1.2))));
            }

            if (t > travel)
            {
                return;
            }

            for (var k = 14; k >= 0; k--)
            {
                var (tx, ty) = At(t - (k * 0.018));
                var a = 1 - (k / 15.0);
                c.FillCircle((tx - ox) * s, (ty - oy) * s, (1.2 + (4.5 * a)) * s, Rgba.Hex("#FFF4CF").WithAlpha(a * 0.85));
            }

            var (hx, hy) = At(t);
            Whimsy.Star(c, (hx - ox) * s, (hy - oy) * s, 9 * s, Rgba.Hex("#FFFFFF"));
        }

        // Confetti falls across all nine keys.
        private static void Confetti(Canvas c, Double s, Double ox, Double oy, Double t, Int32 seed)
        {
            var rng = new Random(seed);
            var colors = new[] { Theme.Running, Theme.NeedsYou, Theme.Done, Rgba.Hex("#D97757"), Rgba.Hex("#A57CF0"), Rgba.Hex("#E2557A") };
            for (var i = 0; i < 80; i++)
            {
                var x0 = rng.NextDouble() * GridSize;
                var delay = rng.NextDouble() * 1.4;
                var vy = 70 + (rng.NextDouble() * 60);
                var sway = 6 + (rng.NextDouble() * 10);
                var spin = (rng.NextDouble() * 10) - 5;
                var col = colors[rng.Next(colors.Length)];
                var tt = t - delay;
                if (tt < 0)
                {
                    continue;
                }

                var x = x0 + (Math.Sin((tt * 3) + i) * sway);
                var y = -12 + (vy * tt) + (20 * tt * tt);
                if (y > GridSize + 10)
                {
                    continue;
                }

                var lx = (x - ox) * s;
                var ly = (y - oy) * s;
                if (lx < -8 * s || ly < -8 * s || lx > c.Width + (8 * s) || ly > c.Height + (8 * s))
                {
                    continue;
                }

                var a = spin * tt;
                var w = 3.2 * s;
                var h = 1.8 * s * Math.Abs(Math.Cos(tt * 6 + i)) + (0.6 * s);
                var ca = Math.Cos(a);
                var sa = Math.Sin(a);
                c.FillPolygon(new List<(Double, Double)>
                {
                    (lx + (-w * ca) - (-h * sa), ly + (-w * sa) + (-h * ca)),
                    (lx + (w * ca) - (-h * sa), ly + (w * sa) + (-h * ca)),
                    (lx + (w * ca) - (h * sa), ly + (w * sa) + (h * ca)),
                    (lx + (-w * ca) - (h * sa), ly + (-w * sa) + (h * ca)),
                }, col);
            }
        }
    }
}
