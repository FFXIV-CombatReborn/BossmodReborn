namespace BossMod.RealmReborn.Dungeon.D24TamTaraDeepcroftHard.D242SpareBody;

public enum OID : uint
{
    Boss = 0xBED, // R=1.000
    PaiyoReiyo = 0xBEE, // R=0.500
    NamelessSpirit = 0xBEB, // R=1.000
    NamelessSoul = 0xBEC, // R=2.000
    CloudcoverVoidzone = 0x1E963D // R=0.500
}

public enum AID : uint
{
    AutoAttack = 1461, // Boss->player, no cast, single-target

    IronJustice1 = 2396, // Boss->self, no cast, range 8+R 120.000-degree cone
    IronJustice2 = 2320, // Boss->self, no cast, range 8+R 120.000-degree cone
    Cloudcover = 2397, // Boss->location, 3.0s cast, range 6 circle
    BlackNebula = 2398, // Boss->self, 2.5s cast, range 50+R circle
    SpiritBurst = 2400, // NamelessSpirit->self, no cast, range 6 circle
    SoulBurst = 2399, // NamelessSoul->self, no cast, range 12 circle
    SoulCharge = 2401 // NamelessSoul->Boss, no cast, single-target
}

public enum SID : uint
{
    Bleeding = 320, // none->player, extra=0x0
    DamageUp = 443 // Damage dealt is increased.
}

sealed class IronJustice(BossModule module) : Components.Cleave(module, (uint)AID.IronJustice1, new AOEShapeCone(9.5f, 60f.Degrees()));
sealed class Cloudcover(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Cloudcover, 6f);
sealed class BlackNebula(BossModule module) : Components.RaidwideCast(module, (uint)AID.BlackNebula);

sealed class CloudcoverVoidzone(BossModule module) : Components.Voidzone(module, 4f, GetVoidzones)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.CloudcoverVoidzone);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }
        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

sealed class ProtectPaiyoReiyo(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _paiyo = module.Enemies((uint)OID.PaiyoReiyo);
    private readonly List<Actor> _spirits = module.Enemies((uint)OID.NamelessSpirit);
    private readonly List<Actor> _souls = module.Enemies((uint)OID.NamelessSoul);

    private Actor? Paiyo => _paiyo.Count != 0 ? _paiyo[0] : null;

    private static bool AnyAlive(List<Actor> orbs)
    {
        var count = orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!orbs[i].IsDead)
            {
                return true;
            }
        }
        return false;
    }

    private bool IsTank(Actor actor) => actor.InstanceID == Module.PrimaryActor.TargetID;

    private Actor? ClosestInterceptor(Actor orb)
    {
        Actor? best = null;
        var bestDist = float.MaxValue;
        var party = Raid.WithoutSlot(false, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var p = party[i];
            if (IsTank(p))
            {
                continue;
            }
            var d = (p.Position - orb.Position).LengthSq();
            if (d < bestDist)
            {
                bestDist = d;
                best = p;
            }
        }
        return best;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (AnyAlive(_spirits) || AnyAlive(_souls))
        {
            hints.Add("Intercept the orbs before they reach Paiyo Reiyo!");
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (IsTank(actor) && Paiyo is Actor paiyo && Module.PrimaryActor.Position.InCircle(paiyo.Position, 10f))
        {
            hints.Add("Pull the boss away from Paiyo Reiyo!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        hints.PrioritizeTargetsByOID((uint)OID.PaiyoReiyo, AIHints.Enemy.PriorityForbidden);
        if (Paiyo is not Actor paiyo)
        {
            return;
        }
        if (IsTank(actor))
        {
            hints.AddForbiddenZone(new SDCircle(paiyo.Position, 13f));
            return;
        }
        var count = _spirits.Count;
        for (var i = 0; i < count; ++i)
        {
            var orb = _spirits[i];
            if (!orb.IsDead)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(Intercept(orb, paiyo), 1.5f, Urgency(orb, paiyo)));
            }
        }
        var countS = _souls.Count;
        for (var i = 0; i < countS; ++i)
        {
            var orb = _souls[i];
            if (!orb.IsDead && ClosestInterceptor(orb) == actor)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(Intercept(orb, paiyo), 2f, Urgency(orb, paiyo)));
            }
        }
    }

    private static WPos Intercept(Actor orb, Actor paiyo) => orb.Position + (paiyo.Position - orb.Position).Normalized();

    private static float Urgency(Actor orb, Actor paiyo) => Math.Max(1f, 20f - (orb.Position - paiyo.Position).Length());

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        Arena.Actor(Paiyo, Colors.Vulnerable, true);
        Arena.Actors(_spirits, Colors.Object);
        Arena.Actors(_souls, Colors.Object);
        var count = _souls.Count;
        for (var i = 0; i < count; ++i)
        {
            var orb = _souls[i];
            if (!orb.IsDead)
            {
                Arena.AddCircleUnfilled(orb.Position, 12f, Colors.Danger);
            }
        }
    }
}

sealed class D242SpareBodyStates : StateMachineBuilder
{
    public D242SpareBodyStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<IronJustice>()
            .ActivateOnEnter<Cloudcover>()
            .ActivateOnEnter<BlackNebula>()
            .ActivateOnEnter<CloudcoverVoidzone>()
            .ActivateOnEnter<ProtectPaiyoReiyo>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 24, NameID = 2855)]
public sealed class D242SpareBody(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly ArenaBoundsCustom arena = new([new Circle(new(88.1f, -41.2f), 19.5f)], [new Rectangle(new(88.1f, -21.4f), 8f, 1.5f)]);
}
