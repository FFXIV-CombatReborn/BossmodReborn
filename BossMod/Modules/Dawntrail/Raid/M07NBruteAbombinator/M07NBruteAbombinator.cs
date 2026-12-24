namespace BossMod.Dawntrail.Raid.M07NBruteAbombinator;

sealed class RevengeOfTheVines1NeoBombarianSpecial(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.RevengeOfTheVines1, (uint)AID.NeoBombarianSpecial]);

sealed class BrutalImpact(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.BrutalImpactVisual, (uint)AID.BrutalImpact, 0.2d)
{
    private int _remaining;
    private bool _finalArena;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == ActionVisual)
        {
            _remaining = _finalArena ? 6 : 3;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            Activation = --_remaining > 0 ? WorldState.FutureTime(1.1d) : default;
        }
        else if (spell.Action.ID == (uint)AID.Powerslam)
        {
            _finalArena = true;
        }
    }

    public override void Update()
    {
        if (Activation != default && Activation.AddSeconds(2d) < WorldState.CurrentTime)
        {
            Activation = default;
        }
    }
}

sealed class Powerslam(BossModule module) : Components.RaidwideCast(module, (uint)AID.Powerslam);
sealed class Slaminator(BossModule module) : Components.CastTowers(module, (uint)AID.Slaminator, 8f, 8, 8);

sealed class ElectrogeneticForce(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.ElectrogeneticForce, 6f);
sealed class SporeSac(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SporeSac, 8f);
sealed class Pollen(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Pollen, 8f);
sealed class Sporesplosion : Components.SimpleAOEs
{
    public Sporesplosion(BossModule module) : base(module, (uint)AID.Sporesplosion, 8f, 12)
    {
        MaxDangerColor = 6;
    }
}

sealed class Explosion : Components.ProximityAOEs
{
    public Explosion(BossModule module) : base(module, (uint)AID.Explosion, 25f)
    {
        MaxCasts = 2;
        MaxDangerColor = 1;
    }
}

sealed class ItCameFromTheDirt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ItCameFromTheDirt, 6f);
sealed class CrossingCrosswinds(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrossingCrosswinds, new AOEShapeCross(50f, 5f));
sealed class CrossingCrosswindsHint(BossModule module) : Components.CastInterruptHint(module, (uint)AID.CrossingCrosswinds, showNameInHint: true);
sealed class TheUnpotted(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TheUnpotted, new AOEShapeCone(60f, 15f.Degrees()));
sealed class WindingWildwinds(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WindingWildwinds, new AOEShapeDonut(5f, 60f));
sealed class WindingWildwindsHint(BossModule module) : Components.CastInterruptHint(module, (uint)AID.WindingWildwinds, showNameInHint: true);
sealed class GlowerPower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GlowerPower, new AOEShapeRect(65f, 7f));

sealed class Stoneringer(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle circle = new(12f);
    private static readonly AOEShapeDonut donut = new(9f, 60f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_aoe.Length != 0)
        {
            _aoe[0].Origin = Module.PrimaryActor.Position;
        }
        return _aoe;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.StoneringerTheBludgeoning1:
                _aoe = [new(circle, caster.Position, default, Module.CastFinishAt(spell, 10.8d), risky: false)];
                break;
            case (uint)AID.StoneringerTheStabbing1:
                _aoe = [new(donut, caster.Position, default, Module.CastFinishAt(spell, 10.8d), risky: false)];
                break;
            case (uint)AID.BrutishSwingCircle2:
            case (uint)AID.BrutishSwingDonut:
                _aoe = [];
                break;
        }
    }
}

sealed class BrutishSwingCircle2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BrutishSwingCircle2, 12f);
sealed class BrutishSwingDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BrutishSwingDonut, new AOEShapeDonut(9f, 60f));

sealed class BrutishSwingCone(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BrutishSwingCone1, (uint)AID.BrutishSwingCone2], new AOEShapeCone(25f, 90f.Degrees()));
sealed class BrutishSwingDonutSegment(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BrutishSwingDonutSegment1, (uint)AID.BrutishSwingDonutSegment2], new AOEShapeDonutSector(22f, 88f, 90f.Degrees()));
sealed class LashingLariat(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.LashingLariat1, (uint)AID.LashingLariat2], new AOEShapeRect(70f, 16f));

sealed class NeoBombarianSpecialKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.NeoBombarianSpecial, 58f, true)
{
    private RelSimplifiedComplexPolygon poly;
    private bool polyInit;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Arena.Bounds is ArenaBoundsCustom) // this doesn't seem to be a regular knockback that ends up in PendingKnockbacks, so forbidden zone must stay longer than cast
        {
            if (!polyInit)
            {
                poly = Arena.Bounds.Shape.Offset(-1f); // shrink polygon by 1 yalm for less suspect kb
                polyInit = true;
            }
            if (Casters.Count == 0)
            {
                return;
            }
            ref readonly var c = ref Casters.Ref(0);
            hints.AddForbiddenZone(new SDKnockbackInComplexPolygonAwayFromOrigin(Arena.Center, Module.PrimaryActor.Position, 58f, poly), c.Activation);
        }
    }
}

sealed class PulpSmash(BossModule module) : Components.StackWithIcon(module, (uint)IconID.PulpSmash, (uint)AID.PulpSmash, 6f, 5.2f, 8, 8);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "The Combat Reborn Team (Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 1023, NameID = 13756)]
public sealed class M07NBruteAbombinator(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsSquare(20f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.BloomingAbomination));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.BloomingAbomination => 1,
                _ => 0
            };
        }
    }
}
