namespace BossMod.RealmReborn.Trial.T17BigKeep;

public enum OID : uint
{
    Boss = 0xE24, // R2.000, x1
    Enkidu = 0xE26, // R1.500, x1
    WokenWind = 0xE27, // R1.000, x0 (spawn during fight)
    EnkiduHelper = 0xE29, // R0.500, x3, Helper type
    GilgameshP2 = 0xE25, // R2.000, x1
    Helper = 0xE28, // R0.500, x26
    IronChain = 0xE2B, // R1.000, x0 (spawn during fight)
    DragonsHead = 0xE2A, // R1.500, x0 (spawn during fight)
    ElectrogeneticForce = 0xE42, // R1.000, x0 (spawn during fight)
    GilgameshVisual = 0xE7D, // R2.000, x1
}

public enum AID : uint
{
    AutoAttack = 871, // Boss->player, no cast, single-target
    AutoAttackEnkidu = 3354, // Enkidu->player, no cast, single-target
    Cockcrow = 3323, // Boss->self, no cast, range 0 ???
    Declaration = 3324, // Boss->self, no cast, range 40+R circle
    TinySong = 3353, // Boss->self, no cast, range 0 ???
    WhirlwindSlashP1 = 3381, // Boss->self, 3.0s cast, range 6+R circle
    BitterEndP1 = 3382, // Boss->self, no cast, range 8+R ?-degree cone
    BitterEndCast = 3476, // Boss->self, 3.0s cast, range 8+R 90.000-degree cone
    GigaJumpP1 = 3477, // Boss->players, no cast, range 8 circle
    Pradamante = 3383, // Boss->location, 2.5s cast, range 6 circle
    Web = 3313, // Enkidu->self, 2.5s cast, single-target
    WebHelper = 3314, // EnkiduHelper->player, 3.0s cast, single-target
    AeroII = 3315, // Enkidu->self, no cast, single-target
    AeroIIHelper = 3316, // EnkiduHelper->players, 1.0s cast, range 4 circle
    WokenWind = 3317, // Enkidu->self, no cast, single-target
    Buffet = 3318, // WokenWind->self, no cast, range 4+R circle
    Turbulence = 3319, // WokenWind->self, no cast, range 60 circle
    Missile = 3320, // Enkidu->player, 3.0s cast, range 6 circle
    EerieSoundwave = 3321, // Enkidu->self, 3.0s cast, range 40+R ?-degree cone
    WhiteWind = 3322, // Enkidu->Boss, 2.0s cast, single-target

    AutoAttackP2 = 3296, // GilgameshP2->player, no cast, single-target
    Masamune = 3325, // GilgameshP2->player, 0.7s cast, width 8 rect charge
    ElectrogeneticForce = 3326, // GilgameshP2->self, no cast, single-target
    InvisibleTouch = 3327, // ElectrogeneticForce->self, 2.0s cast, range 8 circle
    DragonsLair = 3328, // GilgameshP2->self, no cast, single-target
    Dragonfire = 3329, // DragonsHead->self, 3.0s cast, range 40+R width 4 rect
    Dragonspirit = 3330, // DragonsHead->self, 3.0s cast, range 6+R circle
    SwordDanceCast = 3333, // GilgameshP2->self, 1.0s cast, single-target
    SwordDance = 3334, // Helper->self, no cast, range 8+R 120.000-degree cone
    Enchain = 3335, // GilgameshP2->player, 3.0s cast, single-target
    IcewindVisual = 3483, // GilgameshP2->self, no cast, single-target
    Icewind1 = 3337, // Helper->self, 2.5s cast, range 44+R width 4 rect
    Icewind2 = 3511, // Helper->self, 2.5s cast, range 44+R width 4 rect
    MoonlightVisual = 3484, // GilgameshP2->self, no cast, single-target
    Moonlight1 = 3338, // Helper->self, 2.0s cast, range 22+R circle
    Moonlight2 = 3512, // Helper->self, 2.0s cast, range 22+R circle
    BloomshowerVisual = 3485, // GilgameshP2->self, no cast, single-target
    Bloomshower1 = 3339, // Helper->self, 2.5s cast, range 8+R ?-degree cone
    Bloomshower2 = 3513, // Helper->self, 2.5s cast, range 8+R ?-degree cone
    WhirlwindSlashP2 = 3349, // GilgameshP2->self, 3.0s cast, range 6+R circle
    BitterEndP2 = 3350, // GilgameshP2->self, no cast, range 8+R ?-degree cone
    GigaJumpP2 = 3352, // GilgameshP2->players, no cast, range 8 circle
}

public enum SID : uint
{
    Minimum = 438, // Boss->player, extra=0xA
    Chicken = 644, // Boss->player, extra=0x11
    Slow = 9, // EnkiduHelper->player, extra=0x0
    Heavy = 14, // EnkiduHelper->player, extra=0x14
    Fetters = 668, // GilgameshP2->player, extra=0xEC4
    Bleeding = 320, // GilgameshP2->player, extra=0x0
}

