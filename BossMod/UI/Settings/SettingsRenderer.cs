using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

internal static class SettingsRenderer
{
    public sealed class FieldView(ConfigFieldMetadata meta, SettingsLayout.Field? layout, string label)
    {
        public readonly ConfigFieldMetadata Meta = meta;
        public readonly PropertyDisplayAttribute Display = meta.Display!;
        public readonly string Label = label;
        public readonly string Tooltip = meta.Display!.Tooltip;
        public readonly string? Depends = meta.Display!.Depends;
        public readonly string? Format = meta.Display!.Format;
        public readonly string[]? Options = meta.Combo?.Values;
        public readonly M3ColorChoice[]? Choices = layout?.Choices;
        public readonly float Step = meta.Display!.Step;
        public readonly float Factor = meta.Display!.Factor;
        public readonly (float Min, float Max, bool Logarithmic)? Slider = meta.Slider is { } slider ? (slider.Min, slider.Max, slider.Logarithmic) : null;
        public readonly string ResetId = $"##reset{meta.Name}";
        public readonly string OverrideId = $"##override{meta.Name}";
        public string Section = "";
        public string? ResetTooltip;
        public (string Owner, string Text) OverrideNote;
        public (string Source, string Owner, string Text) OverrideText;
        public (string Source, string Text) DisabledText;
    }

    public sealed class NodeView
    {
        public sealed class Group(string? label, FontAwesomeIcon icon)
        {
            public readonly string? Label = label;
            public readonly FontAwesomeIcon Icon = icon;
            public readonly List<int> Roots = [];
        }

        public required ConfigTypeMetadata Metadata;
        public required SettingsLayout.Node? Layout;
        public required FieldView[] Fields;
        public required Dictionary<string, FieldView> FieldsByName;
        public required List<Group> Groups;
        public required List<int>[] Children;
        public required bool HasCustom;
    }

    private static readonly Dictionary<Type, NodeView> _views = [];
    private static readonly Dictionary<Type, PropertyRenderer> _propertyRenderers = [];
    private static readonly Dictionary<Type, string[]> _enumLabels = [];
    private static readonly Dictionary<uint, bool> _expandedGroups = [];
    private static Dictionary<Type, ConfigNode>? _defaults;

    private static float Scale => M3.Scale;
    private static float GutterSize => 22f * M3.Scale;

    private static void DrawNodeCustom(ConfigNode node, UITree tree, WorldState ws) => node.DrawCustom(tree, ws);

    private static void DrawCustom(ConfigNode node, NodeView view, UITree tree, WorldState ws)
    {
        if (view.Layout?.Custom is { } custom)
        {
            custom(node, tree, ws);
        }
        else
        {
            DrawNodeCustom(node, tree, ws);
        }
    }

    public static void DrawNode(ConfigNode node, ConfigRoot root, UITree tree, WorldState ws, ISet<string>? fields = null)
    {
        var type = node.GetType();
        using var id = ImRaii.PushId(type.FullName ?? type.Name);
        var view = View(type);

        foreach (var group in view.Groups)
        {
            if (!AnyVisible(view, group.Roots, fields))
            {
                continue;
            }

            if (group.Label is { Length: > 0 } label)
            {
                M3Widgets.SectionLabel(Loc.T(label));
            }

            if (fields == null)
            {
                view.Layout?.SectionLead?.Invoke(node, group.Label ?? "", tree, ws);
            }
            DrawFields(node, root, tree, ws, view, group.Roots, fields);
            if (fields == null)
            {
                view.Layout?.SectionExtras?.Invoke(node, group.Label ?? "", tree, ws);
            }
        }

        if (fields == null && view.HasCustom)
        {
            DrawCustom(node, view, tree, ws);
        }
    }

