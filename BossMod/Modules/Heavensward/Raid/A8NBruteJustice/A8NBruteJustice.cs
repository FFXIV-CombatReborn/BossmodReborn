namespace BossMod.Heavensward.Raid.A8NBruteJustice;

public enum OID : uint
{
    Boss = 0x15DD, // R5.400, x1
    Helper = 0x15DF, // R0.500, x34 (spawn during fight), mixed types
    Exit = 0x1E850B, // R0.500, x1, EventObj type
    Actor1e9fc8 = 0x1E9FC8, // R2.000, x1, EventObj type
    Exit1 = 0x1E9941, // R2.000, x1, EventObj type
    Actor1e8536 = 0x1E8536, // R2.000, x1, EventObj type
    Actor1e9fcd = 0x1E9FCD, // R2.000, x1, EventObj type
    Blaster = 0x15D8, // R2.250, x0 (spawn during fight)
    Vortexer = 0x15DA, // R2.250, x0 (spawn during fight)
    SteamBomb = 0x15DE, // R1.000, x0 (spawn during fight)
    IceVoidzone = 0x1E958D, // R0.500, x0 (spawn during fight), EventObj type
    Brawler = 0x15DC, // R2.250, x0 (spawn during fight)
    SludgeVoidzone = 0x1E958C, // R0.500, x0 (spawn during fight), EventObj type
    Swindler = 0x15DB, // R2.250, x0 (spawn during fight)
    Onslaughter = 0x15D4, // R6.400, x0 (spawn during fight)
    BlasterMirage = 0x15D9, // R2.250, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 5964, // Boss->player, no cast, single-target
    DoubleRocketPunch = 5966, // Boss->players, 4.0s cast, range 3 circle
    MissileCommand = 5736, // Boss->self, no cast, single-target
    Flarethrower = 5965, // Boss->self, no cast, range 31+R ?-degree cone
    LongNeedlePuddle = 5972, // Helper->location, 3.0s cast, range 6 circle
    LongNeedleStack = 5973, // Helper->players, no cast, range 6 circle
    ApocalypticRayVisual = 5969, // Boss->self, 3.0s cast, single-target
    ApocalypticRay = 5970, // Helper->self, no cast, range 25+R ?-degree cone
    SuperJump = 5968, // Boss->players, 4.0s cast, range 10 circle
    ShortNeedle = 5971, // Helper->self, no cast, range 80 circle
    MegaBeam = 5967, // Boss->self, 4.0s cast, range 70+R width 6 rect
    JKick = 5974, // Boss->self, no cast, range 80+R circle
    Minefield = 5962, // Helper->location, 3.0s cast, range 5 circle
    IceMissile = 5958, // Helper->player, no cast, range 6 circle
    EarthMissile = 5957, // Helper->location, 3.0s cast, range 5 circle
    Attachment = 5692, // Brawler->self, no cast, single-target
    DoubleBuster = 5949, // Brawler->self, no cast, range 70+R width 16 rect
    Drop = 5686, // Helper->self, 3.0s cast, range 80+R circle
    HundredMegatonzeShock = 5942, // Onslaughter->self, no cast, range 80+R circle
    Height = 5952, // Swindler->self, 5.0s cast, single-target
    HeightError = 5953, // Helper->player, no cast, single-target
    MegaBeamOnslaughter = 5938, // Onslaughter->self, 4.0s cast, range 70+R width 6 rect
    BallisticMissile = 5712, // Vortexer->self, no cast, single-target
    Mirage = 5960, // spread marker
    Supercharge = 5961, // 72.3y line, 5y wide
    Transform = 5976, // Transform, 80y circle
}

public enum SID : uint
{
    VulnerabilityUp = 202, // Helper/Boss->player, extra=0x1/0x2/0x3/0x4/0x5
    Stun = 149, // Boss->player, extra=0x0
    Sludge = 287, // none->player, extra=0x0
    Leaden = 67, // none->player, extra=0x1E
    AlliedArithmeticks = 1020, // none->Swindler, extra=0x0
    MagneticLevitation = 1044, // none->player, extra=0x1E
    LowArithmeticks = 1021, // none->player, extra=0x0
    HighArithmeticks = 1022, // none->player, extra=0x0
}

public enum IconID : uint
{
    LongNeedle = 62, // player->self
    IceMissile = 67, // player->self
    Height = 37, // player->self
    Mirage = 8, // spread marker
}

