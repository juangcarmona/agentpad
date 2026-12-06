namespace AgentPad.Core
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;

    public readonly struct Rgba
    {
        public readonly Byte R, G, B, A;

        public Rgba(Byte r, Byte g, Byte b, Byte a = 255)
        {
            this.R = r;
            this.G = g;
            this.B = b;
            this.A = a;
        }

        public static Rgba Hex(String hex)
        {
            var v = Convert.ToUInt32(hex.TrimStart('#'), 16);
            return new Rgba((Byte)(v >> 16), (Byte)(v >> 8), (Byte)v);
        }

        public Rgba WithAlpha(Double a) => new Rgba(this.R, this.G, this.B, (Byte)Math.Round(Math.Clamp(a, 0, 1) * 255));

        /// <summary>Mix toward another opaque color (t = 0 keeps this, 1 gives other).</summary>
        public Rgba Mix(Rgba o, Double t)
        {
            t = Math.Clamp(t, 0, 1);
            return new Rgba(
                (Byte)Math.Round(this.R + ((o.R - this.R) * t)),
                (Byte)Math.Round(this.G + ((o.G - this.G) * t)),
                (Byte)Math.Round(this.B + ((o.B - this.B) * t)),
                this.A);
        }
    }

    /// <summary>
    /// A tiny anti-aliased raster canvas (signed-distance shapes) that encodes to PNG.
    /// No native dependencies, so it renders the same on the keypad host and in tests.
    /// </summary>
    public sealed class Canvas
    {
        private readonly Single[] _px; // straight RGBA, 0..1

        public Canvas(Int32 width, Int32 height)
        {
            this.Width = width;
            this.Height = height;
            this._px = new Single[width * height * 4];
        }

        public Int32 Width { get; }
        public Int32 Height { get; }

        /// <summary>Global multiplier applied to everything drawn (used to fade old results).</summary>
        public Double Opacity { get; set; } = 1;

        public void Clear(Rgba c)
        {
            for (var i = 0; i < this.Width * this.Height; i++)
            {
                this._px[(i * 4) + 0] = c.R / 255f;
                this._px[(i * 4) + 1] = c.G / 255f;
                this._px[(i * 4) + 2] = c.B / 255f;
                this._px[(i * 4) + 3] = c.A / 255f;
            }
        }

        // ── signed distance helpers (negative = inside) ─────────────────────────

        public static Double SdRoundRect(Double px, Double py, Double x, Double y, Double w, Double h, Double r)
        {
            var cx = x + (w / 2);
            var cy = y + (h / 2);
            var qx = Math.Abs(px - cx) - ((w / 2) - r);
            var qy = Math.Abs(py - cy) - ((h / 2) - r);
            var ox = Math.Max(qx, 0);
            var oy = Math.Max(qy, 0);
            return Math.Sqrt((ox * ox) + (oy * oy)) + Math.Min(Math.Max(qx, qy), 0) - r;
        }

        public static Double SdSegment(Double px, Double py, Double ax, Double ay, Double bx, Double by)
        {
            var pax = px - ax;
            var pay = py - ay;
            var bax = bx - ax;
            var bay = by - ay;
            var len2 = (bax * bax) + (bay * bay);
            var h = len2 <= 1e-9 ? 0 : Math.Clamp(((pax * bax) + (pay * bay)) / len2, 0, 1);
            var dx = pax - (bax * h);
            var dy = pay - (bay * h);
            return Math.Sqrt((dx * dx) + (dy * dy));
        }

        // ── shapes ──────────────────────────────────────────────────────────────

        public void FillRoundRect(Double x, Double y, Double w, Double h, Double r, Rgba c) =>
            this.Shade(x - 1, y - 1, x + w + 1, y + h + 1, c, (px, py) => SdRoundRect(px, py, x, y, w, h, r));

        public void StrokeRoundRect(Double x, Double y, Double w, Double h, Double r, Double width, Rgba c) =>
            this.Shade(x - width, y - width, x + w + width, y + h + width, c,
                (px, py) => Math.Abs(SdRoundRect(px, py, x, y, w, h, r)) - (width / 2));

        public void FillCircle(Double cx, Double cy, Double r, Rgba c) =>
            this.Shade(cx - r - 1, cy - r - 1, cx + r + 1, cy + r + 1, c,
                (px, py) => Math.Sqrt(((px - cx) * (px - cx)) + ((py - cy) * (py - cy))) - r);

        public void StrokeCircle(Double cx, Double cy, Double r, Double width, Rgba c) =>
            this.Shade(cx - r - width, cy - r - width, cx + r + width, cy + r + width, c,
                (px, py) => Math.Abs(Math.Sqrt(((px - cx) * (px - cx)) + ((py - cy) * (py - cy))) - r) - (width / 2));

        public void FillEllipse(Double cx, Double cy, Double rx, Double ry, Rgba c) =>
            this.Shade(cx - rx - 1, cy - ry - 1, cx + rx + 1, cy + ry + 1, c, (px, py) =>
            {
                var nx = (px - cx) / rx;
                var ny = (py - cy) / ry;
                return (Math.Sqrt((nx * nx) + (ny * ny)) - 1) * Math.Min(rx, ry);
            });

        /// <summary>Fills any simple polygon (convex or not).</summary>
        public void FillPolygon(IReadOnlyList<(Double x, Double y)> v, Rgba c)
        {
            if (v.Count < 3)
            {
                return;
            }

            Double x0 = Double.MaxValue, y0 = Double.MaxValue, x1 = Double.MinValue, y1 = Double.MinValue;
            foreach (var (x, y) in v)
            {
                x0 = Math.Min(x0, x);
                y0 = Math.Min(y0, y);
                x1 = Math.Max(x1, x);
                y1 = Math.Max(y1, y);
            }

            var arr = new (Double x, Double y)[v.Count];
            for (var i = 0; i < v.Count; i++)
            {
                arr[i] = v[i];
            }

            this.Shade(x0 - 1, y0 - 1, x1 + 1, y1 + 1, c, (px, py) => SdPolygon(px, py, arr));
        }

        public static Double SdPolygon(Double px, Double py, IReadOnlyList<(Double x, Double y)> v)
        {
            var d = ((px - v[0].x) * (px - v[0].x)) + ((py - v[0].y) * (py - v[0].y));
            var sign = 1.0;
            for (Int32 i = 0, j = v.Count - 1; i < v.Count; j = i, i++)
            {
                var ex = v[j].x - v[i].x;
                var ey = v[j].y - v[i].y;
                var wx = px - v[i].x;
                var wy = py - v[i].y;
                var len2 = (ex * ex) + (ey * ey);
                var h = len2 <= 1e-9 ? 0 : Math.Clamp(((wx * ex) + (wy * ey)) / len2, 0, 1);
                var bx = wx - (ex * h);
                var by = wy - (ey * h);
                d = Math.Min(d, (bx * bx) + (by * by));
                var c1 = py >= v[i].y;
                var c2 = py < v[j].y;
                var c3 = (ex * wy) > (ey * wx);
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                {
                    sign = -sign;
                }
            }

            return sign * Math.Sqrt(d);
        }

        public void Line(Double ax, Double ay, Double bx, Double by, Double width, Rgba c) =>
            this.Shade(Math.Min(ax, bx) - width, Math.Min(ay, by) - width, Math.Max(ax, bx) + width, Math.Max(ay, by) + width, c,
                (px, py) => SdSegment(px, py, ax, ay, bx, by) - (width / 2));

        public void Polyline(IReadOnlyList<(Double x, Double y)> pts, Double width, Rgba c)
        {
            if (pts.Count < 2)
            {
                return;
            }

            Double x0 = Double.MaxValue, y0 = Double.MaxValue, x1 = Double.MinValue, y1 = Double.MinValue;
            foreach (var (x, y) in pts)
            {
                x0 = Math.Min(x0, x);
                y0 = Math.Min(y0, y);
                x1 = Math.Max(x1, x);
                y1 = Math.Max(y1, y);
            }

            this.Shade(x0 - width, y0 - width, x1 + width, y1 + width, c, (px, py) =>
            {
                var d = Double.MaxValue;
                for (var i = 1; i < pts.Count; i++)
                {
                    d = Math.Min(d, SdSegment(px, py, pts[i - 1].x, pts[i - 1].y, pts[i].x, pts[i].y));
                }

                return d - (width / 2);
            });
        }

        /// <summary>
        /// Stroke part of a rounded-rect outline: a "comet" whose head is at <paramref name="head"/>
        /// (0..1 around the perimeter, clockwise from top-left) with a tail fading over <paramref name="length"/>.
        /// </summary>
        public void Comet(Double x, Double y, Double w, Double h, Double r, Double width, Double head, Double length, Rgba c)
        {
            var path = PerimeterPath.Get(x, y, w, h, r);
            var map = path.PixelMap(this.Width, this.Height, width);
            this.Shade(x - width, y - width, x + w + width, y + h + width, c, (px, py) =>
            {
                var d = Math.Abs(SdRoundRect(px, py, x, y, w, h, r)) - (width / 2);
                if (d > 1)
                {
                    return d;
                }

                var ix = (Int32)px;
                var iy = (Int32)py;
                var t = ix >= 0 && iy >= 0 && ix < this.Width && iy < this.Height ? map[(iy * this.Width) + ix] : path.ParamAt(px, py);
                var behind = head - t;
                if (behind < 0)
                {
                    behind += 1;
                }

                if (behind > length)
                {
                    return 2; // outside the comet: no coverage
                }

                // Fade the tail by pushing its distance outward.
                var fade = behind / length;
                return d + (fade * fade * 1.6);
            });
        }

        /// <summary>Covers every pixel in the box with color c, weighted by the anti-aliased coverage of sdf.</summary>
        private void Shade(Double x0, Double y0, Double x1, Double y1, Rgba c, Func<Double, Double, Double> sdf)
        {
            var ix0 = Math.Max(0, (Int32)Math.Floor(x0));
            var iy0 = Math.Max(0, (Int32)Math.Floor(y0));
            var ix1 = Math.Min(this.Width - 1, (Int32)Math.Ceiling(x1));
            var iy1 = Math.Min(this.Height - 1, (Int32)Math.Ceiling(y1));
            var ca = (c.A / 255.0) * this.Opacity;
            if (ca <= 0)
            {
                return;
            }

            for (var py = iy0; py <= iy1; py++)
            {
                for (var px = ix0; px <= ix1; px++)
                {
                    var d = sdf(px + 0.5, py + 0.5);
                    var cov = Math.Clamp(0.5 - d, 0, 1);
                    if (cov <= 0)
                    {
                        continue;
                    }

                    this.Blend(px, py, c, cov * ca);
                }
            }
        }

        private void Blend(Int32 x, Int32 y, Rgba c, Double a)
        {
            var i = ((y * this.Width) + x) * 4;
            var da = this._px[i + 3];
            var oa = a + (da * (1 - a));
            if (oa <= 0)
            {
                return;
            }

            this._px[i + 0] = (Single)((((c.R / 255.0) * a) + (this._px[i + 0] * da * (1 - a))) / oa);
            this._px[i + 1] = (Single)((((c.G / 255.0) * a) + (this._px[i + 1] * da * (1 - a))) / oa);
            this._px[i + 2] = (Single)((((c.B / 255.0) * a) + (this._px[i + 2] * da * (1 - a))) / oa);
            this._px[i + 3] = (Single)oa;
        }

        public Rgba GetPixel(Int32 x, Int32 y)
        {
            var i = ((y * this.Width) + x) * 4;
            return new Rgba(ToByte(this._px[i]), ToByte(this._px[i + 1]), ToByte(this._px[i + 2]), ToByte(this._px[i + 3]));
        }

        private static Byte ToByte(Single v) => (Byte)Math.Round(Math.Clamp(v, 0, 1) * 255);

        // ── PNG ─────────────────────────────────────────────────────────────────

        public Byte[] ToPng()
        {
            var raw = new Byte[this.Height * ((this.Width * 4) + 1)];
            var o = 0;
            for (var y = 0; y < this.Height; y++)
            {
                raw[o++] = 0; // filter: none
                for (var x = 0; x < this.Width; x++)
                {
                    var i = ((y * this.Width) + x) * 4;
                    raw[o++] = ToByte(this._px[i]);
                    raw[o++] = ToByte(this._px[i + 1]);
                    raw[o++] = ToByte(this._px[i + 2]);
                    raw[o++] = ToByte(this._px[i + 3]);
                }
            }

            using var ms = new MemoryStream();
            ms.Write(new Byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

            var ihdr = new Byte[13];
            WriteBE(ihdr, 0, (UInt32)this.Width);
            WriteBE(ihdr, 4, (UInt32)this.Height);
            ihdr[8] = 8;  // bit depth
            ihdr[9] = 6;  // RGBA
            WriteChunk(ms, "IHDR", ihdr);

            using (var z = new MemoryStream())
            {
                using (var zs = new ZLibStream(z, CompressionLevel.Fastest, leaveOpen: true))
                {
                    zs.Write(raw);
                }

                WriteChunk(ms, "IDAT", z.ToArray());
            }

            WriteChunk(ms, "IEND", Array.Empty<Byte>());
            return ms.ToArray();
        }

        private static void WriteChunk(Stream s, String type, Byte[] data)
        {
            var len = new Byte[4];
            WriteBE(len, 0, (UInt32)data.Length);
            s.Write(len);
            var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
            s.Write(typeBytes);
            s.Write(data);
            var crc = Crc32.Compute(typeBytes, data);
            var crcBytes = new Byte[4];
            WriteBE(crcBytes, 0, crc);
            s.Write(crcBytes);
        }

        private static void WriteBE(Byte[] b, Int32 o, UInt32 v)
        {
            b[o] = (Byte)(v >> 24);
            b[o + 1] = (Byte)(v >> 16);
            b[o + 2] = (Byte)(v >> 8);
            b[o + 3] = (Byte)v;
        }

        private static class Crc32
        {
            private static readonly UInt32[] Table = Build();

            private static UInt32[] Build()
            {
                var t = new UInt32[256];
                for (UInt32 n = 0; n < 256; n++)
                {
                    var c = n;
                    for (var k = 0; k < 8; k++)
                    {
                        c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                    }

                    t[n] = c;
                }

                return t;
            }

            public static UInt32 Compute(Byte[] a, Byte[] b)
            {
                var c = 0xFFFFFFFFu;
                foreach (var x in a)
                {
                    c = Table[(c ^ x) & 0xFF] ^ (c >> 8);
                }

                foreach (var x in b)
                {
                    c = Table[(c ^ x) & 0xFF] ^ (c >> 8);
                }

                return c ^ 0xFFFFFFFFu;
            }
        }
    }

    /// <summary>Samples a rounded-rect outline so a pixel can be mapped to its position (0..1) along it. Cached per geometry.</summary>
    internal sealed class PerimeterPath
    {
        private static readonly Dictionary<(Double, Double, Double, Double, Double), PerimeterPath> Cache = new();
        private static readonly Object Gate = new();

        private readonly (Double x, Double y, Double t)[] _pts;

        private PerimeterPath((Double, Double, Double)[] pts) => this._pts = pts;

        public static PerimeterPath Get(Double x, Double y, Double w, Double h, Double r)
        {
            var key = (x, y, w, h, r);
            lock (Gate)
            {
                if (!Cache.TryGetValue(key, out var p))
                {
                    p = Build(x, y, w, h, r);
                    Cache[key] = p;
                }

                return p;
            }
        }

        private static PerimeterPath Build(Double x, Double y, Double w, Double h, Double r)
        {
            // Walk clockwise from the top edge just after the top-left corner.
            var raw = new List<(Double x, Double y)>();
            void Edge(Double ax, Double ay, Double bx, Double by)
            {
                var n = Math.Max(2, (Int32)(Math.Sqrt(((bx - ax) * (bx - ax)) + ((by - ay) * (by - ay))) / 2));
                for (var i = 0; i < n; i++)
                {
                    raw.Add((ax + ((bx - ax) * i / n), ay + ((by - ay) * i / n)));
                }
            }

            void Arc(Double cx, Double cy, Double a0)
            {
                for (var i = 0; i < 8; i++)
                {
                    var a = a0 + (Math.PI / 2 * i / 8);
                    raw.Add((cx + (r * Math.Cos(a)), cy + (r * Math.Sin(a))));
                }
            }

            Edge(x + r, y, x + w - r, y);
            Arc(x + w - r, y + r, -Math.PI / 2);
            Edge(x + w, y + r, x + w, y + h - r);
            Arc(x + w - r, y + h - r, 0);
            Edge(x + w - r, y + h, x + r, y + h);
            Arc(x + r, y + h - r, Math.PI / 2);
            Edge(x, y + h - r, x, y + r);
            Arc(x + r, y + r, Math.PI);

            var cum = new Double[raw.Count + 1];
            for (var i = 1; i <= raw.Count; i++)
            {
                var a = raw[i - 1];
                var b = raw[i % raw.Count];
                cum[i] = cum[i - 1] + Math.Sqrt(((b.x - a.x) * (b.x - a.x)) + ((b.y - a.y) * (b.y - a.y)));
            }

            var total = cum[raw.Count];
            var pts = new (Double, Double, Double)[raw.Count];
            for (var i = 0; i < raw.Count; i++)
            {
                pts[i] = (raw[i].x, raw[i].y, cum[i] / total);
            }

            return new PerimeterPath(pts);
        }

        private readonly Dictionary<(Int32, Int32, Double), Single[]> _maps = new();

        /// <summary>Position along the outline for every pixel centre near it (computed once per canvas size).</summary>
        public Single[] PixelMap(Int32 width, Int32 height, Double band)
        {
            lock (this._maps)
            {
                if (this._maps.TryGetValue((width, height, band), out var m))
                {
                    return m;
                }

                m = new Single[width * height];
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        m[(y * width) + x] = (Single)this.ParamAt(x + 0.5, y + 0.5);
                    }
                }

                this._maps[(width, height, band)] = m;
                return m;
            }
        }

        public Double ParamAt(Double px, Double py)
        {
            var best = 0.0;
            var bestD = Double.MaxValue;
            foreach (var (x, y, t) in this._pts)
            {
                var d = ((px - x) * (px - x)) + ((py - y) * (py - y));
                if (d < bestD)
                {
                    bestD = d;
                    best = t;
                }
            }

            return best;
        }
    }
}
