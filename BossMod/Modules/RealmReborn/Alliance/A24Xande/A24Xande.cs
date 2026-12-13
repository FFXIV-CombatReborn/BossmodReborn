namespace BossMod.RealmReborn.Alliance.A24Xande;

class KnucklePress(BossModule module) : Components.SimpleAOEs(module, (uint)AID.KnucklePress, 10);
class BurningRave1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BurningRave1, 8);
class BurningRave2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BurningRave2, 8);
class AuraCannon(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AuraCannon, new AOEShapeRect(64f, 5f));

sealed class AncientQuake(BossModule module) : Components.RaidwideInstant(module, (uint)AID.AncientQuake, 1.7d)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.AetherialMine && Activation == default)
        {
            Activation = WorldState.FutureTime(Delay);
        }
    }
}

sealed class Imperium(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Stackmarker, (uint)AID.Imperium, 6f, 7.1d, 4)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.Imperium || Stacks.Count == 0)
        {
            return;
        }

        var target = spell.TargetXZ;
        var best = 0;
        var bestDist = float.MaxValue;
        for (var i = 0; i < Stacks.Count; ++i)
        {
            var d = (Stacks[i].Target.Position - target).LengthSq();
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        Stacks.RemoveAt(best);
        ++NumFinishedStacks;
    }
}

sealed class Levitation(BossModule module) : BossComponent(module)
{
    private const float PadRadius = 5f;
    private readonly List<WPos> _pads = [];
    private DateTime _quagaAt;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AncientQuaga)
        {
            _quagaAt = Module.CastFinishAt(spell);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Imperium:
                _pads.Add(spell.TargetXZ);
                break;
            case (uint)AID.AncientQuaga:
                _quagaAt = default;
                _pads.Clear();
                break;
        }
    }

    private bool OnPad(Actor actor)
    {
        for (var i = 0; i < _pads.Count; ++i)
        {
            if (actor.Position.InCircle(_pads[i], PadRadius))
            {
                return true;
            }
        }
        return false;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_quagaAt == default)
        {
            return;
        }

        if (_pads.Count != 0)
        {
            hints.Add("Stand on a levitation pad!", !OnPad(actor));
        }
        else if (actor.FindStatus((uint)SID.Levitation) == null)
        {
            hints.Add("Stack for imperium to get levitation!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = _pads.Count;
        if (count == 0)
        {
            return;
        }

        if (_quagaAt != default)
        {
            var zones = new ShapeDistance[count];
            for (var i = 0; i < count; ++i)
            {
                zones[i] = new SDInvertedCircle(_pads[i], PadRadius);
            }

            hints.AddForbiddenZone(new SDIntersection(zones), _quagaAt);
        }
        else if (!OnPad(actor))
        {
            var best = _pads[0];
            var bestDist = (best - actor.Position).LengthSq();
            for (var i = 1; i < count; ++i)
            {
                var d = (_pads[i] - actor.Position).LengthSq();
                if (d < bestDist)
                {
                    bestDist = d;
                    best = _pads[i];
                }
            }
            hints.GoalZones.Add(AIHints.GoalSingleTarget(best, PadRadius, 5f));
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _pads.Count; ++i)
        {
            Arena.ZoneCircle(_pads[i], PadRadius, Colors.SafeFromAOE);
        }
    }
}

sealed class AetherialMines(BossModule module) : Components.GenericTowers(module)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.AetherialMine)
        {
            Towers.Add(new(actor.Position, 3f, 1, int.MaxValue, activation: WorldState.FutureTime(9.8d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.AetherochemicalExplosion or (uint)AID.AetherochemicalReaction)
        {
            ++NumCasts;
            var pos = caster.Position;
            for (var i = Towers.Count - 1; i >= 0; --i)
            {
                if (Towers[i].Position.AlmostEqual(pos, 1f))
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }
}

sealed class Circles(BossModule module) : Components.AddsMulti(module, [(uint)OID.StarfallCircle, (uint)OID.StonefallCircle], 2)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (AnyAlive(Module.Enemies((uint)OID.StarfallCircle)) || AnyAlive(Module.Enemies((uint)OID.StonefallCircle)))
        {
            hints.Add("Kill the starfall and stonefall circles!");
        }
    }

    private static bool AnyAlive(List<Actor> actors)
    {
        for (var i = 0; i < actors.Count; ++i)
        {
            var a = actors[i];
            if (!a.IsDead && a.IsTargetable)
            {
                return true;
            }
        }
        return false;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 102, NameID = 2824)]
public class A24Xande(WorldState ws, Actor primary) : BossModule(ws, primary, new(-400, -200), new ArenaBoundsCircle(30f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.StonefallCircle));
        Arena.Actors(Enemies((uint)OID.StarfallCircle));
    }
}
