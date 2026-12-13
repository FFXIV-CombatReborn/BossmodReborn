namespace BossMod.Shadowbringers.Extreme.Ex3Hades;

public enum OID : uint
{
    Boss = 0x2C1C, // R=6.750
    HadesGiant = 0x2C1D, // R=20.000
    HadesFinal = 0x2C1E, // R=19.992
    Helper = 0x233C, // R=0.500
    ShadowOfTheAncients = 0x2C23, // R=1.250
    NabrialesShade = 0x2C24, // R=1.000
    LahabreasShade = 0x2C25, // R=1.000
    IgeyorhmsShade = 0x2C26, // R=1.000
    AscianPrimesShade = 0x2C27, // R=3.800
    AetherialGaol = 0x2C28, // R=8.000
    CombinedShades = 0x2C57, // R=0.500
    CometMarker = 0x1EAE95 // R=0.500
}

public enum AID : uint
{
    AncientDouble = 18341, // Boss->self, 3.0s cast, single-target
    RavenousAssault = 18342, // baited AoE
    RavenousAssaultRepeat = 18343, // Ravenous Assault, 5y circle
    ShadowSpreadVisual = 18344, // Boss->self, 5.0s cast, single-target
    ShadowSpreadFirst = 18345, // Helper->self, no cast, range 40 ?-degree cone
    ShadowSpreadSecond = 18346, // Helper->self, 2.4s cast, range 40 ?-degree cone
    BadFaithVisual1 = 18347, // Boss->self, 5.0s cast, single-target
    BadFaithVisual2 = 18348, // Bad Faith, 5.0s base cast, single-target
    BadFaith1 = 18349, // Helper->self, 5.0s cast, range 20 width 20 rect
    BadFaith2 = 18350, // Bad Faith, 5.0s base cast, 20y line, 20y wide
    BadFaith3 = 18351, // Bad Faith, 3.0s base cast, 20y line, 20y wide
    BadFaith4 = 18352, // Helper->self, 3.0s cast, range 20 width 20 rect
    BrokenFaithVisual = 18353, // Broken Faith, 3.0s base cast, single-target
    BrokenFaith = 18354, // Broken Faith, 10y circle
    ArcaneUtterance = 18355, // Arcane Utterance, 3.0s base cast, single-target
    ArcaneControl = 18356, // Arcane Control, 5.0s base cast, single-target
    MagicChakram = 18357, // Magic Chakram, 10y circle
    MagicSpear = 18358, // Magic Spear, 40y line, 20y wide
    AncientDarkIV = 18359, // Ancient Dark IV, 3.0s base cast, 100y circle
    QuakeIII = 18360, // NabrialesShade->self, 28.0s cast, range 55 circle
    CometFail = 18361, // Helper->self, no cast, range 50 circle
    DarkII = 18362, // ShadowOfTheAncients->self/players, 8.0s cast, range 50 ?-degree cone
    AncientDarkness = 18363, // ShadowOfTheAncients->player, 5.0s cast, range 5 circle
    AncientWaterIII = 18364, // ShadowOfTheAncients->player, 5.0s cast, range 6 circle
    BlizzardSphere = 18365, // IgeyorhmsShade->self, 5.0s cast, single-target
    FireSphere = 18366, // LahabreasShade->self, 5.0s cast, single-target
    Annihilation = 18367, // CombinedShades->self, 5.0s cast, range 100 circle
    FireIV = 18370, // LahabreasShade->player, 4.0s cast, single-target
    BlizzardIV = 18371, // IgeyorhmsShade->player, 4.0s cast, single-target
    DarkFreezeVisual = 18372, // ShadowOfTheAncients->self, 8.0s cast, single-target
    DarkFreeze = 18373, // Helper->players, no cast, range 6 circle
    DarkFlameVisual = 18374, // ShadowOfTheAncients->self, 8.0s cast, single-target
    DarkFlame = 18375, // Helper->players, no cast, range 6 circle
    UniversalManipulation = 18376, // Universal Manipulation, 10.0s base cast
    ForkedLightning = 18377, // Forked Lightning, 8y circle
    AncientCircle = 18378, // Helper->self, no cast, range ?-20 donut
    DeathShriek = 18379, // Death Shriek, 40y circle
    Blight = 18380, // AscianPrimesShade->self, 17.0s cast, range 40 circle
    MegiddoFlameVisual = 18381, // Megiddo Flame, 5.0s base cast, single-target
    MegiddoFlame = 18383, // Megiddo Flame, 50y line + hitbox, 8y wide
    ShadowFlare = 18384, // Shadow Flare, 4.0s base cast, 40y circle
    HeightOfChaos = 18385, // baited AoE
    AncientEruptionVisual = 18386, // Ancient Eruption, 2.3s base cast, single-target
    AncientEruption = 18387, // 5y circle
    ShadowFlareEnrage = 18388, // Shadow Flare, 10.0s base cast, 40y circle
    AgainTheMajestic = 18389, // HadesGiant->self, 4.0s cast, single-target
    CaptivityVisual = 18390, // HadesGiant->self, 5.0s cast, single-target
    Captivity = 18391, // Captivity, 8y circle
    ChorusOfTheLost = 18395, // HadesGiant->self, 25.0s cast, range 100 circle
    CometFailGiant = 18397, // Comet, 50y circle
    AgainTheMartyr = 18398, // Again the Martyr, 4.0s base cast, single-target
    WailOfTheLost = 18401, // Wail of the Lost, 4.0s base cast, 100y circle
    AgainTheAbyssalCelebrant = 18402, // Again the Abyssal Celebrant, 4.0s base cast, single-target
    Bident = 18403, // Bident, 5.0s base cast, single-target
    BidentShadowSpread = 18404, // 40y 30° cone
    BidentShadowSpreadRepeat = 18405, // Shadow Spread, 40y cone
    NetherBlast = 18406, // Nether Blast, 6y circle
    BidentMegiddoFlame = 18408, // Megiddo Flame, 50y line + hitbox, 8y wide
    DarkSeal = 18409, // Dark Seal, 3.0s base cast, single-target
    ShadowStream = 18410, // Shadow Stream, 5.0s base cast, 100y line, 16y wide
    PolydegmonsPurgationVisual = 18411, // Polydegmon's Purgation, 5.0s base cast, single-target
    PolydegmonsPurgation1 = 18412, // Polydegmon's Purgation, 5.0s base cast, 100y line, 16y wide
    PolydegmonsPurgation2 = 18413, // Polydegmon's Purgation, 5.0s base cast, 100y line, 16y wide
    Titanomachy = 18415, // Titanomachy, 4.0s base cast, 100y circle
    DarkCurrentVisual = 18416, // HadesFinal->self, 4.0s cast, single-target
    DarkCurrentFirst = 18417, // Helper->self, 4.0s cast, range 6 circle
    DarkCurrentRest = 18418, // Helper->self, no cast, range 6 circle
    Gigantomachy = 18419, // HadesFinal->self, 5.0s cast, range 100 circle
    QuadrastrikeVisual = 18420, // Quadrastrike, 4.0s base cast, single-target
    QuadrastrikeRaidwide1 = 18421, // Quadrastrike, 100y circle
    QuadrastrikeTower = 18422, // Quadrastrike, 4.0s base cast, 5y circle
    GigantomachyEnrage = 18425, // Gigantomachy, 25.0s base cast, 100y circle
    ShadowFlareRaidwide = 18428, // Shadow Flare, 4.0s base cast, 100y circle
    ShadowFlareRaidwideEnrage = 18429, // Shadow Flare, 10.0s base cast, 100y circle
    LifeInCaptivity = 18760, // HadesGiant->self, 4.0s cast, range 100 circle
    BlackCauldron = 18762, // Helper->self, no cast, range 100 circle
    Comet = 18769, // Helper->self, no cast, range 4 circle
    CometGiant = 18770 // Helper->self, no cast, range 4 circle
}

