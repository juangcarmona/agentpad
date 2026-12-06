namespace AgentPad.Core
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// The playful bits. Each one still carries information: the fire's size tracks tool-call
    /// activity, the cat wakes up when a wait gets long, sparkles mark a fresh finish.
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

        // ── The cat: a chibi ginger tabby (chubby cheeks, cream mittens/muzzle/tail tip, rosy blush) ──

        public static readonly Rgba Fur = Rgba.Hex("#F4A259");
        public static readonly Rgba Belly = Rgba.Hex("#FAC285");
        public static readonly Rgba Tabby = Rgba.Hex("#D4782A");
        public static readonly Rgba Cream = Rgba.Hex("#FFF3E2");
        public static readonly Rgba Ink = Rgba.Hex("#362215");
        public static readonly Rgba InnerEar = Rgba.Hex("#FF9EB5");
        public static readonly Rgba Nose = Rgba.Hex("#F26482");
        public static readonly Rgba Blush = Rgba.Hex("#FF829D");

        public readonly record struct CatCoat(Rgba Fur, Rgba Belly, Rgba Stripe, Rgba Cream);

        public static readonly CatCoat GingerCoat = new(Fur, Belly, Tabby, Cream);
        public static readonly CatCoat LatteKittenCoat = new(Rgba.Hex("#FCE8CE"), Rgba.Hex("#FFF7EB"), Rgba.Hex("#CF9B68"), Rgba.Hex("#FFFFFF"));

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
        /// A curled-up chibi cat napping. Asleep: happy curved eyes, occasional ear twitch, breathing
        /// tummy, glossy nose bubble and drifting z's. <paramref name="awake"/>: big sparkling eyes
        /// that blink, waving paw, perked ears, and a bouncing "!".
        /// </summary>
        public static void SleepingCat(Canvas c, Double ox, Double oy, Double s, Double now, Boolean awake, Rgba alertColor)
        {
            Double X(Double u) => (ox + u) * s;
            Double Y(Double v) => (oy + v) * s;
            var o = O * s;

            var breathe = awake ? 1.0 : 1.0 + (0.065 * Math.Sin(now * 2.2));
            var twitch = awake ? 0.0 : Math.Pow(Math.Max(0, Math.Sin(now * 1.6)), 24) * 1.8;
            var flick = awake ? 2.2 * Math.Sin(now * 8.0) : 0.5 * Math.Sin(now * 1.1);
            var lift = awake ? 2.2 : 0.0;
            Double hx = -8.5, hy = awake ? -3.0 : -1.2;

            var tailEnd = (x: X(-2.4), y: Y(10.4 + (flick * 0.28)));
            var tail = new List<(Double, Double)>
            {
                (X(14.2), Y(0.5)), (X(18.5), Y(4.8)), (X(14.2), Y(9.6)), (X(4.8), Y(10.9)), tailEnd,
            };
            var tailTip = new List<(Double, Double)> { (X(1.2), Y(10.8 + (flick * 0.14))), tailEnd };

            var earLTip = (x: hx - 6.5, y: hy - 12.2 - lift);
            var earRTip = (x: hx + 6.5 + (twitch * 0.35), y: hy - 12.2 - lift - twitch);
            var earL = new List<(Double x, Double y)> { (X(hx - 8.0), Y(hy - 2.6)), (X(earLTip.x), Y(earLTip.y)), (X(hx - 1.8), Y(hy - 7.6)) };
            var earR = new List<(Double x, Double y)> { (X(hx + 1.8), Y(hy - 7.6)), (X(earRTip.x), Y(earRTip.y)), (X(hx + 8.0), Y(hy - 2.6)) };
            var innerL = new List<(Double, Double)> { (X(hx - 6.8), Y(hy - 3.4)), (X(earLTip.x + 0.4), Y(earLTip.y + 1.9)), (X(hx - 2.7), Y(hy - 6.9)) };
            var innerR = new List<(Double, Double)> { (X(hx + 2.7), Y(hy - 6.9)), (X(earRTip.x - 0.4), Y(earRTip.y + 1.9)), (X(hx + 6.8), Y(hy - 3.4)) };
            var earRound = 1.05 * s;

            Double bx = X(4.2), by = Y(1.4 - ((breathe - 1) * 7)), brx = 15.2 * s, bry = 9.1 * breathe * s;
            var waveX = hx + 10.6;
            var waveY = hy + 1.2 + (1.5 * Math.Sin(now * 9.0));

            // 1. Unified ink silhouette pass.
            c.Polyline(tail, (4.0 * s) + (2 * o), Ink);
            c.FillCircle(tailEnd.x, tailEnd.y, (2.2 * s) + o, Ink);
            c.FillEllipse(bx, by, brx + o, bry + o, Ink);
            FillRoundedTri(c, earL, earRound + o, Ink);
            FillRoundedTri(c, earR, earRound + o, Ink);
            c.FillEllipse(X(hx), Y(hy), (10.3 * s) + o, (9.2 * s) + o, Ink);
            c.FillEllipse(X(hx), Y(hy + 2.1), (11.1 * s) + o, (6.8 * s) + o, Ink); // chubby cheeks
            c.FillEllipse(X(-10.2), Y(8.5), (3.1 * s) + o, (2.1 * s) + o, Ink);
            if (awake)
            {
                c.Line(X(hx + 6.8), Y(hy + 6.2), X(waveX), Y(waveY), (3.8 * s) + (2 * o), Ink);
                c.FillCircle(X(waveX), Y(waveY), (2.4 * s) + o, Ink);
            }
            else
            {
                c.FillEllipse(X(-4.6), Y(9.1), (3.2 * s) + o, (2.1 * s) + o, Ink);
            }

            // 2. Warm ginger & cream fills.
            c.Polyline(tail, 4.0 * s, Fur);
            c.Polyline(tailTip, 4.0 * s, Cream);
            c.FillCircle(tailEnd.x, tailEnd.y, 2.2 * s, Cream);
            c.FillEllipse(bx, by, brx, bry, Fur);
            c.FillEllipse(bx + (1.8 * s), by + (3.2 * s), brx * 0.62, bry * 0.48, Belly);

            // Cozy tabby back stripes.
            c.Line(X(3.8), Y(-6.9 - ((breathe - 1) * 9)), X(2.8), Y(-2.2), 1.9 * s, Tabby);
            c.Line(X(8.8), Y(-6.2 - ((breathe - 1) * 9)), X(7.7), Y(-1.8), 1.9 * s, Tabby);

            FillRoundedTri(c, earL, earRound, Fur);
            FillRoundedTri(c, earR, earRound, Fur);
            c.FillPolygon(innerL, InnerEar);
            c.FillPolygon(innerR, InnerEar);

            c.FillEllipse(X(hx), Y(hy), 10.3 * s, 9.2 * s, Fur);
            c.FillEllipse(X(hx), Y(hy + 2.1), 11.1 * s, 6.8 * s, Fur);

            // Forehead tabby trio.
            c.Line(X(hx), Y(hy - 8.1), X(hx), Y(hy - 5.2), 1.3 * s, Tabby);
            c.Line(X(hx - 2.6), Y(hy - 7.6), X(hx - 2.0), Y(hy - 5.4), 1.1 * s, Tabby);
            c.Line(X(hx + 2.6), Y(hy - 7.6), X(hx + 2.0), Y(hy - 5.4), 1.1 * s, Tabby);

            // Paws (with tiny toe-bean detail).
            c.FillEllipse(X(-10.2), Y(8.5), 3.1 * s, 2.1 * s, Cream);
            c.Line(X(-10.8), Y(9.2), X(-10.5), Y(10.2), 0.7 * s, Ink.WithAlpha(0.45));
            if (awake)
            {
                // Beckoning raised paw beside the cheek with a pink toe-bean pad.
                c.Line(X(hx + 6.8), Y(hy + 6.2), X(waveX), Y(waveY), 3.8 * s, Fur);
                c.FillCircle(X(waveX), Y(waveY), 2.4 * s, Cream);
                c.FillCircle(X(waveX - 0.2), Y(waveY + 0.2), 0.95 * s, InnerEar);
            }
            else
            {
                c.FillEllipse(X(-4.6), Y(9.1), 3.2 * s, 2.1 * s, Cream);
                c.Line(X(-5.2), Y(9.8), X(-4.9), Y(10.8), 0.7 * s, Ink.WithAlpha(0.45));
            }

            // 3. Kawaii face: cream muzzle, rosy cheeks, delicate whiskers, tiny pink nose & ":3" mouth.
            c.FillEllipse(X(hx), Y(hy + 3.8), 4.5 * s, 3.1 * s, Cream);
            c.FillEllipse(X(hx - 6.6), Y(hy + 2.7), 2.5 * s, 1.5 * s, Blush.WithAlpha(0.78));
            c.FillEllipse(X(hx + 6.6), Y(hy + 2.7), 2.5 * s, 1.5 * s, Blush.WithAlpha(0.78));

            var whiskerCol = Ink.WithAlpha(0.65);
            c.Line(X(hx - 8.4), Y(hy + 2.0), X(hx - 11.4), Y(hy + 1.3), 0.75 * s, whiskerCol);
            c.Line(X(hx - 8.3), Y(hy + 3.4), X(hx - 11.3), Y(hy + 3.8), 0.75 * s, whiskerCol);
            c.Line(X(hx + 8.4), Y(hy + 2.0), X(hx + 11.4), Y(hy + 1.3), 0.75 * s, whiskerCol);
            c.Line(X(hx + 8.3), Y(hy + 3.4), X(hx + 11.3), Y(hy + 3.8), 0.75 * s, whiskerCol);

            c.FillPolygon(new List<(Double, Double)> { (X(hx - 1.25), Y(hy + 2.1)), (X(hx + 1.25), Y(hy + 2.1)), (X(hx), Y(hy + 3.4)) }, Nose);
            if (awake)
            {
                c.FillEllipse(X(hx), Y(hy + 4.9), 1.15 * s, 0.95 * s, Nose); // tiny "mew!" tongue
            }

            var mouthL = Arc(X(hx - 1.05), Y(hy + 4.1), 1.05 * s, 0.85 * s, 4);
            var mouthR = Arc(X(hx + 1.05), Y(hy + 4.1), 1.05 * s, 0.85 * s, 4);
            c.Polyline(mouthL, 0.85 * s, Ink);
            c.Polyline(mouthR, 0.85 * s, Ink);

            if (awake)
            {
                var blinking = (now % 3.4) > 3.26;
                foreach (var ex in new[] { hx - 3.9, hx + 3.9 })
                {
                    if (blinking)
                    {
                        c.Polyline(Arc(X(ex), Y(hy - 0.1), 2.1 * s, -1.4 * s), 1.2 * s, Ink);
                    }
                    else
                    {
                        c.FillCircle(X(ex), Y(hy - 0.5), 2.85 * s, Ink);
                        c.FillCircle(X(ex - 0.85), Y(hy - 1.4), 1.05 * s, Rgba.Hex("#FFFFFF"));
                        c.FillCircle(X(ex + 0.95), Y(hy + 0.75), 0.5 * s, Rgba.Hex("#FFFFFF").WithAlpha(0.9));
                    }
                }

                var alertBob = Math.Abs(Math.Sin(now * 6.5)) * 1.6;
                c.Line(X(hx + 13.5), Y(hy - 18.5 - alertBob), X(hx + 13.5), Y(hy - 12.0 - alertBob), 2.6 * s, alertColor);
                c.FillCircle(X(hx + 13.5), Y(hy - 8.5 - alertBob), 1.45 * s, alertColor);
            }
            else
            {
                // Blissful upward-arching crescent eyes (⌒ ⌒) instead of downward furrowed V's.
                c.Polyline(Arc(X(hx - 3.9), Y(hy - 0.1), 2.0 * s, -1.55 * s), 1.25 * s, Ink);
                c.Polyline(Arc(X(hx + 3.9), Y(hy - 0.1), 2.0 * s, -1.55 * s), 1.25 * s, Ink);

                // Glossy nose bubble that grows and shrinks with each breath.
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

        // ── Running cat & yarn (for the parade) ─────────────────────────────────

        /// <summary>The chibi cat bounding playfully, centred at (x, y) in pixels, facing +1 (right) or -1 (left).</summary>
        public static void RunningCat(Canvas c, Double x, Double y, Double s, Double dir, Double now) =>
            RunningCat(c, x, y, s, dir, now, GingerCoat);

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

            // Playful bounding gait: front pair reaches toward the yarn while hind pair pushes off.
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

            var tailTipPt = (x: X(-16.5 + wag), y: Y(-19.5 - bob));
            var tail = new List<(Double, Double)>
            {
                (X(-11.8), Y(-2.2 - bob)), (X(-17.8), Y(-7.8 - bob)), (X(-19.2 + (wag * 0.45)), Y(-14.6 - bob)),
            };
            var tailTip = new List<(Double, Double)> { (X(-19.2 + (wag * 0.45)), Y(-14.6 - bob)), tailTipPt };

            var earBTip = (x: hx - 5.0, y: hy - 12.4);
            var earFTip = (x: hx + 5.6, y: hy - 12.4);
            var earB = new List<(Double x, Double y)> { (X(hx - 7.0), Y(hy - 3.6)), (X(earBTip.x), Y(earBTip.y)), (X(hx - 1.0), Y(hy - 7.8)) };
            var earF = new List<(Double x, Double y)> { (X(hx + 1.2), Y(hy - 7.8)), (X(earFTip.x), Y(earFTip.y)), (X(hx + 7.4), Y(hy - 3.2)) };
            var innerB = new List<(Double, Double)> { (X(hx - 5.8), Y(hy - 4.3)), (X(earBTip.x + 0.4), Y(earBTip.y + 2.0)), (X(hx - 2.0), Y(hy - 7.2)) };
            var innerF = new List<(Double, Double)> { (X(hx + 2.2), Y(hy - 7.2)), (X(earFTip.x - 0.3), Y(earFTip.y + 2.0)), (X(hx + 6.2), Y(hy - 4.0)) };
            var earRound = 0.95 * s;

            // 1. Outlines.
            foreach (var (lhx, lhy, fx, fy) in legs)
            {
                c.Line(X(lhx), Y(lhy), X(fx), Y(fy), (3.8 * s) + (2 * o), Ink);
                c.FillCircle(X(fx), Y(fy), (2.2 * s) + o, Ink);
            }

            c.Polyline(tail, (3.8 * s) + (2 * o), Ink);
            c.Polyline(tailTip, (3.8 * s) + (2 * o), Ink);
            c.FillCircle(tailTipPt.x, tailTipPt.y, (2.0 * s) + o, Ink);
            c.FillEllipse(X(0), Y(-bob), (13.0 * s) + o, (8.2 * s) + o, Ink);
            FillRoundedTri(c, earB, earRound + o, Ink);
            FillRoundedTri(c, earF, earRound + o, Ink);
            c.FillEllipse(X(hx), Y(hy), (10.0 * s) + o, (9.0 * s) + o, Ink);
            c.FillEllipse(X(hx + 0.6), Y(hy + 2.0), (10.6 * s) + o, (6.5 * s) + o, Ink);

            // 2. Fills (far legs → body → near legs → head).
            for (var i = 0; i < 4; i += 2)
            {
                var (lhx, lhy, fx, fy) = legs[i];
                c.Line(X(lhx), Y(lhy), X(fx), Y(fy), 3.8 * s, coat.Fur);
                c.FillCircle(X(fx), Y(fy), 2.2 * s, coat.Cream);
            }

            c.Polyline(tail, 3.8 * s, coat.Fur);
            c.Polyline(tailTip, 3.8 * s, coat.Cream);
            c.FillCircle(tailTipPt.x, tailTipPt.y, 2.0 * s, coat.Cream);

            c.FillEllipse(X(0), Y(-bob), 13.0 * s, 8.2 * s, coat.Fur);
            c.FillEllipse(X(1.2), Y(2.8 - bob), 8.2 * s, 3.9 * s, coat.Belly);
            c.Line(X(-3.2), Y(-7.4 - bob), X(-2.4), Y(-3.0 - bob), 1.8 * s, coat.Stripe);
            c.Line(X(1.8), Y(-7.6 - bob), X(2.4), Y(-3.2 - bob), 1.8 * s, coat.Stripe);

            for (var i = 1; i < 4; i += 2)
            {
                var (lhx, lhy, fx, fy) = legs[i];
                c.Line(X(lhx), Y(lhy), X(fx), Y(fy), 3.8 * s, coat.Fur);
                c.FillCircle(X(fx), Y(fy), 2.2 * s, coat.Cream);
            }

            FillRoundedTri(c, earB, earRound, coat.Fur);
            FillRoundedTri(c, earF, earRound, coat.Fur);
            c.FillPolygon(innerB, InnerEar);
            c.FillPolygon(innerF, InnerEar);

            c.FillEllipse(X(hx), Y(hy), 10.0 * s, 9.0 * s, coat.Fur);
            c.FillEllipse(X(hx + 0.6), Y(hy + 2.0), 10.6 * s, 6.5 * s, coat.Fur);
            c.Line(X(hx - 0.5), Y(hy - 8.0), X(hx - 0.2), Y(hy - 5.3), 1.2 * s, coat.Stripe);
            c.Line(X(hx + 2.0), Y(hy - 7.6), X(hx + 1.8), Y(hy - 5.4), 1.05 * s, coat.Stripe);

            // 3. Expressive 3/4 face looking toward the yarn.
            c.FillEllipse(X(hx + 3.8), Y(hy + 3.6), 4.4 * s, 3.1 * s, coat.Cream);
            c.FillEllipse(X(hx - 1.5), Y(hy + 2.9), 2.4 * s, 1.45 * s, Blush.WithAlpha(0.8));

            c.FillCircle(X(hx + 2.1), Y(hy - 0.8), 2.75 * s, Ink);
            c.FillCircle(X(hx + 2.1 - (dir * 0.75)), Y(hy - 1.7), 1.0 * s, Rgba.Hex("#FFFFFF"));
            c.FillCircle(X(hx + 2.1 + (dir * 0.9)), Y(hy + 0.4), 0.48 * s, Rgba.Hex("#FFFFFF").WithAlpha(0.9));

            c.FillPolygon(new List<(Double, Double)> { (X(hx + 5.8), Y(hy + 1.7)), (X(hx + 7.9), Y(hy + 2.2)), (X(hx + 6.4), Y(hy + 3.4)) }, Nose);
            c.Polyline(Arc(X(hx + 4.9), Y(hy + 3.9), 1.2 * s, 0.85 * s, 4), 0.85 * s, Ink);
            c.Line(X(hx - 3.6), Y(hy + 2.2), X(hx - 6.8), Y(hy + 1.5), 0.75 * s, Ink.WithAlpha(0.6));
            c.Line(X(hx - 3.5), Y(hy + 3.5), X(hx - 6.7), Y(hy + 3.9), 0.75 * s, Ink.WithAlpha(0.6));
        }

        public static void YarnBall(Canvas c, Double x, Double y, Double s, Double spin, Double trailDir = 0, Double groundY = Double.NaN)
        {
            var col = Rgba.Hex("#E85D88");
            var light = Rgba.Hex("#FF94B4");
            var dark = Rgba.Hex("#9E2B52");
            var r = 7.2 * s;
            var o = O * s;

            // Optional trailing loose yarn ribbon for the cat to bat at.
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

            // Curved wrapped yarn strands.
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

        // ── Full-pad 9-key Giant Cat ("video wall" across the entire 3×3 keypad) ──

        /// <summary>
        /// Draws one 3×3-pad-spanning giant chibi cat into key window (<paramref name="ox"/>, <paramref name="oy"/>)
        /// of a <c>406 × 406</c> grid. Features are aligned to the 9 key windows so ears land in Keys 1 &amp; 3,
        /// tabby crown in Key 2, starry tracking eyes in Keys 4 &amp; 6, nose/mouth in Key 5, toe-bean kneading
        /// paws in Keys 7 &amp; 9, and fluffy belly + yarn in Key 8.
        /// </summary>
        public static void GiantCatPad(Canvas c, Double s, Double ox, Double oy, Double t, Double duration)
        {
            Double X(Double gx) => (gx - ox) * s;
            Double Y(Double gy) => (gy - oy) * s;

            // 1. Soft theater veil so all 9 keys fuse into one cohesive 3×3 screen, then dissolve back.
            var fadeIn = Math.Clamp(t / 0.5, 0, 1);
            var fadeOut = Math.Clamp((duration - t) / 0.6, 0, 1);
            var veil = fadeIn * fadeOut;
            c.FillRoundRect(2 * s, 2 * s, c.Width - (4 * s), c.Height - (4 * s), 10 * s, Rgba.Hex("#0D0F16").WithAlpha(0.88 * veil));
            c.StrokeRoundRect(2.5 * s, 2.5 * s, c.Width - (5 * s), c.Height - (5 * s), 9.5 * s, 2 * s, Theme.NeedsYou.WithAlpha(0.35 * veil));

            // 2. Entrance pop-up, purr wiggle, and cozy exit sink.
            Double rise = 0;
            if (t < 0.95)
            {
                var p = t / 0.95;
                var u = p - 1;
                var back = 1 + (2.4 * u * u * u) + (1.4 * u * u); // gentle spring overshoot
                rise = 370 * (1 - back);
            }
            else if (t > duration - 0.9)
            {
                var p = (t - (duration - 0.9)) / 0.9;
                rise = 380 * p * p * p;
            }

            var purring = t >= 4.45 && t <= duration - 0.7;
            var bob = purring ? Math.Sin(t * 9.5) * 3.2 : Math.Sin(t * 2.8) * 3.5;
            var hy = 188 + rise + bob;
            var o = 5.5 * s;

            // Yarn trajectory: arcs Key 1 → Key 2 → Key 3 → swoops onto nose in Key 5 at t=4.25 → bounces to Key 8.
            var hasYarn = t >= 0.85 && t <= duration - 0.75;
            Double yarnX = 203, yarnY = 198;
            if (t < 3.4)
            {
                var p = Math.Clamp((t - 0.85) / 2.55, 0, 1);
                yarnX = 48 + (310 * (0.5 - (0.5 * Math.Cos(p * Math.PI * 1.45))));
                yarnY = 92 - (Math.Abs(Math.Sin(p * Math.PI * 3.0)) * 52) + (p * 18);
            }
            else if (t < 4.35)
            {
                var p = (t - 3.4) / 0.95;
                var ease = p * p * (3 - (2 * p));
                yarnX = 298 + ((203 - 298) * ease);
                yarnY = (76 + ((202 - 76) * ease)) - (Math.Sin(p * Math.PI) * 42);
            }
            else
            {
                var p = Math.Clamp((t - 4.35) / 1.4, 0, 1);
                yarnX = 203 + (Math.Sin(p * 5) * 14 * (1 - p));
                yarnY = 202 + (154 * p) - (Math.Abs(Math.Sin(p * Math.PI * 2.2)) * 46 * (1 - (p * 0.6)));
            }

            var earTwitchL = purring ? Math.Sin(t * 12) * 6 : Math.Pow(Math.Max(0, Math.Sin(t * 2.3)), 18) * 9;
            var earTwitchR = purring ? -Math.Sin(t * 12) * 6 : Math.Pow(Math.Max(0, Math.Sin((t * 2.3) + 1.4)), 18) * 9;
            var wag = Math.Sin(t * (purring ? 9.0 : 5.2)) * 12;

            // Geometry in full-pad coordinates.
            var tailPts = new List<(Double, Double)>
            {
                (X(334), Y(392 + rise)),
                (X(380 + (wag * 0.4)), Y(356 + rise)),
                (X(388 + (wag * 0.8)), Y(318 + rise)),
                (X(374 + wag), Y(294 + rise)),
            };
            var tailTipPts = new List<(Double, Double)> { tailPts[2], tailPts[3] };

            var earLTip = (x: 64 - (earTwitchL * 0.5), y: 20 + rise + Math.Abs(earTwitchL * 0.4));
            var earRTip = (x: 342 + (earTwitchR * 0.5), y: 20 + rise + Math.Abs(earTwitchR * 0.4));
            var earL = new List<(Double x, Double y)> { (X(46), Y(hy - 48)), (X(earLTip.x), Y(earLTip.y)), (X(148), Y(hy - 98)) };
            var earR = new List<(Double x, Double y)> { (X(258), Y(hy - 98)), (X(earRTip.x), Y(earRTip.y)), (X(360), Y(hy - 48)) };
            var innerL = new List<(Double, Double)> { (X(62), Y(hy - 56)), (X(earLTip.x + 6), Y(earLTip.y + 22)), (X(132), Y(hy - 88)) };
            var innerR = new List<(Double, Double)> { (X(274), Y(hy - 88)), (X(earRTip.x - 6), Y(earRTip.y + 22)), (X(344), Y(hy - 56)) };
            var earRound = 11.0 * s;

            // 3. Silhouette ink pass (tail → torso → ears → head).
            c.Polyline(tailPts, (26 * s) + (2 * o), Ink);
            c.FillCircle(tailPts[3].Item1, tailPts[3].Item2, (14 * s) + o, Ink);
            c.FillEllipse(X(203), Y(372 + rise), (160 * s) + o, (108 * s) + o, Ink);
            FillRoundedTri(c, earL, earRound + o, Ink);
            FillRoundedTri(c, earR, earRound + o, Ink);
            c.FillEllipse(X(203), Y(hy), (154 * s) + o, (114 * s) + o, Ink);
            c.FillEllipse(X(203), Y(hy + 28), (170 * s) + o, (82 * s) + o, Ink);

            // 4. Fur, belly & tabby stripe fills.
            c.Polyline(tailPts, 26 * s, Fur);
            c.Polyline(tailTipPts, 26 * s, Cream);
            c.FillCircle(tailPts[3].Item1, tailPts[3].Item2, 14 * s, Cream);

            c.FillEllipse(X(203), Y(372 + rise), 160 * s, 108 * s, Fur);
            c.FillEllipse(X(203), Y(384 + rise), 104 * s, 76 * s, Belly);

            FillRoundedTri(c, earL, earRound, Fur);
            FillRoundedTri(c, earR, earRound, Fur);
            c.FillPolygon(innerL, InnerEar);
            c.FillPolygon(innerR, InnerEar);

            c.FillEllipse(X(203), Y(hy), 154 * s, 114 * s, Fur);
            c.FillEllipse(X(203), Y(hy + 28), 170 * s, 82 * s, Fur);

            // Bold tabby crown stripes in Key 2.
            c.Line(X(203), Y(hy - 108), X(203), Y(hy - 68), 13 * s, Tabby);
            c.Line(X(170), Y(hy - 102), X(178), Y(hy - 70), 11 * s, Tabby);
            c.Line(X(236), Y(hy - 102), X(228), Y(hy - 70), 11 * s, Tabby);

            // 5. Face across Keys 4, 5, 6: rosy cheeks, whiskers, muzzle, nose & ":3" smile.
            c.FillEllipse(X(203), Y(hy + 38), 46 * s, 31 * s, Cream);
            c.FillEllipse(X(48), Y(hy + 44), 23 * s, 14 * s, Blush.WithAlpha(0.82));
            c.FillEllipse(X(358), Y(hy + 44), 23 * s, 14 * s, Blush.WithAlpha(0.82));

            var wCol = Ink.WithAlpha(0.72);
            c.Line(X(36), Y(hy + 32), X(8), Y(hy + 22), 4.2 * s, wCol);
            c.Line(X(36), Y(hy + 50), X(8), Y(hy + 56), 4.2 * s, wCol);
            c.Line(X(370), Y(hy + 32), X(398), Y(hy + 22), 4.2 * s, wCol);
            c.Line(X(370), Y(hy + 50), X(398), Y(hy + 56), 4.2 * s, wCol);

            // Cute pink nose & kitty mouth right in Key 5.
            c.FillPolygon(new List<(Double, Double)>
            {
                (X(190), Y(hy + 17)), (X(216), Y(hy + 17)), (X(203), Y(hy + 31)),
            }, Nose);
            if (purring || (t >= 4.15 && t < 4.5))
            {
                c.FillEllipse(X(203), Y(hy + 48), 12 * s, 11 * s, Nose);
                c.FillEllipse(X(203), Y(hy + 51), 9 * s, 7 * s, InnerEar);
            }

            c.Polyline(Arc(X(191), Y(hy + 38), 12 * s, 9.5 * s, 6), 5.2 * s, Ink);
            c.Polyline(Arc(X(215), Y(hy + 38), 12 * s, 9.5 * s, 6), 5.2 * s, Ink);

            // Giant eyes in Keys 4 & 6: track the yarn ball, blink, then turn into blissful ⌒ ⌒ crescents!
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
                    var gazeX = (dx / dist) * Math.Min(7.5, dist * 0.06);
                    var gazeY = (dy / dist) * Math.Min(6.0, dist * 0.05);

                    c.FillCircle(X(ex), Y(ey), 27.5 * s, Ink);
                    c.FillCircle(X(ex + gazeX), Y(ey + gazeY + 5), 18 * s, Rgba.Hex("#54341E"));
                    c.FillCircle(X(ex + gazeX), Y(ey + gazeY), 16 * s, Ink);
                    c.FillCircle(X(ex + (gazeX * 0.8) - 8.5), Y(ey + (gazeY * 0.8) - 9.5), 9.2 * s, Rgba.Hex("#FFFFFF"));
                    c.FillCircle(X(ex + (gazeX * 0.8) + 9.0), Y(ey + (gazeY * 0.8) + 8.0), 4.4 * s, Rgba.Hex("#FFFFFF").WithAlpha(0.92));
                    c.FillCircle(X(ex + (gazeX * 0.8) + 7.5), Y(ey + (gazeY * 0.8) - 10.0), 2.5 * s, Rgba.Hex("#FFFFFF").WithAlpha(0.85));
                }
            }

            // 6. Giant toe-bean paws in Keys 7 & 9 (kneading "biscuits", plus a nose-boop swat at t≈4.3!).
            var swat = t >= 4.05 && t <= 4.75 ? Math.Sin((t - 4.05) / 0.7 * Math.PI) : 0;
            var kneadL = Math.Sin(t * 7.5) * 10;
            var kneadR = Math.Sin((t * 7.5) + Math.PI) * 10;
            var pawLX = 74 + (swat * 86);
            var pawLY = 352 + rise + (kneadL * (1 - swat)) - (swat * 118);
            var pawRX = 324.0;
            var pawRY = 352 + rise + kneadR;

            GiantPaw(c, X(pawLX), Y(pawLY), s, o);
            GiantPaw(c, X(pawRX), Y(pawRY), s, o);

            // 7. Bouncing yarn ball & purr hearts/sparkles!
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
                    var age = (t - 4.45 - delay) % 1.45;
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
            c.FillEllipse(cx, cy, 34 * s, 25 * s, Cream);
            c.FillEllipse(cx, cy + (5 * s), 13 * s, 9.5 * s, InnerEar); // main pad
            c.FillCircle(cx - (14 * s), cy - (8 * s), 5.5 * s, InnerEar);
            c.FillCircle(cx, cy - (11.5 * s), 5.8 * s, InnerEar);
            c.FillCircle(cx + (14 * s), cy - (8 * s), 5.5 * s, InnerEar);
        }
    }
}
