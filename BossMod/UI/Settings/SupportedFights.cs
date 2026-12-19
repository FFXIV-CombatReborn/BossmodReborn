using BossMod.RebornUI;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Utility;
using RebornMaterial;

namespace BossMod;

public sealed partial class ModuleViewer
{
    private enum MaterialFilterAction { None, Toggle, Solo, Enable, Disable }
    private static readonly Dictionary<uint, ISharedImmediateTexture> _iconTextureCache = [];
    private static readonly string[] _expansionFilterIds = BuildFilterIds("expansion-", (int)BossModuleInfo.Expansion.Count);
    private static readonly string[] _categoryFilterIds = BuildFilterIds("category-", (int)BossModuleInfo.Category.Count);

    private static string[] BuildFilterIds(string prefix, int count)
    {
        var arr = new string[count];
        for (var i = 0; i < count; ++i)
        {
            arr[i] = $"{prefix}{i}";
        }
        return arr;
    }

    private static IDalamudTextureWrap? GetIconWrap(uint icon)
    {
        if (Service.Texture == null)
        {
            return null;
        }
        if (!_iconTextureCache.TryGetValue(icon, out var shared))
        {
            shared = Service.Texture.GetFromGameIcon(icon);
            _iconTextureCache[icon] = shared;
        }
        return shared.GetWrapOrDefault();
    }

    internal static void ResetIconCache() => _iconTextureCache.Clear();

    internal void DrawMaterial(WorldState ws)
    {
        EnsureInitialized();

        var avail = ImGui.GetContentRegionAvail();
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var filterWidth = MathF.Min(280f * M3.Scale, avail.X * 0.4f);

        using (var child = BeginMaterialPanel("FiltersPanel", new(filterWidth, avail.Y)))
        {
            if (child)
            {
                DrawMaterialFilters();
            }
        }

        ImGui.SameLine(0f, spacing);
        using (var child = BeginMaterialPanel("ModulesPanel", new(MathF.Max(1f, avail.X - filterWidth - spacing), avail.Y)))
        {
            if (child)
            {
                DrawMaterialModules(ws);
            }
        }
    }

    private static ImRaii.ChildDisposable BeginMaterialPanel(string id, Vector2 size)
    {
        var s = M3.Scheme;
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + size, M3.U32(s.SurfaceContainerLow, 0.85f), M3.ShapeMedium);
        drawList.AddRect(min, min + size, M3.U32(s.OutlineVariant, 0.55f), M3.ShapeMedium, ImDrawFlags.None, 1f * M3.Scale);

