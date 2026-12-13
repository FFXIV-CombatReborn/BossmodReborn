namespace BossMod.Heavensward.Extreme.Ex5Nidhogg;

sealed class TheScarletWhisper(BossModule module) : Components.Cleave(module, (uint)AID.TheScarletWhisper, new AOEShapeCone(22f, 60f.Degrees()));
sealed class Drachenlance(BossModule module) : Components.Cleave(module, (uint)AID.Drachenlance, new AOEShapeCone(12.7f, 45f.Degrees()));
sealed class DeafeningBellow(BossModule module) : Components.CastCounter(module, (uint)AID.DeafeningBellow);
sealed class Touchdown(BossModule module) : Components.CastCounter(module, (uint)AID.Touchdown);
sealed class HorridRoarFloor(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HorridRoarFloor, 6f);
sealed class HotWing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HotWing, new AOEShapeRect(28.5f, 31f));
sealed class HotTail(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HotTail, new AOEShapeRect(62.5f, 8f));

sealed class TheSerpentsApple(BossModule module) : Components.Cleave(module, (uint)AID.TheSerpentsApple, new AOEShapeCone(12f, 45f.Degrees()), [(uint)OID.ShadowBrobinyak]);
sealed class ElectricPredation(BossModule module) : Components.Cleave(module, (uint)AID.ElectricPredation, new AOEShapeCone(12.9f, 60f.Degrees()), [(uint)OID.ShadowFalak]);
sealed class RipperClaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RipperClaw, new AOEShapeCone(8.4f, 45f.Degrees()));
sealed class Fireball(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fireball, 6f);
sealed class MortalChorus(BossModule module) : Components.CastCounter(module, (uint)AID.MortalChorus);
sealed class FinalChorus(BossModule module) : Components.CastCounter(module, (uint)AID.FinalChorus);

sealed class Geirskogul(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Geirskogul, new AOEShapeRect(64.7f, 4f));
sealed class AlaMorn(BossModule module) : Components.SingleTargetCast(module, (uint)AID.AlaMorn);
sealed class SelfDetonate(BossModule module) : Components.CastHint(module, (uint)AID.SelfDetonate, "Kill the Fang and the Claw!", true);
sealed class SuperJump(BossModule module) : Components.ProximityAOEs(module, (uint)AID.SuperJump, 20f);
sealed class FlareStar(BossModule module) : Components.Voidzone(module, 6f, static m => Components.Voidzone.AliveActors(m, (uint)OID.TheSablePrice));
sealed class HighJumpVoidzone(BossModule module) : Components.Voidzone(module, 8f, static m => Components.Voidzone.ActiveEventObjects(m, (uint)OID.HighJumpVoidzone));
sealed class DarkdragonDiveVoidzone(BossModule module) : Components.Voidzone(module, 6f, static m => Components.Voidzone.ActiveEventObjects(m, (uint)OID.DarkdragonDiveVoidzone));

sealed class Bloodrage(BossModule module) : Components.CastCounter(module, (uint)AID.Bloodrage)
{
    public override bool KeepOnPhaseChange => true;
}