    public static void DrawNodeCards(ConfigNode node, ConfigRoot root, UITree tree, WorldState ws, string? title, FontAwesomeIcon icon = FontAwesomeIcon.None, int accentOffset = 0)
    {
        var type = node.GetType();
        var typeName = type.FullName ?? type.Name;
        using var id = ImRaii.PushId(typeName);
        var view = View(type);

        var last = -1;
        for (var i = 0; i < view.Groups.Count; ++i)
        {
            if (AnyVisible(view, view.Groups[i].Roots, null))
            {
                last = i;
            }
        }

        if (last < 0)
        {
            if (view.HasCustom)
            {
                DrawCustom(node, view, tree, ws);
            }
            return;
        }

        title ??= last > 0 ? Loc.T("General") : null;
        var shown = 0;
        for (var i = 0; i <= last; ++i)
        {
            var group = view.Groups[i];
            if (!AnyVisible(view, group.Roots, null))
            {
                continue;
            }

            var named = group.Label is { Length: > 0 };
            var cardTitle = named ? Loc.T(group.Label!) : shown == 0 ? title : null;
            var cardIcon = named ? group.Icon : shown == 0 ? icon : FontAwesomeIcon.None;
            using (M3Card.Begin($"{typeName}#{i}", cardTitle, cardIcon, M3.AccentFor(shown + accentOffset)))
            {
                view.Layout?.SectionLead?.Invoke(node, group.Label ?? "", tree, ws);
                DrawFields(node, root, tree, ws, view, group.Roots, null);
                view.Layout?.SectionExtras?.Invoke(node, group.Label ?? "", tree, ws);
                if (i == last && view.HasCustom)
                {
                    DrawCustom(node, view, tree, ws);
                }
            }
            ++shown;
        }
    }

    public static bool NodeHasSettings(ConfigNode node)
    {
        var view = View(node.GetType());
        return view.HasCustom || view.Fields.Length > 0;
    }

    public static NodeView View(Type type)
    {
        if (_views.TryGetValue(type, out var cached))
        {
            return cached;
        }

        var metadata = GeneratedConfigMetadata.Get(type);
        var layout = SettingsLayout.For(type);
        var display = metadata.DisplayFields;
        var len = display.Length;

        var fields = new FieldView[len];
        var indexByName = new Dictionary<string, int>(len, StringComparer.Ordinal);
        for (var i = 0; i < len; ++i)
        {
            var meta = display[i];
            var fieldLayout = layout?.Fields.GetValueOrDefault(meta.Name);
            fields[i] = new(meta, fieldLayout, meta.Display!.Label);
            indexByName[meta.Name] = i;
        }

        var parents = new int[len];
        for (var i = 0; i < len; ++i)
        {
            parents[i] = fields[i].Depends is { Length: > 0 } depends && indexByName.TryGetValue(depends, out var p) && p != i ? p : -1;
        }

        for (var i = 0; i < len; ++i)
        {
            var steps = 0;
            for (var p = parents[i]; p >= 0 && steps <= len; p = parents[p])
            {
                ++steps;
            }
            if (steps > len)
            {
                parents[i] = -1;
            }
        }

        var children = new List<int>[len];
        for (var i = 0; i < len; ++i)
        {
            children[i] = [];
        }
        for (var i = 0; i < len; ++i)
        {
            if (parents[i] >= 0)
            {
                children[parents[i]].Add(i);
            }
        }

        var groups = new List<NodeView.Group> { new(null, FontAwesomeIcon.None) };
        for (var i = 0; i < len; ++i)
        {
            if (display[i].SectionStart is { } section)
            {
                if (groups[^1].Roots.Count == 0 && groups[^1].Label == null)
                {
                    groups[^1] = new(section.Label, section.Icon);
                }
                else
                {
                    groups.Add(new(section.Label, section.Icon));
                }
            }

            if (parents[i] < 0)
            {
                groups[^1].Roots.Add(i);
            }
        }

        foreach (var group in groups)
        {
            foreach (var root in group.Roots)
            {
                SetSection(fields, children, root, group.Label ?? "");
            }
        }

        var hasCustom = layout?.Custom is { } custom
            ? custom != SettingsLayout.NoCustom
            : type.GetMethod(nameof(ConfigNode.DrawCustom))?.DeclaringType != typeof(ConfigNode);

        var fieldsByName = new Dictionary<string, FieldView>(fields.Length);
        for (var i = 0; i < fields.Length; ++i)
        {
            fieldsByName.Add(fields[i].Meta.Name, fields[i]);
        }

        return _views[type] = new()
        {
            Metadata = metadata,
            Layout = layout,
            Fields = fields,
            FieldsByName = fieldsByName,
            Groups = groups,
            Children = children,
            HasCustom = hasCustom,
        };
    }

