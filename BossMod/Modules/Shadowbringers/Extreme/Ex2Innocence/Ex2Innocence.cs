namespace BossMod.Shadowbringers.Extreme.Ex2Innocence;

sealed class Shadowreaver(BossModule module) : Components.RaidwideCast(module, (uint)AID.Shadowreaver);
sealed class ScoldsBridle(BossModule module) : Components.RaidwideCast(module, (uint)AID.ScoldsBridle);
sealed class HolySword(BossModule module) : Components.SingleTargetCast(module, (uint)AID.HolySword);
sealed class RighteousBolt(BossModule module) : Components.SingleTargetCast(module, (uint)AID.RighteousBolt);
sealed class HolyTrinity(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HolyTrinity, new AOEShapeRect(40f, 2f));
sealed class SoulAndBody(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeDonutSector _shape = new(15f, 20f, 20f.Degrees());
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var first = aoes[0].Activation;
        var danger = first.AddSeconds(0.5d);
        var max = first.AddSeconds(2.5d);
        var len = 0;
        for (var i = 0; i < count; ++i)
        {
            ref var aoe = ref aoes[i];
            if (aoe.Activation > max)
            {
                break;
            }

            aoe.Color = aoe.Activation < danger ? Colors.Danger : default;
            aoe.Risky = aoe.Activation < danger;
            ++len;
        }
        return aoes[..len];
    }

    public override void Update()
    {
        var threshold = WorldState.CurrentTime.AddSeconds(-1d);
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].Activation < threshold)
            {
                _aoes.RemoveAt(i);
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        int repeats;
        switch (spell.Action.ID)
        {
            case (uint)AID.DreamOfTheRood1:
            case (uint)AID.DreamOfTheRood2:
            case (uint)AID.DreamOfTheRood3:
            case (uint)AID.DreamOfTheRood4:
                repeats = 5;
                break;
            case (uint)AID.SoulAndBody1:
            case (uint)AID.SoulAndBody2:
            case (uint)AID.SoulAndBody3:
            case (uint)AID.SoulAndBody4:
                repeats = 8;
                break;
            default:
                return;
        }
        var center = Arena.Center;
        var offset = spell.LocXZ - center;
        var side = (Angle.FromDirection(offset) - caster.Rotation).Normalized().Rad;
        var step = (side < 0f ? 15f : -15f).Degrees();
        var start = Module.CastFinishAt(spell);
        for (var i = 0; i <= repeats; ++i)
        {
            var rot = step * i;
            var activation = i == 0 ? start : start.AddSeconds(1.35d + (i - 1) * 1d);
            _aoes.Add(new(_shape, center + offset.Rotate(rot), spell.Rotation + rot, activation, actorID: caster.InstanceID));
        }
        _aoes.Sort(static (a, b) => a.Activation.CompareTo(b.Activation));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.DreamOfTheRood1:
            case (uint)AID.DreamOfTheRood2:
            case (uint)AID.DreamOfTheRood3:
            case (uint)AID.DreamOfTheRood4:
            case (uint)AID.DreamOfTheRoodRepeat1:
            case (uint)AID.DreamOfTheRoodRepeat2:
            case (uint)AID.SoulAndBody1:
            case (uint)AID.SoulAndBody2:
            case (uint)AID.SoulAndBody3:
            case (uint)AID.SoulAndBody4:
            case (uint)AID.SoulAndBodyRepeat1:
            case (uint)AID.SoulAndBodyRepeat2:
                ++NumCasts;
                var id = caster.InstanceID;
                var count = _aoes.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (_aoes[i].ActorID == id)
                    {
                        _aoes.RemoveAt(i);
                        return;
                    }
                }
                break;
        }
    }
}

sealed class AddEnrage(BossModule module) : BossComponent(module)
{
    private DateTime _enrage;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_enrage != default)
        {
            hints.Add($"Kill all adds before Flaming Sword enrage in {Math.Max(0d, (_enrage - WorldState.CurrentTime).TotalSeconds):f1}s");
        }
    }

    public override void Update()
    {
        if (_enrage != default && Module.Enemies((uint)OID.ForgivenShame).TrueForAll(static e => e.IsDead) && Module.Enemies((uint)OID.ForgivenVenery).TrueForAll(static e => e.IsDead))
        {
            _enrage = default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SwordSummon:
                _enrage = WorldState.FutureTime(58.9d);
                break;
            case (uint)AID.FlamingSwordEnrage:
                _enrage = default;
                break;
        }
    }
}

sealed class AddLink(BossModule module) : BossComponent(module)
{
    private int _links;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_links > 0)
        {
            hints.Add("Pull the tethered adds apart!");
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.AddLink)
        {
            ++_links;
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.AddLink && _links > 0)
        {
            --_links;
        }
    }
}
sealed class GodRayCone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GodRayCone, new AOEShapeCone(5f, 50f.Degrees()));
sealed class GodRayMedium(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GodRayMedium, new AOEShapeDonutSector(5f, 10f, 50f.Degrees()));
sealed class GodRayOuter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GodRayOuter, new AOEShapeDonutSector(10f, 20f, 50f.Degrees()));
sealed class BeatificVision(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BeatificVision, (uint)AID.BeatificVisionEnrage], new AOEShapeRect(45f, 15f));
sealed class LightPillar(BossModule module) : Components.LineStack(module, aidMarker: (uint)AID.LightPillarMarker, aidResolve: (uint)AID.LightPillar, 5.2d, 40f, 3f, 8, 8);
sealed class DropOfLight(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCircle(10f), (uint)IconID.DropOfLight, (uint)AID.DropOfLight, centerAtTarget: true);
sealed class Starbirth(BossModule module) : Components.CastHint(module, (uint)AID.Starbirth, "Orbs explode when hit by Innocence's attacks (except Holy Trinity)");

