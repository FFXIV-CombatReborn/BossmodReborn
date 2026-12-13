using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;

namespace BossMod.Replays.Analysis;

sealed class IconInfo : CommonEnumInfo
{
    private class IconData
    {
        public HashSet<uint> SourceOIDs = [];
        public HashSet<uint> TargetOIDs = [];
        public bool SeenTargetNonSelf;
    }

    private readonly Type? _iidType;
    private readonly Dictionary<uint, IconData> _data = [];

    public IconInfo(List<Replay> replays, uint oid)
    {
        var moduleInfo = BossModuleRegistry.FindByOID(oid);
        _oidType = moduleInfo?.ObjectIDType;
        _iidType = moduleInfo?.IconIDType;
        foreach (var replay in replays)
        {
            for (var i = 0; i < replay.Encounters.Count; ++i)
            {
                var enc = replay.Encounters[i];
                if (enc.OID != oid)
                {
                    continue;
                }
                foreach (var icon in replay.EncounterIcons(enc))
                {
                    var data = _data.GetOrAdd(icon.ID);
                    data.SourceOIDs.Add(icon.Source.OID);
                    if (icon.Target != null)
                    {
                        data.TargetOIDs.Add(icon.Target.OID);
                        data.SeenTargetNonSelf |= icon.Target != icon.Source;
                    }
                }
            }
        }
    }

    public void Draw(UITree tree)
    {
        UITree.NodeProperties map(KeyValuePair<uint, IconData> kv)
        {
            var name = _iidType?.GeneratedEnumName(kv.Key);
            return new($"{kv.Key} ({name})", false, name == null ? Colors.TextColor2 : Colors.TextColor1);
        }
        foreach (var (iid, data) in tree.Nodes(_data, map))
        {
            tree.LeafNode($"Source IDs: {OIDListString(data.SourceOIDs)}");
            tree.LeafNode($"Target IDs: {(data.TargetOIDs.Count == 0 ? "???" : data.SeenTargetNonSelf ? OIDListString(data.TargetOIDs) : "self")}");
            tree.LeafNode($"VFX: {Service.LuminaRow<Lockon>(iid)?.IconName}");
        }
    }

    public void DrawContextMenu()
    {
        if (ImGui.MenuItem("Generate enum for boss module"))
        {
            ImGui.SetClipboardText(EnumText("IconID", EnumMembers(false)));
        }

        if (ImGui.MenuItem("Generate merged enum for boss module (keeps existing values)"))
        {
            ImGui.SetClipboardText(EnumText("IconID", EnumMembers(false), _iidType, SeenValues(_data.Keys)));
        }

        if (ImGui.MenuItem("Generate missing enum values for boss module"))
        {
            ImGui.SetClipboardText(MemberLinesText(EnumMembers(true)));
        }
    }

    public List<string> MissingEnumMembers() => EnumMembers(true);

    private List<string> EnumMembers(bool missingOnly)
    {
        var used = ReservedEnumNames(_iidType);
        var members = new List<string>(_data.Count);
        foreach (var (iid, data) in _data)
        {
            if (!missingOnly || _iidType?.GeneratedEnumName(iid) == null)
            {
                members.Add(EnumMemberString(iid, data, used));
            }
        }
        return members;
    }

    private string EnumMemberString(uint iid, IconData data, HashSet<string> used)
    {
        string generateIconName() => Service.LuminaRow<Lockon>(iid)?.IconName.ToString() ?? iid.ToString();

        var name = _iidType?.GeneratedEnumName(iid) ?? UniqueEnumName($"Icon_{generateIconName()}", used);
        return $"{name} = {iid}, // {OIDListString(data.SourceOIDs)}->{(data.TargetOIDs.Count == 0 ? "???" : data.SeenTargetNonSelf ? OIDListString(data.TargetOIDs) : "self")}";
    }
}
