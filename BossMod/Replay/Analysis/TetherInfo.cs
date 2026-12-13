using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;

namespace BossMod.Replays.Analysis;

sealed class TetherInfo : CommonEnumInfo
{
    public readonly record struct Instance(Replay Replay, Replay.Encounter Enc, Replay.Tether Tether)
    {
        public string TimestampString() => $"{Replay.Path} @ {Enc.Time.Start:O}+{(Tether.Time.Start - Enc.Time.Start).TotalSeconds:f4}";

        public override string ToString() => $"{TimestampString()}: {ReplayUtils.ParticipantPosRotString(Tether.Source, Tether.Time.Start)} -> {ReplayUtils.ParticipantPosRotString(Tether.Target, Tether.Time.Start)}, active for {Tether.Time}s";
    }

    class BreakAnalysis
    {
        private readonly UIPlot _plot = new();
        private readonly List<(Instance inst, Vector2 startEnd)> _points = [];

        public BreakAnalysis(List<Instance> infos)
        {
            _plot.DataMin = new(float.MaxValue, float.MaxValue);
            _plot.DataMax = new(float.MinValue, float.MinValue);
            _plot.TickAdvance = new(5, 5);
            foreach (var inst in infos)
            {
                var s = (inst.Tether.Target.PosRotAt(inst.Tether.Time.Start).XZ() - inst.Tether.Source.PosRotAt(inst.Tether.Time.Start).XZ()).Length();
                var e = (inst.Tether.Target.PosRotAt(inst.Tether.Time.End).XZ() - inst.Tether.Source.PosRotAt(inst.Tether.Time.End).XZ()).Length();
                _plot.DataMin.X = Math.Min(_plot.DataMin.X, s);
                _plot.DataMin.Y = Math.Min(_plot.DataMin.Y, e);
                _plot.DataMax.X = Math.Max(_plot.DataMax.X, s);
                _plot.DataMax.Y = Math.Max(_plot.DataMax.Y, e);
                _points.Add((inst, new(s, e)));
            }
            _plot.DataMin.X -= 1;
            _plot.DataMin.Y -= 1;
            _plot.DataMax.X += 1;
            _plot.DataMax.Y += 1;
        }

        public void Draw()
        {
            _plot.Begin();
            foreach (var i in _points)
            {
                _plot.Point(i.startEnd, 0xff808080, i.inst.TimestampString);
            }

            _plot.End();
        }
    }

    private class TetherData
    {
        public readonly List<Instance> Instances = [];
        public readonly HashSet<uint> SourceOIDs = [];
        public readonly HashSet<uint> TargetOIDs = [];
        public BreakAnalysis? BreakAnalysis;
    }

    private readonly Type? _tidType;
    private readonly Dictionary<uint, TetherData> _data = [];

    public TetherInfo(List<Replay> replays, uint oid)
    {
        var moduleInfo = BossModuleRegistry.FindByOID(oid);
        _oidType = moduleInfo?.ObjectIDType;
        _tidType = moduleInfo?.TetherIDType;
        foreach (var replay in replays)
        {
            for (var i = 0; i < replay.Encounters.Count; ++i)
            {
                var enc = replay.Encounters[i];
                if (enc.OID != oid)
                {
                    continue;
                }
                foreach (var tether in replay.EncounterTethers(enc))
                {
                    var data = _data.GetOrAdd(tether.ID);
                    data.Instances.Add(new(replay, enc, tether));
                    data.SourceOIDs.Add(tether.Source.OID);
                    data.TargetOIDs.Add(tether.Target.OID);
                }
            }
        }
    }

    public void Draw(UITree tree)
    {
        UITree.NodeProperties map(KeyValuePair<uint, TetherData> kv)
        {
            var name = _tidType?.GeneratedEnumName(kv.Key);
            return new($"{kv.Key} ({name})", false, name == null ? Colors.TextColor2 : Colors.TextColor1);
        }
        foreach (var (tid, data) in tree.Nodes(_data, map))
        {
            tree.LeafNode($"Source IDs: {OIDListString(data.SourceOIDs)}");
            tree.LeafNode($"Target IDs: {OIDListString(data.TargetOIDs)}");
            tree.LeafNode($"VFX: {Service.LuminaRow<Channeling>(tid)?.File}");
            foreach (var n in tree.Node("Instances", data.Instances.Count == 0))
            {
                tree.LeafNodes(data.Instances, inst => inst.ToString());
            }
            foreach (var an in tree.Node("Break distance analysis"))
            {
                data.BreakAnalysis ??= new(data.Instances);
                data.BreakAnalysis.Draw();
            }
        }
    }

    public void DrawContextMenu()
    {
        if (ImGui.MenuItem("Generate enum for boss module"))
        {
            ImGui.SetClipboardText(EnumText("TetherID", EnumMembers(false)));
        }

        if (ImGui.MenuItem("Generate merged enum for boss module (keeps existing values)"))
        {
            ImGui.SetClipboardText(EnumText("TetherID", EnumMembers(false), _tidType, SeenValues(_data.Keys)));
        }

        if (ImGui.MenuItem("Generate missing enum values for boss module"))
        {
            ImGui.SetClipboardText(MemberLinesText(EnumMembers(true)));
        }
    }

    public List<string> MissingEnumMembers() => EnumMembers(true);

    private List<string> EnumMembers(bool missingOnly)
    {
        var used = ReservedEnumNames(_tidType);
        var members = new List<string>(_data.Count);
        foreach (var (tid, data) in _data)
        {
            if (!missingOnly || _tidType?.GeneratedEnumName(tid) == null)
            {
                members.Add(EnumMemberString(tid, data, used));
            }
        }
        return members;
    }

    private string EnumMemberString(uint tid, TetherData data, HashSet<string> used)
    {
        string generateTetherName() => Service.LuminaRow<Channeling>(tid)?.File.ToString() ?? tid.ToString();

        var name = _tidType?.GeneratedEnumName(tid) ?? UniqueEnumName($"Tether_{generateTetherName()}", used);
        return $"{name} = {tid}, // {OIDListString(data.SourceOIDs)}->{OIDListString(data.TargetOIDs)}";
    }
}
