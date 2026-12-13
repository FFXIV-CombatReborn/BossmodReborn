using BossMod.Autorotation;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod;

public sealed class ColumnPlannerTrackStrategy(Timeline timeline, StateMachineTree tree, List<int> phaseBranches, StrategyConfigTrack config, int level, BossModuleRegistry.Info? moduleInfo, StrategyValueTrack defaultOverride)
    : ColumnPlannerTrack(timeline, tree, phaseBranches, config.UIName)
{
    public StrategyValueTrack DefaultOverride = defaultOverride;
    public readonly StrategyConfigTrack Config = config;
    public readonly int Level = level;
    public string ModuleName = "";
    public BossModuleRegistry.Info? ModuleInfo => moduleInfo;
    public bool ReadableByRotationSolver => PlanFactory.IsReadableByRotationSolver(Config);

    public MitigationCatalog.Kind Kind(Element e) => !e.Disabled && e.Value is StrategyValueTrack t ? MitigationCatalog.Classify(Config, t.Option) : MitigationCatalog.Kind.None;

    public override string Describe(Element e) => e.Value is StrategyValueTrack t ? $"{Config.UIName}: {Config.Options[t.Option].UIName}" : Config.UIName;

    protected override string? ElementIssue(Element e)
    {
        if (e.Value is StrategyValueTrack t && t.Option > 0)
        {
            var opt = Config.Options[t.Option];
            if (Level < opt.MinLevel || Level > opt.MaxLevel)
            {
                return $"'{opt.UIName}' isn't available at Level {Level}";
            }
        }
        return null;
    }

    protected override void DrawElementBadge(Element e, Vector2 topLeft)
    {
        if (!ReadableByRotationSolver && !e.Disabled)
        {
            ImGui.GetWindowDrawList().AddTriangleFilled(topLeft, topLeft + new Vector2(6, 0), topLeft + new Vector2(0, 6), 0xFF00A5FF);
        }
    }

    protected override StrategyValueTrack GetDefaultValue()
    {
        var res = new StrategyValueTrack();
        var count = Config.Options.Count;
        for (var i = 1; i < count; ++i)
        {
            var o = Config.Options[i];
            if (Level >= o.MinLevel && Level <= o.MaxLevel)
            {
                res.Option = i;
                break;
            }
        }
        return res;
    }

    public override void Draw()
    {
        base.Draw();

        var mousePos = ImGui.GetMousePos();
        if (!ScreenPosInTrack(mousePos))
        {
            return;
        }

        var hasRangeAtMouse = false;
        for (var ei = 0; ei < Entries.Count; ++ei)
        {
            var e = Entries[ei];
            if (e.EntryType == Entry.Type.Range && ScreenPosInEntry(mousePos, e))
            {
                hasRangeAtMouse = true;
                break;
            }
        }
        if (hasRangeAtMouse)
        {
            return;
        }

        if (DefaultOverride != default)
        {
            Timeline.AddTooltip([Config.Options[DefaultOverride.Option].DisplayName]);
            Timeline.AddTooltip([
                "This value applies to the whole encounter, but will be overridden by entries.",
                $"It can be changed by selecting \"{Name}\" at the top of the timeline."
            ]);
        }
    }

    const float HeaderAngle = 60 * Angle.DegToRad;
    static readonly float HeaderCos = MathF.Cos(HeaderAngle);
    static readonly float HeaderSin = MathF.Sin(HeaderAngle);
    static readonly float HeaderTan = MathF.Tan(HeaderAngle);

    static Vector2 ClickableEdge => new(Timeline.TopMargin * HeaderCos, -Timeline.TopMargin * HeaderSin);

    public override void DrawHeader(Vector2 topLeft)
    {
        using var _ = ImRaii.PushId($"{Config.OptionEnum}_{Config.InternalName}");
        var paddingY = ImGui.GetStyle().ItemSpacing.Y;
        var cursor = ImGui.GetCursorPos();
        var isActuallyHovered = false;
        var wl = ImGui.GetWindowDrawList();
        var wp = ImGui.GetWindowPos();

        var viewMinY = cursor.Y + wl.GetClipRectMin().Y - Timeline.TopMargin;

        wl.PushClipRect(new(0, viewMinY), new(int.MaxValue, int.MaxValue), true);

        var originAdj = topLeft - wp;
        var mouseAbs = ImGui.GetMousePos();
        var mouseRelative = mouseAbs - topLeft;

        // check for hover on bounding box. if we manually try to do hover logic it interferes with other modals and popups etc
        ImGui.SetCursorPos(originAdj + new Vector2(0, ClickableEdge.Y));
        ImGui.Dummy(new Vector2(ClickableEdge.X + Width, -ClickableEdge.Y));

        if (ImGui.IsItemHovered() && mouseAbs.Y > viewMinY && mouseRelative.Y <= 0)
        {
            var offX = mouseRelative.X + mouseRelative.Y / HeaderTan;
            if (offX >= 0 && offX < Width)
            {
                isActuallyHovered = true;
                ImGui.AddQuadFilled(ImGui.GetWindowDrawList(), topLeft, topLeft + ClickableEdge, topLeft + ClickableEdge + new Vector2(Width, 0), topLeft + new Vector2(Width, 0), 0xFF404040);
            }
        }

        ImGui.SetCursorPos(originAdj + new Vector2(Width * 0.5f, 0) + new WDir(ImGui.GetFrameHeight() * 0.5f, 0).Rotate(new WDir(HeaderSin, HeaderCos)).ToVec2());
        UIMisc.TextRotated(Name, HeaderAngle);

        wl.PopClipRect();

        using (var popup = ImRaii.Popup("settings"))
        {
            if (popup)
            {
                var def = DefaultOverride;
                if (UIStrategyValue.DrawEditorTrackOption(def, Config, Level, "Plan default"))
                {
                    DefaultOverride = def;
                    NotifyModified();
                    ImGui.CloseCurrentPopup();
                }
                ImGui.Separator();
                if (UIMisc.MenuItem("Hide column"))
                {
                    Width = 0;
                }
            }
        }

        if (isActuallyHovered && !ReadOnly)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if (Config.UIName != Name)
            {
                ImGui.SetTooltip(Config.UIName);
            }

            if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                ImGui.OpenPopup("settings");
            }
        }

        ImGui.SetCursorPos(cursor);
    }

    protected override Color GetBackgroundColor() => DefaultOverride.Option > 0 ? Timeline.Colors.PlannerBackgroundHighlight : Timeline.Colors.PlannerBackground;

    protected override void RefreshElement(Element e)
    {
        if (e.Value is StrategyValueTrack t)
        {
            var opt = Config.Options[t.Option];
            e.Window.Color = opt.Color > 0 ? new(opt.Color)
                : t.Option > 0 && t.Option <= Timeline.Colors.PlannerWindow.Length ? Timeline.Colors.PlannerWindow[t.Option - 1]
                : Timeline.Colors.PlannerFallback;
            e.CooldownLength = opt.Cooldown;
            e.EffectLength = opt.Effect;
        }
    }

    protected override List<string> DescribeElement(Element e)
    {
        var res = UIStrategyValue.Preview(e.Value, Config, moduleInfo);
        res.Insert(0, $"{ModuleName} › {Config.UIName}");
        res.Add(ReadableByRotationSolver ? "Rotation Solver Reborn can read this entry" : "Rotation Solver Reborn can't read this track; this entry is only pressed while BossMod presses planned actions");
        return res;
    }
}
