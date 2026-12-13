namespace BossMod.RealmReborn.Alliance.A33Cerberus;

static class Belly
{
    public static bool InBelly(Actor actor) => actor.PosRot.Y < -100f;
    public static bool IsMini(Actor actor) => actor.FindStatus((uint)SID.Minimum) != null;
    public static bool WantsBelly(Actor actor) => actor.Role is Role.Melee or Role.Ranged;
}

class TailBlow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailBlow, new AOEShapeCone(19.8f, 45f.Degrees()))
{
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => Belly.InBelly(actor) ? [] : base.ActiveAOEs(slot, actor);
}

class SulphurousBreath1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SulphurousBreath1, new AOEShapeRect(35.8f, 3f))
{
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => Belly.InBelly(actor) ? [] : base.ActiveAOEs(slot, actor);
}

class SulphurousBreath2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SulphurousBreath2, new AOEShapeRect(40.5f, 3f))
{
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => Belly.InBelly(actor) ? [] : base.ActiveAOEs(slot, actor);
}

class LightningBolt2(BossModule module) : Components.ChargeAOEs(module, (uint)AID.LightningBolt2, 2f)
{
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => Belly.InBelly(actor) ? [] : base.ActiveAOEs(slot, actor);
}

class HoundOutOfHell(BossModule module) : Components.ChargeAOEs(module, (uint)AID.HoundOutOfHell, 7f)
{
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => Belly.InBelly(actor) ? [] : base.ActiveAOEs(slot, actor);
}

sealed class PredatorClaws(BossModule module) : Components.Cleave(module, (uint)AID.PredatorClaws, new AOEShapeCone(19.8f, 45f.Degrees()), activeWhileCasting: false)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!Belly.InBelly(actor))
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Belly.InBelly(actor))
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!Belly.InBelly(pc))
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }
}

sealed class HexEye(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HexEye, 4.8f);

class Ululation(BossModule module) : Components.RaidwideCast(module, (uint)AID.Ululation, "Raidwide, stay near allies!")
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Belly.InBelly(actor))
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

class Mini(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Mini, 9f)
{
    private bool WantsHit(Actor actor) => Belly.WantsBelly(actor) && !Belly.IsMini(actor);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => Belly.InBelly(actor) || WantsHit(actor) ? [] : base.ActiveAOEs(slot, actor);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Belly.InBelly(actor) || Casters.Count == 0)
        {
            return;
        }

        if (WantsHit(actor))
        {
            var inside = false;
            for (var i = 0; i < Casters.Count; ++i)
            {
                if (Casters[i].Check(actor.Position))
                {
                    inside = true;
                    break;
                }
            }
            hints.Add("Get hit by Mini!", !inside);
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Belly.InBelly(actor))
        {
            return;
        }

        var count = Casters.Count;
        if (WantsHit(actor))
        {
            if (count == 0)
            {
                return;
            }

            var zones = new ShapeDistance[count];
            var activation = DateTime.MaxValue;
            for (var i = 0; i < count; ++i)
            {
                var c = Casters[i];
                zones[i] = new SDInvertedCircle(c.Origin, 9f);
                if (c.Activation < activation)
                {
                    activation = c.Activation;
                }
            }
            hints.AddForbiddenZone(new SDIntersection(zones), activation);
        }
        else
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

sealed class Slabber(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Slabber, 8f)
{
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => Belly.InBelly(actor) || Belly.IsMini(actor) ? [] : base.ActiveAOEs(slot, actor);
}

sealed class SlabberVoidzone(BossModule module) : BossComponent(module)
{
    private const float Radius = 8f;
    private readonly List<Actor> _voidzones = module.Enemies((uint)OID.SlabberVoidzone);
    private readonly List<Actor> _active = [];

    private List<Actor> Active()
    {
        _active.Clear();
        for (var i = 0; i < _voidzones.Count; ++i)
        {
            var v = _voidzones[i];
            if (!v.IsDestroyed && v.EventState != 7)
            {
                _active.Add(v);
            }
        }
        return _active;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Belly.InBelly(actor))
        {
            return;
        }

        var zones = Active();
        if (zones.Count == 0)
        {
            return;
        }

        var inside = false;
        for (var i = 0; i < zones.Count; ++i)
        {
            if (actor.Position.InCircle(zones[i].Position, Radius))
            {
                inside = true;
                break;
            }
        }
        if (Belly.IsMini(actor))
        {
            hints.Add("Go to Slabber!", !inside);
        }
        else if (inside)
        {
            hints.Add("GTFO from Slabber!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Belly.InBelly(actor))
        {
            return;
        }

        var zones = Active();
        var count = zones.Count;
        if (count == 0)
        {
            return;
        }

        if (Belly.IsMini(actor))
        {
            var shapes = new ShapeDistance[count];
            for (var i = 0; i < count; ++i)
            {
                shapes[i] = new SDInvertedCircle(zones[i].Position, Radius);
            }

            hints.AddForbiddenZone(new SDIntersection(shapes));
        }
        else
        {
            for (var i = 0; i < count; ++i)
            {
                hints.AddForbiddenZone(new SDCircle(zones[i].Position, Radius));
            }
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (Belly.InBelly(pc))
        {
            return;
        }

        var zones = Active();
        var mini = Belly.IsMini(pc);
        for (var i = 0; i < zones.Count; ++i)
        {
            Arena.ZoneCircle(zones[i].Position, Radius, mini ? Colors.SafeFromAOE : Colors.AOE);
        }
    }
}

sealed class BellyArena(BossModule module) : BossComponent(module)
{
    public override void Update()
    {
        if (Raid.Player() is not Actor pc)
        {
            return;
        }

        var inBelly = Belly.InBelly(pc);
        var center = inBelly ? A33Cerberus.BellyCenter : A33Cerberus.OutsideCenter;
        if (Arena.Center != center)
        {
            Arena.Center = center;
            Arena.Bounds = inBelly ? A33Cerberus.BellyBounds : A33Cerberus.OutsideBounds;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var inBelly = Belly.InBelly(actor);
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            var oid = e.Actor.OID;
            if (inBelly)
            {
                e.Priority = oid is (uint)OID.StomachWall or (uint)OID.Unknown ? 2 : AIHints.Enemy.PriorityForbidden;
            }
            else if (oid is (uint)OID.StomachWall or (uint)OID.Unknown or (uint)OID.GastricJuice)
            {
                e.Priority = AIHints.Enemy.PriorityForbidden;
            }
            else if (oid == (uint)OID.Wolfsbane)
            {
                e.Priority = 1;
            }
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 111, NameID = 3234)]
public class A33Cerberus(WorldState ws, Actor primary) : BossModule(ws, primary, OutsideCenter, OutsideBounds)
{
    public static readonly WPos OutsideCenter = new(default, -198f);
    public static readonly ArenaBoundsRect OutsideBounds = new(20f, 40f);
    public static readonly WPos BellyCenter = new(1f, -200f);
    public static readonly ArenaBoundsCircle BellyBounds = new(13f);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.GastricJuice));
        Arena.Actors(Enemies((uint)OID.StomachWall));
        Arena.Actors(Enemies((uint)OID.Wolfsbane));
        Arena.Actors(Enemies((uint)OID.Unknown));
        Arena.Actors(Enemies((uint)OID.Electron));
    }
}