    private static void SetSection(FieldView[] fields, List<int>[] children, int index, string section)
    {
        fields[index].Section = section;
        foreach (var child in children[index])
        {
            SetSection(fields, children, child, section);
        }
    }

    private static bool AnyVisible(NodeView view, List<int> indices, ISet<string>? fields)
    {
        foreach (var i in indices)
        {
            if (fields?.Contains(view.Fields[i].Meta.Name) != false || AnyVisible(view, view.Children[i], fields))
            {
                return true;
            }
        }
        return false;
    }

    private static void DrawFields(ConfigNode node, ConfigRoot root, UITree tree, WorldState ws, NodeView view, List<int> indices, ISet<string>? fields)
    {
        foreach (var i in indices)
        {
            var field = view.Fields[i];
            var visible = fields?.Contains(field.Meta.Name) != false;
            if (visible)
            {
                DrawField(node, root, tree, ws, view, field);
            }

            var children = view.Children[i];
            if (children.Count > 0 && AnyVisible(view, children, fields))
            {
                if (visible)
                {
                    using var group = M3SubGroup.Begin(M3.Scheme.Primary);
                    DrawFields(node, root, tree, ws, view, children, fields);
                }
                else
                {
                    DrawFields(node, root, tree, ws, view, children, fields);
                }
            }
        }
    }

    private static void DrawField(ConfigNode node, ConfigRoot root, UITree tree, WorldState ws, NodeView view, FieldView field)
    {
        var value = field.Meta.Getter(node);
        var dependencyOff = field.Depends is { Length: > 0 } depends && IsDependencyEnabled(node, view, depends, view.Metadata.Fields.Length) == false;
        var enabled = node.IsFieldEnabled(field.Meta.Name) && !dependencyOff;
        var owner = root.OverrideOwner(node, field.Meta);

        var start = ImGui.GetCursorScreenPos();
        bool modified;
        M3SettingRow.ReserveNext(GutterSize);
        try
        {
            if (field.Display.Renderer is { } rendererType)
            {
                using (ImRaii.Disabled(!enabled))
                {
                    modified = GetPropertyRenderer(rendererType).Draw(field.Display, false, node, value!, root, tree, ws);
                }
            }
            else
            {
                var tooltip = Loc.T(field.Tooltip);
                if (dependencyOff)
                {
                    tooltip = DisabledTooltip(view, field, tooltip);
                }
                if (owner != null)
                {
                    tooltip = OverrideTooltip(field, owner, tooltip);
                }
                var row = new RowText(Loc.T(field.Label), field.Meta.Name, tooltip, enabled, owner != null ? M3.Scheme.Tertiary : null);
                modified = DrawProperty(row, node, field, value, root, ws);
            }
        }
        finally
        {
            M3SettingRow.ReserveNext(0f);
        }

        if (modified)
        {
            root.UserChanged(node, field.Meta, ImGui.IsAnyItemActive());
            node.Modified.Fire();
        }

        DrawGutter(node, root, field, start, owner);
    }

    private static void DrawGutter(ConfigNode node, ConfigRoot root, FieldView field, Vector2 start, string? owner)
    {
        if (owner == null && !root.IsStored(node, field.Meta))
        {
            return;
        }

        var row = M3SettingRow.ReservedRow;
        if (row.AccessorySize <= 0f || row.Min.Y < start.Y - 0.5f)
        {
            return;
        }

        var end = ImGui.GetCursorScreenPos();
        var size = row.AccessorySize;
        ImGui.SetCursorScreenPos(row.AccessoryPosition);
        if (owner != null)
        {
            M3Widgets.IconButton(field.OverrideId, FontAwesomeIcon.Plug, OverrideNote(field, owner), tint: M3.Scheme.Tertiary, diameter: size);
        }
        else if (M3Widgets.IconButton(field.ResetId, FontAwesomeIcon.Undo, field.ResetTooltip ??= ResetTooltip(node, field), tint: M3.Scheme.Primary, diameter: size))
        {
            var previous = field.Meta.Getter(node);
            root.Reset(node, field.Meta);
            var label = Loc.T(field.Label);
            M3Snackbar.Show(Loc.F("Reset '{0}' to its default.", label), Loc.T("Undo"), () =>
            {
                if (root.TryGetSetting(node, field.Meta, out var setting))
                {
                    root.Set(setting, previous);
                }
            });
        }
        ImGui.SetCursorScreenPos(end);
    }

