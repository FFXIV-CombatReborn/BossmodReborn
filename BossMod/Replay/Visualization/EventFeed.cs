using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;
using System.Threading;

namespace BossMod.Replays.Visualization;

sealed class EventFeed(Replay replay) : IDisposable
{
    [Flags]
    public enum Kind : ushort
    {
        None = 0,
        Cast = 1 << 0,
        Action = 1 << 1,
        Spawn = 1 << 2,
        Targetable = 1 << 3,
        Death = 1 << 4,
        Status = 1 << 5,
        Tether = 1 << 6,
        Icon = 1 << 7,
        MapEffect = 1 << 8,
        Director = 1 << 9,
        Objects = 1 << 10,
        Yell = 1 << 11,
        Model = 1 << 12,
        Zone = 1 << 13
    }

    public readonly record struct Row(DateTime Time, Kind Kind, string Key, string Detail, string Tooltip, int Count);

    private sealed class Feed(DateTime start, List<Row> rows, Dictionary<Kind, int> counts)
    {
        public readonly DateTime Start = start;
        public readonly List<Row> Rows = rows;
        public readonly Dictionary<Kind, int> Counts = counts;
    }

    private static readonly (Kind Kind, string Label, FontAwesomeIcon Icon, string Tooltip)[] _kinds =
    [
        (Kind.Cast, "Casts", FontAwesomeIcon.Bolt, "Enemy casts: cast time, target or location, rotation; cancelled and interruptible casts are marked"),
        (Kind.Action, "Actions", FontAwesomeIcon.Crosshairs, "Resolved enemy actions with how many party members they hit"),
        (Kind.Status, "Statuses", FontAwesomeIcon.Tag, "Statuses gained from enemies or the environment"),
        (Kind.Spawn, "Spawns", FontAwesomeIcon.PlusCircle, "Enemies, helpers and objects appearing"),
        (Kind.Targetable, "Targetable", FontAwesomeIcon.Bullseye, "Actors becoming targetable or untargetable"),
        (Kind.Death, "Deaths", FontAwesomeIcon.SkullCrossbones, "Players and enemies dying"),
        (Kind.Tether, "Tethers", FontAwesomeIcon.Link, "Tethers between actors"),
        (Kind.Icon, "Icons", FontAwesomeIcon.Star, "Head markers"),
        (Kind.MapEffect, "Map effects", FontAwesomeIcon.Map, "Arena changes by index and state"),
        (Kind.Director, "Director", FontAwesomeIcon.Film, "Director updates, without the frequent bookkeeping ones"),
        (Kind.Objects, "Objects", FontAwesomeIcon.Cube, "Event object animations and event states"),
        (Kind.Yell, "Yells", FontAwesomeIcon.CommentDots, "NPC yells with their text"),
        (Kind.Model, "Models", FontAwesomeIcon.Male, "Enemy model and animation state changes"),
        (Kind.Zone, "Zones", FontAwesomeIcon.Globe, "Zone changes")
    ];

    private static readonly M3Segment[] _scopeSegments =
    [
        new("This pull", FontAwesomeIcon.Flag, "Only the pull under the playhead"),
        new("Whole log", FontAwesomeIcon.File, "Everything in the log")
    ];

    private const double FoldWindow = 0.35;

    private readonly CancellationTokenSource _cancel = new();
    private readonly Dictionary<Replay.Encounter, Task<Feed>> _pulls = [];
    private Task<Feed>? _whole;
    private bool _wholeLog;
    private bool _follow = true;
    private string _search = "";
    private Kind _hidden;
    private readonly List<int> _filtered = [];
    private (Feed? Feed, string Search, Kind Hidden) _filterKey;
    private int _lastCurrent = -1;

    public void Dispose()
    {
        _cancel.Cancel();
        _cancel.Dispose();
    }

