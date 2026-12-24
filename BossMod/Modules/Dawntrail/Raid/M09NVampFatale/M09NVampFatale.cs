namespace BossMod.Dawntrail.Raid.M09NVampFatale;

sealed class KillerVoice(BossModule module) : Components.RaidwideCast(module, (uint)AID.KillerVoice);
sealed class SadisticScreech(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.SadisticScreech, (uint)AID.SadisticScreech1, 0.9d);

sealed class HalfMoon(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.HalfMoon1, (uint)AID.HalfMoon2, (uint)AID.HalfMoon3, (uint)AID.HalfMoon4, (uint)AID.HalfMoon5, (uint)AID.HalfMoon6, (uint)AID.HalfMoon7, (uint)AID.HalfMoon8], new AOEShapeCone(64f, 90f.Degrees()), 1, 2);

sealed class VampStomp(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VampStomp1, 10f);

sealed class Hardcore(BossModule module) : Components.BaitAwayCast(module, (uint)AID.Hardcore1, 6f, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);

sealed class Hardcore2(BossModule module) : Components.BaitAwayCast(module, (uint)AID.Hardcore2, 15f, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster);

sealed class FlayingFry(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.FlayingFry1, 5f);

sealed class CoffinFiller(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Coffinfiller, (uint)AID.Coffinfiller2, (uint)AID.Coffinfiller3], new AOEShapeRect(32f, 2.5f), 2);

sealed class BlastBeat(BossModule module) : Components.GenericAOEs(module, (uint)AID.BlastBeat)
{
    private static readonly AOEShapeCircle circle = new(8f);
    private readonly List<AOEInstance> _aoes = [with(10)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var len = aoes.Length;
        if (len == 0)
        {
            return [];
        }

        var imminentDeadline = aoes[0].Activation.AddSeconds(1d);
        var visibleDeadline = aoes[0].Activation.AddSeconds(4d);
        var hasLaterWave = aoes[^1].Activation > imminentDeadline;
        var count = 0;
        while (count < len && aoes[count].Activation < visibleDeadline)
        {
            ref var aoe = ref aoes[count];
            var imminent = aoe.Activation < imminentDeadline;
            aoe.Risky = imminent;
            aoe.Color = imminent && hasLaterWave ? Colors.Danger : default;
            ++count;
        }
        return aoes[..count];
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID != (uint)SID.BlastBeat)
        {
            return;
        }

        var (rotation, delay) = status.Extra switch
        {
            0x25 => (-90f, 5.2d),
            0x33 => (90f, 8.7d),
            0x37 => (-90f, 12.1d),
            _ => default
        };
        if (delay != default)
        {
            var center = Arena.Center;
            AddAOE(actor.InstanceID, (center + (actor.Position - center).Rotate(rotation.Degrees())).Quantized(), WorldState.FutureTime(delay));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && IndexOf(caster.InstanceID) < 0)
        {
            AddAOE(caster.InstanceID, spell.LocXZ, Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            Remove(caster.InstanceID);
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.VampetteFatale)
        {
            Remove(actor.InstanceID);
        }
    }

    private void AddAOE(ulong actorID, WPos origin, DateTime activation)
    {
        _aoes.Add(new(circle, origin, default, activation, actorID: actorID, shapeDistance: circle.Distance(origin, default)));
        SortHelpers.SortAOEByActivation(_aoes);
    }

    private int IndexOf(ulong actorID)
    {
        var count = _aoes.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_aoes[i].ActorID == actorID)
            {
                return i;
            }
        }
        return -1;
    }

    private void Remove(ulong actorID)
    {
        var index = IndexOf(actorID);
        if (index >= 0)
        {
            _aoes.RemoveAt(index);
        }
    }
}

sealed class DeadWake(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeadWake1, new AOEShapeRect(10f, 10f));

sealed class PenetratingPitch(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.PenetratingPitch1, 5f, 2, 4);

sealed class BrutalRain(BossModule module) : Components.StackWithIcon(module, (uint)IconID.BrutalRain, (uint)AID.BrutalRain1, 6f, 5d, maxCasts: 5)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID != StackAction || Stacks.Count == 0)
        {
            return;
        }

        var satisfied = Module.PrimaryActor.FindStatus((uint)SID.Satisfied)?.Extra ?? 0;
        if (CastCounter >= 3 + satisfied)
        {
            CastCounter = 0;
            Stacks.Clear();
        }
        else
        {
            Stacks.Ref(0).Activation = WorldState.FutureTime(1.1d);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.PulpingPulse)
        {
            CastCounter = 0;
            Stacks.Clear();
        }
    }
}

sealed class FinaleFatale(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeDonut donut = new(20f, 40f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.FinaleFatale or (uint)AID.FinaleFatale2)
        {
            _aoe = [new(donut, Arena.Center, default, Module.CastFinishAt(spell))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.FinaleFatale or (uint)AID.FinaleFatale2)
        {
            _aoe = [];
        }
    }
}

sealed class FinaleFataleRaidwide(BossModule module) : Components.RaidwideCastsDelay(module, [(uint)AID.FinaleFatale, (uint)AID.FinaleFatale2],
[(uint)AID.FinaleFatale1, (uint)AID.FinaleFatale3], 1.1d);
sealed class BarbedBurst(BossModule module) : Components.CastHint(module, (uint)AID.BarbedBurst, "Kill the Fatal Flail!", true);

sealed class CrowdKill(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.CrowdKill, (uint)AID.CrowdKill1, 5.4d);

sealed class PulpingPulse(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PulpingPulse, 5f);

sealed class AetherlettingHit(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Aetherletting1, 6f);

sealed class AetherlettingCross(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Aetherletting2, new AOEShapeCross(40f, 3f));

sealed class InsatiableThirst(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.InsatiableThirst, (uint)AID.InsatiableThirst1, 3.3d);

sealed class Plummet(BossModule module) : Components.CastTowers(module, (uint)AID.Plummet, 3f, 1, 8);

sealed class NeckBiter(BossModule module) : Components.Voidzone(module, 3f, GetNeckbiters, 2f)
{
    private static Actor[] GetNeckbiters(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Neckbiter);
        var count = enemies.Count;
        var index = 0;
        var neckbiters = new Actor[count];
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                neckbiters[index++] = z;
            }
        }
        return neckbiters;

    }
}

sealed class CoffinMaker(BossModule module) : Components.Voidzone(module, 3f, GetCoffinMakers, 7f)
{
    private static Actor[] GetCoffinMakers(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Coffinmaker1);
        var count = enemies.Count;
        var index = 0;
        var coffinmakers = new Actor[count];
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                coffinmakers[index++] = z;
            }
        }
        return coffinmakers;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, PrimaryActorOID = (uint)OID.VampFatale, Contributors = "HerStolenLight", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 1068u, NameID = 14300u)]
public sealed class M09NVampFatale(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsSquare(20f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.FatalFlail));
        Arena.Actors(Enemies((uint)OID.Coffinmaker));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.FatalFlail => 2,
                (uint)OID.Coffinmaker => 1,
                _ => 0
            };
        }
    }
}
