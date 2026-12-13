namespace BossMod.Heavensward.Alliance.A14Echidna;

class SickleStrike(BossModule module) : Components.SingleTargetCast(module, (uint)AID.SickleStrike);

abstract class SickleSlash(BossModule module, uint aid) : Components.SimpleAOEs(module, aid, new AOEShapeRect(18.5f, 30));
class SickleSlash1(BossModule module) : SickleSlash(module, (uint)AID.SickleSlash1);
class SickleSlash2(BossModule module) : SickleSlash(module, (uint)AID.SickleSlash2);

class AbyssalReaper(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AbyssalReaper, 14);
class AbyssalReaperKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.AbyssalReaper, 5, shape: new AOEShapeCircle(14f), stopAtWall: true);
class Petrifaction1(BossModule module) : Components.CastGaze(module, (uint)AID.Petrifaction1);
class Petrifaction2(BossModule module) : Components.CastGaze(module, (uint)AID.Petrifaction2);
class BloodyHarvest(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BloodyHarvest, 12);
class Deathstrike(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Deathstrike, new AOEShapeRect(62, 3));
class FlameWreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlameWreath, 18);
class SerpentineStrike(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SerpentineStrike, 20);
class DemonicDescent(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Icon63, (uint)AID.DemonicDescent, 10f, 5.1f, 8, 24)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == StackAction)
        {
            Stacks.Clear();
            ++NumFinishedStacks;
        }
    }
}
class EchidnaCleave(BossModule module) : Components.Cleave(module, (uint)AID.AutoAttack3, new AOEShapeCone(14f, 60f.Degrees()), [(uint)OID.Echidna]);

class Gehenna(BossModule module) : Components.RaidwideInstant(module, (uint)AID.Gehenna, 1.5d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Unknown && Activation == default)
        {
            Activation = WorldState.FutureTime(Delay);
        }
    }
}

class SplitTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor a, Actor b)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether2 || WorldState.Actors.Find(tether.Target) is not { } target)
        {
            return;
        }

        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a == source && b == target || a == target && b == source)
            {
                return;
            }
        }
        _tethers.Add((source, target));
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether2)
        {
            return;
        }

        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a == source || b == source)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a.IsDeadOrDestroyed || b.IsDeadOrDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            Arena.AddLine(a.Position, b.Position, Colors.Danger);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a.TargetID == actor.InstanceID || b.TargetID == actor.InstanceID)
            {
                hints.Add("Separate tethered adds!");
                return;
            }
        }
    }
}

class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Bloodguard, (uint)OID.Echidna, (uint)OID.Dexter, (uint)OID.Sinister]);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 120, NameID = 4631, SortOrder = 4)]
public class A14Echidna(WorldState ws, Actor primary) : BossModule(ws, primary, new(288, -126), new ArenaBoundsCircle(29.5f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        if (!PrimaryActor.IsDeadOrDestroyed)
        {
            Arena.Actor(PrimaryActor);
        }

        Arena.Actors(Enemies((uint)OID.Echidna));
        Arena.Actors(Enemies((uint)OID.Dexter));
        Arena.Actors(Enemies((uint)OID.Sinister));
        Arena.Actors(Enemies((uint)OID.Bloodguard));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Boss => 0,
                _ => 1
            };
        }
    }
}