    public void Draw(DateTime now, Replay.Encounter? playheadPull, Action<DateTime> seek)
    {
        var scale = M3.Scale;
        var picked = M3Widgets.SegmentedButtons("##feed_scope", _scopeSegments, _wholeLog ? 1 : 0);
        if (picked >= 0)
        {
            _wholeLog = picked == 1;
            _lastCurrent = -1;
        }

        ImGui.SameLine(0f, M3.Space2);
        if (M3Widgets.Chip("##feed_follow", "Follow playhead", _follow, FontAwesomeIcon.Crosshairs, "Keep the row at the playhead in view"))
        {
            _follow = !_follow;
            _lastCurrent = -1;
        }

        ImGui.SameLine(0f, M3.Space2);
        M3TextField.Draw("##feed_search", "Search events", ref _search, MathF.Max(120f * scale, MathF.Min(320f * scale, ImGui.GetContentRegionAvail().X)));

        var pull = _wholeLog ? null : playheadPull;
        if (!_wholeLog && pull == null)
        {
            M3Text.Draw("The playhead is not in a pull, so the whole log is shown.", M3TextStyle.Muted);
        }

        var task = GetFeed(pull);
        if (!task.IsCompleted)
        {
            ImGui.Dummy(new(0f, M3.Space2));
            M3Widgets.LinearProgressIndeterminate(new(MathF.Min(320f * scale, ImGui.GetContentRegionAvail().X), 4f * scale));
            M3Text.Draw("Building the event list...", M3TextStyle.Muted);
            return;
        }

        if (!task.IsCompletedSuccessfully)
        {
            M3Text.Draw($"Building the event list failed: {task.Exception?.InnerException?.Message}", M3TextStyle.Muted);
            return;
        }

        var feed = task.Result;
        DrawKindChips(feed);
        UpdateFilter(feed);

        ImGui.Dummy(new(0f, M3.Space1));
        var avail = ImGui.GetContentRegionAvail();
        if (_filtered.Count == 0)
        {
            M3Widgets.EmptyState("##feed_empty", "No events match", feed.Rows.Count == 0 ? "Nothing happened in this range." : "Clear the search or turn categories back on.", FontAwesomeIcon.Filter);
            return;
        }

        using var style = M3Table.PushStyle();
        using var table = ImRaii.Table("##feed_table", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.Resizable, new(avail.X, MathF.Max(80f * scale, avail.Y)));
        if (!table)
        {
            return;
        }

        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Time", ImGuiTableColumnFlags.WidthFixed, 72f * scale);
        ImGui.TableSetupColumn("Type", ImGuiTableColumnFlags.WidthFixed, 84f * scale);
        ImGui.TableSetupColumn("Event", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableHeadersRow();

        var current = CurrentIndex(feed, now);
        var rowHeight = ImGui.GetTextLineHeight() + ImGui.GetStyle().CellPadding.Y * 2f;
        if (_follow && current != _lastCurrent && current >= 0)
        {
            ImGui.SetScrollY(MathF.Max(0f, current * rowHeight - ImGui.GetWindowHeight() * 0.4f));
        }
        _lastCurrent = current;

        var s = M3.Scheme;
        var clipper = new ImGuiListClipper();
        clipper.Begin(_filtered.Count, rowHeight);
        while (clipper.Step())
        {
            for (var i = clipper.DisplayStart; i < clipper.DisplayEnd; ++i)
            {
                var row = feed.Rows[_filtered[i]];
                ImGui.TableNextRow(ImGuiTableRowFlags.None, rowHeight);
                if (i == current)
                {
                    ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, M3.U32(s.SecondaryContainer, 0.85f));
                }

                var future = row.Time > now;
                using var dim = ImRaii.PushStyle(ImGuiStyleVar.Alpha, future ? 0.55f : 1f);
                ImGui.TableNextColumn();
                if (ImGui.Selectable($"{FormatTime(row.Time - feed.Start)}##feedrow{i}", false, ImGuiSelectableFlags.SpanAllColumns))
                {
                    seek(row.Time);
                }
                if (ImGui.IsItemHovered())
                {
                    M3Tooltip.Show($"{row.Tooltip}\n\nClick to jump here");
                }

                ImGui.TableNextColumn();
                using (ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(KindColor(row.Kind))))
                {
                    ImGui.TextUnformatted(KindLabel(row.Kind));
                }

                ImGui.TableNextColumn();
                ImGui.TextUnformatted(row.Count > 1 ? $"{row.Key}  x{row.Count}" : row.Key);
                if (row.Detail.Length > 0)
                {
                    ImGui.SameLine(0f, M3.Space2);
                    using var muted = ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(s.OnSurfaceVariant));
                    ImGui.TextUnformatted(row.Detail);
                }
            }
        }
        clipper.End();
    }

    private void DrawKindChips(Feed feed)
    {
        var flow = new M3Flow(M3.Space1);
        foreach (var (kind, label, icon, tooltip) in _kinds)
        {
            var count = feed.Counts.GetValueOrDefault(kind);
            if (count == 0)
            {
                continue;
            }
            var text = $"{label} {count}";
            flow.Next(M3Widgets.ChipWidth(text, icon));
            if (M3Widgets.Chip($"##feed_kind_{kind}", text, (_hidden & kind) == 0, icon, tooltip, KindColor(kind)))
            {
                _hidden ^= kind;
            }
        }
    }

    private void UpdateFilter(Feed feed)
    {
        var search = _search.Trim();
        if (ReferenceEquals(_filterKey.Feed, feed) && _filterKey.Search == search && _filterKey.Hidden == _hidden)
        {
            return;
        }

        _filterKey = (feed, search, _hidden);
        _filtered.Clear();
        _lastCurrent = -1;
        for (var i = 0; i < feed.Rows.Count; ++i)
        {
            var row = feed.Rows[i];
            if ((row.Kind & _hidden) != 0)
            {
                continue;
            }
            if (search.Length > 0 && !row.Key.Contains(search, StringComparison.OrdinalIgnoreCase) && !row.Detail.Contains(search, StringComparison.OrdinalIgnoreCase) && !row.Tooltip.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            _filtered.Add(i);
        }
    }

    private int CurrentIndex(Feed feed, DateTime now)
    {
        var lo = 0;
        var hi = _filtered.Count - 1;
        var result = -1;
        while (lo <= hi)
        {
            var mid = (lo + hi) >> 1;
            if (feed.Rows[_filtered[mid]].Time <= now)
            {
                result = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return result;
    }

    private Task<Feed> GetFeed(Replay.Encounter? pull)
    {
        var token = _cancel.Token;
        if (pull == null)
        {
            return _whole ??= Task.Run(() => Build(null, token), token);
        }
        if (!_pulls.TryGetValue(pull, out var task))
        {
            _pulls[pull] = task = Task.Run(() => Build(pull, token), token);
        }
        return task;
    }

    private static string FormatTime(TimeSpan span)
    {
        var sign = span < TimeSpan.Zero ? "-" : "";
        span = span.Duration();
        return $"{sign}{(int)span.TotalMinutes}:{span.Seconds:D2}.{span.Milliseconds:D3}";
    }

    private static string KindLabel(Kind kind)
    {
        foreach (var k in _kinds)
        {
            if (k.Kind == kind)
            {
                return k.Label;
            }
        }
        return kind.ToString();
    }

    public static Vector4 KindColor(Kind kind)
    {
        var s = M3.Scheme;
        return kind switch
        {
            Kind.Cast => M3Chart.SeriesColor(0),
            Kind.Action => M3Chart.SeriesColor(1),
            Kind.Status => M3Chart.SeriesColor(2),
            Kind.Spawn => M3Chart.SeriesColor(3),
            Kind.Targetable => M3Chart.SeriesColor(4),
            Kind.Death => s.Error,
            Kind.Tether => M3Chart.SeriesColor(6),
            Kind.Icon => M3Chart.SeriesColor(5),
            Kind.MapEffect => s.Tertiary,
            Kind.Director => s.Secondary,
            Kind.Yell => s.Primary,
            _ => s.OnSurfaceVariant
        };
    }

    private Feed Build(Replay.Encounter? pull, CancellationToken token)
    {
        var start = pull?.Time.Start ?? replay.Ops[0].Timestamp;
        var end = pull?.Time.End ?? replay.Ops[^1].Timestamp;
        var pullInfo = pull != null ? BossModuleRegistry.FindByOID(pull.OID) : null;
        Replay.Encounter? lastEncounter = null;
        BossModuleRegistry.Info? lastInfo = null;
        BossModuleRegistry.Info? InfoAt(DateTime t)
        {
            if (pull != null)
            {
                return pullInfo;
            }
            if (lastEncounter != null && lastEncounter.Time.Start <= t && lastEncounter.Time.End >= t)
            {
                return lastInfo;
            }
            foreach (var e in replay.Encounters)
            {
                if (e.Time.Start <= t && e.Time.End >= t)
                {
                    lastEncounter = e;
                    lastInfo = BossModuleRegistry.FindByOID(e.OID);
                    return lastInfo;
                }
            }
            return null;
        }
        var raw = new List<(Row Row, int Order)>();
        bool InRange(DateTime t) => t >= start && t <= end;
        void Add(DateTime t, Kind kind, string key, string detail, string tooltip) => raw.Add((new(t, kind, key, detail, tooltip, 1), raw.Count));
        string Name(Replay.Participant? p, DateTime t) => ParticipantName(p, t, InfoAt(t)?.ObjectIDType);
        string Short(Replay.Participant p) => $"{p.InstanceID & 0xFFFF:X4}";
        string Pos(Replay.Participant p, DateTime t)
        {
            var v = p.PosRotAt(t);
            return $"({v.X:f1}, {v.Z:f1}) {v.W.Radians().Deg:f0}°";
        }
        string Aid(ActionID id, DateTime t) => InfoAt(t)?.ActionIDType?.GeneratedEnumName(id.ID) is { } n ? $"{n} ({id.ID})" : $"{ReplayGameData.ActionName(id.ID)} ({id.ID})";

        foreach (var p in replay.Participants)
        {
            token.ThrowIfCancellationRequested();
            if (IsPlayerLike(p))
            {
                if (p.Type == ActorType.Player)
                {
                    foreach (var (t, dead) in p.DeadHistory)
                    {
                        if (dead && InRange(t))
                        {
                            Add(t, Kind.Death, $"{Name(p, t)} died", Pos(p, t), $"{Name(p, t)} [{Short(p)}] died at {Pos(p, t)}");
                        }
                    }
                }
                continue;
            }

            foreach (var c in p.Casts)
            {
                if (!InRange(c.Time.Start))
                {
                    continue;
                }
                var name = Name(p, c.Time.Start);
                var target = c.Target == p ? "self" : c.Target != null ? Name(c.Target, c.Time.Start) : $"location ({c.Location.X:f1}, {c.Location.Z:f1})";
                var cancelled = c.Time.Duration < c.ExpectedCastTime - 0.5f;
                Add(c.Time.Start, Kind.Cast, $"{name} casts {Aid(c.ID, c.Time.Start)}", $"{c.ExpectedCastTime:f1}s -> {target}, rotation {c.Rotation.Deg:f0}°{(cancelled ? $", cancelled after {c.Time.Duration:f1}s" : "")}{(c.Interruptible ? ", interruptible" : "")}  [{Short(p)}] {Pos(p, c.Time.Start)}",
                    ReplayGameData.ActionInfo(c.ID.ID) + $"\n\nCaster: {name} [{Short(p)}] at {Pos(p, c.Time.Start)}\nTarget: {target}");
            }

            if (p.Type is ActorType.Enemy or ActorType.EventObj or ActorType.Helper or ActorType.Part or ActorType.Area or ActorType.EventNpc)
            {
                foreach (var w in p.WorldExistence)
                {
                    if (InRange(w.Start) && w.Start > replay.Ops[0].Timestamp)
                    {
                        var at = w.Start.AddSeconds(0.05);
                        Add(w.Start, Kind.Spawn, $"{Name(p, at)} spawns", $"{p.Type} [{Short(p)}] at {Pos(p, at)}", $"{Name(p, at)} [{Short(p)}], {p.Type}, OID {p.OID:X}\nSpawned at {Pos(p, at)}, existed for {w}");
                    }
                }
            }

            foreach (var (t, targetable) in p.TargetableHistory)
            {
                if (InRange(t))
                {
                    Add(t, Kind.Targetable, $"{Name(p, t)} {(targetable ? "becomes targetable" : "becomes untargetable")}", $"[{Short(p)}] {Pos(p, t)}", $"{Name(p, t)} [{Short(p)}] {(targetable ? "became targetable" : "became untargetable")} at {Pos(p, t)}");
                }
            }

            foreach (var (t, dead) in p.DeadHistory)
            {
                if (dead && InRange(t) && p.Type == ActorType.Enemy)
                {
                    Add(t, Kind.Death, $"{Name(p, t)} died", $"[{Short(p)}] {Pos(p, t)}", $"{Name(p, t)} [{Short(p)}] died at {Pos(p, t)}");
                }
            }

            foreach (var (t, value) in p.EventObjectAnimation)
            {
                if (InRange(t))
                {
                    Add(t, Kind.Objects, $"{Name(p, t)} animation {value:X8}", $"[{Short(p)}] {Pos(p, t)}", $"Event object animation {value >> 16:X4} {value & 0xFFFF:X4} on {Name(p, t)} [{Short(p)}] at {Pos(p, t)}");
                }
            }

            foreach (var (t, value) in p.EventState)
            {
                if (InRange(t))
                {
                    Add(t, Kind.Objects, $"{Name(p, t)} event state {value}", $"[{Short(p)}] {Pos(p, t)}", $"Event state {value} on {Name(p, t)} [{Short(p)}] at {Pos(p, t)}");
                }
            }
        }

        token.ThrowIfCancellationRequested();
        foreach (var a in replay.Actions)
        {
            if (!InRange(a.Timestamp) || IsPlayerLike(a.Source))
            {
                continue;
            }
            var actionName = ReplayGameData.ActionName(a.ID.ID);
            if (a.Targets.Count <= 1 && actionName is "Attack" or "attack" || a.ID.Type != ActionType.Spell && a.Targets.Count <= 1)
            {
                continue;
            }

            var partyHits = 0;
            var hitNames = new StringBuilder();
            for (var i = 0; i < a.Targets.Count; ++i)
            {
                var target = a.Targets[i].Target;
                if (target.Type is ActorType.Player or ActorType.Buddy)
                {
                    ++partyHits;
                }
                if (i < 8)
                {
                    hitNames.Append(i == 0 ? "" : ", ").Append(Name(target, a.Timestamp));
                }
            }
            if (a.Targets.Count > 8)
            {
                hitNames.Append($" and {a.Targets.Count - 8} more");
            }

            var main = a.MainTarget == a.Source ? "self" : a.MainTarget != null ? Name(a.MainTarget, a.Timestamp) : $"location ({a.TargetPos.X:f1}, {a.TargetPos.Z:f1})";
            var srcName = Name(a.Source, a.Timestamp);
            Add(a.Timestamp, Kind.Action, $"{srcName} uses {Aid(a.ID, a.Timestamp)}", $"-> {main}, hit {partyHits} of the party ({a.Targets.Count} targets)  [{Short(a.Source)}] {Pos(a.Source, a.Timestamp)}",
                ReplayGameData.ActionInfo(a.ID.ID) + $"\n\nSource: {srcName} [{Short(a.Source)}] at {Pos(a.Source, a.Timestamp)}, rotation {a.Rotation.Deg:f0}°\nMain target: {main}\nHit: {(hitNames.Length > 0 ? hitNames.ToString() : "nobody")}");
        }

        foreach (var st in replay.Statuses)
        {
            if (!InRange(st.Time.Start) || st.Source != null && IsPlayerLike(st.Source) || st.Target.Type == ActorType.Pet || OpList.BoringSIDs.Contains(st.ID))
            {
                continue;
            }
            var statusName = InfoAt(st.Time.Start)?.StatusIDType?.GeneratedEnumName(st.ID) is { } sn ? $"{sn} ({st.ID})" : $"{ReplayGameData.StatusName(st.ID)} ({st.ID})";
            var onPlayer = IsPlayerLike(st.Target);
            var targetName = Name(st.Target, st.Time.Start);
            Add(st.Time.Start, Kind.Status, $"{statusName} on {(onPlayer ? "player" : targetName)}", $"{(onPlayer ? targetName + ", " : "")}{st.InitialDuration:f1}s, extra {st.StartingExtra:X}, from {Name(st.Source, st.Time.Start)}",
                ReplayGameData.StatusInfo(st.ID) + $"\n\nOn {targetName}, from {Name(st.Source, st.Time.Start)}\nInitial duration {st.InitialDuration:f1}s, lasted {st.Time}, extra {st.StartingExtra:X}");
        }

        foreach (var t in replay.Tethers)
        {
            if (!InRange(t.Time.Start) || IsPlayerLike(t.Source) && IsPlayerLike(t.Target))
            {
                continue;
            }
            var id = InfoAt(t.Time.Start)?.TetherIDType?.GeneratedEnumName(t.ID) is { } tn ? $"{tn} ({t.ID})" : $"{t.ID}";
            var src = IsPlayerLike(t.Source) ? "player" : Name(t.Source, t.Time.Start);
            var dst = IsPlayerLike(t.Target) ? "player" : Name(t.Target, t.Time.Start);
            Add(t.Time.Start, Kind.Tether, $"Tether {id} {src} -> {dst}", $"{Name(t.Source, t.Time.Start)} -> {Name(t.Target, t.Time.Start)} for {t.Time}",
                $"Tether {id}\nFrom {Name(t.Source, t.Time.Start)} at {Pos(t.Source, t.Time.Start)}\nTo {Name(t.Target, t.Time.Start)} at {Pos(t.Target, t.Time.Start)}\nLasted {t.Time}");
        }

        foreach (var icon in replay.Icons)
        {
            if (!InRange(icon.Timestamp))
            {
                continue;
            }
            var id = InfoAt(icon.Timestamp)?.IconIDType?.GeneratedEnumName(icon.ID) is { } inm ? $"{inm} ({icon.ID})" : $"{icon.ID}";
            var onPlayer = IsPlayerLike(icon.Source);
            Add(icon.Timestamp, Kind.Icon, $"Icon {id} on {(onPlayer ? "player" : Name(icon.Source, icon.Timestamp))}", Name(icon.Source, icon.Timestamp),
                $"Icon {id} on {Name(icon.Source, icon.Timestamp)} at {Pos(icon.Source, icon.Timestamp)}{(icon.Target != null && icon.Target != icon.Source ? $"\nTarget: {Name(icon.Target, icon.Timestamp)}" : "")}");
        }

        foreach (var m in replay.MapEffects)
        {
            if (InRange(m.Timestamp))
            {
                Add(m.Timestamp, Kind.MapEffect, $"Map effect {m.Index:X2} = {m.State:X8}", "", $"Map effect index {m.Index:X2} ({m.Index}) set to {m.State:X8}\nHigh word {m.State >> 16:X4}, low word {m.State & 0xFFFF:X4}");
            }
        }

        foreach (var d in replay.DirectorUpdates)
        {
            if (InRange(d.Timestamp) && (d.UpdateID & 0xFFFFFFF0) is not (0x80000000 or 0x40000000))
            {
                Add(d.Timestamp, Kind.Director, $"Director {d.UpdateID:X8}", $"{d.Param1:X} {d.Param2:X} {d.Param3:X} {d.Param4:X}", $"Director {d.DirectorID:X8} update {d.UpdateID:X8}\nParams {d.Param1:X}, {d.Param2:X}, {d.Param3:X}, {d.Param4:X}");
            }
        }

        token.ThrowIfCancellationRequested();
        foreach (var op in replay.Ops)
        {
            if (op.Timestamp < start)
            {
                continue;
            }
            if (op.Timestamp > end)
            {
                break;
            }
            switch (op)
            {
                case ActorState.OpEventNpcYell yell when replay.FindParticipant(yell.InstanceID, yell.Timestamp) is { } yp && !IsPlayerLike(yp):
                    var text = ReplayGameData.Yell(yell.Message);
                    Add(yell.Timestamp, Kind.Yell, $"{Name(yp, yell.Timestamp)}: \"{text}\"", $"yell {yell.Message}", $"{Name(yp, yell.Timestamp)} [{Short(yp)}] yells (NpcYell {yell.Message}):\n{text}");
                    break;
                case ActorState.OpModelState model when replay.FindParticipant(model.InstanceID, model.Timestamp) is { } mp && mp.Type == ActorType.Enemy:
                    Add(model.Timestamp, Kind.Model, $"{Name(mp, model.Timestamp)} model {model.Value.ModelState}/{model.Value.AnimState1}/{model.Value.AnimState2}", $"[{Short(mp)}]", $"Model state {model.Value.ModelState}, animation states {model.Value.AnimState1} and {model.Value.AnimState2} on {Name(mp, model.Timestamp)} [{Short(mp)}]");
                    break;
                case WorldState.OpZoneChange zone:
                    Add(zone.Timestamp, Kind.Zone, $"Zone {zone.Zone}, duty {zone.CFCID}", "", $"Zone changed to territory {zone.Zone}, content finder condition {zone.CFCID}");
                    break;
            }
        }

        token.ThrowIfCancellationRequested();
        raw.Sort(static (a, b) =>
        {
            var c = a.Row.Time.CompareTo(b.Row.Time);
            return c != 0 ? c : a.Order.CompareTo(b.Order);
        });

        var rows = new List<Row>(raw.Count);
        var used = new bool[raw.Count];
        var details = new List<string>();
        for (var i = 0; i < raw.Count; ++i)
        {
            if (used[i])
            {
                continue;
            }
            var first = raw[i].Row;
            details.Clear();
            var count = 0;
            for (var j = i; j < raw.Count && (raw[j].Row.Time - first.Time).TotalSeconds < FoldWindow; ++j)
            {
                if (!used[j] && raw[j].Row.Key == first.Key)
                {
                    used[j] = true;
                    ++count;
                    if (raw[j].Row.Detail.Length > 0 && details.Count < 8)
                    {
                        details.Add(raw[j].Row.Detail);
                    }
                }
            }
            var detail = count > 1 ? string.Join("  |  ", details) + (count > details.Count && details.Count > 0 ? "  | ..." : "") : first.Detail;
            rows.Add(first with { Detail = detail, Count = count });
        }

        var counts = new Dictionary<Kind, int>();
        foreach (var row in rows)
        {
            counts[row.Kind] = counts.GetValueOrDefault(row.Kind) + 1;
        }
        return new(start, rows, counts);
    }

    private static bool IsPlayerLike(Replay.Participant? p) => p != null && (p.Type is ActorType.Player or ActorType.Pet or ActorType.Chocobo or ActorType.Buddy
        || p.Type != ActorType.EventObj && p.Type != ActorType.Enemy && p.AllyHistory.Count > 0 && p.AllyHistory[0].Value);

    private static string ParticipantName(Replay.Participant? p, DateTime t, Type? oidType)
    {
        if (p == null)
        {
            return "environment";
        }
        if (p.Type == ActorType.Player)
        {
            return p.NameAt(t).name is { Length: > 0 } n ? n : $"player {p.InstanceID & 0xFFFF:X4}";
        }
        if (IsPlayerLike(p))
        {
            return $"{p.Type} {p.InstanceID & 0xFFFF:X4}";
        }
        if (oidType?.GeneratedEnumName(p.OID) is { } enumName)
        {
            return enumName;
        }
        return p.NameAt(t).name is { Length: > 0 } name ? $"{name} ({p.OID:X})" : $"{p.OID:X}";
    }
}