sealed class Cauterize(BossModule module) : Components.GenericAOEs(module, (uint)AID.Cauterize)
{
    private static readonly AOEShapeRect _shape = new(92f, 11f);
    private AOEInstance[] _aoe = [];
    private WPos _lastOrigin;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void Update()
    {
        var boss = Module.PrimaryActor;
        if (_aoe.Length != 0 || boss.IsTargetable)
        {
            return;
        }

        var pos = boss.Position;
        var offset = pos - Arena.Center;
        var dist = Math.Max(Math.Abs(offset.X), Math.Abs(offset.Z));
        if (dist is > 30f and < 35f && !pos.AlmostEqual(_lastOrigin, 1f))
        {
            _lastOrigin = pos;
            _aoe = [new(_shape, pos.Quantized(), boss.Rotation, WorldState.FutureTime(6.2d))];
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _lastOrigin = caster.Position;
            _aoe = [new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell, 0.3d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _aoe = [];
        }
    }
}

abstract class LocationSpread(BossModule module, uint icon, uint aid, float radius, double delay) : Components.SpreadFromIcon(module, icon, aid, radius, delay)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != SpreadAction)
        {
            return;
        }

        var count = Spreads.Count;
        if (count == 0)
        {
            return;
        }

        var bestIdx = 0;
        var bestDistSq = (Spreads[0].Target.Position - spell.TargetXZ).LengthSq();
        for (var i = 1; i < count; ++i)
        {
            var d = (Spreads[i].Target.Position - spell.TargetXZ).LengthSq();
            if (d < bestDistSq)
            {
                bestDistSq = d;
                bestIdx = i;
            }
        }
        Spreads.RemoveAt(bestIdx);
        ++NumFinishedSpreads;
    }

    public override void Update()
    {
        base.Update();
        var cutoff = WorldState.CurrentTime.AddSeconds(-2d);
        for (var i = Spreads.Count - 1; i >= 0; --i)
        {
            if (Spreads[i].Activation < cutoff)
            {
                Spreads.RemoveAt(i);
            }
        }
    }
}

sealed class HorridRoarSky(BossModule module) : LocationSpread(module, (uint)IconID.HorridRoar, (uint)AID.HorridRoarSky, 6f, 5.9d);

sealed class HighJump(BossModule module) : LocationSpread(module, (uint)IconID.HighJump, (uint)AID.HighJump, 8f, 5.1d)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Spreads.Count != 0 && IsSpreadTarget(actor))
        {
            hints.AddForbiddenZone(new SDCircle(Arena.Center, 13f), Spreads[0].Activation);
        }
    }
}

sealed class SoulTether(BossModule module) : Components.BaitAwayTethers(module, 5f, (uint)TetherID.SoulTether, (uint)AID.SoulTether, activationDelay: 6.2d)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (CurrentBaits.Count == 0)
        {
            return;
        }

        var tethered = IsBaitTarget(actor);
        if (actor.Role == Role.Tank)
        {
            if (!tethered)
            {
                hints.Add("Take a soul tether from a healer!");
            }
        }
        else if (tethered)
        {
            hints.Add("Pass the soul tether to a tank!");
        }
    }
}

sealed class Fangbound(BossModule module) : BossComponent(module)
{
    public BitMask Players;

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Fangbound && Raid.FindSlot(source.InstanceID) is var slot && slot >= 0)
        {
            Players.Set(slot);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Fangbound && Raid.FindSlot(source.InstanceID) is var slot && slot >= 0)
        {
            Players.Clear(slot);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Players[slot])
        {
            hints.Add("Fangbound: avoid taking damage!", false);
        }
    }
}

sealed class EyeOfTheTyrant(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.EyeOfTheTyrant, 6f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == StackAction && Stacks.Count != 0 && Module.FindComponent<Fangbound>() is Fangbound fang)
        {
            var forbidden = fang.Players;
            var target = Raid.FindSlot(spell.TargetID);
            if (target >= 0)
            {
                forbidden.Clear(target);
            }

            Stacks.Ref(Stacks.Count - 1).ForbiddenPlayers = forbidden;
        }
    }
}

sealed class DarkdragonDive(BossModule module) : Components.CastTowers(module, (uint)AID.DarkdragonDive, 5f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == WatchedAction && Towers.Count != 0 && Module.FindComponent<HighJump>() is HighJump jumps)
        {
            BitMask forbidden = default;
            var spreads = jumps.Spreads;
            var count = spreads.Count;
            for (var i = 0; i < count; ++i)
            {
                var slot = Raid.FindSlot(spreads[i].Target.InstanceID);
                if (slot >= 0)
                {
                    forbidden.Set(slot);
                }
            }
            Towers.Ref(Towers.Count - 1).ForbiddenSoakers = forbidden;
        }
    }
}

sealed class AkhMorn(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.AkhMornFirst, 6f, 6)
{
    private readonly HashSet<ulong> _inProgress = [];
    public int NumRestHits;

