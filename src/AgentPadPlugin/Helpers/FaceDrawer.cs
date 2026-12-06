namespace Loupedeck.AgentPadPlugin
{
    using System;

    using AgentPad.Core;

    /// <summary>Turns a <see cref="KeyFrame"/> into an SDK image: shapes (PNG) → text → show overlay (PNG).</summary>
    internal static class FaceDrawer
    {
        public static (Int32 w, Int32 h) Size(PluginImageSize imageSize)
        {
            // Draw on the full button canvas (not the inset icon area) so the face reaches the edges.
            var w = imageSize.GetButtonWidth();
            var h = imageSize.GetButtonHeight();
            return w > 0 && h > 0 ? (w, h) : (116, 116);
        }

        public static BitmapImage Draw(KeyFrame frame, Int32 w, Int32 h)
        {
            using var b = new BitmapBuilder(w, h);
            b.Clear(BitmapColor.Black);
            b.DrawImage(BitmapImage.FromArray(frame.Png), 0, 0, w, h);
            foreach (var t in frame.Texts)
            {
                b.DrawText(t.Text, t.X, t.Y, t.W, t.H, new BitmapColor(t.Color.R, t.Color.G, t.Color.B), fontSize: t.FontSize);
            }

            if (frame.OverlayPng != null)
            {
                b.DrawImage(BitmapImage.FromArray(frame.OverlayPng), 0, 0, w, h);
            }

            return b.ToImage();
        }

        /// <summary>Renders a detailed Page 2 control/steering key.</summary>
        public static BitmapImage Control(PluginImageSize imageSize, ControlSpec spec)
        {
            var (w, h) = Size(imageSize);
            return Draw(KeyFace.RenderControl(spec, w, h), w, h);
        }

        /// <summary>A simple labelled face for the utility keys.</summary>
        public static BitmapImage Label(PluginImageSize imageSize, String big, String small, Rgba accent, Boolean lit)
        {
            var (w, h) = Size(imageSize);
            var s = Math.Min(w, h) / 116.0;
            var c = new Canvas(w, h);
            c.Clear(Theme.Background);
            c.StrokeRoundRect(3 * s, 3 * s, w - (6 * s), h - (6 * s), 10 * s, (lit ? 3 : 1.5) * s, lit ? accent : Theme.Dim);
            var frame = new KeyFrame
            {
                Png = c.ToPng(),
                Texts =
                {
                    new TextOp(big, 0, (Int32)(28 * s), w, (Int32)(36 * s), lit ? accent : Theme.Title, Math.Max(10, (Int32)(26 * s))),
                    new TextOp(small, 0, (Int32)(70 * s), w, (Int32)(18 * s), Theme.Subtle, Math.Max(8, (Int32)(11 * s))),
                },
            };
            return Draw(frame, w, h);
        }
    }
}
