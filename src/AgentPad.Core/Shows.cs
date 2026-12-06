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
    /// Decides when to play a show across all 9 keys.
    ///  • Everyone busy (3+ agents, all running, nobody waiting): a cat parade or shooting star every few minutes.
    ///  • The last busy agent finishes and nobody's waiting: confetti.
    /// Never starts a show while something needs you.
    /// </summary>
    public sealed class Choreographer
    {
        public static readonly Double FirstBusyShowAfter = 45;
        public static readonly Double MinGap = 180;
        public static readonly Double MaxGap = 300;

        private readonly Random _rng;
        private Double _nextBusyShowAt;
        private Int32 _prevRunning;
        private Int32 _busyShows;

        public Choreographer(Int32 seed = 0) => this._rng = seed == 0 ? new Random() : new Random(seed);

        public Show Current { get; private set; }

        public static Double DurationOf(ShowKind k) => k switch
        {
            ShowKind.GiantCat => 7.2,
            ShowKind.CatParade => 6.6,
            ShowKind.ShootingStar => 2.8,
            _ => 4.2,
        };

        public void Update(IReadOnlyList<Tile> tiles, Double now)
        {
            if (this.Current != null && !this.Current.IsActive(now) && now >= this.Current.Start)
            {
                this.Current = null;
            }

            var agents = tiles.Where(t => t.Kind == TileKind.Agent).Select(t => t.Agent)
                .Concat(tiles.Where(t => t.Kind == TileKind.Overflow).SelectMany(t => t.Hidden))
                .ToList();
            var anyWaiting = agents.Any(a => a.State == AgentState.NeedsYou);
            var running = agents.Count(a => a.State == AgentState.Running);
            var allBusy = agents.Count >= 3 && running == agents.Count;

            if (!anyWaiting && this.Current == null && this._prevRunning >= 2 && running == 0
                && agents.Any(a => a.State == AgentState.Done))
            {
                this.Play(ShowKind.Confetti, now);
            }

            if (allBusy && !anyWaiting)
            {
                if (this._nextBusyShowAt == 0)
                {
                    this._nextBusyShowAt = now + FirstBusyShowAfter;
                }
                else if (now >= this._nextBusyShowAt && this.Current == null)
                {
                    var busyCycle = new[] { ShowKind.GiantCat, ShowKind.CatParade, ShowKind.ShootingStar };
                    this.Play(busyCycle[this._busyShows++ % busyCycle.Length], now);
                    this._nextBusyShowAt = now + MinGap + (this._rng.NextDouble() * (MaxGap - MinGap));
                }
            }
            else
            {
                this._nextBusyShowAt = 0;
            }

            this._prevRunning = running;
        }

        /// <summary>Starts a show now (also used by the "Play a show" demo action).</summary>
        public void Play(ShowKind kind, Double now) =>
            this.Current = new Show(kind, now, DurationOf(kind), this._rng.Next(1, Int32.MaxValue));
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

            // Sparkles dropped along the path linger and twinkle out.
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
                var h = 1.8 * s * Math.Abs(Math.Cos(tt * 6 + i)) + (0.6 * s); // flutter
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
