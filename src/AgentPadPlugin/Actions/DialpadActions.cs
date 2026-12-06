namespace Loupedeck.AgentPadPlugin
{
    using System;

    using AgentPad.Core;

    /// <summary>
    /// MX Creative Dialpad large dial: scrubs across active agent sessions (focusing each terminal)
    /// or highlights options A..G when an interactive keypad question is on screen.
    /// </summary>
    public class AgentScrubDial : PluginDynamicAdjustment
    {
        private String _lastLabel = "agents";

        public AgentScrubDial()
            : base(displayName: "Scrub agents & choices", description: "Turn to cycle active agents or question options A to G", groupName: "Agent dialpad", hasReset: true)
        {
        }

        protected override void ApplyAdjustment(String actionParameter, Int32 diff)
        {
            var lbl = AgentPadPlugin.Hub.Scrub(diff);
            if (!String.IsNullOrEmpty(lbl))
            {
                this._lastLabel = lbl;
            }

            this.AdjustmentValueChanged(actionParameter);
        }

        protected override void RunCommand(String actionParameter)
        {
            AgentPadPlugin.Hub.ConfirmSelection();
            this.AdjustmentValueChanged(actionParameter);
        }

        protected override String GetAdjustmentValue(String actionParameter) => this._lastLabel;
    }

    /// <summary>
    /// MX Creative Dialpad roller: opt-in hardware knobs for agent effort depth, autonomy posture,
    /// and keypad animation calm/speed. Agents read effort &amp; mode via MCP or <c>~/.agentboard/mode.json</c>.
    /// </summary>
    public class AgentSteeringDial : PluginDynamicAdjustment
    {
        private String _calmLabel = "10 fps";

        public AgentSteeringDial()
            : base(hasReset: false)
        {
            this.AddParameter("effort", "Agent effort roller (fast..max)", "Agent dialpad");
            this.AddParameter("mode", "Autonomy mode roller (plan..autopilot)", "Agent dialpad");
            this.AddParameter("calm", "Keypad motion / calm roller", "Agent dialpad");
            AgentPadPlugin.Hub.SteeringChanged += () => this.AdjustmentValueChanged();
        }

        protected override void ApplyAdjustment(String actionParameter, Int32 diff)
        {
            if (diff == 0)
            {
                return;
            }

            var step = diff > 0 ? 1 : -1;
            switch (Tail(actionParameter))
            {
                case "mode":
                    AgentPadPlugin.Hub.StepMode(step);
                    break;
                case "calm":
                    this._calmLabel = AgentPadPlugin.Hub.StepCalmFps(step);
                    break;
                default:
                    AgentPadPlugin.Hub.StepEffort(step);
                    break;
            }

            this.AdjustmentValueChanged(actionParameter);
        }

        protected override String GetAdjustmentValue(String actionParameter)
        {
            var st = AgentPadPlugin.Hub.CurrentSteering;
            return Tail(actionParameter) switch
            {
                "mode" => st.Mode,
                "calm" => this._calmLabel,
                _ => st.Effort,
            };
        }

        private static String Tail(String p)
        {
            if (String.IsNullOrEmpty(p))
            {
                return "effort";
            }

            var sep = p.LastIndexOf("___", StringComparison.Ordinal);
            if (sep >= 0 && sep + 3 < p.Length)
            {
                return p.Substring(sep + 3);
            }

            var idx = p.LastIndexOf('.');
            return idx >= 0 && idx < p.Length - 1 ? p.Substring(idx + 1) : p;
        }
    }

    /// <summary>
    /// Tactile button actions designed for the 4 corner buttons on the MX Creative Dialpad
    /// (and also usable on LCD keypad pages, where they show live mode/status).
    /// </summary>
    public class DialpadButtonCommand : PluginDynamicCommand
    {
        public DialpadButtonCommand()
            : base()
        {
            this.SetWidget(true);
            this.AddParameter("confirm", "Confirm choice / Focus selected", "Agent dialpad");
            this.AddParameter("recommended", "Accept recommended / Next waiting", "Agent dialpad");
            this.AddParameter("mode", "Cycle autonomy mode", "Agent dialpad");
            this.AddParameter("effort", "Cycle effort depth", "Agent dialpad");

            AgentPadPlugin.Hub.SteeringChanged += () => this.ActionImageChanged();
            AgentPadPlugin.Hub.WaitingChanged += () => this.ActionImageChanged();
        }

        protected override void RunCommand(String actionParameter)
        {
            switch (Tail(actionParameter))
            {
                case "confirm":
                    AgentPadPlugin.Hub.ConfirmSelection();
                    break;
                case "recommended":
                    AgentPadPlugin.Hub.AcceptRecommended();
                    break;
                case "mode":
                    AgentPadPlugin.Hub.StepMode(1);
                    break;
                case "effort":
                    AgentPadPlugin.Hub.StepEffort(1);
                    break;
            }
        }

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            var st = AgentPadPlugin.Hub.CurrentSteering;
            var hasQ = AgentPadPlugin.Hub.HasActiveQuestion;
            return Tail(actionParameter) switch
            {
                "confirm" => FaceDrawer.Label(imageSize, "OK", hasQ ? "pick option" : "focus", Theme.Running, hasQ),
                "recommended" => FaceDrawer.Label(imageSize, "REC", hasQ ? "accept ★" : "waiting", Rgba.Hex("#34D399"), hasQ || AgentPadPlugin.Hub.WaitingCount > 0),
                "mode" => FaceDrawer.Label(imageSize, st.Mode, "autonomy", Theme.NeedsYou, st.Mode != "standard"),
                _ => FaceDrawer.Label(imageSize, st.Effort, "effort", Rgba.Hex("#A57CF0"), st.Effort != "balanced"),
            };
        }

        private static String Tail(String p)
        {
            if (String.IsNullOrEmpty(p))
            {
                return "confirm";
            }

            var sep = p.LastIndexOf("___", StringComparison.Ordinal);
            if (sep >= 0 && sep + 3 < p.Length)
            {
                return p.Substring(sep + 3);
            }

            var idx = p.LastIndexOf('.');
            return idx >= 0 && idx < p.Length - 1 ? p.Substring(idx + 1) : p;
        }
    }
}
