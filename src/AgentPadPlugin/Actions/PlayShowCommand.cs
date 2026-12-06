namespace Loupedeck.AgentPadPlugin
{
    using System;

    using AgentPad.Core;

    /// <summary>Plays one of the nine-key shows on demand (they also play by themselves).</summary>
    public class PlayShowCommand : PluginDynamicCommand
    {
        public PlayShowCommand()
            : base()
        {
            this.SetWidget(true);
            this.AddParameter("giant", "George (all 9 keys)", "Agent fun");
            this.AddParameter("parade", "George & Willow parade", "Agent fun");
            this.AddParameter("star", "Shooting star", "Agent fun");
            this.AddParameter("confetti", "Confetti", "Agent fun");
        }

        protected override void RunCommand(String actionParameter)
        {
            var kind = Tail(actionParameter) switch
            {
                "giant" => ShowKind.GiantCat,
                "star" => ShowKind.ShootingStar,
                "confetti" => ShowKind.Confetti,
                _ => ShowKind.CatParade,
            };
            AgentPadPlugin.Hub.PlayShow(kind);
        }

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            Tail(actionParameter) switch
            {
                "giant" => FaceDrawer.Label(imageSize, "GEORGE", "9 keys", Theme.NeedsYou, false),
                "star" => FaceDrawer.Label(imageSize, "star", "show", Theme.Running, false),
                "confetti" => FaceDrawer.Label(imageSize, "party", "show", Theme.Done, false),
                _ => FaceDrawer.Label(imageSize, "George", "& Willow", Theme.NeedsYou, false),
            };

        private static String Tail(String p)
        {
            if (String.IsNullOrEmpty(p))
            {
                return "";
            }

            var sep = p.LastIndexOf("___", StringComparison.Ordinal);
            if (sep >= 0 && sep + 3 < p.Length)
            {
                return p.Substring(sep + 3);
            }

            var dot = p.LastIndexOf('.');
            return dot >= 0 && dot < p.Length - 1 ? p.Substring(dot + 1) : p;
        }
    }
}
