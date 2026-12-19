using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod.RebornUI;

public sealed class PlanSheetView(PlanDatabase db, CooldownPlannerColumns planner, Action<StateMachineTree.Node> requestQuickAdd)
{
    private readonly record struct Row(float Time, StateMachineTree.Node Node, bool PhaseStart);
    private readonly record struct Use(float Start, float End, string Name, MitigationCatalog.Kind Kind);

    private sealed class SheetColumn(ColumnPlannerTrackStrategy track, int module, int option, MitigationCatalog.Kind kind, int rowCount)
    {
        public readonly ColumnPlannerTrackStrategy Track = track;
        public readonly int Module = module;
        public readonly int Option = option;
        public readonly MitigationCatalog.Kind Kind = kind;
        public readonly List<ColumnPlannerTrack.Element>?[] Anchored = new List<ColumnPlannerTrack.Element>?[rowCount];
        public readonly ColumnPlannerTrack.Element?[] ActiveFromEarlier = new ColumnPlannerTrack.Element?[rowCount];
        public readonly string?[] CooldownConflict = new string?[rowCount];
    }

    private sealed class PartyColumn(Class job, string planName, bool editing)
    {
        public readonly Class Job = job;
        public readonly string PlanName = planName;
        public readonly bool Editing = editing;
        public readonly List<Use> Uses = [];
    }

    private static M3Segment[] Modes => [new(Loc.T("My plan"), FontAwesomeIcon.User, Loc.T("Edit this plan, one column per cooldown")), new(Loc.T("Whole party"), FontAwesomeIcon.Users, Loc.T("Every job's active plan (or its first plan) for this fight, read-only"))];

    private static uint PartyColor => M3.U32(M3.Scheme.Primary);
    private static uint PersonalColor => M3.U32(M3.Scheme.Tertiary);
    private static uint OtherColor => M3.U32(M3.Scheme.OnSurfaceVariant);
    private static uint WarningColor => M3.U32(M3.Scheme.Error);
    private static uint CooldownColor => M3.U32(M3.Scheme.OnSurface, 0.1f);
    private static uint SelectedColor => M3.U32(M3.Scheme.OnSurface);
    private static uint PhaseRowColor => M3.U32(M3.Scheme.SecondaryContainer, 0.6f);
    private static uint FaintTextColor => M3.U32(M3.Scheme.Outline);
    private static uint TankbusterRowColor => M3.U32(M3.Scheme.Error, 0.18f);
    private static uint RaidwideRowColor => M3.U32(M3.Scheme.Warning, 0.16f);
    private static uint KnockbackRowColor => M3.U32(M3.Scheme.Tertiary, 0.18f);

    private bool _party;
    private bool _allMechanics;
    private bool _allTracks;
    private static bool _tintRows = true;
    private Action? _pending;
    private bool _openMenu;
    private SheetColumn? _menuColumn;
    private Row _menuRow;
    private List<Row> _rows = [];

    public float? HoveredPressTime { get; private set; }

    public void Draw()
    {
        HoveredPressTime = null;
        DrawControls();
        var rows = _rows = BuildRows();
        if (rows.Count == 0)
        {
            M3Widgets.EmptyState("##nomechanics", Loc.T("No mechanics to list"), _allMechanics ? Loc.T("The selected branches have no named mechanics.") : Loc.T("The selected branches have no raid-wides, tank-busters or knockbacks. Tick 'All mechanics' to list every named mechanic."), FontAwesomeIcon.Table);
            return;
        }

        if (_party)
        {
            DrawParty(rows);
        }
        else
        {
            DrawMine(rows);
        }
        DrawCellMenu();

        var pending = _pending;
        _pending = null;
        pending?.Invoke();
    }

