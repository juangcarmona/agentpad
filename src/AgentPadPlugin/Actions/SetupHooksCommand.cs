namespace Loupedeck.AgentPadPlugin
{
    using System;

    using AgentPad.Core;

    /// <summary>
    /// One-tap setup for standalone Logi Marketplace installs: extracts <c>~/.agentboard/bin</c>,
    /// wires Claude Code / Codex / Antigravity / Gemini CLI hooks + MCP configs (with <c>.agentpad.bak</c>
    /// backups), and writes ready-to-import <c>.lp5</c> profiles into <c>Downloads/AgentPad</c>.
    /// </summary>
    public class SetupHooksCommand : PluginDynamicCommand
    {
        public SetupHooksCommand()
            : base(
                displayName: "Setup agent hooks & MCP",
                description: "Wire Claude, Codex, Antigravity, and Gemini hooks + MCP and export .lp5 profiles to Downloads/AgentPad",
                groupName: "Agent tools")
        {
            this.SetWidget(true);
            PluginProvisioner.SetupCompleted += () => this.ActionImageChanged();
        }

        protected override void RunCommand(String actionParameter) => PluginProvisioner.SetupHooksAndProfiles();

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            var count = PluginProvisioner.LastSetupTargetCount;
            if (count >= 0)
            {
                return FaceDrawer.Label(imageSize, "READY", count > 0 ? $"{count} wired" : "bin ready", Theme.Done, true);
            }

            return FaceDrawer.Label(imageSize, "SETUP", "hooks + mcp", Rgba.Hex("#38BDF8"), false);
        }
    }
}
