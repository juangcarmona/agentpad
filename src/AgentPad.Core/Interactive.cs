namespace AgentPad.Core
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;

    public sealed record PromptOption(String Label, String Detail, Boolean Recommended);

    /// <summary>
    /// An interactive multiple-choice question posted by an agent (via MCP <c>agentpad_ask</c> or
    /// CLI <c>agentpad ask</c>) into <c>~/.agentboard/questions/&lt;id&gt;.json</c>.
    /// </summary>
    public sealed class QuestionPrompt
    {
        public const Int32 MaxOptions = 7; // Key 1 = question card, Keys 2..8 = options A..G, Key 9 = reply in terminal

        public String Id { get; init; } = "";
        public String Session { get; init; } = "";
        public String Tool { get; init; } = "agent";
        public String Project { get; init; } = "";
        public String Question { get; init; } = "";
        public List<PromptOption> Options { get; init; } = new List<PromptOption>();
        public String Tty { get; init; } = "";
        public Int32 Pid { get; init; }
        public Int64 Ts { get; init; }
        public Int64 Expires { get; init; }

        public Int32 RecommendedIndex
        {
            get
            {
                var idx = this.Options.FindIndex(o => o.Recommended);
                return idx >= 0 ? idx : 0;
            }
        }

        public static QuestionPrompt Parse(String id, String json)
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            var ts = Num(r, "ts");
            if (ts <= 0)
            {
                ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            }

            var exp = Num(r, "expires");
            if (exp <= 0)
            {
                exp = ts + 300;
            }

            var recIndex = r.TryGetProperty("recommended", out var recProp) && recProp.ValueKind == JsonValueKind.Number && recProp.TryGetInt32(out var ri) ? ri : -1;
            var recText = r.TryGetProperty("recommended", out var recStr) && recStr.ValueKind == JsonValueKind.String ? recStr.GetString() ?? "" : "";

            var opts = new List<PromptOption>();
            if (r.TryGetProperty("options", out var arr) && arr.ValueKind == JsonValueKind.Array)
            {
                var idx = 0;
                foreach (var el in arr.EnumerateArray())
                {
                    if (opts.Count >= MaxOptions)
                    {
                        break;
                    }

                    if (el.ValueKind == JsonValueKind.String)
                    {
                        var raw = (el.GetString() ?? "").Trim();
                        var isRec = idx == recIndex || (!String.IsNullOrEmpty(recText) && raw.Equals(recText, StringComparison.OrdinalIgnoreCase));
                        raw = StripRecommendedPrefix(raw, ref isRec);
                        if (raw.Length > 0)
                        {
                            opts.Add(new PromptOption(raw, "", isRec));
                        }
                    }
                    else if (el.ValueKind == JsonValueKind.Object)
                    {
                        var label = Str(el, "label");
                        if (String.IsNullOrEmpty(label))
                        {
                            label = Str(el, "title");
                        }

                        var detail = Str(el, "detail");
                        var isRec = (el.TryGetProperty("recommended", out var b) && b.ValueKind == JsonValueKind.True) || idx == recIndex;
                        label = StripRecommendedPrefix(label, ref isRec);
                        if (label.Length > 0)
                        {
                            opts.Add(new PromptOption(label, detail, isRec));
                        }
                    }

                    idx++;
                }
            }

            if (opts.Count == 0)
            {
                return null;
            }

            return new QuestionPrompt
            {
                Id = Str(r, "id").Length > 0 ? SanitizeKey(Str(r, "id")) : SanitizeKey(id),
                Session = Str(r, "session"),
                Tool = Str(r, "tool").Length > 0 ? Str(r, "tool") : "agent",
                Project = Str(r, "project").Length > 0 ? Str(r, "project") : "question",
                Question = Str(r, "question"),
                Options = opts,
                Tty = Str(r, "tty"),
                Pid = (Int32)Num(r, "pid"),
                Ts = ts,
                Expires = exp,
            };
        }

        private static String StripRecommendedPrefix(String s, ref Boolean isRec)
        {
            const String Prefix = "(Recommended)";
            if (s.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                isRec = true;
                return s.Substring(Prefix.Length).Trim();
            }

            if (s.EndsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                isRec = true;
                return s.Substring(0, s.Length - Prefix.Length).Trim();
            }

            return s;
        }

        internal static String SanitizeKey(String s)
        {
            var chars = (s ?? "").Select(ch => (Char.IsLetterOrDigit(ch) || ch == '_' || ch == '.' || ch == '-') ? ch : '_').ToArray();
            return new String(chars);
        }

        private static String Str(JsonElement e, String name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? "").Trim() : "";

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

    /// <summary>Watches <c>~/.agentboard/questions</c> and writes answers to <c>~/.agentboard/answers</c>.</summary>
    public sealed class PromptStore
    {
        private readonly String _questionsDir;
        private readonly String _answersDir;
        private readonly Func<Int64> _now;
        private readonly Func<Int32, Boolean> _isAlive;

        public PromptStore(String rootDir = null, Func<Int64> now = null, Func<Int32, Boolean> isAlive = null)
        {
            var root = rootDir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".agentboard");
            this._questionsDir = Path.Combine(root, "questions");
            this._answersDir = Path.Combine(root, "answers");
            this._now = now ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            this._isAlive = isAlive ?? SlotStore.IsProcessAlive;
        }

        public String QuestionsDir => this._questionsDir;
        public String AnswersDir => this._answersDir;

        public List<QuestionPrompt> Load()
        {
            var list = new List<QuestionPrompt>();
            if (!Directory.Exists(this._questionsDir))
            {
                return list;
            }

            var now = this._now();
            foreach (var path in Directory.EnumerateFiles(this._questionsDir, "*.json").Take(64))
            {
                try
                {
                    var info = new FileInfo(path);
                    if (info.Length <= 0 || info.Length > SlotStore.MaxSlotFileBytes)
                    {
                        continue;
                    }

                    var id = Path.GetFileNameWithoutExtension(path);
                    var q = QuestionPrompt.Parse(id, File.ReadAllText(path));
                    if (q == null || now > q.Expires || (q.Pid > 0 && !this._isAlive(q.Pid)))
                    {
                        TryDelete(path);
                        continue;
                    }

                    list.Add(q);
                }
                catch (Exception)
                {
                }
            }

            return list.OrderBy(q => q.Ts).ThenBy(q => q.Id, StringComparer.Ordinal).ToList();
        }

        public void Answer(QuestionPrompt q, Int32 optionIndex, String via = "keypad")
        {
            if (q == null)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(this._answersDir);
                var now = this._now();
                var cancelled = optionIndex < 0 || optionIndex >= q.Options.Count;
                var opt = cancelled ? null : q.Options[optionIndex];
                var payload = JsonSerializer.Serialize(new
                {
                    id = q.Id,
                    session = q.Session,
                    selected_index = cancelled ? -1 : optionIndex,
                    selected_option = opt?.Label ?? "",
                    recommended = opt?.Recommended ?? false,
                    cancelled,
                    reason = cancelled ? "terminal" : "",
                    via,
                    ts = now,
                });

                var safeId = QuestionPrompt.SanitizeKey(q.Id);
                var tmp = Path.Combine(this._answersDir, ".tmp." + Guid.NewGuid().ToString("N"));
                var dest = Path.Combine(this._answersDir, safeId + ".json");
                File.WriteAllText(tmp, payload);
                File.Move(tmp, dest, overwrite: true);
                TryDelete(Path.Combine(this._questionsDir, safeId + ".json"));
            }
            catch (Exception)
            {
            }
        }

        private static void TryDelete(String path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception)
            {
            }
        }
    }

    /// <summary>
    /// Physical agent steering settings controlled via the MX Creative Dialpad (or <c>agentpad mode</c>),
    /// persisted in <c>~/.agentboard/mode.json</c> for agents to read via MCP or hooks.
    /// </summary>
    public sealed class SteeringState
    {
        public static readonly String[] Modes = { "plan", "careful", "standard", "autopilot" };
        public static readonly String[] Efforts = { "fast", "balanced", "deep", "max" };

        public String Mode { get; set; } = "standard";
        public String Effort { get; set; } = "balanced";
        public Int64 Ts { get; set; }
    }

    public sealed class SteeringStore
    {
        private readonly String _path;
        private readonly Object _gate = new();

        public SteeringStore(String rootDir = null)
        {
            var root = rootDir ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".agentboard");
            this._path = Path.Combine(root, "mode.json");
        }

        public SteeringState Load()
        {
            lock (this._gate)
            {
                try
                {
                    if (File.Exists(this._path))
                    {
                        var st = JsonSerializer.Deserialize<SteeringState>(File.ReadAllText(this._path),
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        if (st != null)
                        {
                            st.Mode = Normalize(st.Mode, SteeringState.Modes, "standard");
                            st.Effort = Normalize(st.Effort, SteeringState.Efforts, "balanced");
                            return st;
                        }
                    }
                }
                catch (Exception)
                {
                }

                return new SteeringState();
            }
        }

        public SteeringState StepMode(Int32 delta)
        {
            lock (this._gate)
            {
                var st = this.Load();
                st.Mode = Step(st.Mode, SteeringState.Modes, delta, wrap: true);
                st.Ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                this.SaveUnlocked(st);
                return st;
            }
        }

        public SteeringState StepEffort(Int32 delta)
        {
            lock (this._gate)
            {
                var st = this.Load();
                st.Effort = Step(st.Effort, SteeringState.Efforts, delta, wrap: false);
                st.Ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                this.SaveUnlocked(st);
                return st;
            }
        }

        private void SaveUnlocked(SteeringState st)
        {
            try
            {
                var dir = Path.GetDirectoryName(this._path);
                Directory.CreateDirectory(dir);
                var tmp = Path.Combine(dir, ".tmp.mode." + Guid.NewGuid().ToString("N"));
                var json = JsonSerializer.Serialize(new { mode = st.Mode, effort = st.Effort, ts = st.Ts });
                File.WriteAllText(tmp, json);
                File.Move(tmp, this._path, overwrite: true);
            }
            catch (Exception)
            {
            }
        }

        private static String Normalize(String val, String[] allowed, String fallback)
        {
            var m = allowed.FirstOrDefault(x => x.Equals(val ?? "", StringComparison.OrdinalIgnoreCase));
            return m ?? fallback;
        }

        private static String Step(String current, String[] list, Int32 delta, Boolean wrap)
        {
            var idx = Array.FindIndex(list, x => x.Equals(current, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
            {
                idx = 0;
            }

            var next = idx + delta;
            if (wrap)
            {
                next = ((next % list.Length) + list.Length) % list.Length;
            }
            else
            {
                next = Math.Clamp(next, 0, list.Length - 1);
            }

            return list[next];
        }
    }
}
