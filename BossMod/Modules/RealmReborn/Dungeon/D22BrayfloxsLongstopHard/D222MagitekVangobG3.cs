namespace BossMod.RealmReborn.Dungeon.D22BrayfloxsLongstopHard.D222MagitekVangobG3;

public enum OID : uint
{
    Boss = 0xAE9, // R=3.500
    IlluminatiGlider = 0xAEA, // R=0.700
    IlluminatiSoldier = 0xAEB, // R=0.700
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target
    AutoAttackAdd = 870, // IlluminatiGlider->player, no cast, single-target
    Career = 1918, // Boss->player, no cast, single-target
    BombToss = 1921, // IlluminatiGlider->location, 3.0s cast, range 6 circle
    NeedleBurst = 1924, // Boss->self, no cast, range 50 circle
    BarrelToss = 1926, // IlluminatiSoldier->location, no cast, range 1 circle
    CeruleumExplosion = 1927, // Helper->self, no cast, range 8 circle
    CermetDrill = 1939, // Boss->self, no cast, range 6+R width 5 rect
    GliderRam = 1929, // IlluminatiGlider->self, no cast, range 2 circle
    DrillCannons = 1940, // Boss->self, 2.0s cast, range 30+R width 5 rect
    Oversurge = 2177 // Boss->self, 5.0s cast, range 1+R circle
}

public enum IconID : uint
{
    Career = 1 // player->self
}

sealed class DrillCannons(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DrillCannons, new AOEShapeRect(33.5f, 2.5f));
sealed class CermetDrill(BossModule module) : Components.Cleave(module, (uint)AID.CermetDrill, new AOEShapeRect(9.5f, 2.5f));
sealed class NeedleBurst(BossModule module) : Components.RaidwideInstant(module, (uint)AID.NeedleBurst, 4.4d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.DrillCannons)
        {
            Activation = WorldState.FutureTime(Delay);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Oversurge)
        {
            Activation = default;
        }
    }

    public override void Update()
    {
        if (Activation != default && WorldState.CurrentTime > Activation.AddSeconds(1d))
        {
            Activation = default;
        }
    }
}
sealed class BombToss(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BombToss, 6f);
sealed class IlluminatiGlider(BossModule module) : Components.Adds(module, (uint)OID.IlluminatiGlider, 1);

sealed class Career(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeRect(60f, 3f), (uint)IconID.Career, (uint)AID.Career, 6.5d, damageType: AIHints.PredictedDamageType.Tankbuster);

sealed class CeruleumExplosion(BossModule module) : Components.GenericAOEs(module, (uint)AID.CeruleumExplosion)
{
    private static readonly AOEShapeCircle _shape = new(8f);
    private readonly List<WPos> _barrels = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.Oversurge)
        {
            return;
        }

        var activation = Module.CastFinishAt(spell, 0.9d);
        for (var i = 0; i < _barrels.Count; ++i)
        {
            _aoes.Add(new(_shape, _barrels[i], default, activation));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.BarrelToss:
                _barrels.Add(spell.TargetXZ);
                break;
            case (uint)AID.CeruleumExplosion:
                ++NumCasts;
                _barrels.Clear();
                _aoes.Clear();
                break;
        }
    }
}

sealed class D222MagitekVangobG3States : StateMachineBuilder
{
    public D222MagitekVangobG3States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DrillCannons>()
            .ActivateOnEnter<CermetDrill>()
            .ActivateOnEnter<NeedleBurst>()
            .ActivateOnEnter<BombToss>()
            .ActivateOnEnter<Career>()
            .ActivateOnEnter<CeruleumExplosion>()
            .ActivateOnEnter<IlluminatiGlider>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 20, NameID = 2549)]
public sealed class D222MagitekVangobG3(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-14f, -139.3f), new(-9.4f, -138.9f), new(-2.7f, -140.7f), new(3.4f, -144.2f), new(8.1f, -149.5f), new(12.5f, -160.3f), new(12.8f, -167.3f), new(10.1f, -171.5f), new(7.5f, -175f), new(5.3f, -178.5f), new(2.1f, -184.1f),
    new(-5.6f, -183f), new(-10f, -187.4f), new(-17.6f, -185.7f), new(-21.3f, -185.1f), new(-32.8f, -163.4f), new(-28.8f, -161f), new(-25.4f, -153.6f), new(-21.1f, -145.4f), new(-18.1f, -142f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}
