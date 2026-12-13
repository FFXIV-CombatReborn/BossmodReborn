namespace BossMod.RealmReborn.Dungeon.D22BrayfloxsLongstopHard.D221IlluminatiCommander;

public enum OID : uint
{
    Boss = 0xAE7, // R=1.400
    IlluminatiSniper = 0xAE8, // R=0.700
    HotCrossBomb = 0xAF0, // R=0.400
    Helper = 0x19A // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    Burst = 1923, // Helper->self, 2.5s cast, range 50+R width 3 rect
    GoblinRush = 2181, // Boss->players, no cast, single-target
    BombToss = 2182, // Boss->location, 3.5s cast, range 6 circle
    SniperShot = 2190 // IlluminatiSniper->player, no cast, single-target
}

public enum TetherID : uint
{
    Sniper = 84, // IlluminatiSniper->player
}

sealed class Burst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Burst, new AOEShapeRect(50.5f, 1.5f));
sealed class BombToss(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BombToss, 6f);

sealed class HotCrossBombs(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCross _shape = new(50f, 1.5f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.HotCrossBomb)
        {
            _aoes.Add(new(_shape, actor.Position, default, WorldState.FutureTime(4.8d), actorID: actor.InstanceID));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.Burst)
        {
            return;
        }

        var pos = caster.Position;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            var o = _aoes[i].Origin;
            if (Math.Abs(o.X - pos.X) < 0.5f || Math.Abs(o.Z - pos.Z) < 0.5f)
            {
                _aoes.RemoveAt(i);
            }
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID != (uint)OID.HotCrossBomb)
        {
            return;
        }

        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID == actor.InstanceID)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class IlluminatiSniper(BossModule module) : Components.Adds(module, (uint)OID.IlluminatiSniper, 1);

sealed class D221IlluminatiCommanderStates : StateMachineBuilder
{
    public D221IlluminatiCommanderStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<BombToss>()
            .ActivateOnEnter<HotCrossBombs>()
            .ActivateOnEnter<IlluminatiSniper>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 20, NameID = 2548)]
public sealed class D221IlluminatiCommander(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(105f, -45f), new(118.5f, -45f), new(127.5f, -37f), new(130f, -26.5f), new(130f, -17f), new(122f, -8f), new(107.5f, -7.5f), new(100.5f, -15.5f), new(98f, -23.5f), new(99f, -35.5f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}
