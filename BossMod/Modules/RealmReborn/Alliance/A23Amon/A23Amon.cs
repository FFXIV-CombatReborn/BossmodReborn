namespace BossMod.RealmReborn.Alliance.A23Amon;

class BlizzagaForte(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlizzagaForte, 10f);
class Darkness(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Darkness, new AOEShapeCone(8f, 60f.Degrees()));
sealed class Coloratura(BossModule module) : Components.Cleave(module, (uint)AID.Coloratura, new AOEShapeCone(12f, 60f.Degrees()));
sealed class ByProducts(BossModule module) : Components.AddsMulti(module, [(uint)OID.ExperimentalByProduct33, (uint)OID.ExperimentalByProduct66], 2);
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Kichiknebik, (uint)OID.KumKum], 1);

sealed class FiragaForte(BossModule module) : Components.RaidwideInstant(module, (uint)AID.FiragaForte)
{
    private bool _afterCurtainCall;

    public override void Update()
    {
        if (Activation != default && WorldState.CurrentTime > Activation.AddSeconds(3d))
        {
            Activation = default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        switch (spell.Action.ID)
        {
            case (uint)AID.MidwinterTragedy:
                Activation = WorldState.FutureTime(6.2d);
                break;
            case (uint)AID.CurtainCall:
                Activation = WorldState.FutureTime(6.2d);
                _afterCurtainCall = true;
                break;
            case (uint)AID.FiragaForte:
                if (_afterCurtainCall)
                {
                    Activation = WorldState.FutureTime(6.3d);
                    _afterCurtainCall = false;
                }
                break;
        }
    }
}

sealed class IceCages(BossModule module) : Components.CastCounter(module, (uint)AID.MidwinterTragedy)
{
    private BitMask _targets;
    private readonly List<Actor> _cages = module.Enemies((uint)OID.IceCage);

    private int AliveCages()
    {
        var count = 0;
        for (var i = 0; i < _cages.Count; ++i)
        {
            if (!_cages[i].IsDead)
            {
                ++count;
            }
        }
        return count;
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Icon3)
        {
            _targets.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _targets.Reset();
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_targets[slot])
        {
            hints.Add("You will be frozen into an ice cage!", false);
        }

        if (actor.FindStatus((uint)SID.FireToad) != null && AliveCages() > 1)
        {
            hints.Add("Toad breath melts a cage, leave one for curtain call", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _cages.Count; ++i)
        {
            var c = _cages[i];
            if (!c.IsDead)
            {
                Arena.Actor(c, Colors.Object, true);
            }
        }
    }
}

sealed class DimensionalCompression(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _orbs = [];
    private readonly List<Actor> _growing = [];

    private List<Actor> GrowingAdds()
    {
        _growing.Clear();
        AddGrowing(Module.Enemies((uint)OID.Kichiknebik));
        AddGrowing(Module.Enemies((uint)OID.KumKum));
        return _growing;
    }

    private void AddGrowing(List<Actor> adds)
    {
        for (var i = 0; i < adds.Count; ++i)
        {
            var a = adds[i];
            if (!a.IsDead && a.FindStatus((uint)SID.Minimum) == null)
            {
                _growing.Add(a);
            }
        }
    }

    private bool IsTethered(Actor actor)
    {
        for (var i = 0; i < _orbs.Count; ++i)
        {
            if (_orbs[i].Tether.Target == actor.InstanceID)
            {
                return true;
            }
        }
        return false;
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether1 && !_orbs.Contains(source))
        {
            _orbs.Add(source);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Tether1)
        {
            _orbs.Remove(source);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (IsTethered(actor))
        {
            hints.Add(GrowingAdds().Count != 0 ? "Lead the orb into an add!" : "Orb will shrink you!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!IsTethered(actor))
        {
            return;
        }

        var adds = GrowingAdds();
        Actor? closest = null;
        var bestDist = float.MaxValue;
        for (var i = 0; i < adds.Count; ++i)
        {
            var d = (adds[i].Position - actor.Position).LengthSq();
            if (d < bestDist)
            {
                bestDist = d;
                closest = adds[i];
            }
        }
        if (closest != null)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(closest.Position, closest.HitboxRadius + 1f, 5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _orbs.Count; ++i)
        {
            var o = _orbs[i];
            Arena.Actor(o, Colors.Object, true);
            if (o.Tether.Target != pc.InstanceID)
            {
                continue;
            }

            Arena.AddLine(o.Position, pc.Position, Colors.Danger);
            var adds = GrowingAdds();
            for (var j = 0; j < adds.Count; ++j)
            {
                Arena.AddCircleUnfilled(adds[j].Position, adds[j].HitboxRadius + 1f, Colors.Safe);
            }
        }
    }
}

class CurtainCall(BossModule module) : Components.CastLineOfSightAOE(module, (uint)AID.CurtainCall, 60f)
{
    private readonly List<Actor> _actorsBuffer = [];
    public override ReadOnlySpan<Actor> BlockerActors()
    {
        var boulders = Module.Enemies((uint)OID.IceCage);
        var count = boulders.Count;
        if (count == 0)
        {
            return [];
        }

        var actors = _actorsBuffer;
        actors.Clear();
        for (var i = 0; i < count; ++i)
        {
            var b = boulders[i];
            if (!b.IsDead)
            {
                actors.Add(b);
            }
        }
        return CollectionsMarshal.AsSpan(actors);
    }
}

class ThundagaForte1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThundagaForte1, 6f);
class ThundagaForte2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThundagaForte2, 6f);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 102, NameID = 2821)]
public class A23Amon(WorldState ws, Actor primary) : BossModule(ws, primary, new(default, -200f), new ArenaBoundsCircle(30f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.KumKum));
        Arena.Actors(Enemies((uint)OID.Kichiknebik));
        Arena.Actors(Enemies((uint)OID.ExperimentalByProduct66));
        Arena.Actors(Enemies((uint)OID.ExperimentalByProduct33));
    }
}
