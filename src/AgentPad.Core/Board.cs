namespace AgentPad.Core
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public enum TileKind
    {
        Empty,
        Agent,
        Overflow,
        Launcher,
    }

    public sealed class Tile
    {
        public static readonly Tile Empty = new Tile { Kind = TileKind.Empty };

        public TileKind Kind { get; init; }
        public AgentRecord Agent { get; init; }
        public LauncherSpec Launcher { get; init; }

        /// <summary>For the overflow tile: the agents not on screen, most urgent first.</summary>
        public IReadOnlyList<AgentRecord> Hidden { get; init; } = Array.Empty<AgentRecord>();

        /// <summary>For the overflow tile: true while showing a later page (press returns to page 1).</summary>
        public Boolean OnLaterPage { get; init; }
    }

    /// <summary>
    /// Maps agents onto the 9 keys. Agents keep their key once they have one, so the pad doesn't
    /// reshuffle under your finger. With more than 9 agents, key 9 becomes an overflow key, and an
    /// agent that needs you swaps in for the least important visible one.
    /// </summary>
    public sealed class Board
    {
        public const Int32 Keys = 9;
        public static readonly TimeSpan PageTimeout = TimeSpan.FromSeconds(20);

        private readonly String[] _assigned = new String[Keys];
        private Tile[] _tiles = Enumerable.Repeat(Tile.Empty, Keys).ToArray();
        private List<AgentRecord> _hidden = new List<AgentRecord>();
        private Int32 _page;
        private Int64 _pageSetAt;

        public IReadOnlyList<Tile> Tiles => this._tiles;

        public Int32 Page => this._page;

        public static Int32 Rank(AgentRecord r) => (Int32)r.State;

        /// <summary>Most urgent first; among agents that need you, the one waiting longest first.</summary>
        public static IEnumerable<AgentRecord> ByUrgency(IEnumerable<AgentRecord> records) =>
            records.OrderBy(Rank)
                   .ThenBy(r => r.State == AgentState.NeedsYou ? r.Since : -r.Ts)
                   .ThenBy(r => r.Key, StringComparer.Ordinal);

        public static Boolean IsDormant(IReadOnlyList<AgentRecord> records, Int64 now) =>
            records.Count == 0
            || records.All(r => r.State == AgentState.Idle && now - r.Since > SlotStore.SessionDoneToIdle.TotalSeconds);

        public void Update(IReadOnlyList<AgentRecord> records, Int64 now, IReadOnlyList<LauncherSpec> launchers = null)
        {
            if (launchers != null && launchers.Count > 0 && IsDormant(records, now))
            {
                Array.Clear(this._assigned, 0, Keys);
                this._hidden = new List<AgentRecord>();
                this._page = 0;
                var launchTiles = new Tile[Keys];
                for (var i = 0; i < Keys; i++)
                {
                    launchTiles[i] = i < launchers.Count
                        ? new Tile { Kind = TileKind.Launcher, Launcher = launchers[i] }
                        : Tile.Empty;
                }

                this._tiles = launchTiles;
                return;
            }

            var byKey = records.ToDictionary(r => r.Key, r => r, StringComparer.Ordinal);
            var overflow = records.Count > Keys;
            var capacity = overflow ? Keys - 1 : Keys;

            // 1. Forget agents that are gone, and free key 9 when it becomes the overflow key.
            for (var i = 0; i < Keys; i++)
            {
                if (this._assigned[i] != null && (!byKey.ContainsKey(this._assigned[i]) || i >= capacity))
                {
                    this._assigned[i] = null;
                }
            }

            var shown = new HashSet<String>(this._assigned.Where(k => k != null), StringComparer.Ordinal);
            var pending = ByUrgency(records.Where(r => !shown.Contains(r.Key))).ToList();

            // 2. New agents fill free keys in order.
            for (var i = 0; i < capacity && pending.Count > 0; i++)
            {
                if (this._assigned[i] == null)
                {
                    this._assigned[i] = pending[0].Key;
                    pending.RemoveAt(0);
                }
            }

            // 3. A more urgent hidden agent replaces the least urgent visible one, in place.
            while (pending.Count > 0)
            {
                var candidate = pending[0];
                var victim = Enumerable.Range(0, capacity)
                    .Select(i => (i, r: byKey[this._assigned[i]]))
                    .OrderByDescending(x => Rank(x.r))
                    .ThenBy(x => x.r.Ts)
                    .First();
                if (Rank(candidate) >= Rank(victim.r))
                {
                    break;
                }

                pending.RemoveAt(0);
                pending.Add(victim.r);
                this._assigned[victim.i] = candidate.Key;
                pending = ByUrgency(pending).ToList();
            }

            this._hidden = pending;

            if (!overflow || (this._page > 0 && now - this._pageSetAt > PageTimeout.TotalSeconds))
            {
                this._page = 0;
            }

            var pageCount = 1 + ((this._hidden.Count + capacity - 1) / capacity);
            if (this._page >= pageCount)
            {
                this._page = 0;
            }

            var tiles = new Tile[Keys];
            if (this._page == 0)
            {
                for (var i = 0; i < capacity; i++)
                {
                    tiles[i] = this._assigned[i] == null ? Tile.Empty : new Tile { Kind = TileKind.Agent, Agent = byKey[this._assigned[i]] };
                }
            }
            else
            {
                var slice = this._hidden.Skip((this._page - 1) * capacity).Take(capacity).ToList();
                for (var i = 0; i < capacity; i++)
                {
                    tiles[i] = i < slice.Count ? new Tile { Kind = TileKind.Agent, Agent = slice[i] } : Tile.Empty;
                }
            }

            if (overflow)
            {
                tiles[Keys - 1] = new Tile { Kind = TileKind.Overflow, Hidden = this._hidden, OnLaterPage = this._page > 0 };
            }

            this._tiles = tiles;
        }

        /// <summary>Overflow key pressed: show the next page of hidden agents (wraps back to page 1).</summary>
        public void NextPage(Int64 now)
        {
            this._page++;
            this._pageSetAt = now;
        }
    }
}
