using Lumina.Excel.Sheets;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BossMod;

internal readonly record struct ReplayDuty(uint Id, uint Type, bool HighEnd, string Coverage)
{
    public bool Ultimate => Type == 28;
    public bool Field => Type is 26 or 29 or 38;
    public bool Dungeon => Type is 2 or 21 or 30;
    public bool Excluded => Field || Type == 3;
    public bool CanClear => Type != 0 && !Dungeon && !Field;
    public bool Missing => Coverage is "Missing" or "Partial";
    public bool Eligible => !Excluded && (Ultimate || HighEnd || Missing);

    private static readonly Dictionary<(uint Duty, uint Fate), string> FieldCoverage = [];
    private static readonly Dictionary<uint, string> CoverageByDuty = BuildCoverage();

    private static Dictionary<uint, string> BuildCoverage()
    {
        Dictionary<uint, string> coverage = [];
        Dictionary<uint, string> quests = [];
        foreach (var module in BossModuleRegistry.OrderedModules)
        {
            if (module.GroupType == BossModuleInfo.GroupType.Quest)
            {
                if (module.Maturity == BossModuleInfo.Maturity.WIP)
                    quests[module.GroupID] = "Partial";
                else if (module.Maturity > BossModuleInfo.Maturity.WIP)
                    quests.TryAdd(module.GroupID, "Complete");
                continue;
            }
            if (module.GroupType is BossModuleInfo.GroupType.ForayFATE or BossModuleInfo.GroupType.EurekaNM)
            {
                FieldCoverage[(module.GroupID, module.NameID)] = module.Maturity >= BossModuleInfo.Maturity.Contributed ? "Complete" : "Partial";
                continue;
            }
            if (module.GroupType is not (BossModuleInfo.GroupType.CFC or BossModuleInfo.GroupType.MaskedCarnivale)
                || module.Maturity == BossModuleInfo.Maturity.Dummy)
                continue;
            if (module.Maturity == BossModuleInfo.Maturity.WIP)
                coverage[module.GroupID] = "Partial";
            else
                coverage.TryAdd(module.GroupID, "Complete");
        }
        Dictionary<uint, string> instances = [];
        foreach (var (quest, status) in quests)
        {
            if (Service.LuminaRow<Quest>(quest) is not { } row)
                continue;
            foreach (var param in row.QuestParams)
                if (param.ScriptArg != 0 && param.ScriptInstruction.ToString().StartsWith("QUESTBATTLE", StringComparison.Ordinal))
                    instances[param.ScriptArg] = instances.TryGetValue(param.ScriptArg, out var prev) && prev == "Partial" ? prev : status;
        }
        if (Service.LuminaSheet<ContentFinderCondition>() is { } duties)
        {
            foreach (var row in duties)
            {
                if (row.ContentType.RowId != 7)
                    continue;
                if (row.ContentLinkType == 5 &&
                    Service.LuminaRow<Lumina.Excel.Sheets.QuestBattle>(row.Content.RowId) is { } battle &&
                    quests.TryGetValue(battle.Quest.RowId, out var status))
                    coverage.TryAdd(row.RowId, status);
                else if (row.ContentLinkType == 1 && instances.TryGetValue(row.Content.RowId, out status))
                    coverage.TryAdd(row.RowId, status);
            }
        }
        foreach (var (id, maturity) in ZoneModuleRegistry.RegisteredCFCs())
        {
            if (maturity != BossModuleInfo.Maturity.Dummy && Service.LuminaRow<ContentFinderCondition>(id)?.ContentType.RowId == 7)
                coverage.TryAdd(id, maturity == BossModuleInfo.Maturity.WIP ? "Partial" : "Complete");
        }
        coverage[28] = "Partial";
        return coverage;
    }

    public ReplayDuty ForFate(uint fate)
    {
        if (!Field || fate == 0 || Service.LuminaRow<Fate>(fate) is not { } row || row.Name.IsEmpty)
            return this;
        return this with { Coverage = FieldCoverage.GetValueOrDefault((Id, fate), "Missing") };
    }

    public static ReplayDuty Get(uint id)
    {
        if (id == 0 || Service.LuminaRow<ContentFinderCondition>(id) is not { } row)
            return new(id, 0, false, "Unknown");
        var type = row.ContentType.RowId;
        var coverage = type is 2 or 3 or 4 or 5 or 7 or 9 or 21 or 27 or 28 or 30 or 37 or 39 && !row.Name.IsEmpty && row.TerritoryType.RowId != 0
            ? CoverageByDuty.GetValueOrDefault(id, "Missing") : "Unknown";
        return new(id, type, row.HighEndDuty && type != 28, coverage);
    }
}

