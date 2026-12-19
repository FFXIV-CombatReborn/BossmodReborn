using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility.Raii;
using RebornMaterial;

namespace BossMod;

public static class UIMisc
{
    public static bool Button(string label, float width, params (bool disabled, string reason)[] disabled)
    {
        var len = disabled.Length;
        var isDisabled = false;
        for (var i = 0; i < len; ++i)
        {
            ref readonly var d = ref disabled[i];
            if (d.disabled)
            {
                isDisabled = true;
                break;
            }
        }
        string? reasons = null;
        if (isDisabled)
        {
            for (var i = 0; i < len; ++i)
            {
                ref readonly var d = ref disabled[i];
                if (d.disabled)
                {
                    reasons = reasons == null ? d.reason : $"{reasons}\n{d.reason}";
                }
            }
        }
        return M3Button(label, width, !isDisabled, reasons);
    }

    public static bool M3Button(string label, float width = default, bool enabled = true, string? tooltip = null, M3ButtonStyle style = M3ButtonStyle.Tonal, FontAwesomeIcon icon = FontAwesomeIcon.None)
    {
        var split = label.IndexOf("##", StringComparison.Ordinal);
        var display = split >= 0 ? label[..split] : label;
        return M3Widgets.Button(label, display, style, icon, width > 0 ? width : null, enabled, tooltip, size: M3ButtonSize.ExtraSmall);
    }

    public static bool Checkbox(string label, ref bool value) => M3Widgets.LabeledCheckbox(label, ref value);

    public static bool MenuItem(string label, bool selected = false, bool enabled = true)
    {
        var split = label.IndexOf("##", StringComparison.Ordinal);
        var display = split >= 0 ? label[..split] : label;
        return M3Menu.Item($"##menu_{label}", display, enabled: enabled, selected: selected);
    }

    public static bool Radio(string label, bool selected, bool enabled = true)
    {
        var split = label.IndexOf("##", StringComparison.Ordinal);
        var display = split >= 0 ? label[..split] : label;
        var pressed = M3Widgets.RadioButton(label, selected, enabled);
        if (display.Length > 0)
        {
            ImGui.SameLine(0f, M3.Space1);
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(display);
            if (enabled && ImGui.IsItemClicked(ImGuiMouseButton.Left))
            {
                pressed = true;
            }
        }

        return pressed;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Button(string label, bool disabled, string reason, float width = default) => Button(label, width, (disabled, reason));

    // button that is disabled unless shift is held, useful for 'dangerous' operations like deletion
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool DangerousButton(string label, float width = default) => Button(label, !ImGui.IsKeyDown(ImGuiKey.ModShift), Loc.T("Hold shift"), width);

    public static void TextUnderlined(Vector4 colour, string text)
    {
        var size = ImGui.CalcTextSize(text);
        var cur = ImGui.GetCursorScreenPos();
        cur.Y += size.Y;
        ImGui.GetWindowDrawList().PathLineTo(cur);
        cur.X += size.X;
        ImGui.GetWindowDrawList().PathLineTo(cur);
        ImGui.GetWindowDrawList().PathStroke(ImGui.ColorConvertFloat4ToU32(colour));
        ImGui.TextColored(M3.TextColor(colour), text);
    }

    public static void Image(ISharedImmediateTexture? icon, Vector2 size)
    {
        ImGui.Dummy(size);
        var wrap = icon?.GetWrapOrDefault();
        if (wrap != null)
        {
            var min = ImGui.GetItemRectMin();
            M3ActionIcon.Image(ImGui.GetWindowDrawList(), wrap, min, min + size, M3.ShapeExtraSmall);
        }
    }

    public static bool ImageToggleButton(ISharedImmediateTexture? icon, Vector2 size, bool state, string text)
    {
        var cursor = ImGui.GetCursorPos();
        var padding = ImGui.GetStyle().FramePadding;
        ImGui.SetCursorPos(new(cursor.X + size.X + 2f * padding.X, cursor.Y + 0.5f * (size.Y - ImGui.GetFontSize())));
        ImGui.TextUnformatted(text);
        ImGui.SetCursorPos(cursor);

        var pressed = ImGui.InvisibleButton($"##ImageToggle_{text}", size);
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var drawList = ImGui.GetWindowDrawList();
        var wrap = icon?.GetWrapOrDefault();
        if (wrap != null)
        {
            M3ActionIcon.Image(drawList, wrap, min, max, M3.ShapeExtraSmall, state ? 1f : 0.45f);
        }
        else
        {
            drawList.AddRectFilled(min, max, M3.U32(M3.Scheme.SurfaceContainerHighest), M3.ShapeExtraSmall);
        }

        if (ImGui.IsItemHovered() || ImGui.IsItemActive())
        {
            drawList.AddRectFilled(min, max, M3.U32(M3.Scheme.OnSurface, ImGui.IsItemActive() ? M3.StatePressed : M3.StateHover), M3.ShapeExtraSmall);
        }

        M3Draw.FocusRing(min, max, M3.ShapeExtraSmall);
        return pressed;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IconButton(FontAwesomeIcon icon, string id) => M3Widgets.IconButton($"##{id}_{(int)icon}", icon, diameter: ImGui.GetFrameHeight());
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IconButton(FontAwesomeIcon icon) => M3Widgets.IconButton($"##icon_{(int)icon}", icon, diameter: ImGui.GetFrameHeight());

    public static bool IconButtonWithText(FontAwesomeIcon icon, string text) => M3Button(text, icon: icon);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void IconText(FontAwesomeIcon icon)
    {
        using var scope = ImRaii.PushFont(Service.IconFont);
        ImGui.TextUnformatted(icon.ToIconString());
    }

    public static void HelpMarker(Func<string> helpText, FontAwesomeIcon icon = FontAwesomeIcon.InfoCircle) => M3Widgets.HelpMarker(helpText(), icon);
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void HelpMarker(string helpText, FontAwesomeIcon icon = FontAwesomeIcon.InfoCircle) => HelpMarker(() => helpText, icon);

    /// <summary>
    /// Draw rotated text at the current cursor position. The origin of rotation is the point on the left edge of the text's bounding box and at its vertical midpoint.
    /// </summary>
    /// <param name="text"></param>
    /// <param name="radians"></param>
    public static unsafe void TextRotated(ImU8String text, float radians)
    {
        var dl = ImGui.GetWindowDrawList();
        var ts = ImGui.CalcTextSize(text, false);
        var startVert = dl.VtxCurrentIdx;
        var screenPos = ImGui.GetCursorScreenPos();
        dl.AddText(screenPos - new Vector2(0, ts.Y * 0.5f), ImGui.GetColorU32(ImGuiCol.Text), text);

        var endVert = dl.VtxCurrentIdx;

        for (var i = (int)startVert; i < endVert; ++i)
        {
            ref var vert = ref dl.Handle->VtxBuffer.Ref(i);
            vert.Pos = Rotate(vert.Pos - screenPos, radians) + screenPos;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static Vector2 Rotate(Vector2 vec, float rad)
    {
        return new WDir(vec).Rotate(new Angle(rad)).ToVec2();
    }
}