public enum SID : uint
{
    AncientDouble = 2201, // Boss->Boss, extra=0x0
    BurningBrand = 2128, // none->player, extra=0x0
    FreezingBrand = 2129, // none->player, extra=0x0
    AncientCircle = 2110, // none->player, extra=0x0
    ForkedLightning = 587, // none->player, extra=0x0
    CursedShriek = 452, // none->player, extra=0x0
    BeyondDeath = 1382, // none->player, extra=0x0
    Doom = 1769 // none->player, extra=0x0
}

public enum IconID : uint
{
    Captivity = 120 // player->self
}

public enum TetherID : uint
{
    DarkII = 17, // ShadowOfTheAncients->player
    DarkFlame = 96, // ShadowOfTheAncients->player
    DarkFreeze = 97 // ShadowOfTheAncients->player
}

sealed class Raidwides(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.Annihilation, (uint)AID.BlizzardSphere, (uint)AID.FireSphere, (uint)AID.UniversalManipulation,
    (uint)AID.Blight, (uint)AID.ShadowFlare, (uint)AID.ShadowFlareRaidwide, (uint)AID.Titanomachy, (uint)AID.LifeInCaptivity, (uint)AID.ChorusOfTheLost, (uint)AID.Gigantomachy]);
sealed class Enrages(BossModule module) : Components.CastHints(module, [(uint)AID.AncientDarkIV, (uint)AID.ShadowFlareEnrage, (uint)AID.ShadowFlareRaidwideEnrage, (uint)AID.GigantomachyEnrage], "Enrage!", true);
sealed class QuakeIII(BossModule module) : Components.CastHint(module, (uint)AID.QuakeIII, "DPS check: push Nabriales below 50%!", true);
sealed class BadFaith(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BadFaith1, (uint)AID.BadFaith2, (uint)AID.BadFaith3, (uint)AID.BadFaith4], new AOEShapeRect(20f, 10f));
sealed class ShadowSpreadSecond(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ShadowSpreadSecond, new AOEShapeCone(40f, 15f.Degrees()));
sealed class BidentShadowSpread(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BidentShadowSpread, new AOEShapeCone(40f, 15f.Degrees()));
sealed class RavenousAssault(BossModule module) : Components.BaitAwayCast(module, (uint)AID.RavenousAssault, new AOEShapeCircle(5f), true, true, true);
sealed class HeightOfChaos(BossModule module) : Components.BaitAwayCast(module, (uint)AID.HeightOfChaos, new AOEShapeCircle(5f), true, true, true);
sealed class DarkII(BossModule module) : Components.BaitAwayCast(module, (uint)AID.DarkII, new AOEShapeCone(51.25f, 15f.Degrees()));
sealed class AncientDarkness(BossModule module) : Components.BaitAwayCast(module, (uint)AID.AncientDarkness, new AOEShapeCircle(5f), true);
sealed class AncientWaterIII(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.AncientWaterIII, 6f, 2, 4);
sealed class Tankbusters(BossModule module) : Components.SingleTargetCasts(module, [(uint)AID.FireIV, (uint)AID.BlizzardIV]);
sealed class DarkFlame(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeCircle(6f), (uint)TetherID.DarkFlame, (uint)AID.DarkFlame, centerAtTarget: true);
sealed class DarkFreeze(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeCircle(6f), (uint)TetherID.DarkFreeze, (uint)AID.DarkFreeze, centerAtTarget: true);
sealed class ForkedLightning(BossModule module) : Components.StatusStackSpread(module, default, (uint)SID.ForkedLightning, default, 8f);
sealed class MegiddoFlame(BossModule module) : Components.CastHint(module, (uint)AID.MegiddoFlameVisual, "Line stacks on healers");
sealed class AncientEruption(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AncientEruption, 5f);
sealed class Captivity(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCircle(8f), (uint)IconID.Captivity, (uint)AID.Captivity, 5.1d, true);
sealed class WailOfTheLost(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.WailOfTheLost, 15f);
sealed class StreamAndPurgation(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.ShadowStream, (uint)AID.PolydegmonsPurgation1, (uint)AID.PolydegmonsPurgation2], new AOEShapeRect(100f, 8f));
sealed class QuadrastrikeTowers(BossModule module) : Components.CastTowers(module, (uint)AID.QuadrastrikeTower, 5f);
sealed class Quadrastrike(BossModule module) : Components.CastHint(module, (uint)AID.QuadrastrikeVisual, "Raidwide, tank towers, then raidwide + bleed");

