namespace Loupedeck.AgentPadPlugin
{
    using System;

    // The Logi Plugin Service requires an application class even for a universal plugin
    // (HasNoApplication). It binds to nothing.
    public class AgentPadApplication : ClientApplication
    {
        protected override String GetProcessName() => "";

        protected override String GetBundleName() => "";

        public override ClientApplicationStatus GetApplicationStatus() => ClientApplicationStatus.Unknown;
    }
}
