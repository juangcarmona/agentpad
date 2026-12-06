namespace Loupedeck.AgentPadPlugin
{
    using System;

    using AgentPad.Core;

    /// <summary>Clears finished and idle agents off the pad (they reappear on their next event).</summary>
    public class ClearFinishedCommand : PluginDynamicCommand
    {
        public ClearFinishedCommand()
            : base(displayName: "Clear finished", description: "Remove done and idle agents from the pad", groupName: "Agent tools")
        {
            this.SetWidget(true);
            AgentPadPlugin.Hub.SummaryChanged += () => this.ActionImageChanged();
            AgentPadPlugin.Hub.SteeringChanged += () => this.ActionImageChanged();
        }

        protected override void RunCommand(String actionParameter) => AgentPadPlugin.Hub.ClearFinished();

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            FaceDrawer.Control(imageSize, ControlDeck.ClearFinished(AgentPadPlugin.Hub.Summary.Clearable));
    }
}
