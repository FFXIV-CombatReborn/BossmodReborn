namespace BossMod.RealmReborn.Dungeon.D22BrayfloxsLongstopHard.D223GobmachineG6;

public enum OID : uint
{
    Boss = 0xAEC, // R=4.000
    IlluminatiSoldier = 0xAB4, // R=0.700
    IlluminatiSniper = 0xAED, // R=0.700
    Bomb = 0xAEE, // R=0.400
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    GoblinRush = 1920, // IlluminatiSoldier->players, no cast, single-target
    Scramble = 1928, // Boss->self, no cast, single-target
    AutoAttack = 1930, // Boss->self, no cast, range 6+R width 5 rect
    FlameThrower = 1931, // Boss->self, no cast, range 8+R 120.000-degree cone
    CarpetBomb = 1933, // Boss->self, no cast, single-target
    Burst = 1935, // Bomb->self, 1.0s cast, range 12 circle
    HitAndRun = 1942, // Helper->player, no cast, single-target
    SniperShot = 2190 // IlluminatiSniper->player, no cast, single-target
}

sealed class AutoAttack(BossModule module) : Components.Cleave(module, (uint)AID.AutoAttack, new AOEShapeRect(10f, 2.5f));
sealed class FlameThrower(BossModule module) : Components.Cleave(module, (uint)AID.FlameThrower, new AOEShapeCone(12f, 60f.Degrees()));
sealed class IlluminatiAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.IlluminatiSoldier, (uint)OID.IlluminatiSniper], 1);

sealed class CarpetBomb(BossModule module) : Components.GenericAOEs(module, (uint)AID.Burst)
{
    private static readonly AOEShapeCircle _shape = new(12f);
    private readonly List<(Actor Bomb, DateTime Activation)> _bombs = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var count = _bombs.Count;
        if (count == 0)
        {
            return [];
        }

        var limit = WorldState.FutureTime(5d);
        for (var i = 0; i < count; ++i)
        {
            var b = _bombs[i];
            _aoes.Add(new(_shape, b.Bomb.Position, default, b.Activation, risky: b.Activation < limit));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Bomb)
        {
            _bombs.Add((actor, WorldState.FutureTime(15.9d)));
        }
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Burst)
        {
            ++NumCasts;
            Remove(caster);
        }
    }

    private void Remove(Actor actor)
    {
        for (var i = _bombs.Count - 1; i >= 0; --i)
        {
            if (_bombs[i].Bomb == actor)
            {
                _bombs.RemoveAt(i);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_bombs.Count != 0)
        {
            hints.Add("Hit the bombs to knock them away!");
        }
    }
}

sealed class D223GobmachineG6States : StateMachineBuilder
{
    public D223GobmachineG6States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AutoAttack>()
            .ActivateOnEnter<FlameThrower>()
            .ActivateOnEnter<IlluminatiAdds>()
            .ActivateOnEnter<CarpetBomb>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 20, NameID = 2547)]
public sealed class D223GobmachineG6(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-28f, -218.8f), new(-20.8f, -221.5f), new(-16f, -225f), new(-9.8f, -232.1f), new(-9f, -235.3f), new(-9.9f, -241.9f), new(-12.7f, -249.8f), new(-18f, -254.4f), new(-28f, -257.6f), new(-35.1f, -256.6f),
    new(-40.1f, -254.3f), new(-46.4f, -245.6f), new(-47.4f, -242.2f), new(-46.2f, -230.4f), new(-39.8f, -222.9f), new(-37.2f, -221.1f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}