internal sealed record ReplayFault(long At, string Module, string Component, bool Crash)
{
    public static string Label(Type? type)
    {
        var name = type?.Name ?? "Module";
        var end = 0;
        while (end < name.Length && end < 100 && (char.IsAsciiLetterOrDigit(name[end]) || name[end] == '_'))
            ++end;
        return end == 0 ? "Module" : name[..end];
    }
}

internal sealed record ReplaySummary
{
    public int Schema { get; init; } = 1;
    public Guid Session { get; init; }
    public string Plugin { get; init; } = "unknown";
    public uint Duty { get; init; }
    public uint Zone { get; init; }
    public uint Fate { get; init; }
    public string Coverage { get; init; } = "Unknown";
    public bool HighEnd { get; init; }
    public bool Ultimate { get; init; }
    public long Start { get; init; }
    public long End { get; init; }
    public int Pulls { get; init; }
    public int Wipes { get; init; }
    public long PullStart { get; init; }
    public long Clear { get; init; }
    public bool Clip { get; init; }
    public bool Mixed { get; init; }
    public bool Converted { get; init; }
    public int Errors { get; init; }
    public int Crashes { get; init; }
    public ReplayFault[] Faults { get; init; } = [];
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasErrors => Errors > 0 || Crashes > 0;

    public static ReplaySummary Read(string json)
    {
        if (json.Length > 16384 || JsonSerializer.Deserialize<ReplaySummary>(json) is not { Schema: 1, Faults.Length: <= 32 } s ||
            s.Start <= 0 || s.End < s.Start || s.End > DateTime.MaxValue.Ticks || s.Errors < 0 || s.Crashes < 0 || s.Pulls < 0 || s.Wipes < 0 ||
            s.Clear != 0 && (s.Clear < s.Start || s.Clear > s.End) || s.PullStart < 0 || s.PullStart > s.Clear ||
            s.Clip && (s.Clear == 0 || s.PullStart < s.Start) || !Safe(s.Plugin) || !Safe(s.Coverage))
            throw new InvalidDataException("Invalid replay summary.");
        foreach (var fault in s.Faults)
            if (fault == null || !Safe(fault.Module) || !Safe(fault.Component) || fault.At < s.Start || fault.At > s.End)
                throw new InvalidDataException("Invalid replay diagnostic.");
        return s;

        static bool Safe(string? value) => value is { Length: > 0 and <= 100 } && Regex.IsMatch(value, @"\A[A-Za-z0-9_.]+\z");
    }

    public static ReplaySummary Analyze(Replay replay, ReplayParserLog.LogInfo info)
    {
        var duty = ReplayDuty.Get(info.CFCID);
        var start = replay.Ops[0].Timestamp.Ticks;
        var end = replay.Ops[^1].Timestamp.Ticks;
        var mixed = false;
        uint fate = 0;
        long clear = 0, wipe = 0;
        var wipes = 0;
        foreach (var op in replay.Ops)
        {
            if (duty.Field && op is ClientState.OpActiveFateChange { Value.ID: > 0 } change && !duty.ForFate(fate).Missing)
                fate = change.Value.ID;
            if (op is WorldState.OpZoneChange zone && (zone.CFCID != info.CFCID || zone.Zone != info.Zone))
                mixed = true;
            if (op is WorldState.OpDirectorUpdate update && duty.CanClear && clear == 0)
            {
                if (update.UpdateID == 0x40000005)
                {
                    wipe = update.Timestamp.Ticks;
                    ++wipes;
                }
                if (update.UpdateID == 0x40000003)
                    clear = update.Timestamp.Ticks;
            }
        }

        if (replay.Summary is { } summary && summary.Duty == duty.Id && summary.Zone == info.Zone)
            return summary with { Fate = fate, Mixed = mixed || summary.Mixed, Clear = duty.CanClear ? summary.Clear : 0, PullStart = duty.CanClear ? summary.PullStart : 0 };

        long pull = 0;
        var errors = 0;
        List<ReplayFault> faults = [];
        foreach (var enc in replay.Encounters)
        {
            if (clear > 0 && enc.Time.Start.Ticks > wipe && enc.Time.Start.Ticks < clear && enc.Time.End.Ticks >= clear - 5 * TimeSpan.TicksPerSecond)
                pull = enc.Time.Start.Ticks;
            errors += enc.Errors.Count;
            foreach (var error in enc.Errors)
            {
                if (faults.Count == 32)
                    break;
                faults.Add(new(error.Timestamp.Ticks, ReplayFault.Label(BossModuleRegistry.FindByOID(enc.OID)?.ModuleType), ReplayFault.Label(error.CompType), false));
            }
        }
        return new()
        {
            Duty = duty.Id,
            Zone = info.Zone,
            Fate = fate,
            Coverage = duty.ForFate(fate).Coverage,
            HighEnd = duty.HighEnd,
            Ultimate = duty.Ultimate,
            Start = start,
            End = end,
            Pulls = Math.Max(replay.Encounters.Count, wipes + (clear > 0 ? 1 : 0)),
            Wipes = wipes,
            PullStart = pull,
            Clear = clear,
            Mixed = mixed,
            Errors = errors,
            Faults = [.. faults]
        };
    }
}