    public override void OnCastFinished(Actor caster, ActorCastInfo spell) { }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var stacks = CollectionsMarshal.AsSpan(Stacks);
        var len = stacks.Length;
        switch (spell.Action.ID)
        {
            case (uint)AID.AkhMornFirst:
                var idx = -1;
                for (var i = 0; i < len; ++i)
                {
                    var s = stacks[i];
                    if (s.Target.InstanceID == spell.MainTargetID)
                    {
                        idx = i;
                        break;
                    }
                    if (!_inProgress.Contains(s.Target.InstanceID) && (idx < 0 || s.Activation < stacks[idx].Activation))
                    {
                        idx = i;
                    }
                }
                if (idx >= 0)
                {
                    stacks[idx].Activation = WorldState.FutureTime(2.2d);
                    _inProgress.Add(stacks[idx].Target.InstanceID);
                }
                break;
            case (uint)AID.AkhMornRest:
                ++NumRestHits;
                var next = WorldState.FutureTime(1.1d);
                for (var i = 0; i < len; ++i)
                {
                    if (_inProgress.Contains(stacks[i].Target.InstanceID))
                    {
                        stacks[i].Activation = next;
                    }
                }
                break;
        }
    }

    public override void Update()
    {
        base.Update();
        var cutoff = WorldState.CurrentTime.AddSeconds(-0.8d);
        for (var i = Stacks.Count - 1; i >= 0; --i)
        {
            var s = Stacks[i];
            if (s.Activation < cutoff)
            {
                _inProgress.Remove(s.Target.InstanceID);
                Stacks.RemoveAt(i);
                ++NumFinishedStacks;
            }
        }
    }
}

sealed class BitterHate(BossModule module) : BossComponent(module)
{
    private readonly int[] _stacks = new int[PartyState.MaxAllianceSize];

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.BitterHate && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _stacks[slot] = status.Extra;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.BitterHate && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _stacks[slot] = 0;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.Role != Role.Tank)
        {
            return;
        }

        var own = _stacks[slot];
        if (own >= 5)
        {
            hints.Add($"Bitter Hate x{own}: pass aggro to co-tank!");
            return;
        }
        var party = Raid.WithSlot(false, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (s, p) = party[i];
            if (s != slot && p.Role == Role.Tank && _stacks[s] >= 5)
            {
                hints.Add("Taunt! Co-tank has high Bitter Hate stacks.");
                return;
            }
        }
    }
}

sealed class FlameBlast(BossModule module) : Components.GenericAOEs(module, (uint)AID.FlameBlast)
{
    private static readonly AOEShapeRect _shape = new(50.5f, 8.5f);
    private readonly List<AOEInstance> _aoes = [];

    public int ActiveCount => _aoes.Count;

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
            aoe.Color = aoe.Activation < deadline ? Colors.Danger : default;
        }
        return aoes;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var activation = Module.CastFinishAt(spell, 0.2d);
            var index = _aoes.Count;
            while (index > 0 && _aoes[index - 1].Activation > activation)
            {
                --index;
            }

            _aoes.Insert(index, new(_shape, spell.LocXZ, spell.Rotation, activation, actorID: caster.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            var count = _aoes.Count;
            var id = caster.InstanceID;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].ActorID == id)
                {
                    _aoes.RemoveAt(i);
                    return;
                }
            }
            if (count != 0)
            {
                _aoes.RemoveAt(0);
            }
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 170u, NameID = 3458u)]
public sealed class Ex5Nidhogg(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsSquare(21.5f))
{
    private static readonly uint[] _adds = [(uint)OID.ShadowBrobinyak, (uint)OID.ShadowFalak, (uint)OID.ShadowDragon, (uint)OID.NidhoggsFang, (uint)OID.NidhoggsClaw];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies(_adds));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.ShadowBrobinyak => 3,
                (uint)OID.ShadowFalak => 2,
                (uint)OID.ShadowDragon or (uint)OID.NidhoggsFang => 1,
                (uint)OID.NidhoggsClaw => AIHints.Enemy.PriorityInvincible,
                _ => 0
            };
        }
    }
}
