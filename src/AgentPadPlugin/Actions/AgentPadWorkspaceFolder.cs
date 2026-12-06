namespace Loupedeck.AgentPadPlugin
{
    using System;
    using System.Collections.Generic;

    using AgentPad.Core;

    /// <summary>
    /// Single-button setup in Logi Options+: drag "AgentPad Workspace (all 9 keys)" onto any 1 key
    /// instead of mapping Agent 1 through Agent 9 individually. When closed, the key shows a live
    /// status badge. Tap to open all 9 AgentPad keys on Page 1 (and controls on Page 2 via &gt;);
    /// hold any key for half a second (or tap EXIT on Page 2) to return to your profile.
    /// </summary>
    public class AgentPadWorkspaceFolder : PluginDynamicFolder
    {
        private const String DynamicFolderEntryAction = "#DynamicFolder";

        private readonly Object _btnGate = new();
        private readonly Dictionary<Int32, (String Param, Boolean LongPressed)> _held = new();
        private Boolean _closing;
        private String[] _actions = Array.Empty<String>();
        private volatile Boolean _isLoaded;
        private volatile Boolean _isOpen;
        private Action<Int32> _onKeyChanged;
        private Action _onSummaryChanged;
        private Action _onWaitingChanged;
        private Action _onSteeringChanged;
        private Action _onSetupCompleted;

        public AgentPadWorkspaceFolder()
        {
            this.DisplayName = "AgentPad Workspace (all 9 keys)";
            this.Description = "One-button setup: tap to open all 9 AgentPad keys and controls; hold any key to exit";
            this.GroupName = "Agent keys";
        }

        public override Boolean Load()
        {
            var list = new List<String>(18);
            for (var i = 0; i < Board.Keys; i++)
            {
                list.Add(this.CreateCommandName(SlotParam(i)));
            }

            list.Add(this.CreateCommandName("next_waiting"));
            list.Add(this.CreateCommandName("accept_rec"));
            list.Add(this.CreateCommandName("clear_done"));
            list.Add(this.CreateCommandName("cycle_mode"));
            list.Add(this.CreateCommandName("cycle_effort"));
            list.Add(this.CreateCommandName("setup_hooks"));
            list.Add(this.CreateCommandName("show_giant"));
            list.Add(this.CreateCommandName("show_confetti"));
            list.Add(this.CreateCommandName("exit"));
            this._actions = list.ToArray();

            this._onKeyChanged = key =>
            {
                if (this._isLoaded && this._isOpen && this.Plugin != null)
                {
                    this.CommandImageChanged(SlotParam(key));
                }
            };
            this._onSummaryChanged = () =>
            {
                if (this._isLoaded && this.Plugin != null)
                {
                    this.RefreshClosedEntryButton();
                }
            };
            this._onWaitingChanged = () =>
            {
                if (this._isLoaded && this._isOpen && this.Plugin != null)
                {
                    this.CommandImageChanged("next_waiting");
                    this.CommandImageChanged("accept_rec");
                }
            };
            this._onSteeringChanged = () =>
            {
                if (this._isLoaded && this._isOpen && this.Plugin != null)
                {
                    this.CommandImageChanged("cycle_mode");
                    this.CommandImageChanged("cycle_effort");
                    this.CommandImageChanged("accept_rec");
                }
            };
            this._onSetupCompleted = () =>
            {
                if (this._isLoaded && this._isOpen && this.Plugin != null)
                {
                    this.CommandImageChanged("setup_hooks");
                }
            };

            this._isLoaded = true;
            AgentPadPlugin.Hub.KeyChanged += this._onKeyChanged;
            AgentPadPlugin.Hub.SummaryChanged += this._onSummaryChanged;
            AgentPadPlugin.Hub.WaitingChanged += this._onWaitingChanged;
            AgentPadPlugin.Hub.SteeringChanged += this._onSteeringChanged;
            PluginProvisioner.SetupCompleted += this._onSetupCompleted;
            return true;
        }

        public override Boolean Unload()
        {
            this._isLoaded = false;
            if (this._onKeyChanged != null)
            {
                AgentPadPlugin.Hub.KeyChanged -= this._onKeyChanged;
            }

            if (this._onSummaryChanged != null)
            {
                AgentPadPlugin.Hub.SummaryChanged -= this._onSummaryChanged;
            }

            if (this._onWaitingChanged != null)
            {
                AgentPadPlugin.Hub.WaitingChanged -= this._onWaitingChanged;
            }

            if (this._onSteeringChanged != null)
            {
                AgentPadPlugin.Hub.SteeringChanged -= this._onSteeringChanged;
            }

            if (this._onSetupCompleted != null)
            {
                PluginProvisioner.SetupCompleted -= this._onSetupCompleted;
            }

            return true;
        }

        // EncoderArea skips injecting a Slot 0 Back tile on MxCreativeKeypad so all 9 LCD keys stay intact.
        public override PluginDynamicFolderNavigation GetNavigationArea(DeviceType _) =>
            PluginDynamicFolderNavigation.EncoderArea;

        public override Boolean Activate()
        {
            this._isOpen = true;
            lock (this._btnGate)
            {
                this._held.Clear();
                this._closing = false;
            }

            if (this._isLoaded && this.Plugin != null)
            {
                this.CommandImageChanged(null);
            }

            return true;
        }

        public override Boolean Deactivate()
        {
            this._isOpen = false;
            lock (this._btnGate)
            {
                this._held.Clear();
                this._closing = false;
            }

            if (this._isLoaded && this.Plugin != null)
            {
                this.RefreshClosedEntryButton();
            }

            return true;
        }

        public override String GetButtonDisplayName(PluginImageSize imageSize) => "";

        public override BitmapImage GetButtonImage(PluginImageSize imageSize)
        {
            var (w, h) = FaceDrawer.Size(imageSize);
            try
            {
                return FaceDrawer.Draw(AgentPadPlugin.Hub.RenderWorkspaceEntry(w, h), w, h);
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "AgentPad: failed to draw workspace entry button");
                return FaceDrawer.Draw(KeyFace.Render(Tile.Empty, w, h, 0), w, h);
            }
        }

        public override IEnumerable<String> GetButtonPressActionNames(DeviceType deviceType) => this._actions;

        public override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => "";

        public override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            var (w, h) = FaceDrawer.Size(imageSize);
            var param = CleanParam(actionParameter);

            if (TrySlot(param, out var key))
            {
                try
                {
                    return FaceDrawer.Draw(AgentPadPlugin.Hub.Render(key, w, h), w, h);
                }
                catch (Exception ex)
                {
                    PluginLog.Error(ex, $"AgentPad: failed to draw workspace key {key + 1}");
                    return FaceDrawer.Draw(KeyFace.Render(Tile.Empty, w, h, 0), w, h);
                }
            }

            var st = AgentPadPlugin.Hub.CurrentSteering;
            var hasQ = AgentPadPlugin.Hub.HasActiveQuestion;
            var waiting = AgentPadPlugin.Hub.WaitingCount;
            return param switch
            {
                "next_waiting" => FaceDrawer.Label(imageSize, waiting > 0 ? waiting.ToString() : "0", waiting == 1 ? "needs you" : "waiting", Theme.NeedsYou, waiting > 0),
                "accept_rec" => FaceDrawer.Label(imageSize, "REC", hasQ ? "accept" : "waiting", Rgba.Hex("#34D399"), hasQ || waiting > 0),
                "clear_done" => FaceDrawer.Label(imageSize, "clear", "finished", Theme.Done, false),
                "cycle_mode" => FaceDrawer.Label(imageSize, st.Mode, "autonomy", Theme.NeedsYou, st.Mode != "standard"),
                "cycle_effort" => FaceDrawer.Label(imageSize, st.Effort, "effort", Rgba.Hex("#A57CF0"), st.Effort != "balanced"),
                "setup_hooks" => PluginProvisioner.LastSetupTargetCount >= 0
                    ? FaceDrawer.Label(imageSize, "READY", PluginProvisioner.LastSetupTargetCount > 0 ? $"{PluginProvisioner.LastSetupTargetCount} wired" : "bin ready", Theme.Done, true)
                    : FaceDrawer.Label(imageSize, "SETUP", "hooks + mcp", Rgba.Hex("#38BDF8"), false),
                "show_giant" => FaceDrawer.Label(imageSize, "GEORGE", "9 keys", Theme.NeedsYou, false),
                "show_parade" => FaceDrawer.Label(imageSize, "George", "& Willow", Theme.NeedsYou, false),
                "show_confetti" => FaceDrawer.Label(imageSize, "party", "show", Theme.Done, false),
                "exit" => FaceDrawer.Label(imageSize, "EXIT", "hold any key", Theme.Title, false),
                _ => FaceDrawer.Draw(KeyFace.Render(Tile.Empty, w, h, 0), w, h),
            };
        }

        public override Boolean ProcessButtonEvent2(String actionParameter, DeviceButtonEvent2 buttonEvent)
        {
            if (buttonEvent == null)
            {
                return false;
            }

            var param = CleanParam(actionParameter);
            var cid = buttonEvent.ControlId;

            if (buttonEvent.IsPress())
            {
                lock (this._btnGate)
                {
                    if (!this._closing)
                    {
                        this._held[cid] = (param, false);
                    }
                }

                return true;
            }

            if (buttonEvent.IsLongPress())
            {
                lock (this._btnGate)
                {
                    this._closing = true;
                    this._held.Clear();
                }

                this.Close();
                return true;
            }

            if (buttonEvent.IsRelease())
            {
                var shouldRun = false;
                lock (this._btnGate)
                {
                    if (!this._closing && this._held.TryGetValue(cid, out var state))
                    {
                        this._held.Remove(cid);
                        shouldRun = !state.LongPressed && String.Equals(state.Param, param, StringComparison.Ordinal);
                    }
                }

                if (shouldRun)
                {
                    this.RunCommand(param);
                }

                return true;
            }

            return true;
        }

        public override void RunCommand(String actionParameter)
        {
            var param = CleanParam(actionParameter);
            if (TrySlot(param, out var key))
            {
                AgentPadPlugin.Hub.Press(key);
                return;
            }

            switch (param)
            {
                case "next_waiting":
                    AgentPadPlugin.Hub.FocusNextWaiting();
                    break;
                case "accept_rec":
                    AgentPadPlugin.Hub.AcceptRecommended();
                    break;
                case "clear_done":
                    AgentPadPlugin.Hub.ClearFinished();
                    break;
                case "cycle_mode":
                    AgentPadPlugin.Hub.StepMode(1);
                    break;
                case "cycle_effort":
                    AgentPadPlugin.Hub.StepEffort(1);
                    break;
                case "setup_hooks":
                    PluginProvisioner.SetupHooksAndProfiles();
                    break;
                case "show_giant":
                    AgentPadPlugin.Hub.PlayShow(ShowKind.GiantCat);
                    break;
                case "show_parade":
                    AgentPadPlugin.Hub.PlayShow(ShowKind.CatParade);
                    break;
                case "show_confetti":
                    AgentPadPlugin.Hub.PlayShow(ShowKind.Confetti);
                    break;
                case "exit":
                    lock (this._btnGate)
                    {
                        this._closing = true;
                        this._held.Clear();
                    }

                    this.Close();
                    break;
            }
        }

        private void RefreshClosedEntryButton() =>
            this.Plugin?.OnActionImageChanged(DynamicFolderEntryAction, this.Name, false);

        private static String SlotParam(Int32 key) => "slot" + (key + 1);

        private static Boolean TrySlot(String param, out Int32 key)
        {
            key = -1;
            if (param == null || param.Length != 5 || !param.StartsWith("slot", StringComparison.Ordinal))
            {
                return false;
            }

            var c = param[4];
            if (c < '1' || c > '9')
            {
                return false;
            }

            key = c - '1';
            return true;
        }

        private static String CleanParam(String actionParameter)
        {
            if (String.IsNullOrEmpty(actionParameter))
            {
                return "";
            }

            var sep = actionParameter.LastIndexOf("___", StringComparison.Ordinal);
            if (sep >= 0 && sep + 3 < actionParameter.Length)
            {
                return actionParameter.Substring(sep + 3);
            }

            var idx = actionParameter.LastIndexOf(':');
            return idx >= 0 && idx < actionParameter.Length - 1 ? actionParameter.Substring(idx + 1) : actionParameter;
        }
    }
}
