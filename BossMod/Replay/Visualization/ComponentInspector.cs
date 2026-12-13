using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;
using System.Reflection;

namespace BossMod.Replays.Visualization;

static class ComponentInspector
{
    private const int MaxDepth = 4;
    private const int MaxItems = 64;
    private static readonly Dictionary<Type, FieldInfo[]> _fields = [];
    private static readonly Dictionary<Type, PropertyInfo?> _countProperties = [];

    public static int Summarize(BossComponent c, int slot, Actor actor, DateTime now, List<string> list)
    {
        string In(DateTime t) => t == default ? "no time" : $"in {(t - now).TotalSeconds:f2}s";
        var active = -1;
        try
        {
            switch (c)
            {
                case Components.GenericAOEs g:
                    var aoes = g.ActiveAOEs(slot, actor);
                    active = aoes.Length;
                    foreach (var aoe in aoes)
                    {
                        list.Add($"AOE {aoe.Shape} at {aoe.Origin}, rotation {aoe.Rotation}, {In(aoe.Activation)}{(aoe.Risky ? "" : ", not risky")}{(aoe.Check(actor.Position) ? ", covers the POV player" : "")}");
                    }
                    break;
                case Components.GenericStackSpread ss:
                    active = ss.Stacks.Count + ss.Spreads.Count;
                    foreach (var s in ss.Stacks)
                    {
                        list.Add($"Stack on {s.Target.Name} [{s.Target.InstanceID & 0xFFFF:X4}], radius {s.Radius}, {s.MinSize}-{(s.MaxSize == int.MaxValue ? "any" : s.MaxSize.ToString())} players, {In(s.Activation)}");
                    }
                    foreach (var s in ss.Spreads)
                    {
                        list.Add($"Spread on {s.Target.Name} [{s.Target.InstanceID & 0xFFFF:X4}], radius {s.Radius}, {In(s.Activation)}");
                    }
                    break;
                case Components.GenericBaitAway ba:
                    active = ba.CurrentBaits.Count;
                    foreach (var b in ba.CurrentBaits)
                    {
                        list.Add($"Bait {b.Shape} from {b.Source.OID:X} [{b.Source.InstanceID & 0xFFFF:X4}] to {b.Target.Name}, rotation {b.Rotation}, {In(b.Activation)}");
                    }
                    break;
                case Components.GenericGaze gz:
                    var eyes = gz.ActiveEyes(slot, actor);
                    active = eyes.Length;
                    foreach (var e in eyes)
                    {
                        list.Add($"{(e.Inverted ? "Inverted gaze" : "Gaze")} at {e.Position}, {In(e.Activation)}");
                    }
                    break;
                case Components.ThinIce:
                    list.Add("Thin ice: knockbacks are simulated in game only");
                    break;
                case Components.GenericKnockback kb:
                    var knockbacks = kb.ActiveKnockbacks(slot, actor);
                    active = knockbacks.Length;
                    foreach (var k in knockbacks)
                    {
                        list.Add($"Knockback {k.Kind} from {k.Origin}, distance {k.Distance}, direction {k.Direction}, {In(k.Activation)}");
                    }
                    break;
                case Components.GenericTowers tw:
                    active = tw.Towers.Count;
                    foreach (var t in tw.Towers)
                    {
                        list.Add($"Tower {Inline(t, now)}");
                    }
                    break;
            }

            if (c is Components.CastCounter cc)
            {
                list.Add($"Counts {ActionName(c, cc.WatchedAction)}: {cc.NumCasts} so far");
            }
            else if (c is Components.CastCounterMulti cm)
            {
                var names = new List<string>(cm.WatchedActions.Length);
                foreach (var aid in cm.WatchedActions)
                {
                    names.Add(ActionName(c, aid));
                }
                list.Add($"Counts {string.Join(", ", names)}: {cm.NumCasts} so far");
            }
        }
        catch (Exception ex)
        {
            list.Add($"Could not read the component: {ex.GetType().Name}: {ex.Message}");
            active = -1;
        }
        return active;
    }

    public static void DrawFields(string id, object target, DateTime now)
    {
        using var idScope = ImRaii.PushId(id);
        DrawMembers(target, now, 0);
    }

    private static string Inline(object value, DateTime now)
    {
        var fields = FieldsOf(value.GetType());
        var parts = new List<string>(fields.Length);
        foreach (var f in fields)
        {
            var v = f.GetValue(value);
            if (v == null || IsSimple(v.GetType()))
            {
                parts.Add($"{CleanName(f.Name)}={Format(v, now)}");
            }
        }
        return string.Join(", ", parts);
    }

    private static string ActionName(BossComponent c, uint aid)
    {
        var aidType = BossModuleRegistry.FindByType(c.Module.GetType())?.ActionIDType;
        return aidType?.GeneratedEnumName(aid) ?? $"{ReplayGameData.ActionName(aid)} ({aid})";
    }

    private static void DrawMembers(object target, DateTime now, int depth)
    {
        var fields = FieldsOf(target.GetType());
        for (var i = 0; i < fields.Length; ++i)
        {
            var field = fields[i];
            object? value;
            try
            {
                value = field.GetValue(target);
            }
            catch (Exception ex)
            {
                value = $"<{ex.GetType().Name}>";
            }
            DrawValue($"f{i}", CleanName(field.Name), field.FieldType, value, now, depth);
        }
    }

