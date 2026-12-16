namespace BossMod.RealmReborn.Trial.T11ShivaH;

public enum OID : uint
{
    Boss = 0xC1C, // R=2.000
    IceSoldier = 0xC20, // R=1.900
    IcicleHelper = 0xC21, // R=0.500
    HailstormHelper = 0xC22, // R=0.500
    Helper = 0xC23 // R=0.500
}

public enum AID : uint
{
    AutoAttackSword = 2458, // Boss->player, no cast, single-target
    AutoAttackStaff = 2459, // Boss->player, no cast, single-target
    AutoAttackUnarmed = 2463, // Boss->player, no cast, single-target
    AutoAttackSoldier = 872, // IceSoldier->player, no cast, single-target

    FrostBlade = 2451, // Boss->self, no cast, single-target
    Melt = 2452, // Boss->self, no cast, single-target
    MeltStaff = 3199, // Boss->self, no cast, single-target
    FrostStaff = 2453, // Boss->self, no cast, single-target
    Icebrand = 2454, // Boss->self, no cast, range 12+R ?-degree cone
    HailstormVisual = 2455, // Boss->self, 3.0s cast, single-target
    Hailstorm = 2456, // HailstormHelper->players, 3.0s cast, range 6 circle
    Permafrost = 2457, // Boss->self, 0.7s cast, range 20 circle, raidwide, thin ice 1.2s later
    AbsoluteZero = 2460, // Boss->self, no cast, range 60+R circle
    DreamsOfIce = 2461, // Boss->self, 2.0s cast, single-target
    IcicleImpact = 2462, // IcicleHelper->self, 5.0s cast, range 10 circle
    HeavenlyStrike = 2464, // Boss->self, no cast, range 20 circle
    GlacierBash = 2465, // Boss->self, 3.0s cast, range 8+R ?-degree cone
    DiamondDust = 2466, // Boss->self, 9.0s cast, range 60+R circle
    DiamondDustHelper = 3094, // HailstormHelper->self, 9.0s cast, range 60+R circle
    DiamondDustFreeze = 2442 // Boss->players, no cast, range 60 circle
}

public enum IconID : uint
{
    Hailstorm = 29 // player->self
}

public enum SID : uint
{
    DeepFreeze = 487, // Boss->player, extra=0x1, after diamond dust
    ThinIce = 604, // none->player, extra=0xC8, 5s after permafrost, any step slides you ~20y
    ThinIceAlt = 905 // Having trouble maintaining a solid foothold upon ice-covered ground.
}

sealed class IcicleImpact(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IcicleImpact, 10f, 5);
sealed class Hailstorm(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Hailstorm, (uint)AID.Hailstorm, 6f, 3.1d);
sealed class GlacierBash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GlacierBash, new AOEShapeCone(10f, 60f.Degrees()));
sealed class DiamondDust(BossModule module) : Components.RaidwideCast(module, (uint)AID.DiamondDust);
sealed class DiamondDustFreeze(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.DiamondDust, (uint)AID.DiamondDustFreeze, 4.9d);

sealed class Icebrand(BossModule module) : Components.Cleave(module, (uint)AID.Icebrand, new AOEShapeCone(14f, 60f.Degrees()))
{
    private bool _active;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.FrostBlade)
        {
            _active = true;
        }
        else if (spell.Action.ID == WatchedAction)
        {
            _active = false;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_active)
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_active)
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_active)
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }
}

sealed class Permafrost(BossModule module) : Components.StayMove(module)
{
    private static bool IsThinIce(uint id) => id is (uint)SID.ThinIce or (uint)SID.ThinIceAlt;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (IsThinIce(status.ID) && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = new(Requirement.Stay2, WorldState.CurrentTime);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (IsThinIce(status.ID) && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            PlayerStates[slot] = default;
        }
    }
}

sealed class ArenaChange(BossModule module) : BossComponent(module)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DiamondDust)
        {
            Arena.Bounds = T11ShivaH.FrozenEdgeArena;
        }
    }
}

sealed class T11ShivaHStates : StateMachineBuilder
{
    public T11ShivaHStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<IcicleImpact>()
            .ActivateOnEnter<Hailstorm>()
            .ActivateOnEnter<GlacierBash>()
            .ActivateOnEnter<DiamondDust>()
            .ActivateOnEnter<DiamondDustFreeze>()
            .ActivateOnEnter<Icebrand>()
            .ActivateOnEnter<Permafrost>()
            .ActivateOnEnter<ArenaChange>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 79, NameID = 2994)]
public sealed class T11ShivaH(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    public static readonly ArenaBoundsCircle FrozenEdgeArena = new(15f);

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID == (uint)OID.IceSoldier)
            {
                e.Priority = 1;
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.IceSoldier));
    }
}