    private void DrawControls()
    {
        var mode = M3Widgets.SegmentedButtons("##sheetmode", Modes, _party ? 1 : 0);
        if (mode >= 0)
        {
            _party = mode == 1;
        }
        ImGui.SameLine(0, M3.Space3);
        M3Widgets.LabeledCheckbox(Loc.T("All mechanics"), ref _allMechanics, tooltip: Loc.T("Lists every named mechanic instead of only raid-wides, tank-busters and knockbacks"));
        if (!_party)
        {
            ImGui.SameLine(0, M3.Space3);
            M3Widgets.LabeledCheckbox(Loc.T("All tracks"), ref _allTracks, tooltip: Loc.T("Shows every track with a usable option instead of only mitigation and tracks with entries"));
        }
        ImGui.SameLine(0, M3.Space3);
        M3Widgets.LabeledCheckbox(Loc.T("Color by type"), ref _tintRows, tooltip: Loc.T("Tints each row by mechanic type: tank-busters, raid-wides and knockbacks. A mechanic with several types uses the first of those three."));

        LegendItem(PartyColor, Loc.T("party mitigation"));
        ImGui.SameLine(0, M3.Space2);
        LegendItem(PersonalColor, Loc.T("personal mitigation"));
        ImGui.SameLine(0, M3.Space2);
        LegendItem(OtherColor, Loc.T("other"));
        if (_tintRows)
        {
            ImGui.SameLine(0, M3.Space3);
            LegendItem(TankbusterRowColor, Loc.T("tank-buster"), true);
            ImGui.SameLine(0, M3.Space2);
            LegendItem(RaidwideRowColor, Loc.T("raid-wide"), true);
            ImGui.SameLine(0, M3.Space2);
            LegendItem(KnockbackRowColor, Loc.T("knockback"), true);
        }
        ImGui.Dummy(new(0, M3.Space1));
    }

    private static uint? RowTint(StateMachine.StateHint hint)
    {
        if ((hint & StateMachine.StateHint.Tankbuster) != 0)
        {
            return TankbusterRowColor;
        }
        if ((hint & StateMachine.StateHint.Raidwide) != 0)
        {
            return RaidwideRowColor;
        }
        return (hint & StateMachine.StateHint.Knockback) != 0 ? KnockbackRowColor : null;
    }

