namespace BossMod.Shadowbringers.Trial.T07DiamondWeapon;

public enum OID : uint
{
    Boss = 0x32DC, // R=5.000
    Helper = 0x233C, // R=0.500
    ArticulatedBitA = 0x32DD, // R=1.200
    ArticulatedBitB = 0x32DE // R=1.200
}

public enum AID : uint
{
    AdamantPurgeRight = 24474, // Boss->self, 4.0s cast, single-target
    AdamantPurgeLeft = 24475, // Boss->self, 4.0s cast, single-target
    AdamantPurgeHomingLaser = 24476, // Boss->self, 4.0s cast, single-target
    AdamantPurgeDiamondFlash = 24477, // Boss->self, 4.0s cast, single-target
    ClawSwipeRightVisual = 24478, // Boss->self, no cast, single-target
    ClawSwipeLeftVisual = 24479, // Boss->self, no cast, single-target
    HomingLaserVisual = 24480, // Boss->self, no cast, single-target
    DiamondRainVisual = 24487, // Boss->self, 5.0s cast, single-target
    PhotonBurstVisual = 24488, // Boss->self, 5.0s cast, single-target
    ArticulatedBits = 24489, // Boss->self, 4.0s cast, single-target
    DiamondShrapnelVisual = 24492, // Boss->self, 4.0s cast, single-target
    CodeChiXiStigma = 24493, // Boss->self, 4.0s cast, single-target
    RestoringArmor = 24494, // Boss->self, no cast, single-target
    AuriArtsVisual1 = 24495, // Boss->location, 7.0s cast, single-target
    AuriArtsVisual2 = 24498, // Boss->location, 2.0s cast, single-target
    AuriArtsTelegraph = 24504, // Helper->location, 1.5s cast, width 10 rect charge
    AuriCycloneVisual = 24505, // Boss->self, 4.9s cast, single-target
    DiamondFlash = 24532, // Boss->self, no cast, range 40 width 6 rect
    AetherialBullet = 24533, // ArticulatedBitA/ArticulatedBitB->self, 5.0s cast, range 40 width 5 rect
    VerticalCleaveVisual = 24534, // Boss->location, 4.0s cast, single-target
    Outrage = 24535, // Boss->self, 5.0s cast, range 45 circle
    AuriDoomstead = 24536, // Boss->players, 5.0s cast, range 5 circle
    ClawSwipeLeft = 24537, // Helper->self, 0.8s cast, range 22 width 42 rect
    ClawSwipeRight = 24538, // Helper->self, 0.8s cast, range 22 width 42 rect
    HomingLaser = 24539, // Helper->player, 5.0s cast, range 5 circle
    Burst = 24540, // Helper->self, no cast, range 3 circle
    DiamondRain = 24543, // Helper->self, no cast, range 82 width 22 rect
    PhotonBurst = 24544, // Helper->players, 6.0s cast, range 60 circle
    DiamondShrapnelFirst = 24545, // Helper->self, 5.0s cast, range 8 circle
    DiamondShrapnelRest = 24546, // Helper->self, no cast, range 8 circle
    AuriArtsDash = 24547, // Helper->location, 0.5s cast, width 10 rect charge
    AuriArtsLine = 24548, // Helper->self, 0.5s cast, range 50 width 10 rect
    VerticalCleave = 24549, // Helper->self, 5.7s cast, range 45 circle
    AuriCyclone1 = 24550, // Helper->self, 5.9s cast, range 5 circle
    AuriCyclone2 = 24551, // Helper->self, 7.4s cast, range 5 circle
    AirshipsBane = 24552, // Helper->self, 4.5s cast, range 42 width 22 rect
    AuriArtsVisual3 = 24568, // Boss->location, 7.0s cast, single-target
    AirshipsBaneVisual = 24574, // Boss->location, 3.5s cast, single-target
    AdamantSphere = 24900, // Boss->self, 4.0s cast, single-target
    AuriArtsVisual4 = 24913, // Boss->self, 4.9s cast, single-target
    AuriArtsCircle = 24914, // Helper->self, 6.9s cast, range 16 circle
    AuriArtsDashFirst = 24922, // Helper->location, 0.5s cast, width 10 rect charge
    AuriArtsLineTelegraph = 24992, // Helper->self, 1.5s cast, range 50 width 10 rect
    DiamondFlashMarker = 22393 // Helper->player, no cast, single-target
}

public enum IconID : uint
{
    DiamondShrapnel = 197 // player->self
}

sealed class DiamondRain(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.DiamondRainVisual, (uint)AID.DiamondRain, 0.9d);
sealed class Outrage(BossModule module) : Components.RaidwideCast(module, (uint)AID.Outrage);
sealed class AuriDoomstead(BossModule module) : Components.BaitAwayCast(module, (uint)AID.AuriDoomstead, new AOEShapeCircle(5f), true, tankbuster: true);
sealed class PhotonBurst(BossModule module) : Components.BaitAwayCast(module, (uint)AID.PhotonBurst, new AOEShapeCircle(15f), true, tankbuster: true);
sealed class HomingLaser(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.HomingLaser, 5f);
sealed class DiamondFlash(BossModule module) : Components.LineStack(module, aidMarker: (uint)AID.DiamondFlashMarker, (uint)AID.DiamondFlash, 8.4d, 40f, 3f, markerIsFinalTarget: false);
sealed class DiamondShrapnel(BossModule module) : Components.StandardChasingAOEs(module, 8f, (uint)AID.DiamondShrapnelFirst, (uint)AID.DiamondShrapnelRest, 6f, 1d, 5, true, (uint)IconID.DiamondShrapnel, 10.1d);
sealed class AetherialBullet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AetherialBullet, new AOEShapeRect(40f, 2.5f));
sealed class AuriCyclone(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.AuriCyclone1, (uint)AID.AuriCyclone2], 5f);
sealed class AirshipsBane(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AirshipsBane, new AOEShapeRect(42f, 11f));
sealed class AuriArtsCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AuriArtsCircle, 16f);
sealed class VerticalCleave(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.VerticalCleave, 15f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }
        ref readonly var c = ref Casters.Ref(0);
        if (!IsImmune(slot, c.Activation))
        {
            hints.AddForbiddenZone(new SDKnockbackAwayFromOriginOutOfBounds(Arena.Bounds, Arena.Center, c.Origin, c.Distance + 1.5f), c.Activation);
        }
    }
}