    private static void DrawValue(string id, string name, Type declared, object? value, DateTime now, int depth)
    {
        if (value == null)
        {
            Leaf(id, name, "null", declared);
            return;
        }

        var type = value.GetType();
        if (IsSimple(type) || depth >= MaxDepth || IsOpaque(value))
        {
            Leaf(id, name, Format(value, now), type);
            return;
        }

        if (value is IEnumerable enumerable and not string)
        {
            var count = CountOf(value);
            using var node = M3Tree.Node($"##{id}", $"{name}", icon: FontAwesomeIcon.List, trailing: count >= 0 ? $"{count} items" : null, tooltip: "");
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
            {
                M3Tooltip.Show(TypeName(type));
            }
            if (!node.Open)
            {
                return;
            }
            var index = 0;
            var more = 0;
            foreach (var item in enumerable)
            {
                if (index >= MaxItems)
                {
                    if (count >= 0)
                    {
                        more = count - MaxItems;
                        break;
                    }
                    ++more;
                    continue;
                }
                DrawValue($"{id}_{index}", $"[{index}]", typeof(object), item, now, depth + 1);
                ++index;
            }
            if (more > 0)
            {
                M3Text.Draw($"... {more} more", M3TextStyle.Muted);
            }
            if (index == 0)
            {
                M3Text.Draw("empty", M3TextStyle.Muted);
            }
            return;
        }

        using (var node = M3Tree.Node($"##{id}", name, icon: type.IsValueType ? FontAwesomeIcon.Cube : FontAwesomeIcon.Box, trailing: TypeName(type), tooltip: ""))
        {
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
            {
                M3Tooltip.Show(Format(value, now));
            }
            if (node.Open)
            {
                DrawMembers(value, now, depth + 1);
            }
        }
    }

    private static void Leaf(string id, string name, string text, Type type)
    {
        using var node = M3Tree.Node($"##{id}", $"{name} = {text}", leaf: true, tooltip: "");
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
        {
            M3Tooltip.Show($"{name} ({TypeName(type)})\n{text}");
        }
    }

    private static int CountOf(object value)
    {
        if (value is ICollection collection)
        {
            return collection.Count;
        }

        var type = value.GetType();
        if (!_countProperties.TryGetValue(type, out var property))
        {
            property = type.GetProperty("Count", BindingFlags.Instance | BindingFlags.Public);
            if (property != null && (property.PropertyType != typeof(int) || property.GetIndexParameters().Length != 0))
            {
                property = null;
            }
            _countProperties[type] = property;
        }

        try
        {
            return property?.GetValue(value) is int count ? count : -1;
        }
        catch
        {
            return -1;
        }
    }

    private static bool IsSimple(Type type) => type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime) || type == typeof(TimeSpan)
        || type == typeof(WPos) || type == typeof(WDir) || type == typeof(Angle) || type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4)
        || type == typeof(ActionID) || type == typeof(BitMask) || type == typeof(Actor) || typeof(AOEShape).IsAssignableFrom(type) || typeof(Delegate).IsAssignableFrom(type);

    private static bool IsOpaque(object value) => value is BossModule or WorldState or BossComponent or Type or ArenaBounds;

    private static string Format(object? value, DateTime now) => value switch
    {
        null => "null",
        DateTime t => t == default ? "default" : $"{(t - now).TotalSeconds:+0.00;-0.00;0.00}s from now",
        float f => f.ToString("0.###"),
        double d => d.ToString("0.###"),
        Actor a => $"{a} [{a.InstanceID & 0xFFFF:X4}] at {a.Position}{(a.IsDead ? ", dead" : "")}",
        BossModule m => m.GetType().Name,
        BossComponent c => c.GetType().Name,
        ArenaBounds b => $"{b.GetType().Name} R={b.Radius:f2}",
        Delegate del => $"delegate {del.Method.Name}",
        _ => value.ToString() ?? ""
    };

    private static FieldInfo[] FieldsOf(Type type)
    {
        if (_fields.TryGetValue(type, out var cached))
        {
            return cached;
        }

        var list = new List<FieldInfo>();
        for (var t = type; t != null && t != typeof(object) && t != typeof(BossComponent) && t != typeof(ValueType); t = t.BaseType)
        {
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                list.Add(f);
            }
        }
        return _fields[type] = [.. list];
    }

    private static string CleanName(string name)
    {
        if (name.Length > 0 && name[0] == '<')
        {
            var end = name.IndexOf('>', StringComparison.Ordinal);
            if (end > 1)
            {
                return name[1..end];
            }
        }
        return name;
    }

    private static string TypeName(Type type)
    {
        if (!type.IsGenericType)
        {
            return type.Name;
        }
        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        var args = type.GetGenericArguments();
        var parts = new string[args.Length];
        for (var i = 0; i < args.Length; ++i)
        {
            parts[i] = TypeName(args[i]);
        }
        return $"{(tick > 0 ? name[..tick] : name)}<{string.Join(", ", parts)}>";
    }
}