    private static string ResetTooltip(ConfigNode node, FieldView field)
    {
        var text = ConfigValues.Format(field.Meta, DefaultValue(node, field.Meta));
        return text.Length is > 0 and <= 40 ? Loc.F("Reset to the default ({0}).", text) : Loc.T("Reset to the default.");
    }

    private static string OverrideTooltip(FieldView field, string owner, string tooltip)
    {
        var cached = field.OverrideText;
        if (ReferenceEquals(cached.Source, tooltip) && ReferenceEquals(cached.Owner, owner))
        {
            return cached.Text;
        }

        var note = OverrideNote(field, owner);
        var text = tooltip.Length > 0 ? $"{note}\n{tooltip}" : note;
        field.OverrideText = (tooltip, owner, text);
        return text;
    }

    private static string OverrideNote(FieldView field, string owner)
    {
        if (!ReferenceEquals(field.OverrideNote.Owner, owner))
        {
            field.OverrideNote = (owner, Loc.F("Set by {0} for now. Changing it here keeps your value.", owner));
        }
        return field.OverrideNote.Text;
    }

    private static string DisabledTooltip(NodeView view, FieldView field, string tooltip)
    {
        var cached = field.DisabledText;
        if (ReferenceEquals(cached.Source, tooltip))
        {
            return cached.Text;
        }

        var dependency = view.FieldsByName.TryGetValue(field.Depends!, out var parent) ? Loc.T(parent.Label) : field.Depends!;
        var note = Loc.F("Turn on '{0}' to change this.", dependency.TrimEnd(':'));
        var text = tooltip.Length > 0 ? $"{tooltip}\n{note}" : note;
        field.DisabledText = (tooltip, text);
        return text;
    }

    private static bool? IsDependencyEnabled(ConfigNode node, NodeView view, string fieldName, int remainingDepth)
    {
        if (remainingDepth <= 0 || !view.Metadata.FieldsByName.TryGetValue(fieldName, out var dependency))
        {
            return null;
        }

        view.FieldsByName.TryGetValue(fieldName, out var dependencyView);
        if (!node.IsFieldEnabled(fieldName))
        {
            return false;
        }

        var parentDepends = dependencyView != null ? dependencyView.Depends : dependency.Display?.Depends;
        if (parentDepends is { Length: > 0 })
        {
            var parentEnabled = IsDependencyEnabled(node, view, parentDepends, remainingDepth - 1);
            if (parentEnabled != true)
            {
                return parentEnabled;
            }
        }

        return dependency.Getter(node) switch
        {
            bool value => value,
            null when dependency.FieldType == typeof(bool?) => false,
            _ => null
        };
    }

    private static PropertyRenderer GetPropertyRenderer(Type type)
        => _propertyRenderers.TryGetValue(type, out var renderer) ? renderer : (_propertyRenderers[type] = GeneratedFactories.CreatePropertyRenderer(type));

    private static object? DefaultValue(ConfigNode node, ConfigFieldMetadata field)
    {
        if (_defaults == null)
        {
            _defaults = [];
            GeneratedRegistries.RegisterConfigNodes((type, n) => _defaults[type] = n);
        }
        return _defaults.TryGetValue(node.GetType(), out var defaults) ? field.Getter(defaults) : null;
    }

    public static void DrawPrePullHintSetting(BossModuleRegistry.Info info, string? label = null)
    {
        label ??= Loc.T("Show pre-fight hint popup for this encounter");
        var show = BossModuleManager.Config.ShowPrePullHintsFor(info.PrimaryActorOID);
        var supporting = BossModuleManager.Config.ShowPrePullHints ? null : Loc.T("Pre-fight hint popups are turned off for every encounter in Radar and hints.");
        if (M3Widgets.RowSwitch($"{label}###PrePullHints{info.PrimaryActorOID:X8}", ref show, supporting))
        {
            BossModuleManager.Config.SetShowPrePullHintsFor(info.PrimaryActorOID, show);
        }
    }

