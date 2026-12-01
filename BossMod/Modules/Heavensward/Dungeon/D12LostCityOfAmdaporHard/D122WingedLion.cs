namespace BossMod.Heavensward.Dungeon.D12LostCityOfAmdaporHard.D122WingedLion;

public enum OID : uint
{
    Boss = 0x14D1,
    Helper = 0xD25,
    ArcaneSphere = 0x155F,
    AmdaporiGargoyle = 0x14D2,
    HolyOrb = 0x1E9F43,
    WindOrb = 0x1E9F44,
    StoneOrb = 0x1E9F45
}

public enum AID : uint
{
    AutoAttack = 872,

    Scratch = 5589,
    AncientAeroVisual = 5582,
    AncientAero = 5583,
    AncientAeroExplosion = 5984,
    Aero = 5585,
    AncientStoneVisual = 5586,
    AncientStone = 5587,
    AncientStoneExplosion = 5755,
    Stone = 5588,
    AncientHolyVisual = 5577,
    AncientHoly1 = 5578,
    AncientHoly2 = 5581,
    Holy = 5580,
    AncientLibraVisual = 5757,
    AncientLibra = 5590
}

public enum SID : uint
{
    WindResistanceDownII = 1052,
    EarthResistanceDownII = 1053
}

sealed class AncientAero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AncientAero, 10f);
sealed class AncientStone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AncientStone, 5f);
sealed class AncientLibra(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.AncientLibraVisual, (uint)AID.AncientLibra, 2.1d);
sealed class AmdaporiGargoyle(BossModule module) : Components.Adds(module, (uint)OID.AmdaporiGargoyle, 1);

sealed class ArcaneSphere(BossModule module) : Components.Adds(module, (uint)OID.ArcaneSphere, 3)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill the Arcane Sphere before it explodes!");
        }
    }
}

sealed class Orbs(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _wind = module.Enemies((uint)OID.WindOrb);
    private readonly List<Actor> _stone = module.Enemies((uint)OID.StoneOrb);
    private readonly List<Actor> _holy = module.Enemies((uint)OID.HolyOrb);
    private readonly HashSet<ulong> _done = [];

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID is (uint)OID.WindOrb or (uint)OID.StoneOrb or (uint)OID.HolyOrb)
        {
            _done.Remove(actor.InstanceID);
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID is (uint)OID.WindOrb or (uint)OID.StoneOrb or (uint)OID.HolyOrb && state is 0x00010002u or 0x01000200u)
        {
            _done.Add(actor.InstanceID);
        }
    }

    private static bool SafeToPop(Actor orb, Actor player) => orb.OID switch
    {
        (uint)OID.WindOrb => player.FindStatus((uint)SID.WindResistanceDownII) == null,
        (uint)OID.StoneOrb => player.FindStatus((uint)SID.EarthResistanceDownII) == null,
        _ => true
    };

    private Actor? Popper(Actor orb)
    {
        Actor? best = null;
        var bestDist = float.MaxValue;
        Actor? fallback = null;
        var fallbackDist = float.MaxValue;
        var tankId = Module.PrimaryActor.TargetID;
        var party = Raid.WithoutSlot(false, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var p = party[i];
            if (!SafeToPop(orb, p))
            {
                continue;
            }
            var d = (p.Position - orb.Position).LengthSq();
            if (p.InstanceID != tankId)
            {
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            else if (d < fallbackDist)
            {
                fallbackDist = d;
                fallback = p;
            }
        }
        return best ?? fallback;
    }

    private IEnumerable<Actor> ActiveOrbs()
    {
        foreach (var list in new[] { _wind, _stone, _holy })
        {
            var count = list.Count;
            for (var i = 0; i < count; ++i)
            {
                var o = list[i];
                if (!_done.Contains(o.InstanceID) && o.EventState != 7)
                {
                    yield return o;
                }
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        foreach (var _ in ActiveOrbs())
        {
            hints.Add("Pop the orbs before they explode!");
            return;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        foreach (var o in ActiveOrbs())
        {
            if (Popper(o) == actor)
            {
                hints.Add("Pop the orb!", false);
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var o in ActiveOrbs())
        {
            if (!SafeToPop(o, actor))
            {
                hints.AddForbiddenZone(new SDCircle(o.Position, 2f));
            }
            else if (Popper(o) == actor)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(o.Position, 1f, 10f));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var o in ActiveOrbs())
        {
            var color = !SafeToPop(o, pc) ? Colors.Danger : Popper(o) == pc ? Colors.Safe : Colors.Object;
            Arena.AddCircleUnfilled(o.Position, 1.5f, color);
        }
    }
}

sealed class D122WingedLionStates : StateMachineBuilder
{
    public D122WingedLionStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AncientAero>()
            .ActivateOnEnter<AncientStone>()
            .ActivateOnEnter<AncientLibra>()
            .ActivateOnEnter<AmdaporiGargoyle>()
            .ActivateOnEnter<ArcaneSphere>()
            .ActivateOnEnter<Orbs>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 140, NameID = 4745)]
public sealed class D122WingedLion(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-272f, -204.1f), new(-268.2f, -204.5f), new(-264.6f, -205.6f), new(-261.2f, -207.3f), new(-258.2f, -209.6f), new(-255.8f, -212.4f),
        new(-253.1f, -217.2f), new(-252.1f, -220.7f), new(-251.8f, -224.2f), new(-252.4f, -229.5f), new(-253.4f, -232.8f), new(-255.1f, -235.8f), new(-258.2f, -239.8f), new(-265.4f, -244.1f),
        new(-272f, -245f), new(-277f, -244.5f), new(-280.1f, -243.5f), new(-285.9f, -239.9f), new(-288.3f, -237.4f), new(-290.9f, -232.9f), new(-292.1f, -229.5f), new(-292.7f, -224.2f),
        new(-292.3f, -220.6f), new(-291.3f, -217f), new(-289.6f, -213.7f), new(-287.4f, -210.6f), new(-277.7f, -204.8f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}
