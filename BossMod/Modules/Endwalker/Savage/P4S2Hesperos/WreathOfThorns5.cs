namespace BossMod.Endwalker.Savage.P4S2Hesperos;

// state related to act 5 (finale) wreath of thorns
sealed class WreathOfThorns5(BossModule module) : BossComponent(module)
{
    private readonly List<ulong> _playersOrder = [];
    private readonly List<Actor> _towersOrder = [];
    private int _castsDone;

    private const float _impulseAOERadius = 5;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var order = _playersOrder.IndexOf(actor.InstanceID);
        if (order >= 0)
        {
            hints.Add($"Order: {order + 1}", false);

            if (order >= _castsDone && order < _towersOrder.Count)
            {
                hints.Add("Soak tower!", !actor.Position.InCircle(_towersOrder[order].Position, P4S2.WreathTowerRadius));
            }
        }

        if (_playersOrder.Count < 8)
        {
            hints.Add("Spread!", Raid.WithoutSlot(false, true, true).AnyInRadiusExcluding(actor, _impulseAOERadius));
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var sb = new StringBuilder();
        for (var i = _castsDone; i < _playersOrder.Count; ++i)
        {
            if (i > _castsDone)
            {
                sb.Append(" -> ");
            }

            sb.Append(WorldState.Actors.Find(_playersOrder[i])?.Name ?? "???");
        }
        hints.Add($"Order: {sb}");
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var order = _playersOrder.IndexOf(pc.InstanceID);
        if (order >= _castsDone && order < _towersOrder.Count)
        {
            Arena.ZoneCircleOutline(_towersOrder[order].Position, P4S2.WreathTowerRadius, Colors.Safe);
        }

        var pcTetherTarget = WorldState.Actors.Find(pc.Tether.Target);
        if (pcTetherTarget != null)
        {
            Arena.AddLine(pc.Position, pcTetherTarget.Position, pc.Tether.ID == (uint)TetherID.WreathOfThorns ? Colors.Danger : Colors.Safe);
        }

        if (_playersOrder.Count < 8)
        {
            Arena.ZoneCircleOutline(pc.Position, _impulseAOERadius, Colors.Danger);
            foreach (var player in Raid.WithoutSlot(false, true, true))
            {
                if (player == pc)
                {
                    continue;
                }
                var isindanger = player.Position.InCircle(pc.Position, _impulseAOERadius);
                Arena.Actor(player, isindanger ? Colors.PlayerInteresting : Colors.PlayerGeneric, drawWorld: isindanger ? true : null);
            }
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (source.OID == (uint)OID.Helper)
        {
            _towersOrder.Add(source);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.FleetingImpulseAOE:
                _playersOrder.Add(spell.MainTargetID);
                break;
            case (uint)AID.AkanthaiExplodeTower:
                ++_castsDone;
                break;
        }
    }
}