public enum TetherID : uint
{
    Minimum = 1, // player->player, GilgameshP2->player
    Tether_chn_arrow01f = 57, // GilgameshP2->player
    Tether_chn_gilkusa01f = 31, // GilgameshP2->player
}

public enum IconID : uint
{
    Missile = 1, // player->self
}

sealed class BitterEnd(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BitterEndCast, new AOEShapeCone(10f, 45f.Degrees()));
sealed class BitterEndCleaveP1(BossModule module) : Components.Cleave(module, (uint)AID.BitterEndP1, new AOEShapeCone(10f, 45f.Degrees()));
sealed class WhirlwindSlashP1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhirlwindSlashP1, 8f);
sealed class AeroII(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.AeroIIHelper, 4f);
sealed class Missile(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Missile, 6f);
sealed class EerieSoundwave(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EerieSoundwave, new AOEShapeCone(41.5f, 45f.Degrees()));
sealed class Pradamante(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Pradamante, 6f);

sealed class MinimumTethers(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor A, Actor B)> _pairs = [];

    private Actor? Partner(Actor actor)
    {
        var count = _pairs.Count;
        for (var i = 0; i < count; ++i)
        {
            var p = _pairs[i];
            if (p.A == actor)
            {
                return p.B;
            }
            if (p.B == actor)
            {
                return p.A;
            }
        }
        return null;
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Minimum && Raid.FindSlot(source.InstanceID) >= 0 && WorldState.Actors.Find(tether.Target) is Actor target && Raid.FindSlot(target.InstanceID) >= 0)
        {
            _pairs.Add((source, target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Minimum)
        {
            return;
        }
        var count = _pairs.Count;
        for (var i = count - 1; i >= 0; --i)
        {
            if (_pairs[i].A == source)
            {
                _pairs.RemoveAt(i);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Partner(actor) != null)
        {
            hints.Add("Minimum: move next to your tethered partner!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Partner(actor) is Actor partner)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(partner.Position, 2f, 5f));
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => Partner(pc) == player ? PlayerPriority.Interesting : PlayerPriority.Irrelevant;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Partner(pc) is Actor partner)
        {
            Arena.AddLine(pc.Position, partner.Position, Colors.Safe);
        }
    }
}

sealed class WokenWind(BossModule module) : BossComponent(module)
{
    private const float Radius = 5f;
    private readonly List<Actor> _winds = module.Enemies((uint)OID.WokenWind);

    private static bool IsChicken(Actor actor) => actor.FindStatus((uint)SID.Chicken) != null;

    private bool AnyActive()
    {
        var count = _winds.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!_winds[i].IsDeadOrDestroyed)
            {
                return true;
            }
        }
        return false;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!AnyActive())
        {
            return;
        }
        if (IsChicken(actor))
        {
            hints.Add("Chicken: run through the Woken Winds!", false);
            return;
        }
        var count = _winds.Count;
        for (var i = 0; i < count; ++i)
        {
            var w = _winds[i];
            if (!w.IsDeadOrDestroyed && actor.Position.InCircle(w.Position, Radius))
            {
                hints.Add("GTFO from Woken Wind!");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var chicken = IsChicken(actor);
        var count = _winds.Count;
        for (var i = 0; i < count; ++i)
        {
            var w = _winds[i];
            if (w.IsDeadOrDestroyed)
            {
                continue;
            }
            if (chicken)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(w.Position, 1.5f, 5f));
            }
            else
            {
                hints.AddForbiddenZone(new SDCircle(w.Position, Radius));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var color = IsChicken(pc) ? Colors.Safe : Colors.Danger;
        var count = _winds.Count;
        for (var i = 0; i < count; ++i)
        {
            var w = _winds[i];
            if (!w.IsDeadOrDestroyed)
            {
                Arena.AddCircleUnfilled(w.Position, Radius, color);
            }
        }
    }
}

sealed class T17GilgameshEnkiduStates : StateMachineBuilder
{
    public T17GilgameshEnkiduStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BitterEnd>()
            .ActivateOnEnter<BitterEndCleaveP1>()
            .ActivateOnEnter<WhirlwindSlashP1>()
            .ActivateOnEnter<AeroII>()
            .ActivateOnEnter<Missile>()
            .ActivateOnEnter<EerieSoundwave>()
            .ActivateOnEnter<Pradamante>()
            .ActivateOnEnter<MinimumTethers>()
            .ActivateOnEnter<WokenWind>()
            .Raw.Update = () => module.PrimaryActor.IsDeadOrDestroyed || EnkiduDead(module);
    }

    private static bool EnkiduDead(BossModule module)
    {
        var enkidu = module.Enemies((uint)OID.Enkidu);
        return enkidu.Count != 0 && enkidu[0].IsDead;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 85u, NameID = 2665u, SortOrder = 1)]
