namespace Loupedeck.AgentPadPlugin
{
    using System;
    using System.Threading.Tasks;

    using AgentPad.Core;

    /// <summary>
    /// Standalone launcher keys ("Launch Claude", "Launch Antigravity", etc.) for a secondary
    /// keypad page. The main 9 Agent keys also turn into a Launchpad automatically when idle.
    /// </summary>
    public class LaunchAgentCommand : PluginDynamicCommand
    {
        public LaunchAgentCommand()
            : base()
        {
            this.SetWidget(true);
            foreach (var spec in Launchpad.AllBuiltIns)
            {
                this.AddParameter(spec.Id, $"Launch {spec.Title}", "Agent launchers");
            }
        }

        protected override void RunCommand(String actionParameter)
        {
            var spec = Launchpad.GetById(ExtractId(actionParameter));
            var cwd = AgentPadPlugin.Hub.Settings.LaunchpadCwd;
            Task.Run(() => Launchpad.Launch(spec, cwd));
        }

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            var (w, h) = FaceDrawer.Size(imageSize);
            var spec = Launchpad.GetById(ExtractId(actionParameter));
            var tile = new Tile { Kind = TileKind.Launcher, Launcher = spec };
            return FaceDrawer.Draw(KeyFace.Render(tile, w, h, 0), w, h);
        }

        private static String ExtractId(String parameter)
        {
            if (String.IsNullOrEmpty(parameter))
            {
                return "claude";
            }

            var sep = parameter.LastIndexOf("___", StringComparison.Ordinal);
            if (sep >= 0 && sep + 3 < parameter.Length)
            {
                return parameter.Substring(sep + 3);
            }

            var idx = parameter.LastIndexOf('.');
            return idx >= 0 && idx < parameter.Length - 1 ? parameter.Substring(idx + 1) : parameter;
        }
    }
}
