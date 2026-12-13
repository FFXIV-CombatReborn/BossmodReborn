namespace BossMod.RealmReborn.Dungeon.D23HullbreakerIsle.D231Sasquatch;

public enum OID : uint
{
    Boss = 0xB98, // R=3.000
    SmallfootSifaka = 0xB99 // R=0.840
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    AutoAttackAdd = 872, // SmallfootSifaka->player, no cast, single-target
    RipeBanana = 2204, // Boss->self, no cast, single-target
    Browbeat = 2205, // Boss->player, no cast, single-target
    StoolPelt = 2206, // Boss->location, 2.5s cast, range 5 circle
    ChestThump = 2207, // Boss->self, no cast, range 50+R circle
    Streak = 2208 // Boss->players, no cast, width 6 rect charge
}

public enum IconID : uint
{
    Streak = 1 // player->self
}

public enum SID : uint
{
    VulnerabilityDown = 350, // none->Boss, extra=0x0
    DamageUp = 443, // boss, a stack per banana eaten
}

sealed class StoolPelt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.StoolPelt, 5f);
sealed class SmallfootSifaka(BossModule module) : Components.Adds(module, (uint)OID.SmallfootSifaka, 1);
sealed class Streak(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeRect(50f, 3f), (uint)IconID.Streak, (uint)AID.Streak, 4.7d);

sealed class ChestThump(BossModule module) : Components.CastCounter(module, (uint)AID.ChestThump)
{
    private bool _active;
    private DateTime _next;

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor == Module.PrimaryActor)
        {
            _active = modelState == 4;
            _next = _active ? WorldState.FutureTime(0.9d) : default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            if (_active)
            {
                _next = WorldState.FutureTime(6.1d);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_active)
        {
            hints.Add("Stacking raidwides, drop bananas on the boss to interrupt!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_active && _next != default)
        {
            hints.AddPredictedDamage(Raid.WithSlot().Mask(), _next);
        }
    }
}

sealed class D231SasquatchStates : StateMachineBuilder
{
    public D231SasquatchStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<StoolPelt>()
            .ActivateOnEnter<SmallfootSifaka>()
            .ActivateOnEnter<Streak>()
            .ActivateOnEnter<ChestThump>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 23, NameID = 2901)]
public sealed class D231Sasquatch(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(212.5f, -33.5f), new(230f, -33.5f), new(232f, -31f), new(236.5f, -29f), new(239.5f, -23.5f), new(241f, -17.5f), new(241f, -6.5f), new(239.5f, -0.5f), new(234.5f, 3f), new(229.5f, 11f), new(228f, 11.5f),
    new(215f, 11.5f), new(213.5f, 9.5f), new(208.5f, 7.5f), new(200.5f, 0f), new(198.5f, -8f), new(199.5f, -12f), new(198.5f, -16f), new(200.5f, -23.5f), new(206.5f, -27.5f), new(208f, -32.5f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}
