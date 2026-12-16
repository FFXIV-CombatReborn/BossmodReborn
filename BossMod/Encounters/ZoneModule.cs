using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod;

public abstract class ZoneModule(WorldState ws) : IDisposable
{
    public readonly WorldState World = ws;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
    }

    public virtual void Update() { }
    public virtual bool WantDrawHints() => false; // return true if it wants to draw hints (higher priority than inactive boss modules, but lower priority than active)
    public virtual List<string> CalculateGlobalHints() => [];
    public virtual bool RunDuringBossEncounter => false;
    public virtual void CalculateAIHints(int playerSlot, Actor player, AIHints hints) { } // note: this is called after framework automatically fills auto-detected hints
    public virtual bool WantDrawExtra() => false; // return true if it wants to draw something in a separate window
    public virtual void DrawExtra() { }
    public virtual string WindowName() => "";

    public virtual void OnWindowClose() { }

    public void DrawGlobalHints()
    {
        using var color = ImRaii.PushColor(ImGuiCol.Text, RebornUI.MaterialUI.TextColor(Colors.TextColor11));
        var hints = CalculateGlobalHints();
        var count = hints.Count;
        for (var i = 0; i < count; ++i)
        {
            UIText.DrawHint(hints[i], BossModuleManager.Config);
            //ImGui.SameLine();
        }
        //ImGui.NewLine();
    }
}
