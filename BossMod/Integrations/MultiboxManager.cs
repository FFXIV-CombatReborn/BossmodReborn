using Dalamud.Game.Chat;
using Dalamud.Game.Text;

namespace BossMod;

internal sealed class MultiboxManager : IDisposable
{
    private readonly WorldState _ws;

    public MultiboxManager(WorldState ws)
    {
        _ws = ws;
        Service.ChatGui.ChatMessage += OnChatMessage;
    }

    public void Dispose() => Service.ChatGui.ChatMessage -= OnChatMessage;

    private void OnChatMessage(IHandleableChatMessage chatMessage)
    {
        if (chatMessage.LogKind == XivChatType.Echo && chatMessage.Message.TextValue == "test")
        {
            var leader = Math.Max(0, _ws.Party.FindSlot(_ws.Party.Members[0].InstanceId));
#if DEBUG
            var config = Service.Config;
            if (config.TryFind("ai.LooseFollowSlot", out var slot) && config.TryFind("ai.LooseFollow", out var follow))
            {
                config.SetTemporary("multibox", slot, leader);
                config.SetTemporary("multibox", follow, true);
            }
#endif
        }
    }
}
