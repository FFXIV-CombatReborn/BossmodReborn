using System.Reflection;
using System.Threading;

namespace BossMod;

public static class Integrity
{
    public sealed record class Violation(string Source, string Detail);

    private static readonly Assembly _own = typeof(Integrity).Assembly;
    private static Violation? _current;

    public static Violation? Current => _current;

    public static bool IsOwn(Type? type) => type?.Assembly == _own;

    public static bool Accept(Type type, params ReadOnlySpan<Delegate> callbacks)
    {
        if (!IsOwn(type))
        {
            Report(type.Assembly, $"{type.FullName} was added from outside BossMod Reborn");
            return false;
        }

        var len = callbacks.Length;
        for (var i = 0; i < len; ++i)
        {
            var method = callbacks[i].Method;
            if (method.Module.Assembly != _own)
            {
                Report(method.Module.Assembly, $"{type.FullName} was replaced from outside BossMod Reborn");
                return false;
            }
        }
        return true;
    }

    public static void Report(Assembly? source, string detail)
    {
        var name = source?.GetName().Name ?? "";
        if (Interlocked.CompareExchange(ref _current, new(name, detail), null) == null)
        {
            Service.Log($"[Integrity] {detail} (source: {name})");
        }
    }
}