sealed class Reprobation(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _out = new(21f, 2f);
    private static readonly AOEShapeRect _back = new(42f, 2f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var first = aoes[0].Activation.AddSeconds(1d);
        for (var i = 0; i < count; ++i)
        {
            aoes[i].Color = aoes[i].Activation < first ? Colors.Danger : default;
        }

        return aoes;
    }

    private void Insert(AOEInstance aoe)
    {
        var index = _aoes.Count;
        while (index > 0 && _aoes[index - 1].Activation > aoe.Activation)
        {
            --index;
        }

        _aoes.Insert(index, aoe);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Reprobation:
                Insert(new(_out, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
                break;
            case (uint)AID.SwordThrow:
                var dir = spell.LocXZ - caster.Position;
                if (dir.LengthSq() > 1f)
                {
                    Insert(new(_back, spell.LocXZ, Angle.FromDirection(-dir), Module.CastFinishAt(spell, 6.9d), actorID: caster.InstanceID));
                }

                break;
            case (uint)AID.ReprobationReturn:
                RemoveBacks(spell.LocXZ);
                Insert(new(_back, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
                break;
        }
    }

    private void RemoveBacks(WPos near)
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].Shape == _back && _aoes[i].Origin.AlmostEqual(near, 2f))
            {
                _aoes.RemoveAt(i);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is not ((uint)AID.Reprobation or (uint)AID.ReprobationReturn))
        {
            return;
        }

        ++NumCasts;
        var shape = spell.Action.ID == (uint)AID.Reprobation ? _out : _back;
        for (var i = 0; i < _aoes.Count; ++i)
        {
            if (_aoes[i].ActorID == caster.InstanceID && _aoes[i].Shape == shape)
            {
                _aoes.RemoveAt(i);
                return;
            }
        }
    }
}

sealed class DuelDescent(BossModule module) : Components.GenericAOEs(module)
{
    private const float HalfWidth = 2.5f;
    private const float Speed = 12f;
    private const float HeadStart = 4f;
    private const double BranchDuration = 1.8d;
    private static readonly AOEShapeRect _branch = new(40f, HalfWidth);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        var threshold = WorldState.CurrentTime.AddSeconds(-BranchDuration);
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].Shape == _branch && _aoes[i].Activation < threshold)
            {
                _aoes.RemoveAt(i);
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.DuelDescentPath)
        {
            return;
        }

        var start = caster.Position;
        var stop = spell.LocXZ;
        var dir = stop - start;
        var len = dir.Length();
        if (len < 1f)
        {
            return;
        }

        var rot = Angle.FromDirection(dir);
        var now = WorldState.CurrentTime;
        var id = caster.InstanceID;
        _aoes.Add(new(new AOEShapeRect(len, HalfWidth), start, rot, now, actorID: id));
        var split = now.AddSeconds(Math.Max(0f, len - HeadStart) / Speed);
        _aoes.Add(new(_branch, stop, rot, split, actorID: id));
        _aoes.Add(new(_branch, stop, rot + 90f.Degrees(), split, actorID: id));
        _aoes.Add(new(_branch, stop, rot - 90f.Degrees(), split, actorID: id));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.DuelDescentPath)
        {
            return;
        }

        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID != caster.InstanceID)
            {
                continue;
            }

            if (_aoes[i].Shape == _branch)
            {
                _aoes.Ref(i).Activation = WorldState.CurrentTime;
            }
            else
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class DuelDescentTether(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeRect(40f, 2.5f), (uint)TetherID.DuelDescent, (uint)AID.DuelDescent, activationDelay: 6.2d)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (IsBaitTarget(actor))
        {
            hints.Add("Run to the far edge, away from the other sword's path!", false);
        }
    }
}

sealed class Ex2InnocenceStates : StateMachineBuilder
{
    public Ex2InnocenceStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Shadowreaver>()
            .ActivateOnEnter<ScoldsBridle>()
            .ActivateOnEnter<HolySword>()
            .ActivateOnEnter<RighteousBolt>()
            .ActivateOnEnter<HolyTrinity>()
            .ActivateOnEnter<SoulAndBody>()
            .ActivateOnEnter<GodRayCone>()
            .ActivateOnEnter<GodRayMedium>()
            .ActivateOnEnter<GodRayOuter>()
            .ActivateOnEnter<BeatificVision>()
            .ActivateOnEnter<LightPillar>()
            .ActivateOnEnter<DropOfLight>()
            .ActivateOnEnter<Starbirth>()
            .ActivateOnEnter<Reprobation>()
            .ActivateOnEnter<DuelDescent>()
            .ActivateOnEnter<DuelDescentTether>()
            .ActivateOnEnter<AddEnrage>()
            .ActivateOnEnter<AddLink>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 667u, NameID = 8353u)]
public sealed class Ex2Innocence(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(20f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.ForgivenShame));
        Arena.Actors(Enemies((uint)OID.ForgivenVenery));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.ForgivenShame => 2,
                (uint)OID.ForgivenVenery => 1,
                _ => 0
            };
        }
    }
}