    private readonly record struct RowText(string Label, string Id, string Supporting, bool Enabled, Vector4? LabelColor);

    private static M3RowInfo BeginRow(in RowText text, Vector2 controlSize)
    {
        var row = M3SettingRow.Begin(text.Label, text.Supporting.Length > 0 ? text.Supporting : null, controlSize, text.LabelColor, disabled: !text.Enabled);
        ImGui.SetCursorScreenPos(row.ControlPosition);
        return row;
    }

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, object? value, ConfigRoot root, WorldState ws) => value switch
    {
        bool v => DrawProperty(row, node, field, v),
        Enum v => DrawProperty(row, node, field, v),
        float v => DrawProperty(row, node, field, v),
        double v => DrawProperty(row, node, field, v),
        int v => DrawProperty(row, node, field, v),
        string v => DrawProperty(row, node, field, v),
        Color v => DrawProperty(row, node, field, v),
        Color[] v => DrawProperty(row, node, field, v),
        GroupAssignment v => DrawProperty(row, node, field, v, root, ws),
        _ => false
    };

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, bool v)
    {
        if (field.Options is { Length: >= 2 } options)
        {
            var index = v ? 1 : 0;
            if (DrawComboRow(row, ref index, Loc.T(options)))
            {
                field.Meta.Setter(node, index != 0);
                return true;
            }
            return false;
        }

        var info = BeginRow(row, M3Widgets.SwitchSize());
        var changed = M3Widgets.Switch($"##{row.Id}", ref v, row.Enabled);
        M3SettingRow.End(info);
        if (changed)
        {
            field.Meta.Setter(node, v);
        }
        return changed;
    }

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, Enum v)
    {
        var type = field.Meta.FieldType;
        var values = GeneratedEnumMetadata.Values(type);
        var labels = EnumLabels(type);
        if (field.Options is { } options && options.Length == labels.Length)
        {
            labels = Loc.T(options);
        }

        var index = GeneratedEnumMetadata.IndexOf(type, v);
        bool changed;
        if (field.Meta.Radio)
        {
            var segments = new M3Segment[labels.Length];
            for (var i = 0; i < labels.Length; ++i)
            {
                segments[i] = new(labels[i]);
            }

            var width = MathF.Min(M3Widgets.SegmentedWidth(segments), M3SettingRow.MaxControlWidth());
            var info = BeginRow(row, new(width, M3Widgets.SegmentedHeight));
            var clicked = M3Widgets.SegmentedButtons($"##{row.Id}", segments, index, width, enabled: row.Enabled);
            M3SettingRow.End(info);
            changed = clicked >= 0 && clicked != index;
            index = clicked;
        }
        else
        {
            changed = DrawComboRow(row, ref index, labels);
        }

        if (changed)
        {
            field.Meta.Setter(node, (Enum)values.GetValue(index)!);
        }
        return changed;
    }

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, float v)
    {
        var changed = field.Slider is { } slider ? DrawSliderRow(row, ref v, slider, field) : DrawNumberRow(row, ref v);
        if (changed)
        {
            field.Meta.Setter(node, v);
        }
        return changed;
    }

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, double v)
    {
        var f = (float)v;
        var changed = field.Slider is { } slider ? DrawSliderRow(row, ref f, slider, field) : DrawNumberRow(row, ref f);
        if (changed)
        {
            field.Meta.Setter(node, (double)f);
        }
        return changed;
    }

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, int v)
    {
        bool changed;
        if (field.Slider is { } slider)
        {
            var trackWidth = 150f * Scale;
            var min = (int)slider.Min;
            var max = (int)slider.Max;
            var info = BeginRow(row, new(trackWidth + ReadoutGutter(min.ToString(), max.ToString()), M3Widgets.ButtonHeight));
            changed = M3Widgets.SliderInt($"##{row.Id}", ref v, min, max, v.ToString(), trackWidth, slider.Logarithmic, row.Enabled);
            M3SettingRow.End(info);
        }
        else
        {
            var width = M3Widgets.NumberFieldWidth(true);
            var info = BeginRow(row, new(width, M3Widgets.NumberFieldHeight));
            changed = M3Widgets.NumberField($"##{row.Id}", ref v, width, 1, enabled: row.Enabled);
            M3SettingRow.End(info);
        }

        if (changed)
        {
            field.Meta.Setter(node, v);
        }
        return changed;
    }

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, string v)
    {
        var width = MathF.Min(240f * Scale, M3SettingRow.MaxControlWidth() * 0.6f);
        var info = BeginRow(row, new(width, M3TextField.Height));
        bool changed;
        using (ImRaii.Disabled(!row.Enabled))
        {
            changed = M3TextField.Draw($"##{row.Id}", "", ref v, width);
        }
        M3SettingRow.End(info);

        if (changed)
        {
            field.Meta.Setter(node, v);
        }
        return changed;
    }

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, Color v)
    {
        var current = v.ToFloat4();
        bool changed;
        if (field.Choices is { Length: > 0 } choices)
        {
            changed = M3Widgets.RowColorChoices($"{row.Label}###{row.Id}", ref current, choices, row.Supporting.Length > 0 ? row.Supporting : null, enabled: row.Enabled);
        }
        else
        {
            Vector4? fallback = DefaultValue(node, field.Meta) is Color def ? def.ToFloat4() : null;
            changed = DrawColorRow(row, ref current, fallback);
        }

        if (changed)
        {
            field.Meta.Setter(node, Color.FromFloat4(current));
        }
        return changed;
    }

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, Color[] v)
    {
        var swatch = M3Widgets.ColorSwatchSize;
        var gap = M3.Space1;
        var count = v.Length;

        var maxWidth = M3SettingRow.MaxControlWidth();
        var perLine = Math.Clamp((int)((maxWidth + gap) / (swatch + gap)), 1, Math.Max(1, count));
        var lines = (count + perLine - 1) / perLine;
        var size = new Vector2(perLine * (swatch + gap) - gap, lines * (swatch + gap) - gap);

        var info = BeginRow(row, size);
        var origin = info.ControlPosition;
        var changed = false;
        for (var i = 0; i < count; ++i)
        {
            ImGui.SetCursorScreenPos(origin + new Vector2(i % perLine * (swatch + gap), i / perLine * (swatch + gap)));
            var color = v[i].ToFloat4();
            Vector4? fallback = DefaultValue(node, field.Meta) is Color[] defaults && i < defaults.Length ? defaults[i].ToFloat4() : null;
            if (M3Widgets.ColorSwatch($"##{row.Id}{i}", ref color, fallback, true, row.Enabled, $"{row.Label} {i + 1}"))
            {
                v[i] = Color.FromFloat4(color);
                changed = true;
            }
        }
        M3SettingRow.End(info);

        if (changed)
        {
            field.Meta.Setter(node, v);
        }
        return changed;
    }

    private static bool DrawProperty(in RowText row, ConfigNode node, FieldView field, GroupAssignment v, ConfigRoot root, WorldState ws)
    {
        var group = field.Meta.Group;
        if (group == null)
        {
            return false;
        }

        var key = ImGui.GetID(row.Id);
        var expanded = _expandedGroups.GetValueOrDefault(key);
        var presets = field.Meta.GroupPresets;
        var hasPresets = presets.Length > 0;
        var button = M3Widgets.IconButtonSize;
        var controls = new Vector2(button * (hasPresets ? 2 : 1) + (hasPresets ? M3.Space1 : 0), button);

        var valid = v.IsValid();
        var text = valid ? row : row with { LabelColor = M3.Scheme.Error, Supporting = row.Supporting.Length > 0 ? $"{row.Supporting}\n{Loc.T("Every role needs a valid, unique group.")}" : Loc.T("Every role needs a valid, unique group.") };
        var info = BeginRow(text, controls);

        var modified = false;
        if (hasPresets)
        {
            var popup = $"##{row.Id}presets";
            if (M3Widgets.IconButton($"##{row.Id}preset", FontAwesomeIcon.ListUl, Loc.T("Apply a preset"), enabled: row.Enabled))
            {
                M3Menu.Open(popup);
            }

            using (var menu = M3Menu.Begin(popup))
            {
                if (menu.IsOpen)
                {
                    foreach (var preset in presets)
                    {
                        if (M3Menu.Item($"##{preset.Name}", Loc.T(preset.Name)))
                        {
                            var len = Math.Min(preset.Preset.Length, v.Assignments.Length);
                            for (var j = 0; j < len; ++j)
                            {
                                v.Assignments[j] = preset.Preset[j];
                            }
                            modified = true;
                        }
                    }
                }
            }

            ImGui.SameLine(0f, M3.Space1);
        }

        if (M3Widgets.IconButton($"##{row.Id}expand", expanded ? FontAwesomeIcon.ChevronUp : FontAwesomeIcon.ChevronDown, expanded ? Loc.T("Hide assignments") : Loc.T("Edit assignments")))
        {
            _expandedGroups[key] = expanded = !expanded;
        }
        M3SettingRow.End(info);

        if (expanded)
        {
            var indent = M3.Space3;
            if (indent > 0f)
            {
                ImGui.Indent(indent);
            }
            modified |= DrawGroupAssignmentTable(row, v, group, root, ws);
            if (indent > 0f)
            {
                ImGui.Unindent(indent);
            }
        }
        return modified;
    }

    private static bool DrawGroupAssignmentTable(in RowText row, GroupAssignment v, GroupDetailsAttribute group, ConfigRoot root, WorldState ws)
    {
        var modified = false;
        var names = Loc.T(group.Names);
        var columns = names.Length;
        using var table = ImRaii.Table($"##{row.Id}table", columns + 2, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg);
        if (!table)
        {
            return modified;
        }

        var radioWidth = M3Widgets.RadioSize().X;
        for (var i = 0; i < columns; ++i)
        {
            ImGui.TableSetupColumn(names[i], ImGuiTableColumnFlags.WidthFixed, MathF.Max(radioWidth, ImGui.CalcTextSize(names[i]).X));
        }
        ImGui.TableSetupColumn(Loc.T("None"), ImGuiTableColumnFlags.WidthFixed, MathF.Max(radioWidth, ImGui.CalcTextSize(Loc.T("None")).X));
        ImGui.TableSetupColumn(Loc.T("Role"));
        ImGui.TableHeadersRow();

        var assignments = root.Get<PartyRolesConfig>().SlotsPerAssignment(ws.Party);
        for (var i = 0; i < (int)PartyRolesConfig.Assignment.Unassigned; ++i)
        {
            var r = (PartyRolesConfig.Assignment)i;
            ImGui.TableNextRow();
            for (var c = 0; c < columns; ++c)
            {
                ImGui.TableNextColumn();
                if (M3Widgets.RadioButton($"##{r}:{c}", v[r] == c, row.Enabled))
                {
                    v[r] = c;
                    modified = true;
                }
            }

            ImGui.TableNextColumn();
            if (M3Widgets.RadioButton($"##{r}:none", v[r] < 0 || v[r] >= columns, row.Enabled))
            {
                v[r] = -1;
                modified = true;
            }

            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            M3Text.Draw(assignments.Length > 0 ? $"{r} ({ws.Party[assignments[i]]?.Name})" : r.ToString());
        }
        return modified;
    }

    private static bool DrawComboRow(in RowText row, ref int index, string[] labels)
    {
        var count = labels.Length;
        var widest = "";
        var widestWidth = 0f;
        for (var i = 0; i < count; ++i)
        {
            var text = labels[i];
            var textWidth = ImGui.CalcTextSize(text).X;
            if (textWidth > widestWidth)
            {
                widest = text;
                widestWidth = textWidth;
            }
        }

        var width = MathF.Min(MathF.Max(160f * Scale, M3Widgets.ComboWidthFor(widest)), MathF.Max(120f * Scale, M3SettingRow.MaxControlWidth() * 0.6f));
        var info = BeginRow(row, new(width, M3Widgets.ComboHeight));
        var changed = M3Widgets.Combo($"##{row.Id}", ref index, labels, width, search: count > 12, enabled: row.Enabled);
        M3SettingRow.End(info);
        return changed;
    }

    private static bool DrawSliderRow(in RowText row, ref float v, (float Min, float Max, bool Logarithmic) slider, FieldView field)
    {
        var factor = field.Factor;
        var min = slider.Min * factor;
        var max = slider.Max * factor;
        var range = max - min;
        var format = field.Format ?? (range >= 50f ? "%.0f" : range >= 5f ? "%.1f" : "%.2f");
        var shown = v * factor;
        var trackWidth = 150f * Scale;
        var info = BeginRow(row, new(trackWidth + ReadoutGutter(FormatReadout(format, min), FormatReadout(format, max)), M3Widgets.ButtonHeight));
        var changed = M3Widgets.Slider($"##{row.Id}", ref shown, min, max, FormatReadout(format, shown), trackWidth, slider.Logarithmic, row.Enabled, field.Step * factor);
        M3SettingRow.End(info);
        if (changed)
        {
            v = field.Step > 0f ? MathF.Round(shown / factor, 4) : shown / factor;
        }
        return changed;
    }

    // Room for the value beside a slider track. A negative minimum can be wider than the maximum.
    private static float ReadoutGutter(string min, string max) => MathF.Max(M3Widgets.SliderValueGutter(min), M3Widgets.SliderValueGutter(max));

    private static bool DrawNumberRow(in RowText row, ref float v)
    {
        var width = M3Widgets.NumberFieldWidth();
        var info = BeginRow(row, new(width, M3Widgets.NumberFieldHeight));
        var changed = M3Widgets.NumberField($"##{row.Id}", ref v, width, format: "%.3f", enabled: row.Enabled);
        M3SettingRow.End(info);
        return changed;
    }

    private static bool DrawColorRow(in RowText row, ref Vector4 color, Vector4? fallback)
    {
        var swatch = M3Widgets.ColorSwatchSize;
        var reset = 32f * Scale;
        var canReset = fallback is { } f && f != color;
        var size = new Vector2(swatch + (canReset ? M3.Space1 + reset : 0f), MathF.Max(swatch, reset));
        var info = BeginRow(row, size);
        var origin = info.ControlPosition;
        ImGui.SetCursorScreenPos(origin + new Vector2(0f, (size.Y - swatch) * 0.5f));
        var changed = M3Widgets.ColorSwatch($"##{row.Id}", ref color, fallback, true, row.Enabled);
        if (canReset)
        {
            ImGui.SetCursorScreenPos(origin + new Vector2(swatch + M3.Space1, (size.Y - reset) * 0.5f));
            if (M3Widgets.IconButton($"##{row.Id}reset", FontAwesomeIcon.Undo, Loc.T("Reset to default"), diameter: reset, enabled: row.Enabled))
            {
                color = fallback!.Value;
                changed = true;
            }
        }
        M3SettingRow.End(info);
        return changed;
    }

    private static string FormatReadout(string format, float value)
    {
        var start = format.IndexOf('%', StringComparison.Ordinal);
        var end = start >= 0 ? format.IndexOf('f', start) : -1;
        if (start < 0 || end < 0)
        {
            return value.ToString("0.##");
        }

        var digits = 0;
        var dot = format.IndexOf('.', start);
        if (dot > start && dot < end)
        {
            _ = int.TryParse(format.AsSpan(dot + 1, end - dot - 1), out digits);
        }
        return string.Concat(format.AsSpan(0, start), value.ToString($"F{digits}"), format.AsSpan(end + 1));
    }

    public static string[] EnumLabels(Type type)
    {
        if (_enumLabels.TryGetValue(type, out var labels))
        {
            return Loc.T(labels);
        }

        var values = GeneratedEnumMetadata.Values(type);
        labels = new string[values.Length];
        for (var i = 0; i < labels.Length; ++i)
        {
            labels[i] = GeneratedEnumMetadata.DisplayName(type, (Enum)values.GetValue(i)!);
        }
        return Loc.T(_enumLabels[type] = labels);
    }
}
