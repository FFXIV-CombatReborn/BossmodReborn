namespace BossMod.Replays.Analysis;

class CommonEnumInfo
{
    protected Type? _oidType;

    protected string JoinStrings(IEnumerable<string> strings)
    {
        var s = string.Join('/', strings);
        return s.Length > 0 ? s : "none";
    }

    protected static string ValidIdentifier(string name, string fallback)
    {
        if (name.Length == 0)
        {
            name = fallback;
        }
        return char.IsAsciiDigit(name[0]) ? $"_{name}" : name;
    }

    protected static HashSet<string> ReservedEnumNames(Type? enumType) => enumType != null && GeneratedEnumMetadata.IsRegistered(enumType) ? [.. enumType.GeneratedEnumNames()] : [];

    protected static string EnumText(string enumName, List<string> members, Type? mergeType = null, HashSet<ulong>? seen = null, bool hexValues = false)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"public enum {enumName} : uint");
        sb.AppendLine("{");
        for (var i = 0; i < members.Count; ++i)
        {
            sb.AppendLine($"    {members[i]}");
        }
        if (mergeType != null && seen != null && GeneratedEnumMetadata.IsRegistered(mergeType))
        {
            var metadata = GeneratedEnumMetadata.Get(mergeType);
            for (var i = 0; i < metadata.Names.Length; ++i)
            {
                var raw = metadata.RawValues[i];
                if (!seen.Contains(raw))
                {
                    sb.AppendLine(hexValues ? $"    {metadata.Names[i]} = 0x{raw:X}," : $"    {metadata.Names[i]} = {raw},");
                }
            }
        }
        sb.AppendLine("}");
        return sb.ToString();
    }

    protected static HashSet<ulong> SeenValues(IEnumerable<uint> values)
    {
        var seen = new HashSet<ulong>();
        foreach (var v in values)
        {
            seen.Add(v);
        }
        return seen;
    }

    public static string MissingLinesText(List<string> members) => MemberLinesText(members);

    protected static string MemberLinesText(List<string> members)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < members.Count; ++i)
        {
            sb.AppendLine($"    {members[i]}");
        }
        return sb.ToString();
    }

    protected static string UniqueEnumName(string name, HashSet<string> used)
    {
        var key = name;
        var i = 0;
        while (!used.Add(key))
        {
            key = $"{name}{++i}";
        }
        return key;
    }

    protected string OIDString(uint oid) => oid == 0 ? "player" : _oidType?.GeneratedEnumName(oid) ?? $"{oid:X}";

    protected string OIDListString(IEnumerable<uint> oids)
    {
        var sb = new StringBuilder();
        foreach (var oid in oids)
        {
            if (sb.Length > 0)
            {
                sb.Append('/');
            }
            sb.Append(OIDString(oid));
        }
        return sb.Length > 0 ? sb.ToString() : "none";
    }
}
