using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using System.Globalization;

namespace BossMod;

sealed unsafe class DebugMapEffect : IDisposable
{
    private readonly List<string> _history = [];
    private string _current = "";
    private bool deduplicate;

    private readonly EventSubscriptions _subscriptions;

    public DebugMapEffect(WorldState ws) => _subscriptions = new(
            ws.MapEffect.Subscribe(OnMapEffect),
            ws.LegacyMapEffect.Subscribe(OnLegacyMapEffect)
        );

    public void Dispose() => _subscriptions.Dispose();

    public void Draw()
    {
        if (ImGui.Button("Load effect list for current zone"))
        {
            var inst = EventFramework.Instance()->GetContentDirector();
            if (inst == null)
            {
                Service.Log($"no content director available");
                return;
            }
            var count = inst->MapEffects->ItemCount;
            for (var i = 0; i < count; ++i)
            {
                var item = inst->MapEffects->Items[i];
                var itemStr = $"LayoutId = {item.LayoutId:X}, State = {item.State:X}, Flags = {item.Flags:X}";
                Service.Log($"effect {i}: {{ {itemStr} }}");
            }
        }

        ImGui.SetNextItemWidth(100 * ImGuiHelpers.GlobalScale);
        ImGui.InputText("ii.ssssssss", ref _current, 12);
        ImGui.SameLine();
        if (ImGui.Button("Execute"))
        {
            ApplyMapEffect();
        }

        ImGui.SameLine();
        if (ImGui.Button("Clear history"))
        {
            _history.Clear();
        }

        using var hist = ImRaii.ListBox("History");
        if (hist)
        {
            foreach (var h in _history)
            {
                if (ImGui.Selectable(h, h == _current))
                {
                    _current = h;
                }
            }
        }
    }

    private void OnMapEffect(WorldState.OpMapEffect ec)
    {
        if (deduplicate)
        {
            deduplicate = false;
            return;
        }
        _history.Insert(0, $"{ec.Index:X2}.{ec.State:X8}");
    }

    private void OnLegacyMapEffect(WorldState.OpLegacyMapEffect ec)
    {
        var sb = new StringBuilder();
        foreach (var d in ec.Data)
        {
            if (sb.Length > 0)
            {
                sb.Append(' ');
            }

            sb.Append(d.ToString("X2"));
        }
        _history.Insert(0, $"{ec.Sequence:X2} {ec.Param:X2} [{sb}]");
    }

    private void ApplyMapEffect()
    {
        var parts = _current.Split('.');
        if (parts.Length != 2 || !byte.TryParse(parts[0], NumberStyles.HexNumber, null, out var index) || !uint.TryParse(parts[1], NumberStyles.HexNumber, null, out var state))
        {
            return;
        }

        _history.Remove(_current);
        _history.Insert(0, _current);
        var director = EventFramework.Instance()->DirectorModule.ActiveContentDirector;
        if (director == null)
        {
            Service.Log("No active content director, doing nothing");
            return;
        }
        deduplicate = true;
        director->ApplyMapEffect(index, (ushort)(state & 0xFFFF), (ushort)(state >> 16));
    }
}
