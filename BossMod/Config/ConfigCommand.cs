namespace BossMod;

internal static class ConfigCommand
{
    public const string Usage = "cfg list [node] | get <path> | set <path> <value> [--temp] | reset <path|node> | clear-temp";

    public static bool IsVerb(string word) => word.ToLowerInvariant() is "list" or "get" or "set" or "reset" or "clear-temp";

    public static List<string> Run(ConfigRoot root, string arguments)
    {
        var parts = arguments.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var verb = parts.Length > 0 ? parts[0].ToLowerInvariant() : "";
        var rest = parts.Length > 1 ? parts[1] : "";
        return verb switch
        {
            "list" => List(root, rest),
            "get" => Get(root, rest),
            "set" => Set(root, rest),
            "reset" => Reset(root, rest),
            "clear-temp" => [$"Cleared {root.ClearTemporary(ConfigRoot.CommandOwner)} temporary values."],
            _ => [$"Usage: /bmr {Usage}"]
        };
    }

    private static List<string> List(ConfigRoot root, string nodeName)
    {
        if (nodeName.Length == 0)
        {
            var lines = new List<string>(root.States.Count);
            foreach (var state in root.States)
            {
                lines.Add($"{state.Key} ({state.Fields.Length} settings)");
            }
            return lines;
        }

        var (node, error) = ResolveNode(root, nodeName);
        if (node == null)
        {
            return error;
        }

        var result = new List<string>(node.Fields.Length);
        for (var i = 0; i < node.Fields.Length; ++i)
        {
            var setting = new ConfigSetting(node, i);
            result.Add($"{setting.Path} = {Describe(root, setting)}");
        }
        return result;
    }

    private static List<string> Get(ConfigRoot root, string path)
    {
        var (setting, error) = ResolveSetting(root, path);
        return setting is { } s ? [$"{s.Path} = {Describe(root, s)}"] : error;
    }

    private static List<string> Set(ConfigRoot root, string arguments)
    {
        var temporary = arguments.EndsWith(" --temp", StringComparison.OrdinalIgnoreCase);
        if (temporary)
        {
            arguments = arguments[..^" --temp".Length];
        }

        var parts = arguments.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            return ["Usage: /bmr cfg set <path> <value> [--temp]"];
        }

        var (found, error) = ResolveSetting(root, parts[0]);
        if (found is not { } setting)
        {
            return error;
        }

        if (!ConfigValues.TryParse(setting.Field, parts[1], out var value, out var parseError))
        {
            return [parseError];
        }

        var ok = temporary ? root.SetTemporary(ConfigRoot.CommandOwner, setting, value) : root.Set(setting, value);
        return ok ? [$"{setting.Path} = {Describe(root, setting)}"] : [$"'{parts[1]}' is not a valid value for {setting.Path}."];
    }

    private static List<string> Reset(ConfigRoot root, string name)
    {
        if (root.FindNode(name.ToLowerInvariant()) is { } node)
        {
            root.ResetNode(node);
            return [$"Reset every setting in {node.Key}."];
        }

        var (found, error) = ResolveSetting(root, name);
        if (found is not { } setting)
        {
            return error;
        }

        root.Reset(setting);
        return [$"{setting.Path} = {Describe(root, setting)}"];
    }

    private static string Describe(ConfigRoot root, ConfigSetting setting)
    {
        var value = ConfigValues.Format(setting.Field, root.GetValue(setting));
        if (value.Length > 120)
        {
            value = $"{value[..117]}...";
        }

        if (root.OverrideOwner(setting) is { } owner)
        {
            return $"{value} (temporary, set by {owner})";
        }
        return root.IsStored(setting) ? value : $"{value} (default)";
    }

    private static (ConfigNodeState? Node, List<string> Error) ResolveNode(ConfigRoot root, string name)
    {
        var matches = new List<ConfigNodeState>();
        foreach (var node in root.States)
        {
            if (node.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return (node, []);
            }
            if (node.Key.Contains(name, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(node);
            }
        }

        return matches.Count switch
        {
            1 => (matches[0], []),
            0 => (null, [$"No settings node matches '{name}'. Use /bmr cfg list to see them."]),
            _ => (null, [$"'{name}' matches several nodes: {JoinKeys(matches)}"])
        };
    }

    private static (ConfigSetting? Setting, List<string> Error) ResolveSetting(ConfigRoot root, string path)
    {
        if (root.TryFind(path, out var exact))
        {
            return (exact, []);
        }

        IReadOnlyList<ConfigNodeState> nodes = root.States;
        var key = path;
        var dot = path.LastIndexOf('.');
        if (dot > 0)
        {
            var (node, error) = ResolveNode(root, path[..dot]);
            if (node == null)
            {
                return (null, error);
            }
            nodes = [node];
            key = path[(dot + 1)..];
        }

        var exactKey = new List<ConfigSetting>();
        var partial = new List<ConfigSetting>();
        foreach (var node in nodes)
        {
            for (var i = 0; i < node.Fields.Length; ++i)
            {
                var name = node.Fields[i].Name;
                if (name.Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    exactKey.Add(new(node, i));
                }
                else if (name.Contains(key, StringComparison.OrdinalIgnoreCase))
                {
                    partial.Add(new(node, i));
                }
            }
        }

        var matches = exactKey.Count > 0 ? exactKey : partial;
        if (matches.Count == 1)
        {
            return (matches[0], []);
        }
        if (matches.Count == 0)
        {
            return (null, [$"No setting matches '{path}'."]);
        }

        var shown = Math.Min(matches.Count, 15);
        var paths = new string[shown];
        for (var i = 0; i < shown; ++i)
        {
            paths[i] = matches[i].Path;
        }
        return (null, [$"'{path}' matches several settings: {string.Join(", ", paths)}{(matches.Count > shown ? ", ..." : "")}"]);
    }

    private static string JoinKeys(List<ConfigNodeState> nodes)
    {
        var keys = new string[nodes.Count];
        for (var i = 0; i < nodes.Count; ++i)
        {
            keys[i] = nodes[i].Key;
        }
        return string.Join(", ", keys);
    }
}