sealed class Flarethrower(BossModule module) : Components.Cleave(module, (uint)AID.Flarethrower, new AOEShapeCone(36.4f, 45f.Degrees()));
sealed class DoubleRocketPunch(BossModule module) : Components.CastSharedTankbuster(module, (uint)AID.DoubleRocketPunch, 3f);
sealed class MegaBeam(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.MegaBeam, (uint)AID.MegaBeamOnslaughter], new AOEShapeRect(76.4f, 3f));
sealed class SuperJump(BossModule module) : Components.BaitAwayCast(module, (uint)AID.SuperJump, new AOEShapeCircle(10f), true);
sealed class LongNeedlePuddle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LongNeedlePuddle, 6f);
sealed class LongNeedleStack(BossModule module) : Components.StackWithIcon(module, (uint)IconID.LongNeedle, (uint)AID.LongNeedleStack, 6f, 5.5d, 6);
sealed class Minefield(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Minefield, 5f);
sealed class EarthMissile(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EarthMissile, 5f);
sealed class IceMissile(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.IceMissile, (uint)AID.IceMissile, 6f, 5.2d);
sealed class Supercharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Supercharge, new AOEShapeRect(72.3f, 2.5f));

sealed class SteamBomb(BossModule module) : Components.Voidzone(module, 5f, GetBombs)
{
    private static List<Actor> GetBombs(BossModule module)
    {
        var bombs = module.Enemies((uint)OID.SteamBomb);
        var count = bombs.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (!bombs[i].IsDeadOrDestroyed)
            {
                res.Add(bombs[i]);
            }
        }

        return res;
    }
}

sealed class Mirage(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Mirage, (uint)AID.Mirage, 5f, 5.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Mirage)
        {
            Spreads.Clear();
        }
    }
}

sealed class DoubleBuster(BossModule module) : Components.GenericBaitAway(module, (uint)AID.DoubleBuster, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeRect _shape = new(72.3f, 8f);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Attachment)
        {
            if (WorldState.Actors.Find(caster.TargetID) is { } target)
            {
                CurrentBaits.Add(new(caster, target, _shape, WorldState.FutureTime(6.2d)));
            }
        }
        else if (spell.Action.ID == (uint)AID.DoubleBuster)
        {
            CurrentBaits.Clear();
        }
    }
}

sealed class ApocalypticRay(BossModule module) : Components.GenericAOEs(module, (uint)AID.ApocalypticRay)
{
    private static readonly AOEShapeCone _shape = new(25.5f, 45f.Degrees());
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ApocalypticRayVisual)
        {
            NumCasts = 0;
            _aoe = [new(_shape, caster.Position, spell.Rotation, Module.CastFinishAt(spell, 0.6d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ApocalypticRay && ++NumCasts == 5)
        {
            _aoe = [];
        }
    }
}

sealed class Height(BossModule module) : Components.CastCounter(module, (uint)AID.Height)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.HighArithmeticks) != null)
        {
            hints.Add("Go to low ground!", false);
        }
        else if (actor.FindStatus((uint)SID.LowArithmeticks) != null)
        {
            hints.Add("Go to high ground!", false);
        }
    }
}

sealed class Sludge(BossModule module) : Components.Voidzone(module, 5f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.SludgeVoidzone);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class IcePatch(BossModule module) : Components.Voidzone(module, 6f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.IceVoidzone);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }

        return res;
    }
}

sealed class A8NBruteJusticeStates : StateMachineBuilder
{
    public A8NBruteJusticeStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Flarethrower>()
            .ActivateOnEnter<DoubleRocketPunch>()
            .ActivateOnEnter<MegaBeam>()
            .ActivateOnEnter<SuperJump>()
            .ActivateOnEnter<LongNeedlePuddle>()
            .ActivateOnEnter<LongNeedleStack>()
            .ActivateOnEnter<Minefield>()
            .ActivateOnEnter<EarthMissile>()
            .ActivateOnEnter<IceMissile>()
            .ActivateOnEnter<Supercharge>()
            .ActivateOnEnter<SteamBomb>()
            .ActivateOnEnter<Mirage>()
            .ActivateOnEnter<DoubleBuster>()
            .ActivateOnEnter<ApocalypticRay>()
            .ActivateOnEnter<Height>()
            .ActivateOnEnter<Sludge>()
            .ActivateOnEnter<IcePatch>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 139, NameID = 4708, SortOrder = 8)]
public sealed class A8NBruteJustice(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsSquare(23f));
