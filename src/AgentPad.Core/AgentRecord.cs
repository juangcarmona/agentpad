namespace AgentPad.Core
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;

    public enum AgentState
    {
        NeedsYou = 0,
        Error = 1,
        Running = 2,
        Done = 3,
        Idle = 4,
    }

    /// <summary>One agent or sub-agent, as written by hooks/agent-status into ~/.agentboard/slots.</summary>
    public sealed class AgentRecord
    {
        public String Key { get; set; } = "";
        public String Tool { get; set; } = "";
        public Boolean IsSubagent { get; set; }
        public String Session { get; set; } = "";
        public String Agent { get; set; } = "";
        public String AgentType { get; set; } = "";
        public String Project { get; set; } = "";
        public String Cwd { get; set; } = "";
        public AgentState State { get; set; } = AgentState.Idle;
        public String Event { get; set; } = "";
        public String Detail { get; set; } = "";
        public String Tty { get; set; } = "";
        public Int32 Pid { get; set; }

        /// <summary>Optional task progress percentage (0..100), or -1 when unreported.</summary>
        public Int32 Progress { get; set; } = -1;

        /// <summary>Unix seconds of the last event.</summary>
        public Int64 Ts { get; set; }

        /// <summary>Unix seconds when the current state began.</summary>
        public Int64 Since { get; set; }

        /// <summary>Unix seconds of recent tool calls (newest last), for the heartbeat line.</summary>
        public List<Int64> Beats { get; set; } = new List<Int64>();

        public String Title => this.IsSubagent && this.AgentType.Length > 0 ? this.AgentType : this.Project;

        public static AgentRecord Parse(String key, String json)
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            var rec = new AgentRecord
            {
                Key = key,
                Tool = Str(r, "tool"),
                IsSubagent = Str(r, "kind") == "subagent",
                Session = Str(r, "session"),
                Agent = Str(r, "agent"),
                AgentType = Str(r, "agent_type"),
                Project = Str(r, "project"),
                Cwd = Str(r, "cwd"),
                State = ParseState(Str(r, "state")),
                Event = Str(r, "event"),
                Detail = Str(r, "detail"),
                Tty = Str(r, "tty"),
                Pid = (Int32)Num(r, "pid"),
                Progress = r.TryGetProperty("progress", out var pr) && (pr.ValueKind == JsonValueKind.Number || pr.ValueKind == JsonValueKind.String)
                    ? Math.Clamp((Int32)Num(r, "progress"), 0, 100)
                    : -1,
                Ts = Num(r, "ts"),
                Since = Num(r, "since"),
            };
            if (rec.Since == 0)
            {
                rec.Since = rec.Ts;
            }

            if (r.TryGetProperty("beats", out var beats) && beats.ValueKind == JsonValueKind.Array)
            {
                foreach (var b in beats.EnumerateArray())
                {
                    if (b.ValueKind == JsonValueKind.Number && b.TryGetInt64(out var v))
                    {
                        rec.Beats.Add(v);
                    }
                }
            }

            return rec;
        }

        public static AgentState ParseState(String s) => s switch
        {
            "needs_you" => AgentState.NeedsYou,
            "error" => AgentState.Error,
            "running" => AgentState.Running,
            "done" => AgentState.Done,
            _ => AgentState.Idle,
        };

        private static String Str(JsonElement e, String name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

        private static Int64 Num(JsonElement e, String name)
        {
            if (!e.TryGetProperty(name, out var v))
            {
                return 0;
            }

            if (v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n))
            {
                return n;
            }

            return v.ValueKind == JsonValueKind.String && Int64.TryParse(v.GetString(), out var p) ? p : 0;
        }
    }
}
