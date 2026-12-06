namespace Loupedeck.AgentPadPlugin
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;

    using AgentPad.Core;

    internal static class PluginProvisioner
    {
        private const String Prefix = "AgentPad.Embedded.";
        private static readonly Object Sync = new();
        private static volatile Int32 _lastSetupTargetCount = -1;

        public static event Action SetupCompleted;

        public static Int32 LastSetupTargetCount => _lastSetupTargetCount;

        public static void ExtractRuntimeOnStartup()
        {
            _ = Task.Run(() =>
            {
                try
                {
                    Int32 count;
                    lock (Sync)
                    {
                        var assets = LoadEmbeddedAssets();
                        if (assets.Count == 0)
                        {
                            return;
                        }

                        count = HookBootstrap.ExtractRuntimeFiles(assets, exportDownloads: false);
                    }

                    if (count > 0)
                    {
                        PluginLog.Info($"AgentPad extracted {count} runtime script(s) to ~/.agentboard/bin");
                    }
                }
                catch (Exception ex)
                {
                    PluginLog.Warning("AgentPad failed to extract embedded runtime scripts: " + ex.Message);
                }
            });
        }

        public static HookBootstrapResult SetupHooksAndProfiles()
        {
            try
            {
                HookBootstrapResult result;
                lock (Sync)
                {
                    var assets = LoadEmbeddedAssets();
                    result = HookBootstrap.ConfigureAgentHooks(assets, wireMcp: true, exportDownloads: true);
                    _lastSetupTargetCount = result.ConfiguredTargets.Count;
                }
                var summary = result.ConfiguredTargets.Count > 0
                    ? String.Join(", ", result.ConfiguredTargets)
                    : "none detected";
                PluginLog.Info(
                    $"AgentPad setup complete: updated {result.UpdatedFiles} file(s); targets=[{summary}]; profiles={result.ProfilesDirectory}");
                SetupCompleted?.Invoke();
                return result;
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "AgentPad failed to configure hooks and profiles");
                return new HookBootstrapResult();
            }
        }

        internal static Dictionary<String, Byte[]> LoadEmbeddedAssets()
        {
            var dict = new Dictionary<String, Byte[]>(StringComparer.Ordinal);
            var asm = typeof(AgentPadPlugin).Assembly;
            foreach (var resName in asm.GetManifestResourceNames())
            {
                if (!resName.StartsWith(Prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                var key = resName.Substring(Prefix.Length);
                using var stream = asm.GetManifestResourceStream(resName);
                if (stream == null)
                {
                    continue;
                }

                using var ms = new MemoryStream();
                stream.CopyTo(ms);
                dict[key] = ms.ToArray();
            }

            return dict;
        }
    }
}
