namespace BossMod.Stormblood.Dungeon.D12SwallowsCompass.D123QitianDasheng;

public enum OID : uint
{
    Boss = 0x21D9,
    ShadowOfTheSage = 0x21DA,
    Adds = 0x2232,
    Helper = 0x18D6
}

public enum AID : uint
{
    AutoAttack = 871,
    AutoAttackAdd = 870,
    TheShortEnd = 11174,
    TheLongEnd = 11175,
    BothEndsOut = 11176,
    BothEndsIn = 11177,
    MountHuaguo = 11178,
    FiveFingeredPunishment = 11179,
    Teleport = 11180,
    TheLongEndShadow = 11181,
    BothEndsOutShadow = 11182,
    BothEndsInShadow = 11183,
    FiveFingeredPunishmentShadow = 11184,
    SecondHeaven = 11185,
    SplittingHairs = 11186,
    SplittingHairsShadow = 11187,
    EqualOfHeaven = 11188,
    TheShortEndShadow = 11527,
    MountHuaguoShadow = 11528
}

public enum IconID : uint
{
    FiveFingeredPunishment = 62
}

public enum TetherID : uint
{
    TheLongEnd = 41
}

sealed class TheShortEnd(BossModule module) : Components.SingleTargetCasts(module, [(uint)AID.TheShortEnd, (uint)AID.TheShortEndShadow]);
sealed class TheLongEnd(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeRect(62.4f, 3f), (uint)TetherID.TheLongEnd, activationDelay: 5.1d);
sealed class BothEndsOut(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BothEndsOut, (uint)AID.BothEndsOutShadow], 8f);
sealed class BothEndsIn(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BothEndsIn, (uint)AID.BothEndsInShadow], new AOEShapeDonut(6f, 40f));
sealed class MountHuaguo(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.MountHuaguo, (uint)AID.MountHuaguoShadow]);
sealed class FiveFingeredPunishment(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.FiveFingeredPunishment, 6f, 4, 4);
sealed class FiveFingeredPunishmentShadow(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.FiveFingeredPunishmentShadow, 6f, 4, 4);
sealed class SecondHeaven(BossModule module) : Components.RaidwideCast(module, (uint)AID.SecondHeaven);
sealed class EqualOfHeaven(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EqualOfHeaven, 4f);

sealed class TheLongEndKnockback(BossModule module) : Components.GenericKnockback(module, (uint)AID.TheLongEnd, stopAtWall: false)
{
    private static readonly AOEShapeRect _shape = new(62.4f, 3f);
    private Actor? _source;
    private Actor? _target;
    private DateTime _activation;
    private readonly Knockback[] _kb = new Knockback[1];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_source == null || _target == null)
            return [];
        _kb[0] = actor == _target
            ? new(_source.Position, 20f, _activation)
            : new(_source.Position, 20f, _activation, _shape, Angle.FromDirection(_target.Position - _source.Position));
        return _kb;
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.TheLongEnd && source.OID == (uint)OID.Boss)
        {
            _source = source;
            _target = WorldState.Actors.Find(tether.Target);
            _activation = WorldState.FutureTime(5.1d);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (source == _source && tether.ID == (uint)TetherID.TheLongEnd)
        {
            _source = null;
            _target = null;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.TheLongEnd)
        {
            _source = null;
            _target = null;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_source != null && _target == actor && !IsImmune(slot, _activation))
            hints.AddForbiddenZone(new SDKnockbackInCircleAwayFromOrigin(Arena.Center, _source.Position, 20f, 19.5f), _activation);
    }
}

sealed class BothEndsOutKnockback(BossModule module) : Components.SimpleKnockbackGroups(module, [(uint)AID.BothEndsOut, (uint)AID.BothEndsOutShadow], 30f, shape: new AOEShapeCircle(8f), stopAtWall: false)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints) { }
}

sealed class D123QitianDashengStates : StateMachineBuilder
{
    public D123QitianDashengStates(BossModule module) : base(module)
    {
        SimplePhase(default, id => SimpleState(id, 10000f, "Enrage")
            .ActivateOnEnter<TheShortEnd>()
            .ActivateOnEnter<TheLongEnd>()
            .ActivateOnEnter<TheLongEndKnockback>()
            .ActivateOnEnter<BothEndsOut>()
            .ActivateOnEnter<BothEndsOutKnockback>()
            .ActivateOnEnter<BothEndsIn>()
            .ActivateOnEnter<MountHuaguo>()
            .ActivateOnEnter<FiveFingeredPunishment>()
            .ActivateOnEnter<FiveFingeredPunishmentShadow>()
            .ActivateOnEnter<SecondHeaven>()
            .ActivateOnEnter<EqualOfHeaven>(), "Single phase")
            .Raw.Update = () =>
            {
                if (!module.PrimaryActor.IsDeadOrDestroyed)
                    return false;
                var shadows = module.Enemies((uint)OID.ShadowOfTheSage);
                var count = shadows.Count;
                for (var i = 0; i < count; ++i)
                    if (!shadows[i].IsDeadOrDestroyed)
                        return false;
                return true;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 536, NameID = 7203)]
public sealed class D123QitianDasheng(WorldState ws, Actor primary) : BossModule(ws, primary, new(15f, -245f), new ArenaBoundsCircle(19.5f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.ShadowOfTheSage));
        Arena.Actors(Enemies((uint)OID.Adds));
    }
}
