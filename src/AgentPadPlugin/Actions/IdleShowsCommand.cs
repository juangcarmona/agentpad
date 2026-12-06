namespace Loupedeck.AgentPadPlugin
{
    using System;

    using AgentPad.Core;

    /// <summary>Toggles automatic George &amp; Willow visits when your Mac or PC is idle (saved to ~/.agentboard/config.json).</summary>
    public class IdleShowsCommand : PluginDynamicCommand
    {
        public IdleShowsCommand()
            : base(
                displayName: "Idle computer cat shows",
                description: "Toggle automatic George & Willow shows when your computer is idle",
                groupName: "Agent tools")
        {
            this.SetWidget(true);
            AgentPadPlugin.Hub.SteeringChanged += () => this.ActionImageChanged();
        }

        protected override void RunCommand(String actionParameter) => AgentPadPlugin.Hub.ToggleIdleShows();

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            var s = AgentPadPlugin.Hub.Settings;
            return FaceDrawer.Control(imageSize, ControlDeck.IdleCats(s.IdleShows, s.IdleSeconds));
        }
    }

    /// <summary>Cycles keypad animation frame rate (10, 20, 30, Calm/0, 6 FPS) and saves to ~/.agentboard/config.json.</summary>
    public class MotionCommand : PluginDynamicCommand
    {
        public MotionCommand()
            : base(
                displayName: "Keypad animation speed",
                description: "Cycle live animation frame rate or switch to static Calm mode",
                groupName: "Agent tools")
        {
            this.SetWidget(true);
            AgentPadPlugin.Hub.SteeringChanged += () => this.ActionImageChanged();
        }

        protected override void RunCommand(String actionParameter) => AgentPadPlugin.Hub.CycleCalmFps();

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            var s = AgentPadPlugin.Hub.Settings;
            return FaceDrawer.Control(imageSize, ControlDeck.Motion(s.Animations, s.Fps));
        }
    }
}
