namespace BossMod.RealmReborn.Alliance.A22Glasya;

class Aura(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Aura, 8);
class VileUtterance(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VileUtterance, new AOEShapeCone(64f, 22.5f.Degrees()));

sealed class BloodMoon(BossModule module) : Components.RaidwideInstant(module, (uint)AID.BloodMoon)
{
    private int _numUtterances;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.VileUtterance)
        {
            Activation = WorldState.FutureTime((++_numUtterances & 1) != 0 ? 16.4d : 5.1d);
        }
    }
}

sealed class AstralPunch(BossModule module) : Components.Cleave(module, (uint)AID.AstralPunch, new AOEShapeCone(12f, 45f.Degrees()))
{
    private const double Warning = 3d;
    private static readonly double[] _delays = [14.5d, 34d, 15.2d];

    private bool Due => NextExpected != default && WorldState.CurrentTime >= NextExpected.AddSeconds(-Warning);

    public override void Update()
    {
        if (NextExpected == default)
        {
            NextExpected = WorldState.FutureTime(_delays[0]);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            NextExpected = WorldState.FutureTime(_delays[Math.Min(NumCasts, _delays.Length - 1)]);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Due)
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Due)
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Due)
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }
}

sealed class ClockworkWrights(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _wrights = module.Enemies((uint)OID.ClockworkWright);

    private Actor? Held(Actor wright)
        => wright.Tether.ID == (uint)TetherID.Tether22 && WorldState.Actors.Find(wright.Tether.Target) is Actor target && Raid.FindSlot(target.InstanceID) >= 0 ? target : null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        for (var i = 0; i < _wrights.Count; ++i)
        {
            var w = _wrights[i];
            if (!w.IsDead && Held(w) == actor)
            {
                hints.Add("Bound by a wright until it dies!", false);
                return;
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        for (var i = 0; i < _wrights.Count; ++i)
        {
            var w = _wrights[i];
            if (!w.IsDead && Held(w) != null)
            {
                hints.Add("Kill the wright holding a player");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        for (var i = 0; i < _wrights.Count; ++i)
        {
            var w = _wrights[i];
            if (!w.IsDead && hints.FindEnemy(w) is AIHints.Enemy e)
            {
                e.Priority = Held(w) != null ? 1 : AIHints.Enemy.PriorityPointless;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _wrights.Count; ++i)
        {
            var w = _wrights[i];
            if (w.IsDead)
            {
                continue;
            }

            Arena.Actor(w, Colors.Enemy);
            if (Held(w) is Actor target)
            {
                Arena.AddLine(w.Position, target.Position, target == pc ? Colors.Danger : Colors.Object);
            }
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 102, NameID = 2815)]
public class A22Glasya(WorldState ws, Actor primary) : BossModule(ws, primary, new(0, -200), new ArenaBoundsCircle(30));
