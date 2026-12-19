using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod.Autorotation;

public sealed class UIRotationModule
{
    public static void DescribeModule(Type type, RotationModuleDefinition definition)
    {
        ImGui.TextUnformatted(definition.DisplayName);
        ImGui.TextUnformatted(definition.Description);
        ImGui.TextUnformatted(Loc.F("L{0}-{1} {2}", definition.MinLevel, definition.MaxLevel, string.Join(" ", GetClasses(definition))));
        ImGui.TextUnformatted(Loc.F("Author/contributors: {0}", definition.Author));
        ImGui.TextUnformatted(Loc.F("Quality: {0}/{1} {2}", (int)definition.Quality, (int)RotationModuleQuality.Count - 1, GeneratedEnumMetadata.For(definition.Quality).Attribute<PropertyDisplayAttribute>()?.Label ?? ""));
        using (ImRaii.Disabled())
        {
            ImGui.TextUnformatted(Loc.F("Class: {0}", type.FullName));
            ImGui.TextUnformatted(Loc.F("Order group: {0}", definition.Order));
        }
    }

    private static Class[] GetClasses(RotationModuleDefinition definition)
    {
        var classes = definition.Classes.SetBits();
        var len = classes.Length;
        var strings = new Class[len];
        for (var i = 0; i < len; ++i)
        {
            strings[i] = (Class)classes[i];
        }
        return strings;
    }
}
