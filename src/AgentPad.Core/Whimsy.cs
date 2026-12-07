namespace AgentPad.Core
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// The playful bits. Each one still carries information: the fire's size tracks tool-call
    /// activity, George wakes up when a wait gets long, sparkles mark a fresh finish.
    /// All coordinates are in "key units" (a 116-unit key) and scaled by <c>s</c>.
    /// </summary>
    public static class Whimsy
    {
        public static readonly Rgba FlameOuter = Rgba.Hex("#F07A1E");
        public static readonly Rgba FlameMid = Rgba.Hex("#F7A531");
        public static readonly Rgba FlameCore = Rgba.Hex("#FFE07A");
        public static readonly Rgba Log = Rgba.Hex("#6B4A2B");

        // ── Campfire: "cooking" ─────────────────────────────────────────────────

        /// <summary>How hard the agent is working, 0..1, from tool calls in the last 15 s, plus a flare right after each call.</summary>
        public static Double Heat(IReadOnlyList<Int64> beats, Double now)
        {
            if (beats.Count == 0)
            {
                return 0.25;
            }

            var recent = beats.Count(b => now - b <= 15);
            var last = now - beats.Max();
            var flare = Math.Max(0, 1 - (last / 1.4)) * 0.3;
            var baseHeat = last > 60 ? 0.12 : 0.35 + (0.55 * Math.Min(1, recent / 4.0));
            return Math.Clamp(baseHeat + flare, 0, 1);
        }

        public static void Campfire(Canvas c, Double cx, Double baseY, Double s, Double now, Double heat, IReadOnlyList<Int64> beats)
        {
            // Logs.
            c.Line((cx - 15) * s, (baseY + 3) * s, (cx + 13) * s, (baseY - 1) * s, 3.4 * s, Log);
            c.Line((cx - 13) * s, (baseY - 1) * s, (cx + 15) * s, (baseY + 3) * s, 3.4 * s, Log);

            // Embers glow even when the fire is low.
            c.FillEllipse(cx * s, (baseY + 0.5) * s, 12 * s, 2.8 * s, FlameOuter.WithAlpha(0.35 + (0.25 * Math.Sin(now * 5))));

            var flames = new[] { (dx: -8.0, hk: 0.70, ph: 0.0), (dx: 8.0, hk: 0.75, ph: 2.1), (dx: 0.0, hk: 1.0, ph: 4.2) };
            foreach (var (dx, hk, ph) in flames)
            {
                var flicker = 1 + (0.16 * Math.Sin((now * 9) + ph)) + (0.08 * Math.Sin((now * 17.3) + (ph * 1.7)));
                var h = Math.Max(4, 26 * heat * hk * flicker);
                var w = 7 + (5 * heat * hk);
                var sway = 2.2 * Math.Sin((now * 6) + ph);
                Flame(c, (cx + dx) * s, baseY * s, w * s, h * s, sway * s, FlameOuter);
                Flame(c, (cx + dx) * s, baseY * s, w * 0.66 * s, h * 0.68 * s, sway * 0.8 * s, FlameMid);
                Flame(c, (cx + dx) * s, baseY * s, w * 0.36 * s, h * 0.4 * s, sway * 0.6 * s, FlameCore);
            }

            // A spark floats up from each recent tool call.
            foreach (var b in beats)
            {
                var age = now - b;
                if (age < 0 || age > 1.8)
                {
                    continue;
                }

                var jitter = ((b * 7919) % 13) - 6;
                var sx = cx + jitter + (3 * Math.Sin(age * 6));
                var sy = baseY - 10 - (age * 22);
                c.FillCircle(sx * s, sy * s, 1.3 * s, FlameCore.WithAlpha(1 - (age / 1.8)));
            }
        }

        /// <summary>A teardrop flame: round bottom of width w sitting on baseY, tip h above it, leaning by sway.</summary>
        public static void Flame(Canvas c, Double x, Double baseY, Double w, Double h, Double sway, Rgba col)
        {
            var r = w / 2;
            var cy = baseY - r;
            var tipX = x + sway;
            var tipY = baseY - Math.Max(h, w);
            var pts = new List<(Double, Double)>();
            for (var i = 0; i <= 6; i++)
            {
                var a = Math.PI * i / 6; // right → bottom → left
                pts.Add((x + (r * Math.Cos(a)), cy + (r * Math.Sin(a))));
            }

            for (var i = 1; i <= 5; i++)
            {
                pts.Add(Bez((x - r, cy), (x - (r * 0.85) + (sway * 0.2), cy - ((cy - tipY) * 0.55)), (tipX, tipY), i / 5.0));
            }

            for (var i = 1; i < 5; i++)
            {
                pts.Add(Bez((tipX, tipY), (x + (r * 0.85) + (sway * 0.2), cy - ((cy - tipY) * 0.55)), (x + r, cy), i / 5.0));
            }

            c.FillPolygon(pts, col);
        }

        private static (Double, Double) Bez((Double x, Double y) a, (Double x, Double y) b, (Double x, Double y) d, Double t)
        {
            var u = 1 - t;
            return ((u * u * a.x) + (2 * u * t * b.x) + (t * t * d.x), (u * u * a.y) + (2 * u * t * b.y) + (t * t * d.y));
        }

        // ── George (Scottish Straight: plush cream-buff coat, round cheeks, olive-gold eyes, white whiskers)
        //    & his friend Willow (Scottish Fold: folded cap ears, plush blue-silver coat, amber eyes) ──

        public static readonly Rgba Fur = Rgba.Hex("#E5BA88");
        public static readonly Rgba Belly = Rgba.Hex("#F1D4AF");
        public static readonly Rgba Tabby = Rgba.Hex("#CB9A67");
        public static readonly Rgba PawFur = Rgba.Hex("#EECA9E");
        public static readonly Rgba Cream = Rgba.Hex("#FAF0E4");
        public static readonly Rgba Whisker = Rgba.Hex("#FFFDF9");
        public static readonly Rgba Iris = Rgba.Hex("#ABA95E");
        public static readonly Rgba IrisGlow = Rgba.Hex("#C5C278");
        public static readonly Rgba Pupil = Rgba.Hex("#181512");
        public static readonly Rgba Ink = Rgba.Hex("#332216");
        public static readonly Rgba InnerEar = Rgba.Hex("#E3A196");
        public static readonly Rgba Nose = Rgba.Hex("#D97E73");
        public static readonly Rgba Blush = Rgba.Hex("#EA928B");

        public readonly record struct CatCoat(
            Rgba Fur,
            Rgba Belly,
            Rgba Stripe,
            Rgba Cream,
            Rgba Paw,
            Rgba Iris,
            Boolean FoldedEars = false);

        public static readonly CatCoat GeorgeCoat = new(Fur, Belly, Tabby, Cream, PawFur, Iris, FoldedEars: false);
        public static readonly CatCoat WillowCoat = new(
            Rgba.Hex("#B6BECC"),
            Rgba.Hex("#DCE1EB"),
            Rgba.Hex("#8E97A8"),
            Rgba.Hex("#F5F7FB"),
            Rgba.Hex("#CBD2DF"),
            Rgba.Hex("#D89643"),
            FoldedEars: true);

        // Kept as aliases so external callers / tests remain source-compatible.
        public static readonly CatCoat GingerCoat = GeorgeCoat;
        public static readonly CatCoat LatteKittenCoat = WillowCoat;

        private const Double O = 1.4; // outline thickness, key units

        private static void FillRoundedTri(Canvas c, List<(Double x, Double y)> tri, Double r, Rgba col)
        {
            var closed = new List<(Double, Double)> { tri[0], tri[1], tri[2], tri[0] };
            c.FillPolygon(tri, col);
            c.Polyline(closed, r * 2, col);
        }

        private static List<(Double, Double)> Arc(Double cx, Double cy, Double rx, Double ry, Int32 steps = 6)
        {
            var pts = new List<(Double, Double)>(steps + 1);
            for (var i = 0; i <= steps; i++)
            {
                var t = -1.0 + (2.0 * i / steps);
                pts.Add((cx + (t * rx), cy + ((1 - (t * t)) * ry)));
            }

            return pts;
        }

        /// <summary>
        /// George the Scottish Straight curled up napping on a warm laptop. Asleep: happy curved eyes,
        /// occasional ear twitch, breathing tummy, glossy nose bubble and drifting z's. <paramref name="awake"/>:
        /// big round olive-gold eyes that blink, waving paw, perked Scottish Straight ears, and a bouncing "!".
        /// </summary>
        public static void SleepingCat(Canvas c, Double ox, Double oy, Double s, Double now, Boolean awake, Rgba alertColor)
        {
            Double X(Double u) => (ox + u) * s;
            Double Y(Double v) => (oy + v) * s;
            var o = O * s;

            var breathe = awake ? 1.0 : 1.0 + (0.065 * Math.Sin(now * 2.2));
            var twitch = awake ? 0.0 : Math.Pow(Math.Max(0, Math.Sin(now * 1.6)), 24) * 1.8;
            var flick = awake ? 2.2 * Math.Sin(now * 8.0) : 0.5 * Math.Sin(now * 1.1);
            var lift = awake ? 1.9 : 0.0;
            Double hx = -8.5, hy = awake ? -3.0 : -1.2;

            // Thick plush Scottish Straight tail wrapped snugly around his hip (solid warm buff-cream).
            var tailEnd = (x: X(-2.4), y: Y(10.5 + (flick * 0.25)));
            var tail = new List<(Double, Double)>
            {
                (X(14.4), Y(0.5)), (X(18.8), Y(4.9)), (X(14.4), Y(9.8)), (X(4.8), Y(11.0)), tailEnd,
            };
            var tailPlushTip = new List<(Double, Double)> { (X(1.4), Y(10.9 + (flick * 0.14))), tailEnd };

            // Neat, slightly shorter & wider-set rounded Scottish Straight ears.
            var earLTip = (x: hx - 7.3, y: hy - 10.7 - lift);
            var earRTip = (x: hx + 7.3 + (twitch * 0.35), y: hy - 10.7 - lift - twitch);
            var earL = new List<(Double x, Double y)> { (X(hx - 8.6), Y(hy - 2.3)), (X(earLTip.x), Y(earLTip.y)), (X(hx - 2.2), Y(hy - 7.3)) };
            var earR = new List<(Double x, Double y)> { (X(hx + 2.2), Y(hy - 7.3)), (X(earRTip.x), Y(earRTip.y)), (X(hx + 8.6), Y(hy - 2.3)) };
            var innerL = new List<(Double, Double)> { (X(hx - 7.3), Y(hy - 3.2)), (X(earLTip.x + 0.5), Y(earLTip.y + 1.9)), (X(hx - 3.1), Y(hy - 6.6)) };
            var innerR = new List<(Double, Double)> { (X(hx + 3.1), Y(hy - 6.6)), (X(earRTip.x - 0.5), Y(earRTip.y + 1.9)), (X(hx + 7.3), Y(hy - 3.2)) };
            var earRound = 1.35 * s;

            Double bx = X(4.4), by = Y(1.4 - ((breathe - 1) * 7)), brx = 15.6 * s, bry = 9.4 * breathe * s;
            var waveX = hx + 10.8;
            var waveY = hy + 1.2 + (1.5 * Math.Sin(now * 9.0));

            // 1. Unified ink silhouette pass.
            c.Polyline(tail, (4.6 * s) + (2 * o), Ink);
            c.FillCircle(tailEnd.x, tailEnd.y, (2.5 * s) + o, Ink);
            c.FillEllipse(bx, by, brx + o, bry + o, Ink);
            FillRoundedTri(c, earL, earRound + o, Ink);
            FillRoundedTri(c, earR, earRound + o, Ink);
            c.FillEllipse(X(hx), Y(hy), (10.6 * s) + o, (9.3 * s) + o, Ink);
            c.FillEllipse(X(hx), Y(hy + 2.2), (11.9 * s) + o, (7.1 * s) + o, Ink); // wide plush Scottish Straight cheeks
            c.FillEllipse(X(-10.2), Y(8.6), (3.2 * s) + o, (2.1 * s) + o, Ink);
            if (awake)
            {
                c.Line(X(hx + 6.9), Y(hy + 6.2), X(waveX), Y(waveY), (3.9 * s) + (2 * o), Ink);
                c.FillCircle(X(waveX), Y(waveY), (2.5 * s) + o, Ink);
            }
            else
            {
                c.FillEllipse(X(-4.6), Y(9.2), (3.2 * s) + o, (2.1 * s) + o, Ink);
            }

            // 2. Plush champagne-buff & oat-cream fills.
            c.Polyline(tail, 4.6 * s, Fur);
            c.Polyline(tailPlushTip, 4.4 * s, PawFur);
            c.FillCircle(tailEnd.x, tailEnd.y, 2.4 * s, PawFur);
            c.FillEllipse(bx, by, brx, bry, Fur);
            c.FillEllipse(bx + (1.6 * s), by + (3.1 * s), brx * 0.60, bry * 0.46, Belly);

            // Subtle warm honey coat shading along George's plush back.
            c.Line(X(4.0), Y(-6.6 - ((breathe - 1) * 9)), X(3.1), Y(-2.6), 1.6 * s, Tabby.WithAlpha(0.65));
            c.Line(X(8.9), Y(-5.9 - ((breathe - 1) * 9)), X(7.9), Y(-2.2), 1.6 * s, Tabby.WithAlpha(0.65));

            FillRoundedTri(c, earL, earRound, Fur);
            FillRoundedTri(c, earR, earRound, Fur);
            c.FillPolygon(innerL, InnerEar);
            c.FillPolygon(innerR, InnerEar);

            c.FillEllipse(X(hx), Y(hy), 10.6 * s, 9.3 * s, Fur);
            c.FillEllipse(X(hx), Y(hy + 2.2), 11.9 * s, 7.1 * s, Fur);

            // Soft Scottish Straight forehead "M" shading.
            c.Line(X(hx), Y(hy - 7.8), X(hx), Y(hy - 5.1), 1.15 * s, Tabby.WithAlpha(0.8));
            c.Line(X(hx - 2.6), Y(hy - 7.3), X(hx - 2.0), Y(hy - 5.3), 1.0 * s, Tabby.WithAlpha(0.8));
            c.Line(X(hx + 2.6), Y(hy - 7.3), X(hx + 2.0), Y(hy - 5.3), 1.0 * s, Tabby.WithAlpha(0.8));

            // Tucked paws in warm buff-cream.
            c.FillEllipse(X(-10.2), Y(8.6), 3.2 * s, 2.1 * s, PawFur);
            c.Line(X(-10.8), Y(9.3), X(-10.5), Y(10.2), 0.7 * s, Ink.WithAlpha(0.4));
            if (awake)
            {
                c.Line(X(hx + 6.9), Y(hy + 6.2), X(waveX), Y(waveY), 3.9 * s, Fur);
                c.FillCircle(X(waveX), Y(waveY), 2.5 * s, PawFur);
                c.FillCircle(X(waveX - 0.2), Y(waveY + 0.2), 0.95 * s, Nose);
            }
            else
            {
                c.FillEllipse(X(-4.6), Y(9.2), 3.2 * s, 2.1 * s, PawFur);
                c.Line(X(-5.2), Y(9.9), X(-4.9), Y(10.8), 0.7 * s, Ink.WithAlpha(0.4));
            }

            // 3. Plump ivory-cream peanut whisker pads, terracotta-rose nose, and bright white whiskers.
            c.FillEllipse(X(hx - 2.0), Y(hy + 3.6), 3.1 * s, 2.4 * s, Cream);
            c.FillEllipse(X(hx + 2.0), Y(hy + 3.6), 3.1 * s, 2.4 * s, Cream);
            c.FillEllipse(X(hx), Y(hy + 4.5), 2.8 * s, 1.9 * s, Cream);
            c.FillEllipse(X(hx - 7.2), Y(hy + 2.8), 2.3 * s, 1.4 * s, Blush.WithAlpha(0.55));
            c.FillEllipse(X(hx + 7.2), Y(hy + 2.8), 2.3 * s, 1.4 * s, Blush.WithAlpha(0.55));

            var wWhite = Whisker.WithAlpha(0.92);
            c.Line(X(hx - 7.8), Y(hy + 2.4), X(hx - 12.2), Y(hy + 2.1), 0.85 * s, wWhite);
            c.Line(X(hx - 7.6), Y(hy + 3.7), X(hx - 12.0), Y(hy + 4.9), 0.85 * s, wWhite);
            c.Line(X(hx + 7.8), Y(hy + 2.4), X(hx + 12.2), Y(hy + 2.1), 0.85 * s, wWhite);
            c.Line(X(hx + 7.6), Y(hy + 3.7), X(hx + 12.0), Y(hy + 4.9), 0.85 * s, wWhite);

            c.FillPolygon(new List<(Double, Double)> { (X(hx - 1.3), Y(hy + 2.0)), (X(hx + 1.3), Y(hy + 2.0)), (X(hx), Y(hy + 3.4)) }, Nose);
            if (awake)
            {
                c.FillEllipse(X(hx), Y(hy + 4.9), 1.1 * s, 0.9 * s, Nose);
            }

            var mouthL = Arc(X(hx - 1.05), Y(hy + 4.1), 1.05 * s, 0.85 * s, 4);
            var mouthR = Arc(X(hx + 1.05), Y(hy + 4.1), 1.05 * s, 0.85 * s, 4);
            c.Polyline(mouthL, 0.85 * s, Ink);
            c.Polyline(mouthR, 0.85 * s, Ink);

            if (awake)
            {
                var blinking = (now % 3.4) > 3.26;
                foreach (var ex in new[] { hx - 4.1, hx + 4.1 })
                {
                    if (blinking)
                    {
                        c.Polyline(Arc(X(ex), Y(hy - 0.1), 2.2 * s, -1.4 * s), 1.2 * s, Ink);
                    }
                    else
                    {
                        // George's big round sage-olive-gold Scottish Straight eyes!
                        c.FillCircle(X(ex), Y(hy - 0.4), 3.05 * s, Ink);
                        c.FillCircle(X(ex), Y(hy - 0.4), 2.4 * s, Iris);
                        c.FillCircle(X(ex), Y(hy - 0.4), 1.5 * s, Pupil);
                        c.FillCircle(X(ex - 0.85), Y(hy - 1.25), 0.85 * s, Rgba.Hex("#FFFFFF"));
                    }
                }

                var alertBob = Math.Abs(Math.Sin(now * 6.5)) * 1.6;
                c.Line(X(hx + 13.5), Y(hy - 18.5 - alertBob), X(hx + 13.5), Y(hy - 12.0 - alertBob), 2.6 * s, alertColor);
                c.FillCircle(X(hx + 13.5), Y(hy - 8.5 - alertBob), 1.45 * s, alertColor);
            }
            else
            {
                c.Polyline(Arc(X(hx - 4.1), Y(hy - 0.1), 2.1 * s, -1.55 * s), 1.25 * s, Ink);
                c.Polyline(Arc(X(hx + 4.1), Y(hy - 0.1), 2.1 * s, -1.55 * s), 1.25 * s, Ink);

                var bubble = 1.0 + (2.3 * (0.5 + (0.5 * Math.Sin(now * 2.2))));
                var bx0 = hx + 3.3 + (bubble * 0.6);
                var by0 = hy + 3.3;
                c.FillCircle(X(bx0), Y(by0), bubble * s, Rgba.Hex("#BFE3FF").WithAlpha(0.20));
                c.StrokeCircle(X(bx0), Y(by0), bubble * s, 0.8 * s, Rgba.Hex("#CBE8FF").WithAlpha(0.9));
                c.FillCircle(X(bx0 - (bubble * 0.35)), Y(by0 - (bubble * 0.35)), Math.Max(0.45, bubble * 0.24) * s, Rgba.Hex("#FFFFFF").WithAlpha(0.92));

                for (var i = 0; i < 3; i++)
                {
                    var p = ((now / 2.6) + (i / 3.0)) % 1.0;
                    var size = 3.4 + (4.6 * p);
                    var zx = hx + 9.5 + (p * 18) + (1.5 * Math.Sin((p * 6) + i));
                    var zy = hy - 9.5 - (p * 15);
                    var alpha = p < 0.15 ? p / 0.15 : 1 - ((p - 0.15) / 0.85);
                    Zed(c, X(zx), Y(zy), size * s, 1.5 * s, Rgba.Hex("#F2EDE4").WithAlpha(alpha));
                }
            }
        }

        public static void Zed(Canvas c, Double x, Double y, Double size, Double w, Rgba col)
        {
            var h = size / 2;
            c.Line(x - h, y - h, x + h, y - h, w, col);
            c.Line(x + h, y - h, x - h, y + h, w, col);
            c.Line(x - h, y + h, x + h, y + h, w, col);
        }

        // ── Finish sparkles and error smoke ─────────────────────────────────────

        public static void Star(Canvas c, Double x, Double y, Double r, Rgba col)
        {
            var k = r * 0.28;
            c.FillPolygon(new List<(Double, Double)>
            {
                (x, y - r), (x + k, y - k), (x + r, y), (x + k, y + k), (x, y + r), (x - k, y + k), (x - r, y), (x - k, y - k),
            }, col);
        }

        public static void Heart(Canvas c, Double x, Double y, Double r, Rgba col)
        {
            var lobe = r * 0.54;
            c.FillCircle(x - (r * 0.46), y - (r * 0.22), lobe, col);
            c.FillCircle(x + (r * 0.46), y - (r * 0.22), lobe, col);
            c.FillPolygon(new List<(Double, Double)>
            {
                (x - (r * 0.96), y - (r * 0.02)),
                (x + (r * 0.96), y - (r * 0.02)),
                (x, y + (r * 0.95)),
            }, col);
        }

        /// <summary>A burst of sparkles from (x, y) during the first 1.5 s after finishing.</summary>
        public static void Sparkles(Canvas c, Double x, Double y, Double s, Double age)
        {
            if (age < 0 || age > 1.5)
            {
                return;
            }

            var p = age / 1.5;
            var colors = new[] { FlameCore, Theme.Done, Rgba.Hex("#FFFFFF"), Theme.Running };
            for (var i = 0; i < 7; i++)
            {
                var a = (i * Math.PI * 2 / 7) + 0.4;
                var dist = (6 + (22 * Math.Sqrt(p))) * s;
                var r = (3.2 * (1 - p) + 0.8) * s;
                Star(c, x + (Math.Cos(a) * dist), y + (Math.Sin(a) * dist), r, colors[i % colors.Length].WithAlpha(1 - (p * p)));
            }
        }

        /// <summary>Slow grey puffs rising from (x, y): something stopped with an error.</summary>
        public static void Smoke(Canvas c, Double x, Double y, Double s, Double now)
        {
            for (var i = 0; i < 3; i++)
            {
                var p = ((now / 3.2) + (i / 3.0)) % 1.0;
                var px = x + ((4 * Math.Sin((p * 5) + i)) * s);
                var py = y - (p * 20 * s);
                c.FillCircle(px, py, (2.5 + (4 * p)) * s, Rgba.Hex("#8A8A8A").WithAlpha(0.55 * (1 - p)));
            }
        }

        // ── George & Willow chasing yarn (for the parade) ───────────────────────

        /// <summary>George (Scottish Straight) or Willow (Scottish Fold) bounding playfully after yarn.</summary>
        public static void RunningCat(Canvas c, Double x, Double y, Double s, Double dir, Double now) =>
            RunningCat(c, x, y, s, dir, now, GeorgeCoat);

        public static void RunningCat(Canvas c, Double x, Double y, Double s, Double dir, Double now, CatCoat coat)
        {
            Double X(Double u) => x + (dir * u * s);
            Double Y(Double v) => y + (v * s);
            var o = O * s;

            var stride = now * 14.5;
            var bob = Math.Abs(Math.Sin(stride)) * 2.4;
            var tilt = Math.Cos(stride) * 1.1;
            var wag = Math.Sin(now * 10.5) * 3.2;
            Double hx = 12.2, hy = -8.6 - bob - (tilt * 0.4);

            var legs = new List<(Double hx, Double hy, Double fx, Double fy)>();
            for (var i = 0; i < 4; i++)
            {
                var front = i < 2;
                var hipX = front ? 7.2 : -7.4;
                var hipY = (front ? 2.2 + (tilt * 0.4) : 2.2 - (tilt * 0.4)) - bob;
                var phase = stride + (front ? 0.0 : Math.PI * 0.85) + (i % 2 == 0 ? 0.0 : 0.55);
                var swing = Math.Sin(phase) * 5.0;
                var liftPaw = Math.Max(0, Math.Cos(phase)) * 2.8;
                legs.Add((hipX, hipY, hipX + swing, 10.6 - liftPaw));
            }

            var tailTipPt = (x: X(-16.5 + wag), y: Y(-18.8 - bob));
            var tail = new List<(Double, Double)>
            {
                (X(-11.8), Y(-2.2 - bob)), (X(-17.8), Y(-7.6 - bob)), (X(-19.0 + (wag * 0.45)), Y(-14.2 - bob)),
            };
            var tailTip = new List<(Double, Double)> { (X(-19.0 + (wag * 0.45)), Y(-14.2 - bob)), tailTipPt };

            // George has neat upright Scottish Straight ears; Willow has folded-forward Scottish Fold cap ears!
            List<(Double x, Double y)> earB, earF;
            Double earRound;
            if (coat.FoldedEars)
            {
                earB = new List<(Double x, Double y)> { (X(hx - 6.8), Y(hy - 5.2)), (X(hx - 8.6), Y(hy - 7.8)), (X(hx - 2.2), Y(hy - 8.5)) };
                earF = new List<(Double x, Double y)> { (X(hx + 1.8), Y(hy - 8.5)), (X(hx + 8.6), Y(hy - 7.2)), (X(hx + 7.2), Y(hy - 4.4)) };
                earRound = 1.45 * s;
            }
            else
            {
                var earBTip = (x: hx - 5.6, y: hy - 11.2);
                var earFTip = (x: hx + 6.0, y: hy - 11.2);
                earB = new List<(Double x, Double y)> { (X(hx - 7.4), Y(hy - 3.3)), (X(earBTip.x), Y(earBTip.y)), (X(hx - 1.2), Y(hy - 7.6)) };
                earF = new List<(Double x, Double y)> { (X(hx + 1.4), Y(hy - 7.6)), (X(earFTip.x), Y(earFTip.y)), (X(hx + 7.8), Y(hy - 3.0)) };
                earRound = 1.15 * s;
            }

            // 1. Outlines.
            foreach (var (lhx, lhy, fx, fy) in legs)
            {
                c.Line(X(lhx), Y(lhy), X(fx), Y(fy), (3.8 * s) + (2 * o), Ink);
                c.FillCircle(X(fx), Y(fy), (2.2 * s) + o, Ink);
            }

            c.Polyline(tail, (4.2 * s) + (2 * o), Ink);
            c.Polyline(tailTip, (4.2 * s) + (2 * o), Ink);
            c.FillCircle(tailTipPt.x, tailTipPt.y, (2.2 * s) + o, Ink);
            c.FillEllipse(X(0), Y(-bob), (13.4 * s) + o, (8.5 * s) + o, Ink);
            if (!coat.FoldedEars)
            {
                FillRoundedTri(c, earB, earRound + o, Ink);
                FillRoundedTri(c, earF, earRound + o, Ink);
            }

            c.FillEllipse(X(hx), Y(hy), (10.4 * s) + o, (9.2 * s) + o, Ink);
            c.FillEllipse(X(hx + 0.5), Y(hy + 2.1), (11.2 * s) + o, (6.8 * s) + o, Ink);
            if (coat.FoldedEars)
            {
                FillRoundedTri(c, earB, earRound + (o * 0.85), Ink);
                FillRoundedTri(c, earF, earRound + (o * 0.85), Ink);
            }

            // 2. Fills (far legs → body → near legs → head).
            for (var i = 0; i < 4; i += 2)
            {
                var (lhx, lhy, fx, fy) = legs[i];
                c.Line(X(lhx), Y(lhy), X(fx), Y(fy), 3.8 * s, coat.Fur);
                c.FillCircle(X(fx), Y(fy), 2.2 * s, coat.Paw);
            }

            c.Polyline(tail, 4.2 * s, coat.Fur);
            c.Polyline(tailTip, 4.1 * s, coat.Paw);
            c.FillCircle(tailTipPt.x, tailTipPt.y, 2.1 * s, coat.Paw);

            c.FillEllipse(X(0), Y(-bob), 13.4 * s, 8.5 * s, coat.Fur);
            c.FillEllipse(X(1.2), Y(2.8 - bob), 8.2 * s, 4.0 * s, coat.Belly);
            c.Line(X(-3.2), Y(-7.2 - bob), X(-2.4), Y(-3.2 - bob), 1.5 * s, coat.Stripe.WithAlpha(0.65));
            c.Line(X(1.8), Y(-7.4 - bob), X(2.4), Y(-3.4 - bob), 1.5 * s, coat.Stripe.WithAlpha(0.65));

            for (var i = 1; i < 4; i += 2)
            {
                var (lhx, lhy, fx, fy) = legs[i];
                c.Line(X(lhx), Y(lhy), X(fx), Y(fy), 3.8 * s, coat.Fur);
                c.FillCircle(X(fx), Y(fy), 2.2 * s, coat.Paw);
            }

            if (!coat.FoldedEars)
            {
                FillRoundedTri(c, earB, earRound, coat.Fur);
                FillRoundedTri(c, earF, earRound, coat.Fur);
                var innerB = new List<(Double, Double)> { (X(hx - 6.1), Y(hy - 4.1)), (X(hx - 5.1), Y(hy - 9.2)), (X(hx - 2.1), Y(hy - 7.0)) };
                var innerF = new List<(Double, Double)> { (X(hx + 2.3), Y(hy - 7.0)), (X(hx + 5.6), Y(hy - 9.2)), (X(hx + 6.4), Y(hy - 3.8)) };
                c.FillPolygon(innerB, InnerEar);
                c.FillPolygon(innerF, InnerEar);
            }

            c.FillEllipse(X(hx), Y(hy), 10.4 * s, 9.2 * s, coat.Fur);
            c.FillEllipse(X(hx + 0.5), Y(hy + 2.1), 11.2 * s, 6.8 * s, coat.Fur);
            if (coat.FoldedEars)
            {
                // Folded-down Scottish Fold cap ears resting snugly atop Willow's round head!
                FillRoundedTri(c, earB, earRound, coat.Fur);
                FillRoundedTri(c, earF, earRound, coat.Fur);
                c.Line(X(hx - 6.5), Y(hy - 5.0), X(hx - 2.6), Y(hy - 7.6), 0.9 * s, Ink.WithAlpha(0.55));
                c.Line(X(hx + 2.2), Y(hy - 7.6), X(hx + 6.8), Y(hy - 4.5), 0.9 * s, Ink.WithAlpha(0.55));
            }

            c.Line(X(hx - 0.5), Y(hy - 7.8), X(hx - 0.2), Y(hy - 5.3), 1.1 * s, coat.Stripe.WithAlpha(0.75));
            c.Line(X(hx + 2.0), Y(hy - 7.4), X(hx + 1.8), Y(hy - 5.4), 1.0 * s, coat.Stripe.WithAlpha(0.75));

            // 3. Expressive 3/4 Scottish face with round iris & bright white whiskers.
            c.FillEllipse(X(hx + 3.9), Y(hy + 3.6), 4.5 * s, 3.1 * s, coat.Cream);
            c.FillEllipse(X(hx - 1.5), Y(hy + 2.9), 2.3 * s, 1.4 * s, Blush.WithAlpha(0.55));

            c.FillCircle(X(hx + 2.1), Y(hy - 0.7), 2.95 * s, Ink);
            c.FillCircle(X(hx + 2.1), Y(hy - 0.7), 2.3 * s, coat.Iris);
            c.FillCircle(X(hx + 2.1), Y(hy - 0.7), 1.45 * s, Pupil);
            c.FillCircle(X(hx + 2.1 - (dir * 0.75)), Y(hy - 1.55), 0.85 * s, Rgba.Hex("#FFFFFF"));

            c.FillPolygon(new List<(Double, Double)> { (X(hx + 5.8), Y(hy + 1.7)), (X(hx + 7.9), Y(hy + 2.2)), (X(hx + 6.4), Y(hy + 3.4)) }, Nose);
            c.Polyline(Arc(X(hx + 4.9), Y(hy + 3.9), 1.2 * s, 0.85 * s, 4), 0.85 * s, Ink);
            c.Line(X(hx - 3.2), Y(hy + 2.4), X(hx - 7.4), Y(hy + 2.0), 0.85 * s, Whisker.WithAlpha(0.9));
            c.Line(X(hx - 3.1), Y(hy + 3.6), X(hx - 7.3), Y(hy + 4.6), 0.85 * s, Whisker.WithAlpha(0.9));
        }

        public static void YarnBall(Canvas c, Double x, Double y, Double s, Double spin, Double trailDir = 0, Double groundY = Double.NaN)
        {
            var col = Rgba.Hex("#E85D88");
            var light = Rgba.Hex("#FF94B4");
            var dark = Rgba.Hex("#9E2B52");
            var r = 7.2 * s;
            var o = O * s;

            if (trailDir != 0)
            {
                var gy = Double.IsNaN(groundY) ? y + (6 * s) : groundY;
                var startY = y + (r * 0.65);
                var pts = new List<(Double, Double)>();
                for (var i = 0; i <= 12; i++)
                {
                    var p = i / 12.0;
                    var tx = x - (trailDir * p * 23 * s);
                    var drop = 1 - Math.Pow(1 - p, 2.6);
                    var wave = Math.Sin((spin * 1.6) - (p * 9.5)) * 3.0 * Math.Sin(p * Math.PI) * s;
                    pts.Add((tx, startY + ((gy - startY) * drop) + wave));
                }

                c.Polyline(pts, (1.5 * s) + (1.2 * o), Ink);
                c.Polyline(pts, 1.5 * s, col);
            }

            c.FillCircle(x, y, r + o, Ink);
            c.FillCircle(x, y, r, col);
            c.FillCircle(x - (2.0 * s), y - (2.2 * s), r * 0.45, light.WithAlpha(0.55));

            for (var i = 0; i < 3; i++)
            {
                var a = spin + (i * Math.PI * 2 / 3);
                var bow = 2.6 * s;
                var p0 = (x + (Math.Cos(a) * r * 0.86), y + (Math.Sin(a) * r * 0.86));
                var p2 = (x - (Math.Cos(a) * r * 0.86), y - (Math.Sin(a) * r * 0.86));
                var ctrl = (x + (-Math.Sin(a) * bow), y + (Math.Cos(a) * bow));
                var strand = new List<(Double, Double)>();
                for (var k = 0; k <= 6; k++)
                {
                    strand.Add(Bez(p0, ctrl, p2, k / 6.0));
                }

                c.Polyline(strand, 1.15 * s, dark);
            }
        }

        // ── Full-pad 9-key George ("video wall" across the entire 3×3 keypad) ───

        /// <summary>
        /// Draws George the Scottish Straight spanning the 3×3 keypad (<c>406 × 406</c> grid):
        /// rounded Scottish Straight ears in Keys 1 &amp; 3, honey forehead M in Key 2, big round
        /// olive-gold tracking eyes + white whiskers in Keys 4 &amp; 6, peanut whisker pads + terracotta
        /// nose in Key 5, kneading buff paws in Keys 7 &amp; 9, and plush cream belly + yarn in Key 8.
        /// </summary>
        public static void GiantCatPad(Canvas c, Double s, Double ox, Double oy, Double t, Double duration)
        {
            Double X(Double gx) => (gx - ox) * s;
            Double Y(Double gy) => (gy - oy) * s;

            var fadeIn = Math.Clamp(t / 0.5, 0, 1);
            var fadeOut = Math.Clamp((duration - t) / 0.6, 0, 1);
            var veil = fadeIn * fadeOut;
            c.FillRoundRect(2 * s, 2 * s, c.Width - (4 * s), c.Height - (4 * s), 10 * s, Rgba.Hex("#0D0F16").WithAlpha(0.88 * veil));
            c.StrokeRoundRect(2.5 * s, 2.5 * s, c.Width - (5 * s), c.Height - (5 * s), 9.5 * s, 2 * s, Theme.NeedsYou.WithAlpha(0.35 * veil));

            Double rise = 0;
            if (t < 0.95)
            {
                var p = t / 0.95;
                var u = p - 1;
                var back = 1 + (2.4 * u * u * u) + (1.4 * u * u);
                rise = 370 * (1 - back);
            }
            else if (t > duration - 0.9)
            {
                var p = (t - (duration - 0.9)) / 0.9;
                rise = 380 * p * p * p;
            }

            var purring = t >= 4.75 && t <= duration - 0.7;
            var bob = purring ? Math.Sin(t * 9.5) * 3.2 : Math.Sin(t * 2.8) * 3.5;
            var hy = 188 + rise + bob;
            var o = 5.5 * s;

            // Yarn trajectory: arcs Key 1 → Key 2 → Key 3 → swoops onto George's nose in Key 5 → bounces to Key 8.
            var hasYarn = t >= 0.85 && t <= duration - 0.75;
            Double yarnX = 203, yarnY = 198;
            if (t < 3.4)
            {
                var p = Math.Clamp((t - 0.85) / 2.55, 0, 1);
                yarnX = 48 + (310 * (0.5 - (0.5 * Math.Cos(p * Math.PI * 1.45))));
                yarnY = 92 - (Math.Abs(Math.Sin(p * Math.PI * 3.0)) * 52) + (p * 18);
            }
            else if (t < 4.55)
            {
                var p = (t - 3.4) / 1.15;
                var ease = p * p * (3 - (2 * p));
                yarnX = 298 + ((203 - 298) * ease);
                yarnY = (76 + ((202 - 76) * ease)) - (Math.Sin(p * Math.PI) * 42);
            }
            else
            {
                var p = Math.Clamp((t - 4.55) / 1.3, 0, 1);
                yarnX = 203 + (Math.Sin(p * 5) * 14 * (1 - p));
                yarnY = 202 + (154 * p) - (Math.Abs(Math.Sin(p * Math.PI * 2.2)) * 46 * (1 - (p * 0.6)));
            }

            var earTwitchL = purring ? Math.Sin(t * 12) * 5 : Math.Pow(Math.Max(0, Math.Sin(t * 2.3)), 18) * 8;
            var earTwitchR = purring ? -Math.Sin(t * 12) * 5 : Math.Pow(Math.Max(0, Math.Sin((t * 2.3) + 1.4)), 18) * 8;
            var wag = Math.Sin(t * (purring ? 9.0 : 5.2)) * 12;

            // Thick solid plush buff tail.
            var tailPts = new List<(Double, Double)>
            {
                (X(334), Y(392 + rise)),
                (X(380 + (wag * 0.4)), Y(356 + rise)),
                (X(388 + (wag * 0.8)), Y(318 + rise)),
                (X(374 + wag), Y(294 + rise)),
            };
            var tailTipPts = new List<(Double, Double)> { tailPts[2], tailPts[3] };

            // Neat rounded Scottish Straight ears in Keys 1 & 3 (shorter & wider-set than pointed tabby ears).
            var earLTip = (x: 62 - (earTwitchL * 0.45), y: 38 + rise + Math.Abs(earTwitchL * 0.35));
            var earRTip = (x: 344 + (earTwitchR * 0.45), y: 38 + rise + Math.Abs(earTwitchR * 0.35));
            var earL = new List<(Double x, Double y)> { (X(42), Y(hy - 42)), (X(earLTip.x), Y(earLTip.y)), (X(142), Y(hy - 95)) };
            var earR = new List<(Double x, Double y)> { (X(264), Y(hy - 95)), (X(earRTip.x), Y(earRTip.y)), (X(364), Y(hy - 42)) };
            var innerL = new List<(Double, Double)> { (X(58), Y(hy - 50)), (X(earLTip.x + 6), Y(earLTip.y + 22)), (X(126), Y(hy - 85)) };
            var innerR = new List<(Double, Double)> { (X(280), Y(hy - 85)), (X(earRTip.x - 6), Y(earRTip.y + 22)), (X(348), Y(hy - 50)) };
            var earRound = 15.0 * s;

            // Silhouette ink pass (tail → torso → ears → round Scottish Straight head & wide plush cheeks).
            c.Polyline(tailPts, (30 * s) + (2 * o), Ink);
            c.FillCircle(tailPts[3].Item1, tailPts[3].Item2, (16 * s) + o, Ink);
            c.FillEllipse(X(203), Y(372 + rise), (164 * s) + o, (110 * s) + o, Ink);
            FillRoundedTri(c, earL, earRound + o, Ink);
            FillRoundedTri(c, earR, earRound + o, Ink);
            c.FillEllipse(X(203), Y(hy), (158 * s) + o, (116 * s) + o, Ink);
            c.FillEllipse(X(203), Y(hy + 28), (178 * s) + o, (86 * s) + o, Ink);

            // Plush champagne-buff coat, oat-cream chest, & solid buff tail.
            c.Polyline(tailPts, 30 * s, Fur);
            c.Polyline(tailTipPts, 29 * s, PawFur);
            c.FillCircle(tailPts[3].Item1, tailPts[3].Item2, 15.5 * s, PawFur);

            c.FillEllipse(X(203), Y(372 + rise), 164 * s, 110 * s, Fur);
            c.FillEllipse(X(203), Y(384 + rise), 106 * s, 76 * s, Belly);

            FillRoundedTri(c, earL, earRound, Fur);
            FillRoundedTri(c, earR, earRound, Fur);
            c.FillPolygon(innerL, InnerEar);
            c.FillPolygon(innerR, InnerEar);
            // Soft cream ear-furnishing tufts at the base of George's ears.
            c.Line(X(62), Y(hy - 54), X(96), Y(hy - 66), 6.5 * s, Cream.WithAlpha(0.75));
            c.Line(X(344), Y(hy - 54), X(310), Y(hy - 66), 6.5 * s, Cream.WithAlpha(0.75));

            c.FillEllipse(X(203), Y(hy), 158 * s, 116 * s, Fur);
            c.FillEllipse(X(203), Y(hy + 28), 178 * s, 86 * s, Fur);

            // Subtle warm honey forehead "M" shading in Key 2.
            c.Line(X(203), Y(hy - 106), X(203), Y(hy - 68), 10.5 * s, Tabby.WithAlpha(0.72));
            c.Line(X(171), Y(hy - 100), X(179), Y(hy - 70), 9.0 * s, Tabby.WithAlpha(0.72));
            c.Line(X(235), Y(hy - 100), X(227), Y(hy - 70), 9.0 * s, Tabby.WithAlpha(0.72));

            // Plump ivory-cream peanut whisker pads + chin in Key 5, soft cheek warmth, and long curved white whiskers!
            c.FillEllipse(X(178), Y(hy + 38), 32 * s, 23 * s, Cream);
            c.FillEllipse(X(228), Y(hy + 38), 32 * s, 23 * s, Cream);
            c.FillEllipse(X(203), Y(hy + 50), 28 * s, 18 * s, Cream);
            c.FillEllipse(X(46), Y(hy + 44), 22 * s, 13 * s, Blush.WithAlpha(0.50));
            c.FillEllipse(X(360), Y(hy + 44), 22 * s, 13 * s, Blush.WithAlpha(0.50));

            var wWhite = Whisker.WithAlpha(0.95);
            for (var wi = 0; wi < 3; wi++)
            {
                var wy0 = hy + 30 + (wi * 10);
                var drop = 6 + (wi * 12);
                var leftPts = new List<(Double, Double)>();
                var rightPts = new List<(Double, Double)>();
                for (var k = 0; k <= 5; k++)
                {
                    leftPts.Add(Bez((X(148), Y(wy0)), (X(68), Y(wy0 - 2)), (X(6), Y(wy0 + drop)), k / 5.0));
                    rightPts.Add(Bez((X(258), Y(wy0)), (X(338), Y(wy0 - 2)), (X(400), Y(wy0 + drop)), k / 5.0));
                }

                c.Polyline(leftPts, 3.6 * s, wWhite);
                c.Polyline(rightPts, 3.6 * s, wWhite);
            }

            // Terracotta-rose nose & kitty mouth right in Key 5.
            c.FillPolygon(new List<(Double, Double)>
            {
                (X(188), Y(hy + 17)), (X(218), Y(hy + 17)), (X(203), Y(hy + 33)),
            }, Ink);
            c.FillPolygon(new List<(Double, Double)>
            {
                (X(190), Y(hy + 18.5)), (X(216), Y(hy + 18.5)), (X(203), Y(hy + 31.5)),
            }, Nose);
            if (purring || (t >= 4.35 && t < 4.75))
            {
                c.FillEllipse(X(203), Y(hy + 48), 11 * s, 10 * s, Nose);
                c.FillEllipse(X(203), Y(hy + 50), 8 * s, 6 * s, InnerEar);
            }

            c.Polyline(Arc(X(191), Y(hy + 38), 12 * s, 9.5 * s, 6), 5.0 * s, Ink);
            c.Polyline(Arc(X(215), Y(hy + 38), 12 * s, 9.5 * s, 6), 5.0 * s, Ink);

            // George's big round pale olive-gold Scottish Straight eyes in Keys 4 & 6!
            var blinking = t > 2.42 && t < 2.58;
            foreach (var ex in new[] { 86.0, 320.0 })
            {
                var ey = hy + 6;
                if (purring || blinking)
                {
                    c.Polyline(Arc(X(ex), Y(ey + 4), 24 * s, -17 * s, 8), 8.5 * s, Ink);
                }
                else
                {
                    var dx = yarnX - ex;
                    var dy = yarnY - ey;
                    var dist = Math.Max(1, Math.Sqrt((dx * dx) + (dy * dy)));
                    var gazeX = (dx / dist) * Math.Min(7.0, dist * 0.055);
                    var gazeY = (dy / dist) * Math.Min(5.5, dist * 0.045);

                    c.FillCircle(X(ex), Y(ey), 29.0 * s, Ink);
                    c.FillCircle(X(ex + (gazeX * 0.35)), Y(ey + (gazeY * 0.35)), 24.2 * s, Iris);
                    c.FillCircle(X(ex + (gazeX * 0.5)), Y(ey + (gazeY * 0.5)), 19.8 * s, IrisGlow);
                    c.FillCircle(X(ex + gazeX), Y(ey + gazeY), 14.2 * s, Pupil);
                    c.FillCircle(X(ex + (gazeX * 0.8) - 8.5), Y(ey + (gazeY * 0.8) - 9.5), 7.8 * s, Rgba.Hex("#FFFFFF"));
                    c.FillCircle(X(ex + (gazeX * 0.8) + 8.5), Y(ey + (gazeY * 0.8) + 7.5), 3.6 * s, Rgba.Hex("#FFFFFF").WithAlpha(0.9));
                }
            }

            // Kneading warm buff paws in Keys 7 & 9, plus a nose-boop swat!
            var swat = t >= 4.25 && t <= 4.95 ? Math.Sin((t - 4.25) / 0.7 * Math.PI) : 0;
            var kneadL = Math.Sin(t * 7.5) * 10;
            var kneadR = Math.Sin((t * 7.5) + Math.PI) * 10;
            var pawLX = 74 + (swat * 86);
            var pawLY = 352 + rise + (kneadL * (1 - swat)) - (swat * 118);
            var pawRX = 324.0;
            var pawRY = 352 + rise + kneadR;

            GiantPaw(c, X(pawLX), Y(pawLY), s, o);
            GiantPaw(c, X(pawRX), Y(pawRY), s, o);

            if (hasYarn)
            {
                YarnBall(c, X(yarnX), Y(yarnY + (rise * 0.25)), 2.2 * s, t * 7.5);
            }

            if (purring)
            {
                var bursts = new[]
                {
                    (bx: 54.0, by: 88.0, delay: 0.0, heart: true),
                    (bx: 203.0, by: 56.0, delay: 0.22, heart: true),
                    (bx: 350.0, by: 84.0, delay: 0.44, heart: true),
                    (bx: 102.0, by: 52.0, delay: 0.15, heart: false),
                    (bx: 304.0, by: 48.0, delay: 0.35, heart: false),
                    (bx: 203.0, by: 102.0, delay: 0.55, heart: false),
                };
                foreach (var (bx, by, delay, isHeart) in bursts)
                {
                    var age = (t - 4.75 - delay) % 1.45;
                    if (age < 0)
                    {
                        continue;
                    }

                    var p = age / 1.45;
                    var alpha = p < 0.2 ? p / 0.2 : 1 - ((p - 0.2) / 0.8);
                    var fx = X(bx + (Math.Sin((p * 6) + bx) * 8));
                    var fy = Y(by - (p * 42));
                    if (isHeart)
                    {
                        Heart(c, fx, fy, (11 + (4 * p)) * s, Blush.WithAlpha(alpha * veil));
                    }
                    else
                    {
                        Star(c, fx, fy, (9 + (3 * (1 - p))) * s, FlameCore.WithAlpha(alpha * veil));
                    }
                }
            }
        }

        private static void GiantPaw(Canvas c, Double cx, Double cy, Double s, Double o)
        {
            c.FillEllipse(cx, cy, (34 * s) + o, (25 * s) + o, Ink);
            c.FillEllipse(cx, cy, 34 * s, 25 * s, PawFur);
            c.FillEllipse(cx, cy + (5 * s), 13 * s, 9.5 * s, Nose.WithAlpha(0.88));
            c.FillCircle(cx - (14 * s), cy - (8 * s), 5.5 * s, Nose.WithAlpha(0.88));
            c.FillCircle(cx, cy - (11.5 * s), 5.8 * s, Nose.WithAlpha(0.88));
            c.FillCircle(cx + (14 * s), cy - (8 * s), 5.5 * s, Nose.WithAlpha(0.88));
        }

        // ── Plugin & Actions sidebar icon: close-up portrait of George ──────────

        /// <summary>
        /// Draws George the Scottish Straight's face badge so he stays crisp and recognizable
        /// from 256x256 Marketplace cards all the way down to 16x16 / 32x32 in Logi Options+.
        /// </summary>
        public static void GeorgeBadge(Canvas c)
        {
            var s = Math.Min(c.Width, c.Height) / 256.0;
            Double U(Double v) => v * s;
            var o = U(6.5);

            c.Clear(new Rgba(0, 0, 0, 0));
            c.FillRoundRect(U(8), U(8), U(240), U(240), U(52), Theme.Background);
            c.StrokeRoundRect(U(13), U(13), U(230), U(230), U(47), U(7.5), Theme.NeedsYou);

            // Neat rounded Scottish Straight upright ears set wide on George's round plush head.
            var earL = new List<(Double x, Double y)> { (U(44), U(120)), (U(55), U(52)), (U(102), U(86)) };
            var earR = new List<(Double x, Double y)> { (U(154), U(86)), (U(201), U(52)), (U(212), U(120)) };
            var innerL = new List<(Double, Double)> { (U(56), U(110)), (U(63), U(67)), (U(93), U(89)) };
            var innerR = new List<(Double, Double)> { (U(163), U(89)), (U(193), U(67)), (U(200), U(110)) };
            var earRound = U(11);

            // Bold dark-espresso ink silhouette so 16x16 / 32x32 reads cleanly.
            FillRoundedTri(c, earL, earRound + o, Ink);
            FillRoundedTri(c, earR, earRound + o, Ink);
            c.FillEllipse(U(128), U(142), U(88) + o, U(70) + o, Ink);
            c.FillEllipse(U(128), U(158), U(98) + o, U(53) + o, Ink);

            // Plush champagne-buff coat & warm rose inner ears.
            FillRoundedTri(c, earL, earRound, Fur);
            FillRoundedTri(c, earR, earRound, Fur);
            c.FillPolygon(innerL, InnerEar);
            c.FillPolygon(innerR, InnerEar);
            c.Line(U(61), U(104), U(82), U(96), U(4.5), Cream.WithAlpha(0.75));
            c.Line(U(195), U(104), U(174), U(96), U(4.5), Cream.WithAlpha(0.75));

            c.FillEllipse(U(128), U(142), U(88), U(70), Fur);
            c.FillEllipse(U(128), U(158), U(98), U(53), Fur);

            // Subtle Scottish Straight forehead "M" shading.
            c.Line(U(128), U(84), U(128), U(106), U(6.5), Tabby.WithAlpha(0.75));
            c.Line(U(109), U(87), U(114), U(105), U(5.8), Tabby.WithAlpha(0.75));
            c.Line(U(147), U(87), U(142), U(105), U(5.8), Tabby.WithAlpha(0.75));

            // Plump ivory-cream peanut whisker pads + chin, soft cheek warmth, and curved white whiskers.
            c.FillEllipse(U(111), U(169), U(22), U(16), Cream);
            c.FillEllipse(U(145), U(169), U(22), U(16), Cream);
            c.FillEllipse(U(128), U(178), U(19), U(12), Cream);
            c.FillEllipse(U(56), U(164), U(14), U(9), Blush.WithAlpha(0.48));
            c.FillEllipse(U(200), U(164), U(14), U(9), Blush.WithAlpha(0.48));

            var wWhite = Whisker.WithAlpha(0.95);
            for (var wi = 0; wi < 2; wi++)
            {
                var wy0 = 164 + (wi * 10);
                var drop = 5 + (wi * 10);
                var leftPts = new List<(Double, Double)>();
                var rightPts = new List<(Double, Double)>();
                for (var k = 0; k <= 4; k++)
                {
                    leftPts.Add(Bez((U(92), U(wy0)), (U(58), U(wy0 - 1)), (U(26), U(wy0 + drop)), k / 4.0));
                    rightPts.Add(Bez((U(164), U(wy0)), (U(198), U(wy0 - 1)), (U(230), U(wy0 + drop)), k / 4.0));
                }

                c.Polyline(leftPts, U(3.4), wWhite);
                c.Polyline(rightPts, U(3.4), wWhite);
            }

            // Terracotta-rose nose & sweet kitty mouth.
            c.FillPolygon(new List<(Double, Double)> { (U(117), U(154)), (U(139), U(154)), (U(128), U(166)) }, Ink);
            c.FillPolygon(new List<(Double, Double)> { (U(119), U(155.5)), (U(137), U(155.5)), (U(128), U(164.5)) }, Nose);
            c.Polyline(Arc(U(120), U(169), U(8.5), U(6.5), 6), U(4.0), Ink);
            c.Polyline(Arc(U(136), U(169), U(8.5), U(6.5), 6), U(4.0), Ink);

            // Big round olive-gold Scottish Straight eyes!
            foreach (var ex in new[] { 86.0, 170.0 })
            {
                var ey = 138.0;
                c.FillCircle(U(ex), U(ey), U(21.5), Ink);
                c.FillCircle(U(ex), U(ey), U(17.6), Iris);
                c.FillCircle(U(ex), U(ey), U(14.0), IrisGlow);
                c.FillCircle(U(ex), U(ey), U(10.2), Pupil);
                c.FillCircle(U(ex - 6.2), U(ey - 6.8), U(5.6), Rgba.Hex("#FFFFFF"));
                c.FillCircle(U(ex + 5.8), U(ey + 5.4), U(2.6), Rgba.Hex("#FFFFFF").WithAlpha(0.9));
            }
        }
    }
}
