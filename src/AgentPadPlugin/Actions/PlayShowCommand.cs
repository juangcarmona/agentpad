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
            this.AddParameter("giant", "Big cat (all 9 keys)", "Agent fun");
            this.AddParameter("parade", "Cat parade", "Agent fun");
            this.AddParameter("star", "Shooting star", "Agent fun");
            this.AddParameter("confetti", "Confetti", "Agent fun");
        }

        protected override void RunCommand(String actionParameter)
        {
            var kind = actionParameter switch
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
            actionParameter switch
            {
                "giant" => FaceDrawer.Label(imageSize, "BIG", "cat", Theme.NeedsYou, false),
                "star" => FaceDrawer.Label(imageSize, "star", "show", Theme.Running, false),
                "confetti" => FaceDrawer.Label(imageSize, "party", "show", Theme.Done, false),
                _ => FaceDrawer.Label(imageSize, "cat", "show", Theme.NeedsYou, false),
            };
    }
}