    private static void TintRow(Row row)
    {
        if (_tintRows && RowTint(row.Node.State.EndHint) is { } color)
        {
            ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, color);
        }
    }

    private static void LegendItem(uint color, string label, bool swatch = false)
    {
        var h = ImGui.GetTextLineHeight();
        var pos = ImGui.GetCursorScreenPos();
        var center = pos + new Vector2(h * 0.5f, h * 0.5f + ImGui.GetStyle().FramePadding.Y);
        if (swatch)
        {
            var half = new Vector2(h * 0.4f);
            ImGui.GetWindowDrawList().AddRectFilled(center - half, center + half, color, M3.ShapeExtraSmall);
            ImGui.GetWindowDrawList().AddRect(center - half, center + half, M3.U32(M3.Scheme.OutlineVariant), M3.ShapeExtraSmall);
        }
        else
        {
            ImGui.GetWindowDrawList().AddCircleFilled(center, h * 0.3f, color);
        }
        ImGui.Dummy(new(h, ImGui.GetFrameHeight()));
        ImGui.SameLine(0, 2);
        ImGui.AlignTextToFramePadding();
        M3Text.Draw(label, M3TextStyle.Muted);
    }

    private List<Row> BuildRows()
    {
        List<Row> rows = [];
        var lastPhase = -1;
        const StateMachine.StateHint interesting = StateMachine.StateHint.Raidwide | StateMachine.StateHint.Tankbuster | StateMachine.StateHint.Knockback;
        foreach (var (time, node) in PlanTemplates.Mechanics(planner.Tree, planner.PhaseBranches))
        {
            if ((node.State.EndHint & interesting) == 0 && !(_allMechanics && node.State.Name.Length > 0))
            {
                continue;
            }
            rows.Add(new(time, node, node.PhaseID != lastPhase));
            lastPhase = node.PhaseID;
        }
        return rows;
    }

    private static int AnchorRow(List<Row> rows, float start)
    {
        int lo = 0, hi = rows.Count;
        while (lo < hi)
        {
            var mid = (lo + hi) >> 1;
            if (rows[mid].Time < start - 0.01f)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }
        return lo;
    }

    private static (int Option, MitigationCatalog.Kind Kind) PrimaryOption(ColumnPlannerTrackStrategy track)
    {
        var first = 0;
        for (var oi = 1; oi < track.Config.Options.Count; ++oi)
        {
            var opt = track.Config.Options[oi];
            if (track.Level < opt.MinLevel || track.Level > opt.MaxLevel)
            {
                continue;
            }
            var kind = MitigationCatalog.Classify(track.Config, oi);
            if (kind != MitigationCatalog.Kind.None)
            {
                return (oi, kind);
            }
            if (first == 0)
            {
                first = oi;
            }
        }
        return (first, MitigationCatalog.Kind.None);
    }

    private static float ActiveEnd(ColumnPlannerTrack.Element e, float start) => start + Math.Max(e.Window.Duration, e.EffectLength);

    private static uint KindColor(MitigationCatalog.Kind kind) => kind switch
    {
        MitigationCatalog.Kind.Party => PartyColor,
        MitigationCatalog.Kind.Personal => PersonalColor,
        _ => OtherColor
    };

    private static Vector4 KindTextColor(MitigationCatalog.Kind kind) => kind switch
    {
        MitigationCatalog.Kind.Party => M3.Scheme.Primary,
        MitigationCatalog.Kind.Personal => M3.Scheme.Tertiary,
        _ => M3.Scheme.OnSurfaceVariant
    };

    private List<SheetColumn> BuildColumns(List<Row> rows)
    {
        List<SheetColumn> columns = [];
        var modules = planner.StrategyColumns;
        for (var mi = 0; mi < modules.Count; ++mi)
        {
            foreach (var track in modules[mi])
            {
                var (option, kind) = PrimaryOption(track);
                if (option <= 0 || !_allTracks && kind == MitigationCatalog.Kind.None && !track.Elements.Exists(track.IsVisible))
                {
                    continue;
                }
                var col = new SheetColumn(track, mi, option, kind, rows.Count);
                FillColumn(col, rows);
                columns.Add(col);
            }
        }
        return columns;
    }

    private void FillColumn(SheetColumn col, List<Row> rows)
    {
        var track = col.Track;
        List<(float Start, ColumnPlannerTrack.Element Element)> uses = [];
        foreach (var e in track.Elements)
        {
            if (track.IsVisible(e))
            {
                uses.Add((e.Window.TimeSinceGlobalStart(track.Tree), e));
            }
        }
        uses.Sort((a, b) => a.Start.CompareTo(b.Start));

        foreach (var (start, e) in uses)
        {
            var row = AnchorRow(rows, start);
            if (row < rows.Count)
            {
                (col.Anchored[row] ??= []).Add(e);
            }
            if (e.Disabled)
            {
                continue;
            }
            var end = ActiveEnd(e, start);
            for (var r = row + 1; r < rows.Count && rows[r].Time <= end; ++r)
            {
                col.ActiveFromEarlier[r] ??= e;
            }
        }

        var cooldown = track.Config.Options[col.Option].Cooldown;
        for (var r = 0; r < rows.Count; ++r)
        {
            var press = planner.PressTimeFor(rows[r].Node);
            foreach (var (start, e) in uses)
            {
                if (e.Disabled)
                {
                    continue;
                }
                if (start <= press && press < start + e.CooldownLength)
                {
                    col.CooldownConflict[r] = Loc.F("On cooldown until {0:f1}s (used at {1:f1}s)", start + e.CooldownLength, start);
                    break;
                }
                if (press < start && start < press + cooldown)
                {
                    col.CooldownConflict[r] = Loc.F("Pressing here would leave it on cooldown for the use at {0:f1}s", start);
                    break;
                }
            }
        }
    }

    private static string FormatTime(float t)
    {
        var sign = t < 0 ? "-" : "";
        var s = (int)MathF.Round(MathF.Abs(t));
        return $"{sign}{s / 60}:{s % 60:00}";
    }

    private static string MechanicName(StateMachineTree.Node node) => node.State.Name.Length > 0 ? node.State.Name : Loc.F("state {0:X}", node.State.ID);

    private static float ColumnWidth(string name)
    {
        var s = ImGuiHelpers.GlobalScale;
        return Math.Clamp(ImGui.CalcTextSize(name).X + ImGui.GetStyle().CellPadding.X * 2, 44 * s, 120 * s);
    }

    private static void SetupFixedColumns(string coverageHeader)
    {
        var s = ImGuiHelpers.GlobalScale;
        ImGui.TableSetupScrollFreeze(3, 1);
        ImGui.TableSetupColumn(Loc.T("Time"), ImGuiTableColumnFlags.WidthFixed, 46 * s);
        ImGui.TableSetupColumn(Loc.T("Mechanic"), ImGuiTableColumnFlags.WidthFixed, 230 * s);
        ImGui.TableSetupColumn(coverageHeader, ImGuiTableColumnFlags.WidthFixed, 120 * s);
    }

    private static void DrawFixedHeaders(string coverageHeader, string coverageTooltip)
    {
        ImGui.TableNextRow(ImGuiTableRowFlags.Headers);
        ImGui.TableSetColumnIndex(0);
        M3Table.Header(Loc.T("Time"), center: false);
        ImGui.TableSetColumnIndex(1);
        M3Table.Header(Loc.T("Mechanic"), Loc.T("Click a mechanic for the full list of cooldowns you can add before it"), false);
        ImGui.TableSetColumnIndex(2);
        M3Table.Header(coverageHeader, coverageTooltip, false);
    }

    private void DrawPhaseRow(Row row)
    {
        if (!row.PhaseStart || planner.Tree.Phases.Count <= 1)
        {
            return;
        }
        ImGui.TableNextRow();
        ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, PhaseRowColor);
        ImGui.TableSetColumnIndex(0);
        ImGui.TextUnformatted(FormatTime(planner.Tree.Phases[row.Node.PhaseID].StartTime));
        ImGui.TableSetColumnIndex(1);
        var phase = planner.Tree.Phases[row.Node.PhaseID];
        M3Text.Draw(phase.Name.Length > 0 ? phase.Name : Loc.F("Phase {0}", row.Node.PhaseID + 1), M3TextStyle.Label);
    }

    private void DrawTimeAndMechanic(Row row, bool clickable)
    {
        ImGui.TableSetColumnIndex(0);
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(FormatTime(row.Time));
        if (ImGui.IsItemHovered())
        {
            var phase = planner.Tree.Phases[row.Node.PhaseID];
            M3Tooltip.Show(Loc.F("{0:f1}s after the pull, {1:f1}s into {2}", row.Time, row.Time - phase.StartTime, phase.Name.Length > 0 ? phase.Name : Loc.F("phase {0}", row.Node.PhaseID + 1)));
        }

        ImGui.TableSetColumnIndex(1);
        var label = $"{MechanicName(row.Node)}{ColumnStateMachine.HintTags(row.Node.State.EndHint)}";
        if (clickable)
        {
            if (ImGui.Selectable($"{label}##m{row.Node.State.ID}"))
            {
                requestQuickAdd(row.Node);
            }
            if (ImGui.IsItemHovered())
            {
                HoveredPressTime = planner.PressTimeFor(row.Node);
                M3Tooltip.Show(Loc.T("Click for the full list of cooldowns you can add before this mechanic"));
            }
        }
        else
        {
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(label);
        }
    }

    private static void DrawColoredText(string text, Vector4 color)
    {
        using var c = ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(color));
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(text);
    }

    private static string CoverageText(int party, int personal)
    {
        if (party == 0 && personal == 0)
        {
            return "";
        }
        if (personal == 0)
        {
            return Loc.F("{0} party", party);
        }
        return party == 0 ? Loc.F("{0} personal", personal) : Loc.F("{0} party, {1} personal", party, personal);
    }

    private void DrawMine(List<Row> rows)
    {
        var columns = BuildColumns(rows);
        if (columns.Count == 0)
        {
            M3Widgets.EmptyState("##notracks", Loc.T("No mitigation tracks"), Loc.T("This plan has no mitigation tracks for the job. Tick 'All tracks' to see the rest, or add modules with the Tracks button."), FontAwesomeIcon.Columns);
            return;
        }

        var flags = ImGuiTableFlags.ScrollX | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersInner | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit;
        using var style = M3Table.PushStyle();
        using var table = ImRaii.Table("plansheet", 3 + columns.Count, flags, ImGui.GetContentRegionAvail());
        if (!table)
        {
            return;
        }
        SetupFixedColumns(Loc.T("Coverage"));
        foreach (var col in columns)
        {
            ImGui.TableSetupColumn(col.Track.Config.UIName, ImGuiTableColumnFlags.WidthFixed, ColumnWidth(col.Track.Config.UIName));
        }

        DrawFixedHeaders(Loc.T("Coverage"), Loc.T("Mitigation from this plan that is active when the mechanic hits; 'none' marks a raid-wide (or a tank-buster for tanks) with nothing planned"));
        for (var ci = 0; ci < columns.Count; ++ci)
        {
            var col = columns[ci];
            ImGui.TableSetColumnIndex(3 + ci);
            using var hid = ImRaii.PushId(ci);
            M3Table.Header(col.Track.Config.UIName);
            if (ImGui.IsItemHovered())
            {
                var opt = col.Track.Config.Options[col.Option];
                var kind = col.Kind switch
                {
                    MitigationCatalog.Kind.Party => Loc.T("party mitigation"),
                    MitigationCatalog.Kind.Personal => Loc.T("personal mitigation"),
                    _ => Loc.T("not mitigation")
                };
                var rsr = col.Track.ReadableByRotationSolver ? "" : "\n" + Loc.T("Rotation Solver Reborn can't read this track; it is only pressed while BossMod presses planned actions");
                M3Tooltip.Show(Loc.F("{0} ({1})\nClicking a cell adds '{2}', {3}\nCooldown {4:f0}s, effect {5:f0}s{6}", col.Track.Config.UIName, planner.ModuleName(col.Module), opt.UIName, kind, opt.Cooldown, opt.Effect, rsr));
            }
        }

        var rowHeight = ImGui.GetFrameHeight();
        for (var ri = 0; ri < rows.Count; ++ri)
        {
            var row = rows[ri];
            DrawPhaseRow(row);
            ImGui.TableNextRow(ImGuiTableRowFlags.None, rowHeight);
            TintRow(row);
            using var id = ImRaii.PushId(ri);
            DrawTimeAndMechanic(row, !planner.ReadOnly);

            ImGui.TableSetColumnIndex(2);
            if (planner.NodeIssue(row.Node) != null)
            {
                DrawColoredText(Loc.T("none"), M3.Scheme.Error);
            }
            else
            {
                var (party, personal) = CountCoverage(columns, ri);
                DrawColoredText(CoverageText(party, personal), M3.Scheme.Outline);
            }

            for (var ci = 0; ci < columns.Count; ++ci)
            {
                ImGui.TableSetColumnIndex(3 + ci);
                DrawCell(columns[ci], row, ri, ci, rowHeight);
            }
        }
    }

    private static (int Party, int Personal) CountCoverage(List<SheetColumn> columns, int ri)
    {
        var party = 0;
        var personal = 0;
        foreach (var col in columns)
        {
            var covering = col.ActiveFromEarlier[ri] != null || col.Anchored[ri]?.Exists(e => !e.Disabled) == true;
            if (!covering)
            {
                continue;
            }
            var e = col.Anchored[ri]?.Find(e => !e.Disabled) ?? col.ActiveFromEarlier[ri]!;
            switch (col.Track.Kind(e))
            {
                case MitigationCatalog.Kind.Party:
                    ++party;
                    break;
                case MitigationCatalog.Kind.Personal:
                    ++personal;
                    break;
            }
        }
        return (party, personal);
    }

    private void DrawCell(SheetColumn col, Row row, int ri, int ci, float rowHeight)
    {
        var anchored = col.Anchored[ri];
        var earlier = col.ActiveFromEarlier[ri];
        var conflict = col.CooldownConflict[ri];
        var hasAnchored = anchored is { Count: > 0 };

        var width = ImGui.GetContentRegionAvail().X;
        var clicked = ImGui.Selectable($"##c{ci}", false, ImGuiSelectableFlags.None, new(width, rowHeight));
        var hovered = ImGui.IsItemHovered();
        var rightClicked = hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Right);
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var center = (min + max) * 0.5f;
        var radius = MathF.Min(rowHeight * 0.3f, 7 * ImGuiHelpers.GlobalScale);
        var dl = ImGui.GetWindowDrawList();

        if (conflict != null && !hasAnchored)
        {
            dl.AddRectFilled(min, max, CooldownColor);
        }
        if (earlier != null)
        {
            var color = (KindColor(col.Track.Kind(earlier)) & 0x00FFFFFF) | 0x90000000;
            dl.AddLine(new(center.X, min.Y), new(center.X, max.Y), color, 3 * ImGuiHelpers.GlobalScale);
        }
        if (hasAnchored)
        {
            var e = anchored![0];
            var color = e.Disabled ? FaintTextColor : KindColor(col.Track.Kind(e) is var k and not MitigationCatalog.Kind.None ? k : col.Kind);
            if (e.Disabled)
            {
                dl.AddCircle(center, radius, color, 0, 2);
            }
            else
            {
                dl.AddCircleFilled(center, radius, color);
            }
            if (anchored.Exists(a => a.Issue != null))
            {
                dl.AddCircle(center, radius + 3, WarningColor, 0, 2);
            }
            if (anchored.Count > 1)
            {
                dl.AddText(new(center.X + radius + 2, min.Y), M3.TextU32(M3.Scheme.OnSurface), anchored.Count.ToString());
            }
            if (anchored.Exists(planner.IsSelected))
            {
                dl.AddRect(min, max, SelectedColor);
            }
        }

        if (hovered)
        {
            HoveredPressTime = planner.PressTimeFor(row.Node);
            M3Tooltip.Show(CellTooltip(col, row, anchored, earlier, conflict));
        }
        if (planner.ReadOnly)
        {
            return;
        }

        if (clicked)
        {
            var track = col.Track;
            if (hasAnchored && ImGui.GetIO().KeyCtrl)
            {
                var e = anchored![0];
                _pending = () => planner.SelectElement(track, e, true);
            }
            else if (hasAnchored)
            {
                var e = anchored![0];
                _pending = () => planner.RemoveElement(track, e);
            }
            else
            {
                var option = col.Option;
                var node = row.Node;
                _pending = () => planner.AddForMechanic(track, option, node);
            }
        }
        else if (rightClicked)
        {
            _menuColumn = col;
            _menuRow = row;
            _openMenu = true;
        }
    }

    private string CellTooltip(SheetColumn col, Row row, List<ColumnPlannerTrack.Element>? anchored, ColumnPlannerTrack.Element? earlier, string? conflict)
    {
        List<string> lines = [];
        if (anchored != null)
        {
            foreach (var e in anchored)
            {
                var press = e.Window.TimeSinceGlobalStart(col.Track.Tree);
                lines.Add(Loc.F("{0}{1}, pressed at {2:f1}s", col.Track.Describe(e), e.Disabled ? Loc.T(" (disabled)") : "", press));
                lines.Add($"  {col.Track.TimingSummary(e)}");
                if (e.Issue != null)
                {
                    lines.Add(Loc.F("  Warning: {0}", e.Issue));
                }
            }
        }
        if (earlier != null)
        {
            var press = earlier.Window.TimeSinceGlobalStart(col.Track.Tree);
            lines.Add(Loc.F("Still active from {0} pressed at {1:f1}s", col.Track.Describe(earlier), press));
        }
        if (conflict != null && anchored == null)
        {
            lines.Add(conflict);
        }
        if (!planner.ReadOnly)
        {
            if (lines.Count > 0)
            {
                lines.Add("");
            }
            lines.Add(anchored != null
                ? Loc.T("Click to remove, Ctrl+click to select it for the inspector, right-click for more")
                : Loc.F("Click to press '{0}' {1:f0}s before {2}, right-click for other options", col.Track.Config.Options[col.Option].UIName, PlanTemplates.LeadTime, MechanicName(row.Node)));
        }
        return string.Join("\n", lines);
    }

    private void DrawCellMenu()
    {
        if (_openMenu)
        {
            M3Menu.Open("##sheetcell");
            _openMenu = false;
        }
        using var menu = M3Menu.Begin("##sheetcell");
        if (!menu.IsOpen || _menuColumn == null)
        {
            return;
        }

        var col = _menuColumn;
        var track = col.Track;
        var node = _menuRow.Node;
        List<ColumnPlannerTrack.Element> anchored = [];
        foreach (var e in track.Elements)
        {
            if (track.IsVisible(e) && ReferenceEquals(Anchor(e), node))
            {
                anchored.Add(e);
            }
        }
        M3Menu.Heading(Loc.F("{0} before {1}", track.Config.UIName, MechanicName(node)));

        for (var oi = 1; oi < track.Config.Options.Count; ++oi)
        {
            var opt = track.Config.Options[oi];
            if (track.Level < opt.MinLevel || track.Level > opt.MaxLevel)
            {
                continue;
            }
            var option = oi;
            if (M3Menu.Item($"##add{oi}", Loc.F("Add '{0}'", opt.UIName), FontAwesomeIcon.Plus))
            {
                _pending = () => planner.AddForMechanic(track, option, node);
            }
            foreach (var e in anchored)
            {
                if (e.Value is StrategyValueTrack t && t.Option != oi && M3Menu.Item($"##chg{oi}_{e.GetHashCode()}", Loc.F("Change to '{0}'", opt.UIName), FontAwesomeIcon.ExchangeAlt))
                {
                    _pending = () =>
                    {
                        e.Value = t with { Option = option };
                        track.UpdateElement(e);
                        track.Commit();
                    };
                }
            }
        }

        if (anchored.Count > 0)
        {
            M3Menu.Divider();
            foreach (var e in anchored)
            {
                var label = track.Describe(e);
                var key = e.GetHashCode();
                if (M3Menu.Item($"##sel{key}", Loc.F("Select {0}", label), FontAwesomeIcon.MousePointer))
                {
                    _pending = () => planner.SelectElement(track, e, false);
                }
                if (M3Menu.Item($"##dis{key}", e.Disabled ? Loc.F("Enable {0}", label) : Loc.F("Disable {0}", label), e.Disabled ? FontAwesomeIcon.Eye : FontAwesomeIcon.EyeSlash))
                {
                    _pending = () =>
                    {
                        e.Disabled = !e.Disabled;
                        track.UpdateElement(e);
                        track.Commit();
                    };
                }
                if (M3Menu.Item($"##rem{key}", Loc.F("Remove {0}", label), FontAwesomeIcon.Trash))
                {
                    _pending = () => planner.RemoveElement(track, e);
                }
            }
        }
    }

    private StateMachineTree.Node? Anchor(ColumnPlannerTrack.Element e)
    {
        var row = AnchorRow(_rows, e.Window.TimeSinceGlobalStart(planner.Tree));
        return row < _rows.Count ? _rows[row].Node : null;
    }

    private List<PartyColumn> BuildParty()
    {
        List<PartyColumn> columns = [];
        HashSet<StateMachineTree.Node> visible = [];
        for (var pi = 0; pi < planner.Tree.Phases.Count && pi < planner.PhaseBranches.Count; ++pi)
        {
            visible.UnionWith(planner.Tree.Phases[pi].BranchNodes(planner.PhaseBranches[pi]));
        }

        foreach (var job in PlanFactory.Jobs)
        {
            if (job == planner.Plan.Class)
            {
                var mine = new PartyColumn(job, planner.Plan.Name, true);
                foreach (var tracks in planner.StrategyColumns)
                {
                    foreach (var track in tracks)
                    {
                        foreach (var e in track.Elements)
                        {
                            if (!e.Disabled && track.IsVisible(e) && e.Value is StrategyValueTrack { Option: > 0 })
                            {
                                var start = e.Window.TimeSinceGlobalStart(planner.Tree);
                                mine.Uses.Add(new(start, ActiveEnd(e, start), track.Config.UIName, track.Kind(e)));
                            }
                        }
                    }
                }
                columns.Add(mine);
                continue;
            }

            if (!db.Plans.TryGetValue(planner.Plan.Encounter, out var perClass) || !perClass.TryGetValue(job, out var list) || list.Plans.Count == 0)
            {
                continue;
            }
            var plan = list.Plans[list.SelectedIndex >= 0 ? list.SelectedIndex : 0];
            var col = new PartyColumn(job, plan.Name, false);
            foreach (var m in plan.Modules)
            {
                for (var ti = 0; ti < m.Tracks.Count && ti < m.Definition.Configs.Count; ++ti)
                {
                    if (m.Definition.Configs[ti] is not StrategyConfigTrack config)
                    {
                        continue;
                    }
                    foreach (var entry in m.Tracks[ti])
                    {
                        if (entry.Disabled || entry.Value is not StrategyValueTrack { Option: > 0 } value || value.Option >= config.Options.Count
                            || planner.Tree.Nodes.GetValueOrDefault(entry.StateID) is not { } node || !visible.Contains(node))
                        {
                            continue;
                        }
                        var start = planner.Tree.Phases[node.PhaseID].StartTime + (node.Predecessor?.Time ?? 0) + entry.TimeSinceActivation;
                        var end = start + Math.Max(entry.WindowLength, config.Options[value.Option].Effect);
                        col.Uses.Add(new(start, end, config.UIName, MitigationCatalog.Classify(config, value.Option)));
                    }
                }
            }
            col.Uses.Sort((a, b) => a.Start.CompareTo(b.Start));
            columns.Add(col);
        }
        return columns;
    }

    private void DrawParty(List<Row> rows)
    {
        var columns = BuildParty();
        if (columns.Count <= 1)
        {
            M3Text.Draw(Loc.T("No other job has a plan for this fight yet."), M3TextStyle.Muted);
        }

        var flags = ImGuiTableFlags.ScrollX | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersInner | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit;
        using var style = M3Table.PushStyle();
        using var table = ImRaii.Table("partysheet", 3 + columns.Count, flags, ImGui.GetContentRegionAvail());
        if (!table)
        {
            return;
        }
        SetupFixedColumns(Loc.T("Party coverage"));
        foreach (var col in columns)
        {
            ImGui.TableSetupColumn(col.Job.ToString(), ImGuiTableColumnFlags.WidthFixed, 150 * ImGuiHelpers.GlobalScale);
        }

        DrawFixedHeaders(Loc.T("Party coverage"), Loc.T("Mitigation from every job's plan that is active when the mechanic hits; 'none' marks a raid-wide without party mitigation or a tank-buster without any tank cooldown"));
        for (var ci = 0; ci < columns.Count; ++ci)
        {
            var col = columns[ci];
            ImGui.TableSetColumnIndex(3 + ci);
            M3Table.Header(col.Editing ? Loc.F("{0} (editing)", col.Job) : col.Job.ToString(), col.Editing ? Loc.F("{0}: the plan open in this editor, including unsaved changes", col.PlanName) : Loc.F("{0}: open that job's plan to change it", col.PlanName), false);
        }

        var rowHeight = ImGui.GetFrameHeight();
        for (var ri = 0; ri < rows.Count; ++ri)
        {
            var row = rows[ri];
            var prevTime = ri > 0 ? rows[ri - 1].Time : float.MinValue;
            DrawPhaseRow(row);
            ImGui.TableNextRow(ImGuiTableRowFlags.None, rowHeight);
            TintRow(row);
            using var id = ImRaii.PushId(ri);
            DrawTimeAndMechanic(row, false);

            var party = 0;
            var personal = 0;
            var tankCover = false;
            for (var ci = 0; ci < columns.Count; ++ci)
            {
                foreach (var u in columns[ci].Uses)
                {
                    if (u.Start <= row.Time && row.Time <= u.End)
                    {
                        party += u.Kind == MitigationCatalog.Kind.Party ? 1 : 0;
                        personal += u.Kind == MitigationCatalog.Kind.Personal ? 1 : 0;
                        tankCover |= u.Kind != MitigationCatalog.Kind.None && columns[ci].Job.GetRole() == Role.Tank;
                    }
                }
            }
            var hint = row.Node.State.EndHint;
            var missing = (hint & StateMachine.StateHint.Raidwide) != 0 && party == 0 || (hint & StateMachine.StateHint.Tankbuster) != 0 && !tankCover;
            ImGui.TableSetColumnIndex(2);
            if (missing)
            {
                DrawColoredText(Loc.T("none"), M3.Scheme.Error);
            }
            else
            {
                DrawColoredText(CoverageText(party, personal), M3.Scheme.Outline);
            }

            for (var ci = 0; ci < columns.Count; ++ci)
            {
                ImGui.TableSetColumnIndex(3 + ci);
                DrawPartyCell(columns[ci], row, prevTime);
            }
        }
    }

    private static void DrawPartyCell(PartyColumn col, Row row, float prevTime)
    {
        List<Use> pressed = [];
        List<Use> active = [];
        foreach (var u in col.Uses)
        {
            if (u.Start > prevTime + 0.01f && u.Start <= row.Time + 0.01f)
            {
                pressed.Add(u);
            }
            else if (u.Start <= row.Time && row.Time <= u.End)
            {
                active.Add(u);
            }
        }
        if (pressed.Count == 0 && active.Count == 0)
        {
            return;
        }

        using (ImRaii.Group())
        {
            DrawPartyNames(pressed, active);
        }
        if (ImGui.IsItemHovered())
        {
            List<string> lines = [];
            foreach (var u in pressed)
            {
                lines.Add(Loc.F("{0}: pressed at {1:f1}s, active until {2:f1}s", u.Name, u.Start, u.End));
            }
            foreach (var u in active)
            {
                lines.Add(Loc.F("{0}: still active from {1:f1}s until {2:f1}s", u.Name, u.Start, u.End));
            }
            M3Tooltip.Show(string.Join("\n", lines));
        }
    }

    private static void DrawPartyNames(List<Use> pressed, List<Use> active)
    {
        ImGui.AlignTextToFramePadding();
        var first = true;
        for (var i = 0; i < pressed.Count + active.Count; ++i)
        {
            var faint = i >= pressed.Count;
            var u = faint ? active[i - pressed.Count] : pressed[i];
            if (!first)
            {
                ImGui.SameLine(0, 0);
                ImGui.TextUnformatted(", ");
                ImGui.SameLine(0, 0);
            }
            using (ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(faint ? M3.Scheme.Outline : KindTextColor(u.Kind))))
            {
                ImGui.TextUnformatted(faint ? $"({u.Name})" : u.Name);
            }
            first = false;
        }
    }
}