        using var padding = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, new Vector2(M3.Space2, M3.Space2));
        return ImRaii.Child(id, size, false, ImGuiWindowFlags.AlwaysUseWindowPadding);
    }

    private void DrawMaterialFilters()
    {
        M3Widgets.SearchField("##search", Loc.T("Search fights, e.g. \"Ultimate\""), ref _searchText, ImGui.GetContentRegionAvail().X, 100);

        M3Widgets.SectionLabel(Loc.T("Expansions"));
        for (var e = BossModuleInfo.Expansion.RealmReborn; e < BossModuleInfo.Expansion.Count; ++e)
        {
            ref var expansion = ref Expansions[(int)e];
            var (anyEnabled, allEnabled) = _moduleConfig.ExpansionEnabledState(e);
            var action = DrawMaterialFilterRow(_expansionFilterIds[(int)e], expansion.name, expansion.icon, !_filterExpansions[(int)e], anyEnabled, allEnabled, Loc.T("expansion"));
            switch (action)
            {
                case MaterialFilterAction.Toggle:
                    _filterExpansions.Toggle((int)e);
                    break;
                case MaterialFilterAction.Solo:
                    _filterExpansions = ~_filterExpansions;
                    _filterExpansions.Toggle((int)e);
                    break;
                case MaterialFilterAction.Enable or MaterialFilterAction.Disable:
                    _moduleConfig.SetExpansionEnabled(e, action == MaterialFilterAction.Enable);
                    break;
            }
        }

        M3Widgets.SectionLabel(Loc.T("Content types"));
        for (var c = BossModuleInfo.Category.Uncategorized; c < BossModuleInfo.Category.Count; ++c)
        {
            ref var category = ref Categories[(int)c];
            var (anyEnabled, allEnabled) = _moduleConfig.CategoryEnabledState(c);
            var action = DrawMaterialFilterRow(_categoryFilterIds[(int)c], category.name, category.icon, !_filterCategories[(int)c], anyEnabled, allEnabled, Loc.T("category"));
            switch (action)
            {
                case MaterialFilterAction.Toggle:
                    _filterCategories.Toggle((int)c);
                    break;
                case MaterialFilterAction.Solo:
                    _filterCategories = ~_filterCategories;
                    _filterCategories.Toggle((int)c);
                    break;
                case MaterialFilterAction.Enable or MaterialFilterAction.Disable:
                    _moduleConfig.SetCategoryEnabled(c, action == MaterialFilterAction.Enable);
                    break;
            }
        }
    }

    private static MaterialFilterAction DrawMaterialFilterRow(string id, string name, uint icon, bool visible, bool anyEnabled, bool allEnabled, string kind)
    {
        using var scope = ImRaii.PushId(id);
        var action = MaterialFilterAction.None;
        var start = ImGui.GetCursorScreenPos();
        var height = M3Widgets.ChipHeight;
        var hit = M3Widgets.CheckboxHitSize().Y;

        ImGui.SetCursorScreenPos(start + new Vector2(0f, (height - hit) * 0.5f));
        var enabled = allEnabled;
        if (M3Widgets.Checkbox("##enable", ref enabled, mixed: anyEnabled && !allEnabled))
        {
            action = enabled ? MaterialFilterAction.Enable : MaterialFilterAction.Disable;
        }
        M3Tooltip.Hovered(anyEnabled != allEnabled ? Loc.F("Some modules in this {0} are disabled. Click to enable all.", kind) : allEnabled ? Loc.F("Disable all modules in this {0}.", kind) : Loc.F("Enable all modules in this {0}.", kind));

        ImGui.SetCursorScreenPos(new(start.X + hit + M3.Space1, start.Y));
        var texture = GetIconWrap(icon);
        var room = ImGui.GetContentRegionAvail().X - (M3Widgets.ChipWidth("", texture: texture) + 1f);
        var label = M3Navigation.Truncate(name, MathF.Max(16f * M3.Scale, room));
        var tooltip = label != name ? $"{name}\n{Loc.T("Click to show or hide. Right-click to show only this one.")}" : Loc.T("Click to show or hide. Right-click to show only this one.");
        if (M3Widgets.Chip("##filter", label, visible, tooltip: tooltip, texture: texture))
        {
            action = MaterialFilterAction.Toggle;
        }
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            action = MaterialFilterAction.Solo;
        }
        return action;
    }

    private void DrawMaterialModules(WorldState ws)
    {
        var rowHeight = M3Tree.RowHeight;
        var anyShown = false;
        for (var i = 0; i < (int)BossModuleInfo.Expansion.Count; ++i)
        {
            if (_filterExpansions[i])
            {
                continue;
            }

            for (var j = 0; j < (int)BossModuleInfo.Category.Count; ++j)
            {
                if (_filterCategories[j])
                {
                    continue;
                }

                var groupList = Groups[i, j];
                if (groupList == null)
                {
                    continue;
                }

                var groups = CollectionsMarshal.AsSpan(groupList);
                var countG = groups.Length;
                for (var k = 0; k < countG; ++k)
                {
                    var group = groups[k];
                    var groupModuleOIDs = _moduleConfig.MinMaturity == BossModuleInfo.Maturity.Dummy ? group.ModuleOIDs : group.NonDummyModuleOIDs;
                    if (groupModuleOIDs.Count == 0)
                    {
                        continue;
                    }

                    if (!_searchText.IsNullOrEmpty() && !group.Info.Name.Contains(_searchText, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    anyShown = true;
                    DrawMaterialGroup(i, j, group, groupModuleOIDs, rowHeight, ws);
                }
            }
        }

        if (!anyShown)
        {
            M3Widgets.EmptyState("##nofights", Loc.T("No fights to show"),
                _searchText.Length > 0 ? Loc.F("Nothing matches \"{0}\" with the current filters.", _searchText) : Loc.T("Every expansion or content type is hidden by the filters."), FontAwesomeIcon.Filter);
        }
    }

    private void DrawMaterialGroup(int expansion, int category, ModuleGroup group, List<uint> moduleOIDs, float rowHeight, WorldState ws)
    {
        var start = ImGui.GetCursorScreenPos();
        var width = MathF.Max(1f, ImGui.GetContentRegionAvail().X);

        if (!ImGui.IsRectVisible(start, start + new Vector2(width, rowHeight)) && !M3Tree.IsOpen(group.NodeLabel))
        {
            ImGui.Dummy(new(width, rowHeight));
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        var x = start.X;
        DrawMaterialIcon(drawList, Expansions[expansion].icon, new(x, start.Y), rowHeight);
        x += rowHeight + M3.Space1;
        DrawMaterialIcon(drawList, group.Info.Icon != 0u ? group.Info.Icon : Categories[category].icon, new(x, start.Y), rowHeight);
        x += rowHeight + M3.Space2;

        var hit = M3Widgets.CheckboxHitSize().Y;
        ImGui.SetCursorScreenPos(new(x, start.Y + (rowHeight - hit) * 0.5f));
        var (anyEnabled, allEnabled) = _moduleConfig.ModulesEnabledState(moduleOIDs);
        var enabled = allEnabled;
        if (M3Widgets.Checkbox(group.EnableID, ref enabled, mixed: anyEnabled && !allEnabled))
        {
            _moduleConfig.SetModulesEnabled(moduleOIDs, enabled);
        }
        M3Tooltip.Hovered(anyEnabled != allEnabled ? Loc.T("Some modules in this group are disabled. Click to enable all.") : enabled ? Loc.T("Disable all modules in this group.") : Loc.T("Enable all modules in this group."));
        x += hit + M3.Space1;

        ImGui.SetCursorScreenPos(new(x, start.Y));
        using var node = M3Tree.Node(group.NodeLabel, group.Info.Name, trailing: moduleOIDs.Count > 1 ? moduleOIDs.Count.ToString() : null);
        if (!node.Open)
        {
            return;
        }

        var indent = x - start.X;
        ImGui.Indent(indent);
        var modules = CollectionsMarshal.AsSpan(EnsureModules(group));
        var len = modules.Length;
        for (var l = 0; l < len; ++l)
        {
            ref readonly var mod = ref modules[l];
            if (_moduleConfig.IncludeInSupportedFightControls(mod.Info))
            {
                DrawMaterialModuleRow(mod, rowHeight, ws);
            }
        }
        ImGui.Unindent(indent);
    }

    private void DrawMaterialModuleRow(in ModuleInfo mod, float height, WorldState ws)
    {
        var start = ImGui.GetCursorScreenPos();
        var hit = M3Widgets.CheckboxHitSize().Y;

        ImGui.SetCursorScreenPos(start + new Vector2(0f, (height - hit) * 0.5f));
        var moduleEnabled = _moduleConfig.IsModuleEnabled(mod.Info.PrimaryActorOID);
        if (M3Widgets.Checkbox(mod.EnableID, ref moduleEnabled))
        {
            _moduleConfig.SetModuleEnabled(mod.Info.PrimaryActorOID, moduleEnabled);
        }
        M3Tooltip.Hovered(moduleEnabled ? Loc.T("Disable this module.") : Loc.T("Enable this module."));

        var x = start.X + hit + M3.Space1;
        ImGui.SetCursorScreenPos(new(x, start.Y));
        var hasConfig = mod.Info.ConfigType != null || mod.Info.HasPrePullHints;
        if (M3Widgets.IconButton(mod.ConfigID, FontAwesomeIcon.Cog, hasConfig ? Loc.T("Encounter settings") : Loc.T("This module has no settings"), diameter: height, enabled: hasConfig))
        {
            _ = new EncounterSettingsWindow(mod.Info, ws);
        }

        x += height;
        ImGui.SetCursorScreenPos(new(x, start.Y));
        var hasPlans = mod.Info.PlanLevel > 0 && _planDB != null;
        if (M3Widgets.IconButton(mod.PlansID, FontAwesomeIcon.ClipboardList, hasPlans ? Loc.T("Cooldown plans") : Loc.T("This module doesn't support cooldown planning"), diameter: height, enabled: hasPlans))
        {
            OpenPlans?.Invoke(mod.Info);
        }

        x += height + M3.Space1;
        var drawList = ImGui.GetWindowDrawList();
        var maturity = mod.Info.Maturity;
        var accent = MaterialMaturityColor(maturity);
        var textSize = ImGui.CalcTextSize(mod.DisplayName);
        var textPos = new Vector2(x, start.Y + (height - textSize.Y) * 0.5f);
        drawList.AddText(textPos, M3.TextU32(accent), mod.DisplayName);
        var hoverMax = textPos + textSize;

        if (MaterialMaturityBadge(maturity) is { } badge)
        {
            var badgeMin = new Vector2(hoverMax.X + M3.Space2, start.Y + (height - M3Badge.Size(badge).Y) * 0.5f);
            var badgeMax = M3Badge.Paint(drawList, badgeMin, badge, accent);
            hoverMax = new(badgeMax.X, MathF.Max(hoverMax.Y, badgeMax.Y));
        }

        if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(textPos, hoverMax))
        {
            var description = GeneratedEnumMetadata.For(maturity).Attribute<PropertyDisplayAttribute>()?.Label ?? maturity.ToString();
            description = Loc.T(description);
            M3Tooltip.Show(Loc.F("Maturity: {0}\n{1}", description, mod.HelpText.TrimEnd()));
        }

        ImGui.SetCursorScreenPos(new(start.X, start.Y + height));
        ImGui.Dummy(new(1f, 0f));
    }

    private static void DrawMaterialIcon(ImDrawListPtr drawList, uint icon, Vector2 min, float size)
    {
        if (GetIconWrap(icon) is { } wrap)
        {
            drawList.AddImage(wrap.Handle, min, min + new Vector2(size));
        }
    }

    private static Vector4 MaterialMaturityColor(BossModuleInfo.Maturity maturity) => maturity switch
    {
        BossModuleInfo.Maturity.WIP => M3.Severity(M3Severity.Error),
        BossModuleInfo.Maturity.Verified => M3.Severity(M3Severity.Success),
        BossModuleInfo.Maturity.AISupport => M3.Severity(M3Severity.Warning),
        BossModuleInfo.Maturity.Dummy => M3.Alpha(M3.Scheme.OnSurfaceVariant, 0.6f),
        _ => M3.Scheme.OnSurface
    };

    private static string? MaterialMaturityBadge(BossModuleInfo.Maturity maturity) => maturity switch
    {
        BossModuleInfo.Maturity.WIP => Loc.T("WIP"),
        BossModuleInfo.Maturity.Verified => Loc.T("Verified"),
        BossModuleInfo.Maturity.AISupport => Loc.T("AI support"),
        BossModuleInfo.Maturity.Dummy => Loc.T("Dummy"),
        _ => null
    };
}
