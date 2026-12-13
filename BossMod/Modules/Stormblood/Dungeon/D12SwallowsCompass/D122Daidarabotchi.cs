namespace BossMod.Stormblood.Dungeon.D12SwallowsCompass.D122Daidarabotchi;

public enum OID : uint
{
    Boss = 0x21D8, // R=12.000
    Helper = 0x18D6, // R=0.500
    MudPitSmall = 0x1EA98A, // R=0.500
    MudPitMedium = 0x1EA98B, // R=0.500
    MudPitLarge = 0x1EA98C // R=0.500
}

public enum AID : uint
{
    AutoAttack = 11473, // Boss->player, no cast, single-target
    GreaterPalmVisualRight = 11163, // Boss->self, no cast, single-target
    GreaterPalmVisualLeft = 11164, // Boss->self, no cast, single-target
    GreaterPalmRight = 11165, // Helper->self, 4.5s cast, range 40+R width 20 rect
    GreaterPalmLeft = 11166, // Helper->self, 4.5s cast, range 40+R width 20 rect
    TributaryVisual = 11167, // Boss->self, 4.0s cast, single-target
    Tributary = 11168, // Helper->self, 3.0s cast, range 40+R 30.000-degree cone
    MirageFirst = 11169, // Helper->location, 4.0s cast, range 4 circle
    MirageRest = 11170, // Helper->location, no cast, range 4 circle
    MythmakerVisual = 11171, // Boss->self, no cast, single-target
    Mythmaker = 11172, // Helper->self, no cast, range 40+R circle
    MountainFalls = 11173 // Helper->player, 5.0s cast, range 8 circle
}

public enum IconID : uint
{
    Mirage = 1, // player->self
    MountainFalls = 135 // player->self
}

sealed class Tributary(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Tributary, new AOEShapeCone(40.5f, 15f.Degrees()));
sealed class MountainFalls(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.MountainFalls, 8f);
sealed class Mirage(BossModule module) : Components.StandardChasingAOEs(module, 4f, (uint)AID.MirageFirst, (uint)AID.MirageRest, 5f, 1d, 5, true, (uint)IconID.Mirage);
sealed class Mythmaker(BossModule module) : Components.RaidwideInstant(module, (uint)AID.Mythmaker, 5.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.MythmakerVisual)
        {
            Activation = WorldState.FutureTime(Delay);
        }
    }
}

sealed class GreaterPalm(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.GreaterPalmRight, (uint)AID.GreaterPalmLeft], new AOEShapeRect(40.5f, 10f));

sealed class MudPit(BossModule module) : Components.GenericAOEs(module, default, "GTFO from mud!")
{
    private static readonly AOEShapeCircle _small = new(8f);
    private static readonly AOEShapeCircle _medium = new(11f);
    private static readonly AOEShapeCircle _large = new(14f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void Update()
    {
        if (FindActive((uint)OID.MudPitLarge) is { } large)
        {
            _aoe = [new(_large, large.Position)];
        }
        else if (FindActive((uint)OID.MudPitMedium) is { } medium)
        {
            _aoe = [new(_medium, medium.Position)];
        }
        else if (FindActive((uint)OID.MudPitSmall) is { } small)
        {
            _aoe = [new(_small, small.Position)];
        }
        else
        {
            _aoe = [];
        }
    }

    private Actor? FindActive(uint oid)
    {
        var zones = Module.Enemies(oid);
        var count = zones.Count;
        for (var i = 0; i < count; ++i)
        {
            var z = zones[i];
            if (!z.IsDeadOrDestroyed && z.EventState != 7)
            {
                return z;
            }
        }
        return null;
    }
}

sealed class D122DaidarabotchiStates : StateMachineBuilder
{
    public D122DaidarabotchiStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Tributary>()
            .ActivateOnEnter<MountainFalls>()
            .ActivateOnEnter<Mirage>()
            .ActivateOnEnter<Mythmaker>()
            .ActivateOnEnter<GreaterPalm>()
            .ActivateOnEnter<MudPit>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 536, NameID = 7202)]
public sealed class D122Daidarabotchi(WorldState ws, Actor primary) : BossModule(ws, primary, new(25.82f, 314.5f), new ArenaBoundsCircle(19.5f));
