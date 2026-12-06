namespace Loupedeck.AgentPadPlugin
{
    using System;

    using AgentPad.Core;

    /// <summary>
    /// AgentPad: nine live keys for your coding agents and their sub-agents
    /// (Claude Code, Codex, Antigravity, Gemini CLI), fed by hooks/agent-status.
    /// Commands are auto-discovered by the SDK; they share the one <see cref="Hub"/>.
    /// </summary>
    public class AgentPadPlugin : Plugin
    {
        private static readonly Lazy<AgentHub> SharedHub = new(() => new AgentHub());

        public static AgentHub Hub => SharedHub.Value;

        public override Boolean UsesApplicationApiOnly => true;

        public override Boolean HasNoApplication => true;

        public AgentPadPlugin()
        {
            PluginLog.Init(this.Log);
        }

        public override void Load()
        {
            try
            {
                Hub.Start();
                PluginProvisioner.ExtractRuntimeOnStartup();
                PluginLog.Info("AgentPad started; watching " + SlotStore.DefaultDir);
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "AgentPad failed to start");
            }
        }

        public override void Unload()
        {
            if (SharedHub.IsValueCreated)
            {
                Hub.Stop();
            }
        }
    }
}
