namespace BossMod.Stormblood.Quest.Job.Samurai.MasterMusosai;

public enum OID : uint
{
    Boss = 0x1EAC, // R0.500, x1
    LoyalGrunt1 = 0x1EAD, // R0.500, x2
    LoyalGrunt2 = 0x1EAE, // R0.500, x4
    FastBladeHelper = 0x1EAF, // R0.500, x0 (spawn during fight)
    MusosaiDuel = 0x1EAB, // R0.500, x1
    Musosai = 0x1F42 // R0.500, x1, ally
}

public enum AID : uint
{
    AutoAttack1 = 870, // Boss/LoyalGrunt1/MusosaiDuel->player, no cast, single-target
    AutoAttack2 = 873, // LoyalGrunt2->player, no cast, single-target

    Bloodstain = 9501, // Boss->self, 3.0s cast, range 5+R circle
    ShieldBash = 9502, // Boss->player, no cast, single-target, knockback 20, away from source
    FastBladeTelegraph = 9503, // Boss->self, 3.0s cast, range 40+R width 6 rect
    FastBlade = 9504, // FastBladeHelper->self, no cast, range 40+R width 6 rect
    Rebuke = 9505, // Musosai->self, no cast, range 10+R circle
    SanguineBlade = 9507, // Boss->self, 7.0s cast, range 40+R 180-degree cone
    Overpower = 720, // LoyalGrunt1->self, 2.5s cast, range 6+R 90-degree cone
    BarbaricSurge = 474 // LoyalGrunt1->self, 2.5s cast, single-target
}

sealed class Bloodstain(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Bloodstain, 5.5f);
sealed class SanguineBlade(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SanguineBlade, new AOEShapeCone(40.5f, 90f.Degrees()));
sealed class Overpower(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Overpower, new AOEShapeCone(6.5f, 45f.Degrees()));

sealed class FastBlade(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect rect = new(40.5f, 3f);
    private readonly List<AOEInstance> _aoes = [with(2)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FastBladeTelegraph)
        {
            _aoes.Add(new(rect, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell, 1.1d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.FastBlade && _aoes.Count != 0)
        {
            _aoes.RemoveAt(0);
        }
    }

    public override void Update()
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return;
        }
        var expiry = WorldState.CurrentTime.AddSeconds(-1d);
        for (var i = count - 1; i >= 0; --i)
        {
            if (_aoes[i].Activation < expiry)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class BeroaldTheLastStandingStates : StateMachineBuilder
{
    public BeroaldTheLastStandingStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Bloodstain>()
            .ActivateOnEnter<FastBlade>()
            .ActivateOnEnter<SanguineBlade>()
            .ActivateOnEnter<Overpower>();
    }
}

//TODO: gotta verify the arena shape for this one
[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Kagekazu (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 68096, NameID = 6683)]
public sealed class BeroaldTheLastStanding(WorldState ws, Actor primary) : BossModule(ws, primary, new(-88f, 0.75f), new ArenaBoundsRect(16f, 9.5f))
{
    private static readonly uint[] all = [(uint)OID.Boss, (uint)OID.LoyalGrunt1, (uint)OID.LoyalGrunt2];

    protected override bool CheckPull() => Raid.Player() is Actor { InCombat: true };

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(this, all);
    }
}