public sealed class T17GilgameshEnkidu(WorldState ws, Actor primary) : BossModule(ws, primary, new(-128f, default), new ArenaBoundsCircle(23f))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID == (uint)OID.Enkidu ? 1 : 0;
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Enkidu));
    }
}

sealed class WhirlwindSlashP2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhirlwindSlashP2, 8f);
sealed class BitterEndCleaveP2(BossModule module) : Components.Cleave(module, (uint)AID.BitterEndP2, new AOEShapeCone(10f, 45f.Degrees()));
sealed class Bloomshower(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Bloomshower1, (uint)AID.Bloomshower2], new AOEShapeDonutSector(4f, 8.5f, 45f.Degrees()));
sealed class Moonlight(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.Moonlight1, (uint)AID.Moonlight2]);
sealed class InvisibleTouch(BossModule module) : Components.SimpleAOEs(module, (uint)AID.InvisibleTouch, 8f);
sealed class Dragonfire(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Dragonfire, new AOEShapeRect(41.5f, 2f));
sealed class Dragonspirit(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Dragonspirit, 7.5f);
sealed class Masamune(BossModule module) : Components.ChargeAOEs(module, (uint)AID.Masamune, 4f);

sealed class Icewind(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect rect = new(44.5f, 2f);
    private readonly List<AOEInstance> _aoes = [with(24)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var deadline = aoes[0].Activation.AddSeconds(1d);
        for (var i = 0; i < count; ++i)
        {
            ref var aoe = ref aoes[i];
            var imminent = aoe.Activation <= deadline;
            aoe.Risky = imminent;
            aoe.Color = imminent ? Colors.Danger : default;
        }
        return aoes;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.Icewind1 or (uint)AID.Icewind2)
        {
            _aoes.Add(new(rect, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
            _aoes.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.Icewind1 or (uint)AID.Icewind2)
        {
            var count = _aoes.Count;
            var id = caster.InstanceID;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].ActorID == id)
                {
                    _aoes.RemoveAt(i);
                    ++NumCasts;
                    return;
                }
            }
        }
    }
}

sealed class SwordDance(BossModule module) : Components.GenericAOEs(module)
{
    private const int Hits = 8;
    private static readonly AOEShapeCone cone = new(8.5f, 60f.Degrees());
    private AOEInstance[] _aoe = [];
    private int _hits;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SwordDanceCast)
        {
            _aoe = [new(cone, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell, 0.1d))];
            _hits = 0;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.SwordDance && ++_hits >= Hits)
        {
            _aoe = [];
            ++NumCasts;
        }
    }

    public override void Update()
    {
        if (_aoe.Length != 0 && WorldState.CurrentTime > _aoe[0].Activation.AddSeconds(5d))
        {
            _aoe = [];
        }
    }
}

sealed class AddsHints(BossModule module) : BossComponent(module)
{
    private static bool AnyAlive(List<Actor> actors)
    {
        var count = actors.Count;
        for (var i = 0; i < count; ++i)
        {
            var a = actors[i];
            if (!a.IsDeadOrDestroyed && a.IsTargetable)
            {
                return true;
            }
        }
        return false;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (AnyAlive(Module.Enemies((uint)OID.IronChain)))
        {
            hints.Add("Kill the Iron Chain to free the chained player!");
        }
        if (AnyAlive(Module.Enemies((uint)OID.DragonsHead)))
        {
            hints.Add("Kill the Dragon's Heads before Dragonstrike!");
        }
    }
}

sealed class T17GilgameshStates : StateMachineBuilder
{
    public T17GilgameshStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<WhirlwindSlashP2>()
            .ActivateOnEnter<BitterEndCleaveP2>()
            .ActivateOnEnter<Bloomshower>()
            .ActivateOnEnter<Moonlight>()
            .ActivateOnEnter<InvisibleTouch>()
            .ActivateOnEnter<Dragonfire>()
            .ActivateOnEnter<Dragonspirit>()
            .ActivateOnEnter<Masamune>()
            .ActivateOnEnter<Icewind>()
            .ActivateOnEnter<SwordDance>()
            .ActivateOnEnter<AddsHints>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", PrimaryActorOID = (uint)OID.GilgameshP2, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 85u, NameID = 2665u, SortOrder = 2)]
public sealed class T17Gilgamesh(WorldState ws, Actor primary) : BossModule(ws, primary, new(-25.6f, default), new ArenaBoundsCircle(21.5f))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.IronChain => 2,
                (uint)OID.DragonsHead => 1,
                _ => 0
            };
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.IronChain));
        Arena.Actors(Enemies((uint)OID.DragonsHead));
    }
}
