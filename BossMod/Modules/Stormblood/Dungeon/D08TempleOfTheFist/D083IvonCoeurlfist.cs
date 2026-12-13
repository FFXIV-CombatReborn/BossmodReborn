namespace BossMod.Stormblood.Dungeon.D08TempleOfTheFist.D083IvonCoeurlfist;

public enum OID : uint
{
    Boss = 0x1B56, // R=2.500
    Twister = 0x1B57, // R=1.000
    HeadOfTheCoeurl = 0x1B58, // R=3.000
    SpiritOrb = 0x1B59, // R=0.500
    Helper = 0x18D6 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss->player, no cast, single-target

    HurricaneKick = 8165, // Boss->self, 2.5s cast, range 6+R 270.000-degree cone
    TouchOfSlaughter = 8166, // Boss->player, 4.0s cast, single-target
    SpiritWave = 8167, // Boss->self, 4.0s cast, range 60+R circle
    Windburn = 8168, // Twister->self, no cast, range 6 circle
    CoeurlWhisper = 8169, // Boss->self, no cast, single-target
    MightyBlow = 8170, // Helper->player, no cast, single-target
    SilentRoar = 8171, // Boss->self, 3.0s cast, range 60+R width 12 rect
    Jump = 8172, // Boss->location, no cast, single-target
    RhalgrsPiece = 8173, // Boss->self, 4.5s cast, range 80+R circle
    TheRoseOfDestruction = 8174, // stack on cast target
    FuriousFists = 8175, // Boss->self, 15.0s cast, single-target
    RhalgrsFist = 8176, // Helper->self, no cast, range 80 circle
    Impact = 8177, // Helper->self, no cast, range 80 circle
    ChakraDrain1 = 8178, // Chakra Drain, single-target
    ChakraDrain2 = 8179 // SpiritOrb->player, no cast, single-target
}

public enum SID : uint
{
    VulnerabilityUp = 202, // Helper->player, extra=0x1
    DamageUp = 566 // none->Boss, extra=stacks, one per orb that reaches him
}

public enum IconID : uint
{
    TouchOfSlaughter = 16 // player->self
}

sealed class SpiritWave(BossModule module) : Components.RaidwideCast(module, (uint)AID.SpiritWave);
sealed class HurricaneKick(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HurricaneKick, new AOEShapeCone(8.5f, 135f.Degrees()));
sealed class TouchOfSlaughter(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TouchOfSlaughter, "HP set to 1 on target, heal them!");
sealed class SilentRoar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SilentRoar, new AOEShapeRect(62.5f, 6f));
sealed class RhalgrsPiece(BossModule module) : Components.ProximityAOEs(module, (uint)AID.RhalgrsPiece, 20f);
sealed class TheRoseOfDestruction(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.TheRoseOfDestruction, 5f);
sealed class RhalgrsFist(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.FuriousFists, (uint)AID.RhalgrsFist, 4d);
sealed class Twister(BossModule module) : Components.Voidzone(module, 6f, m => m.Enemies((uint)OID.Twister));
sealed class HeadsOfTheCoeurl(BossModule module) : Components.Voidzone(module, 3f, m => m.Enemies((uint)OID.HeadOfTheCoeurl), 3f);

sealed class SpiritOrbs(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _orbs = module.Enemies((uint)OID.SpiritOrb);

    private bool AnyAlive()
    {
        var count = _orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!_orbs[i].IsDead)
            {
                return true;
            }
        }
        return false;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (AnyAlive())
        {
            hints.Add("Collect the chakra orbs to weaken Furious Fists!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = _orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            var o = _orbs[i];
            if (!o.IsDead)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(o.Position, 1f, 2f));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc) => Arena.Actors(_orbs, Colors.Object, true);
}

sealed class D083IvonCoeurlfistStates : StateMachineBuilder
{
    public D083IvonCoeurlfistStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<SpiritWave>()
            .ActivateOnEnter<HurricaneKick>()
            .ActivateOnEnter<TouchOfSlaughter>()
            .ActivateOnEnter<SilentRoar>()
            .ActivateOnEnter<RhalgrsPiece>()
            .ActivateOnEnter<TheRoseOfDestruction>()
            .ActivateOnEnter<RhalgrsFist>()
            .ActivateOnEnter<Twister>()
            .ActivateOnEnter<HeadsOfTheCoeurl>()
            .ActivateOnEnter<SpiritOrbs>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 236, NameID = 6117)]
public sealed class D083IvonCoeurlfist(WorldState ws, Actor primary) : BossModule(ws, primary, new(-250f, -462f), new ArenaBoundsSquare(20f));
