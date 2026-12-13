namespace BossMod.RealmReborn.Dungeon.D23HullbreakerIsle.D233Kraken;

public enum OID : uint
{
    Boss = 0xB9A, // R=18.000
    Tentacle = 0xB9B, // R=7.500
    KrakensArm = 0xB9C, // R=7.200
    Waterspout = 0xB9D, // R=1.000
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    WallopArm = 2209, // KrakensArm->self, no cast, range 26+R width 8 rect
    ClearoutArm = 2210, // KrakensArm->self, 4.0s cast, range 13+R ?-degree cone
    InkBlot = 2212, // Boss->location, 3.0s cast, range 5 circle
    InkBlotHelper = 2213, // Helper->location, no cast, range 3 circle
    Seize = 2215, // Tentacle->player, no cast, single-target
    Hurl = 2216, // Tentacle->player, no cast, single-target
    WaterCannon = 2217, // Tentacle->player, no cast, single-target
    Clearout = 2218, // Tentacle->self, 4.0s cast, range 13+R ?-degree cone
    Wallop = 2219, // Tentacle->player, no cast, single-target
    WorldsEnd = 2220, // Waterspout->self, no cast, range 23+R circle
    Ink = 2318 // Boss->player, no cast, single-target
}

public enum IconID : uint
{
    Waterspout = 7 // player->self
}

public enum SID : uint
{
    Suppuration = 375, // player, +1 stack per spout jump (max HP down, damage taken up)
    Fetters = 504, // Tentacle->player, extra=0x18
}

sealed class InkBlot(BossModule module) : Components.SimpleAOEs(module, (uint)AID.InkBlot, 5f);
sealed class Clearout(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Clearout, (uint)AID.ClearoutArm], new AOEShapeCone(20.5f, 60f.Degrees()));
sealed class WallopArm(BossModule module) : Components.Cleave(module, (uint)AID.WallopArm, new AOEShapeRect(33.2f, 4f), [(uint)OID.KrakensArm]);
sealed class KrakenAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Tentacle, (uint)OID.KrakensArm], 1);

sealed class WaterspoutBait(BossModule module) : Components.BaitAwayIcon(module, 24f, (uint)IconID.Waterspout, default, 10.5d)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Waterspout && CurrentBaits.Count != 0)
        {
            CurrentBaits.RemoveAt(0);
        }
    }
}

sealed class WorldsEnd(BossModule module) : Components.GenericAOEs(module, (uint)AID.WorldsEnd)
{
    private static readonly AOEShapeCircle _shape = new(24f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Waterspout)
        {
            _aoes.Add(new(_shape, actor.Position, default, WorldState.FutureTime(10.4d), actorID: actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.WorldsEnd)
        {
            ++NumCasts;
            Remove(caster);
        }
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor);

    private void Remove(Actor actor)
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID == actor.InstanceID)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class D233KrakenStates : StateMachineBuilder
{
    public D233KrakenStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<InkBlot>()
            .ActivateOnEnter<Clearout>()
            .ActivateOnEnter<WallopArm>()
            .ActivateOnEnter<KrakenAdds>()
            .ActivateOnEnter<WaterspoutBait>()
            .ActivateOnEnter<WorldsEnd>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 23, NameID = 2904)]
public sealed class D233Kraken(WorldState ws, Actor primary) : BossModule(ws, primary, new(-353f, 33f), new ArenaBoundsSquare(38f))
{
    protected override bool CheckPull() => IsAnyActorInCombat([(uint)OID.Tentacle, (uint)OID.KrakensArm]);
}
