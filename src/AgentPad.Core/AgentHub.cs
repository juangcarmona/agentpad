namespace AgentPad.Core
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Owns the live state: watches the status folder, keeps the board and choreographer up to
    /// date, runs the animation clock, and tells keys when to redraw. One per plugin.
    /// </summary>
    public sealed class AgentHub : IDisposable
    {
        private readonly Object _gate = new();
        private readonly SlotStore _store;
        private readonly Board _board = new();
        private readonly Choreographer _choreographer = new();
        private readonly Boolean[] _animated = new Boolean[Board.Keys];
        private readonly String[] _signatures = new String[Board.Keys];
        private readonly Func<Double> _clock;
        private readonly IReadOnlyList<LauncherSpec> _launchers;
        private Timer _refreshTimer;
        private Timer _animTimer;
        private FileSystemWatcher _watcher;
        private Int32 _pendingRefresh;
        private Int32 _inRefresh;
        private Int32 _inAnimTick;
        private Int32 _waitingCursor;

        public AgentHub(SlotStore store = null, Func<Double> clock = null)
        {
            this._store = store ?? new SlotStore(SlotStore.DefaultDir);
            this._clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0);
            this.Settings = PadSettings.Load();
            this._launchers = this.Settings.Launchpad ? Launchpad.Resolve(this.Settings.Launchers) : null;
        }

        /// <summary>Raised when key <c>i</c> has actually changed and should be redrawn.</summary>
        public event Action<Int32> KeyChanged;

        /// <summary>Raised when the number of agents waiting on you changes.</summary>
        public event Action WaitingChanged;

        public PadSettings Settings { get; }

        public Int32 WaitingCount { get; private set; }

        public void Start()
        {
            this.Stop();
            Directory.CreateDirectory(this._store.Directory);
            lock (this._gate)
            {
                Array.Clear(this._signatures, 0, Board.Keys);
            }

            this.Refresh();
            this._refreshTimer = new Timer(_ => this.RefreshTimerTick(), null, 1000, 1000);
            var period = (Int32)Math.Round(1000.0 / Math.Clamp(this.Settings.Fps, 2, 30));
            this._animTimer = new Timer(_ => this.AnimationTick(), null, period, period);

            try
            {
                this._watcher = new FileSystemWatcher(this._store.Directory, "*.json")
                {
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite,
                    EnableRaisingEvents = true,
                };
                this._watcher.Changed += (_, _) => this.RefreshSoon();
                this._watcher.Created += (_, _) => this.RefreshSoon();
                this._watcher.Deleted += (_, _) => this.RefreshSoon();
                this._watcher.Renamed += (_, _) => this.RefreshSoon();
            }
            catch (Exception)
            {
                // The 1 s poll still keeps the pad current.
            }
        }

        public void Stop()
        {
            this._refreshTimer?.Dispose();
            this._refreshTimer = null;
            this._animTimer?.Dispose();
            this._animTimer = null;
            this._watcher?.Dispose();
            this._watcher = null;
        }

        public void Dispose() => this.Stop();

        // ── state ───────────────────────────────────────────────────────────────

        private void RefreshTimerTick()
        {
            if (Interlocked.CompareExchange(ref this._inRefresh, 1, 0) != 0)
            {
                return;
            }

            try
            {
                this.Refresh();
            }
            finally
            {
                Interlocked.Exchange(ref this._inRefresh, 0);
            }
        }

        public void Refresh()
        {
            Int32 waiting;
            var dirty = new Boolean[Board.Keys];
            lock (this._gate)
            {
                var now = this._clock();
                var records = this._store.Load();
                this._board.Update(records, (Int64)now, this._launchers);
                if (this.Settings.Shows)
                {
                    this._choreographer.Update(this._board.Tiles, now);
                }

                var showActive = this._choreographer.Current?.IsActive(now) == true;
                for (var i = 0; i < Board.Keys; i++)
                {
                    var sig = SignatureOf(this._board.Tiles[i], now, showActive);
                    if (!String.Equals(sig, this._signatures[i], StringComparison.Ordinal))
                    {
                        this._signatures[i] = sig;
                        dirty[i] = true;
                    }
                }

                waiting = records.Count(r => r.State == AgentState.NeedsYou);
            }

            if (waiting != this.WaitingCount)
            {
                this.WaitingCount = waiting;
                this.WaitingChanged?.Invoke();
            }

            for (var i = 0; i < Board.Keys; i++)
            {
                if (dirty[i])
                {
                    this.KeyChanged?.Invoke(i);
                }
            }
        }

        /// <summary>Compact display fingerprint so idle/launchpad keys don't push redundant USB frames every second.</summary>
        private static String SignatureOf(Tile tile, Double now, Boolean showActive)
        {
            if (showActive)
            {
                return "S:" + now.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            }

            switch (tile.Kind)
            {
                case TileKind.Launcher:
                    return "L:" + tile.Launcher.Id;
                case TileKind.Overflow:
                {
                    var waiting = tile.Hidden.Any(r => r.State == AgentState.NeedsYou);
                    var bucket = waiting ? (Int64)now : 0;
                    return $"O:{tile.OnLaterPage}:{tile.Hidden.Count}:{bucket}:" +
                           String.Join(",", tile.Hidden.Take(4).Select(h => (Int32)h.State));
                }

                case TileKind.Agent:
                {
                    var a = tile.Agent;
                    var inState = Math.Max(0, now - a.Since);
                    var fast = a.State == AgentState.Running || a.State == AgentState.NeedsYou || a.State == AgentState.Error
                               || (a.State == AgentState.Done && inState < 2.0);
                    var bucket = fast ? (Int64)now : (Int64)(inState / 15.0);
                    return $"A:{a.Key}:{(Int32)a.State}:{a.Tool}:{a.Title}:{a.Detail}:{a.Event}:{a.Beats.Count}:{bucket}";
                }

                default:
                    return "E";
            }
        }

        private void RefreshSoon()
        {
            // Hooks fire in bursts (one file per event); coalesce into one refresh.
            if (Interlocked.Exchange(ref this._pendingRefresh, 1) == 1)
            {
                return;
            }

            Task.Delay(80).ContinueWith(_ =>
            {
                Interlocked.Exchange(ref this._pendingRefresh, 0);
                this.Refresh();
            });
        }

        private void AnimationTick()
        {
            if (Interlocked.CompareExchange(ref this._inAnimTick, 1, 0) != 0)
            {
                return;
            }

            try
            {
                Boolean showOn;
                lock (this._gate)
                {
                    showOn = this._choreographer.Current?.IsActive(this._clock()) == true;
                }

                for (var i = 0; i < Board.Keys; i++)
                {
                    if (showOn || this._animated[i])
                    {
                        this.KeyChanged?.Invoke(i);
                    }
                }
            }
            finally
            {
                Interlocked.Exchange(ref this._inAnimTick, 0);
            }
        }

        /// <summary>Renders key <c>i</c> at the given pixel size. Thread-safe.</summary>
        public KeyFrame Render(Int32 key, Int32 width, Int32 height)
        {
            Tile tile;
            Show show;
            Double now;
            lock (this._gate)
            {
                now = this._clock();
                tile = this._board.Tiles[key];
                show = this._choreographer.Current;
            }

            var frame = KeyFace.Render(tile, width, height, now, show, key);
            this._animated[key] = frame.Animated && this.Settings.Animations;
            return frame;
        }

        // ── actions ─────────────────────────────────────────────────────────────

        /// <summary>A slot key was pressed: jump to that agent's terminal, page through overflow, or trigger a launcher.</summary>
        public void Press(Int32 key)
        {
            Tile tile;
            lock (this._gate)
            {
                tile = this._board.Tiles[key];
                if (tile.Kind == TileKind.Overflow)
                {
                    this._board.NextPage((Int64)this._clock());
                }
            }

            if (tile.Kind == TileKind.Overflow)
            {
                this.Refresh();
            }
            else if (tile.Kind == TileKind.Agent)
            {
                Focus(tile.Agent);
            }
            else if (tile.Kind == TileKind.Launcher)
            {
                var spec = tile.Launcher;
                var cwd = this.Settings.LaunchpadCwd;
                Task.Run(() => Launchpad.Launch(spec, cwd));
            }
        }

        /// <summary>Jump to the next agent waiting on you, longest wait first; each press moves on.</summary>
        public Boolean FocusNextWaiting()
        {
            List<AgentRecord> waiting;
            lock (this._gate)
            {
                waiting = this._store.Load().Where(r => r.State == AgentState.NeedsYou).OrderBy(r => r.Since).ToList();
            }

            if (waiting.Count == 0)
            {
                return false;
            }

            var pick = waiting[this._waitingCursor++ % waiting.Count];
            Focus(pick);
            return true;
        }

        /// <summary>Removes finished, stopped and idle agents off the pad (active sessions come back on their next event).</summary>
        public Int32 ClearFinished()
        {
            var n = 0;
            lock (this._gate)
            {
                foreach (var r in this._store.Load())
                {
                    if (r.State == AgentState.Done || r.State == AgentState.Idle || r.State == AgentState.Error)
                    {
                        this._store.Delete(r.Key);
                        n++;
                    }
                }
            }

            this.Refresh();
            return n;
        }

        public void PlayShow(ShowKind kind)
        {
            lock (this._gate)
            {
                this._choreographer.Play(kind, this._clock());
            }
        }

        private static void Focus(AgentRecord a)
        {
            var tty = a.Tty;
            var pid = a.Pid;
            Task.Run(() => TerminalFocus.Focus(tty, pid));
        }
    }

    /// <summary>Optional ~/.agentboard/config.json: { "fps": 10, "animations": true, "shows": true, "launchpad": true, "launchpadCwd": "~/projects" }.</summary>
    public sealed class PadSettings
    {
        public Int32 Fps { get; set; } = 10;
        public Boolean Animations { get; set; } = true;
        public Boolean Shows { get; set; } = true;
        public Boolean Launchpad { get; set; } = true;
        public String LaunchpadCwd { get; set; } = "";
        public List<String> Launchers { get; set; }

        public static PadSettings Load()
        {
            try
            {
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".agentboard", "config.json");
                if (File.Exists(path))
                {
                    return JsonSerializer.Deserialize<PadSettings>(File.ReadAllText(path),
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new PadSettings();
                }
            }
            catch (Exception)
            {
            }

            return new PadSettings();
        }
    }
}
