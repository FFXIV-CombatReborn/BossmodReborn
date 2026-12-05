using Dalamud.Game.ClientState.Keys;

namespace BossMod.AI;

internal sealed partial class Broadcast
{
    private readonly AIConfig _config = Service.Config.Get<AIConfig>();
    private readonly List<(VirtualKey, bool)> _broadcasts = [
        (VirtualKey.F10, false), // target focus
        (VirtualKey.T, false), // target target's target
        (VirtualKey.G, false), // mount
        (VirtualKey.SPACE, false), // jump
        (VirtualKey.NUMPAD0, false), // interact
        (VirtualKey.NUMPAD2, false), // menu navigation
        (VirtualKey.NUMPAD4, false), // menu navigation
        (VirtualKey.NUMPAD6, false), // menu navigation
        (VirtualKey.NUMPAD8, false), // menu navigation
    ];

    public void Update()
    {
        if (!_config.BroadcastToSlaves)
        {
            return;
        }

        List<IntPtr>? slaves = null;
        for (var i = 0; i < _broadcasts.Count; ++i)
        {
            var vk = _broadcasts[i].Item1;
            var pressed = (GetKeyState((int)vk) & 0x8000) == 0x8000;
            if (pressed != _broadcasts[i].Item2)
            {
                slaves ??= EnumerateSlaves();
                foreach (var w in slaves)
                {
                    Service.Log($"Broadcast: {vk} to {w}");
                    PostMessageW(w, pressed ? 0x0100u : 0x0101u, (ulong)vk, 0);
                }
                _broadcasts[i] = (vk, pressed);
            }
        }
    }

    public static void BroadcastKeypress(VirtualKey vk)
    {
        foreach (var w in EnumerateSlaves())
        {
            SendKeypress(w, vk);
        }
    }

    private static void SendKeypress(IntPtr hwnd, VirtualKey vk)
    {
        PostMessageW(hwnd, 0x0100, (ulong)vk, 0);
        PostMessageW(hwnd, 0x0101, (ulong)vk, 0);
    }

    private static List<IntPtr> EnumerateSlaves()
    {
        List<IntPtr> res = [];
        var active = GetActiveWindow();
        var activeName = WindowName(active);
        if (activeName.Length == 0)
        {
            return res;
        }

        _ = EnumWindows((hwnd, lparam) =>
        {
            if (hwnd != active && !IsIconic(hwnd) && WindowNameMatches(hwnd, activeName))
            {
                res.Add(hwnd);
            }

            return true;
        }, IntPtr.Zero);
        return res;
    }

    private static unsafe string WindowName(IntPtr hwnd)
    {
        var size = GetWindowTextLengthW(hwnd);
        if (size <= 0)
        {
            return "";
        }

        Span<char> buf = size < 256 ? stackalloc char[256] : new char[size + 1];
        fixed (char* pbuf = buf)
        {
            var len = GetWindowTextW(hwnd, pbuf, buf.Length);
            return len > 0 ? new(pbuf, 0, len) : "";
        }
    }

    private static unsafe bool WindowNameMatches(IntPtr hwnd, string target)
    {
        var size = GetWindowTextLengthW(hwnd);
        if (size != target.Length)
        {
            return false;
        }

        Span<char> buf = size < 256 ? stackalloc char[256] : new char[size + 1];
        fixed (char* pbuf = buf)
        {
            var len = GetWindowTextW(hwnd, pbuf, buf.Length);
            return len == target.Length && buf[..len].SequenceEqual(target);
        }
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [LibraryImport("user32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);

    [LibraryImport("user32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(IntPtr hWnd);

    [LibraryImport("user32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static unsafe partial int GetWindowTextW(IntPtr hWnd, char* strText, int maxCount);

    [LibraryImport("user32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int GetWindowTextLengthW(IntPtr hWnd);

    [LibraryImport("user32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial IntPtr GetActiveWindow();

    [LibraryImport("user32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessageW(IntPtr hWnd, uint msg, ulong wparam, ulong lparam);

    [LibraryImport("user32.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial short GetKeyState(int keyCode);
}
