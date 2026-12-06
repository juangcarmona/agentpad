namespace Loupedeck.AgentPadPlugin
{
    using System;

    using AgentPad.Core;

    /// <summary>Jumps to the next agent waiting on you (longest wait first). Shows how many are waiting.</summary>
    public class NextWaitingCommand : PluginDynamicCommand
    {
        public NextWaitingCommand()
            : base(displayName: "Next waiting agent", description: "Jump to the next agent that needs you", groupName: "Agent tools")
        {
            this.SetWidget(true);
            AgentPadPlugin.Hub.WaitingChanged += () => this.ActionImageChanged();
        }

        protected override void RunCommand(String actionParameter) => AgentPadPlugin.Hub.FocusNextWaiting();

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            var n = AgentPadPlugin.Hub.WaitingCount;
            return FaceDrawer.Label(imageSize, n.ToString(), "waiting", Theme.NeedsYou, n > 0);
        }
    }
}