sealed class SDKnockbackAwayFromOriginOutOfBounds(ArenaBounds Bounds, WPos Center, WPos Origin, float Distance) : ShapeDistance
{
    private readonly ArenaBounds bounds = Bounds;
    private readonly WPos center = Center;
    private readonly WPos origin = Origin;
    private readonly float distance = Distance;

    public override bool Contains(in WPos p) => !bounds.Contains(p + distance * (p - origin).Normalized() - center);

    public override float Distance(in WPos p) => Contains(p) ? 0f : 1f;

    public override bool RowIntersectsShape(WPos rowStart, WDir dx, float width, float cushion = default) => true;
}
sealed class AdamantSphere(BossModule module) : Components.CastHint(module, (uint)AID.AdamantSphere, "Soak the towers!");

sealed class AdamantPurge(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _rect = new(22f, 21f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        if (id == (uint)AID.AdamantPurgeLeft)
        {
            _aoe = [new(_rect, new WPos(91f, 100f), -90f.Degrees(), Module.CastFinishAt(spell, 10.9d))];
        }
        else if (id == (uint)AID.AdamantPurgeRight)
        {
            _aoe = [new(_rect, new WPos(109f, 100f), 90f.Degrees(), Module.CastFinishAt(spell, 10.9d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.ClawSwipeLeft or (uint)AID.ClawSwipeRight)
        {
            ++NumCasts;
            _aoe = [];
        }
    }
}

sealed class AuriArts(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _line = new(50f, 5f);
    private readonly List<AOEInstance> _dashes = [];
    private AOEInstance? _finalLine;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_dashes.Count != 0)
        {
            return CollectionsMarshal.AsSpan(_dashes);
        }

        return _finalLine is AOEInstance l ? new[] { l } : [];
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        if (id == (uint)AID.AuriArtsTelegraph)
        {
            var dir = spell.LocXZ - caster.Position;
            _dashes.Add(new(new AOEShapeRect(dir.Length(), 5f), caster.Position, Angle.FromDirection(dir), Module.CastFinishAt(spell, 4.5d + 0.27d * _dashes.Count)));
        }
        else if (id == (uint)AID.AuriArtsLineTelegraph)
        {
            _finalLine = new(_line, caster.Position, spell.Rotation, Module.CastFinishAt(spell, 8.8d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var id = spell.Action.ID;
        if (id is (uint)AID.AuriArtsDash or (uint)AID.AuriArtsDashFirst)
        {
            ++NumCasts;
            if (_dashes.Count != 0)
            {
                _dashes.RemoveAt(0);
            }
        }
        else if (id == (uint)AID.AuriArtsLine)
        {
            ++NumCasts;
            _finalLine = null;
        }
    }
}

sealed class ArenaChanges(BossModule module) : BossComponent(module)
{
    private bool _leftRemains;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AirshipsBane)
        {
            _leftRemains = spell.LocXZ.X > 100f;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var id = spell.Action.ID;
        if (id == (uint)AID.AirshipsBane)
        {
            var ship = _leftRemains ? T07DiamondWeapon.LeftShip : T07DiamondWeapon.RightShip;
            Arena.Bounds = ship;
            Arena.Center = ship.Center;
        }
        else if (id == (uint)AID.RestoringArmor)
        {
            Arena.Bounds = T07DiamondWeapon.BothShips;
            Arena.Center = T07DiamondWeapon.BothShips.Center;
        }
    }
}

sealed class T07DiamondWeaponStates : StateMachineBuilder
{
    public T07DiamondWeaponStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ArenaChanges>()
            .ActivateOnEnter<DiamondRain>()
            .ActivateOnEnter<Outrage>()
            .ActivateOnEnter<AuriDoomstead>()
            .ActivateOnEnter<PhotonBurst>()
            .ActivateOnEnter<HomingLaser>()
            .ActivateOnEnter<DiamondFlash>()
            .ActivateOnEnter<DiamondShrapnel>()
            .ActivateOnEnter<AetherialBullet>()
            .ActivateOnEnter<AuriCyclone>()
            .ActivateOnEnter<AirshipsBane>()
            .ActivateOnEnter<AuriArtsCircle>()
            .ActivateOnEnter<VerticalCleave>()
            .ActivateOnEnter<AdamantSphere>()
            .ActivateOnEnter<AdamantPurge>()
            .ActivateOnEnter<AuriArts>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 781, NameID = 9953)]
public sealed class T07DiamondWeapon(WorldState ws, Actor primary) : BossModule(ws, primary, BothShips.Center, BothShips)
{
    public static readonly ArenaBoundsCustom LeftShip = new([new Rectangle(new(80f, 100f), 11f, 21f)]);
    public static readonly ArenaBoundsCustom RightShip = new([new Rectangle(new(120f, 100f), 11f, 21f)]);
    public static readonly ArenaBoundsCustom BothShips = new([new Rectangle(new(80f, 100f), 11f, 21f), new Rectangle(new(120f, 100f), 11f, 21f)]);

    private static readonly uint[] _bits = [(uint)OID.ArticulatedBitA, (uint)OID.ArticulatedBitB];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, _bits);
    }
}