sealed class ShadowSpreadFirst(BossModule module) : Components.GenericBaitAway(module, (uint)AID.ShadowSpreadFirst)
{
    private static readonly AOEShapeCone _cone = new(40f, 15f.Degrees());

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.ShadowSpreadVisual)
        {
            return;
        }

        var party = Raid.WithoutSlot();
        var activation = Module.CastFinishAt(spell, 1d);
        for (var i = 0; i < party.Length; ++i)
        {
            CurrentBaits.Add(new(caster, party[i], _cone, activation));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            CurrentBaits.Clear();
        }
    }
}

sealed class CometTowers(BossModule module) : Components.GenericTowers(module)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.CometMarker)
        {
            Towers.Add(new(actor.Position, 4f, 1, 1, activation: WorldState.FutureTime(5.7d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is not ((uint)AID.Comet or (uint)AID.CometGiant or (uint)AID.CometFail or (uint)AID.CometFailGiant))
        {
            return;
        }

        ++NumCasts;
        var pos = spell.TargetXZ;
        for (var i = Towers.Count - 1; i >= 0; --i)
        {
            if (Towers[i].Position.AlmostEqual(pos, 1f))
            {
                Towers.RemoveAt(i);
            }
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID != (uint)OID.CometMarker)
        {
            return;
        }

        for (var i = Towers.Count - 1; i >= 0; --i)
        {
            if (Towers[i].Position.AlmostEqual(actor.Position, 1f))
            {
                Towers.RemoveAt(i);
            }
        }
    }
}

sealed class Brands(BossModule module) : Components.GenericInvincible(module)
{
    private readonly List<Actor> _forbidden = [];

    protected override ReadOnlySpan<Actor> ForbiddenTargets(int slot, Actor actor)
    {
        _forbidden.Clear();
        if (actor.FindStatus((uint)SID.BurningBrand) != null)
        {
            _forbidden.AddRange(Module.Enemies((uint)OID.LahabreasShade));
        }

        if (actor.FindStatus((uint)SID.FreezingBrand) != null)
        {
            _forbidden.AddRange(Module.Enemies((uint)OID.IgeyorhmsShade));
        }

        return CollectionsMarshal.AsSpan(_forbidden);
    }
}

sealed class AncientCircle(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeDonut _donut = new(10f, 20f);
    private readonly List<(Actor Owner, DateTime Expire)> _circles = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        if (actor.FindStatus((uint)SID.BeyondDeath) != null)
        {
            return [];
        }

        for (var i = 0; i < _circles.Count; ++i)
        {
            var c = _circles[i];
            if (c.Owner != actor)
            {
                _aoes.Add(new(_donut, c.Owner.Position, default, c.Expire));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.AncientCircle)
        {
            _circles.Add((actor, status.ExpireAt));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID != (uint)SID.AncientCircle)
        {
            return;
        }

        for (var i = _circles.Count - 1; i >= 0; --i)
        {
            if (_circles[i].Owner == actor)
            {
                _circles.RemoveAt(i);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_circles.Count != 0 && actor.FindStatus((uint)SID.BeyondDeath) != null)
        {
            hints.Add("Get hit by one Ancient Circle!");
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_circles.Count != 0 && actor.FindStatus((uint)SID.BeyondDeath) != null)
        {
            (Actor Owner, DateTime Expire)? best = null;
            var bestDist = float.MaxValue;
            for (var i = 0; i < _circles.Count; ++i)
            {
                var d = (_circles[i].Owner.Position - actor.Position).LengthSq();
                if (d < bestDist)
                {
                    bestDist = d;
                    best = _circles[i];
                }
            }
            if (best is var (owner, _))
            {
                hints.GoalZones.Add(AIHints.GoalDonut(owner.Position, 11f, 19f, 5f));
            }
        }
        else
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

sealed class CursedShriek(BossModule module) : Components.GenericGaze(module)
{
    private readonly List<(Actor Owner, DateTime Expire)> _shrieks = [];
    private readonly List<Eye> _eyes = [];

    public override ReadOnlySpan<Eye> ActiveEyes(int slot, Actor actor)
    {
        _eyes.Clear();
        for (var i = 0; i < _shrieks.Count; ++i)
        {
            var s = _shrieks[i];
            if (s.Owner != actor)
            {
                _eyes.Add(new(s.Owner.Position, s.Expire));
            }
        }
        return CollectionsMarshal.AsSpan(_eyes);
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.CursedShriek)
        {
            _shrieks.Add((actor, status.ExpireAt));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID != (uint)SID.CursedShriek)
        {
            return;
        }

        for (var i = _shrieks.Count - 1; i >= 0; --i)
        {
            if (_shrieks[i].Owner == actor)
            {
                _shrieks.RemoveAt(i);
            }
        }
    }
}

sealed class DarkCurrent(BossModule module) : Components.Exaflare(module, 6f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DarkCurrentFirst)
        {
            Lines.Add(new(spell.LocXZ, 10f * spell.Rotation.ToDirection(), Module.CastFinishAt(spell), 1.46d, 5, 2));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is not ((uint)AID.DarkCurrentFirst or (uint)AID.DarkCurrentRest))
        {
            return;
        }

        var pos = caster.Position;
        for (var i = 0; i < Lines.Count; ++i)
        {
            var line = Lines[i];
            if (line.Next.AlmostEqual(pos, 1f))
            {
                AdvanceLine(line, pos);
                if (line.ExplosionsLeft == 0)
                {
                    Lines.RemoveAt(i);
                }

                return;
            }
        }
    }
}

sealed class Ex3HadesStates : StateMachineBuilder
{
    public Ex3HadesStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Raidwides>()
            .ActivateOnEnter<Enrages>()
            .ActivateOnEnter<QuakeIII>()
            .ActivateOnEnter<BadFaith>()
            .ActivateOnEnter<ShadowSpreadFirst>()
            .ActivateOnEnter<ShadowSpreadSecond>()
            .ActivateOnEnter<BidentShadowSpread>()
            .ActivateOnEnter<RavenousAssault>()
            .ActivateOnEnter<HeightOfChaos>()
            .ActivateOnEnter<DarkII>()
            .ActivateOnEnter<AncientDarkness>()
            .ActivateOnEnter<AncientWaterIII>()
            .ActivateOnEnter<Tankbusters>()
            .ActivateOnEnter<DarkFlame>()
            .ActivateOnEnter<DarkFreeze>()
            .ActivateOnEnter<ForkedLightning>()
            .ActivateOnEnter<MegiddoFlame>()
            .ActivateOnEnter<AncientEruption>()
            .ActivateOnEnter<Captivity>()
            .ActivateOnEnter<WailOfTheLost>()
            .ActivateOnEnter<StreamAndPurgation>()
            .ActivateOnEnter<QuadrastrikeTowers>()
            .ActivateOnEnter<Quadrastrike>()
            .ActivateOnEnter<CometTowers>()
            .ActivateOnEnter<Brands>()
            .ActivateOnEnter<AncientCircle>()
            .ActivateOnEnter<CursedShriek>()
            .ActivateOnEnter<DarkCurrent>()
            .Raw.Update = () =>
            {
                var finals = module.Enemies((uint)OID.HadesFinal);
                for (var i = 0; i < finals.Count; ++i)
                {
                    if (finals[i].IsDead)
                    {
                        return true;
                    }
                }
                return false;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 693, NameID = 8352, PlanLevel = 80)]
public sealed class Ex3Hades(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(20f))
{
    private static readonly uint[] _enemies = [(uint)OID.HadesGiant, (uint)OID.HadesFinal, (uint)OID.NabrialesShade, (uint)OID.LahabreasShade, (uint)OID.IgeyorhmsShade,
        (uint)OID.AscianPrimesShade, (uint)OID.AetherialGaol];

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID == (uint)OID.AetherialGaol)
            {
                e.Priority = 2;
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, _enemies);
    }
}