internal sealed class AutoRecording
{
    private bool _completed, _suppressed, _enabled;
    private DateTime _stopAt;

    public void Reset()
    {
        _completed = _suppressed = false;
        _stopAt = default;
    }

    public void Suppress() => _suppressed = true;

    public void Complete(DateTime now)
    {
        if (!_completed)
        {
            _completed = true;
            _stopAt = now.AddSeconds(5);
        }
    }

    public bool ShouldRecord(ReplayDuty duty, DateTime now, bool enabled, bool combat, bool module, bool recording)
    {
        if (!enabled)
        {
            _enabled = false;
            _stopAt = default;
            return false;
        }
        if (!_enabled)
        {
            _enabled = true;
            _suppressed = false;
        }
        if (_completed)
            return recording && now < _stopAt;
        if (!duty.Field && duty.Id != 0)
            return !_suppressed;
        if (duty.Field ? combat : module)
        {
            _stopAt = default;
            return !_suppressed;
        }
        _suppressed = false;
        if (!recording)
            return false;
        if (_stopAt == default)
            _stopAt = now.AddSeconds(5);
        return now < _stopAt;
    }
}

internal sealed class RecordingSession(WorldState ws, ReplayDuty duty)
{
    public readonly ReplayDuty Duty = duty;
    private readonly uint _zone = ws.CurrentZone;
    private readonly long _start = ws.CurrentTime.Ticks;
    private readonly List<ReplayFault> _faults = [];
    private long _combat, _combatEnd, _module, _moduleEnd, _clear, _pull, _cutoff;
    private int _pulls, _errors, _crashes, _wipes;
    public bool Mixed;
    private uint _fate = duty.Field ? ws.Client.ActiveFate.ID : 0;

    public void OnFate(uint id)
    {
        if (Duty.Field && id != 0 && !Duty.ForFate(_fate).Missing)
            _fate = id;
    }

    public void Fault(BossModule module, BossComponent? component, bool crash)
    {
        if (crash)
            ++_crashes;
        else
            ++_errors;
        if (_faults.Count < 32)
            _faults.Add(new(ws.CurrentTime.Ticks, ReplayFault.Label(module.GetType()), ReplayFault.Label(component?.GetType()), crash));
    }

    public void Combat(bool active)
    {
        if (active)
        {
            _combat = ws.CurrentTime.Ticks;
            _combatEnd = 0;
            if (_module == 0 || _moduleEnd != 0)
                ++_pulls;
        }
        else
            _combatEnd = ws.CurrentTime.Ticks;
    }

    public void Module(bool active)
    {
        if (active)
        {
            _module = ws.CurrentTime.Ticks;
            _moduleEnd = 0;
            if (_combat == 0 || _combatEnd != 0)
                ++_pulls;
        }
        else
            _moduleEnd = ws.CurrentTime.Ticks;
    }

    public void Wipe()
    {
        ++_wipes;
        _cutoff = ws.CurrentTime.Ticks;
        _combat = _module = 0;
    }

    public bool Complete()
    {
        if (Mixed || !Duty.CanClear || _clear > 0)
            return false;
        _clear = ws.CurrentTime.Ticks;
        var threshold = _clear - 5 * TimeSpan.TicksPerSecond;
        _pull = _module > _cutoff && (_moduleEnd == 0 || _moduleEnd >= threshold) ? _module :
            _combat > _cutoff && (_combatEnd == 0 || _combatEnd >= threshold) ? _combat : 0;
        if (_pull <= _start || _pull >= _clear)
            _pull = 0;
        return true;
    }

    public ReplaySummary Finish() => new()
    {
        Session = Guid.NewGuid(),
        Plugin = typeof(ReplayRecorder).Assembly.GetName().Version?.ToString() ?? "unknown",
        Duty = Duty.Id,
        Zone = _zone,
        Fate = _fate,
        Coverage = Duty.ForFate(_fate).Coverage,
        HighEnd = Duty.HighEnd,
        Ultimate = Duty.Ultimate,
        Start = _start,
        End = ws.CurrentTime.Ticks,
        Pulls = Math.Max(_pulls, _wipes + (_clear > 0 ? 1 : 0)),
        Wipes = _wipes,
        PullStart = _pull,
        Clear = _clear,
        Mixed = Mixed,
        Errors = _errors,
        Crashes = _crashes,
        Faults = [.. _faults]
    };
}
