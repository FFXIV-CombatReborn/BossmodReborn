namespace BossMod.RealmReborn.Dungeon.D20LostCityOfAmdapor.D202Arioch;

public enum OID : uint
{
    Boss = 0xA8D, // R=4.000
    RanchWamoura = 0xA8E // R=1.000
}

public enum AID : uint
{
    AutoAttack = 872, // RanchWamoura->player, no cast, single-target
    ScaleFlakes = 1896, // RanchWamoura->self, no cast, range 10+R ?-degree cone
    PoisonDust = 1898, // RanchWamoura->self, 2.5s cast, range 10+R 120.000-degree cone
    Swoop = 1899, // Boss->self, no cast, range 6+R circle, when he comes down onto someone with Scale Flakes while hovering
    Stormwind = 1900, // Boss->players, no cast, range 12+R ?-degree cone
    Climb = 1901, // Boss->self, no cast, single-target, flies off (Hover, Regen) once nobody has Scale Flakes
    EerieSoundwave = 1902, // Boss->self, 3.5s cast, range 50+R circle
    PlagueSwipe = 1903, // Boss->self, 3.0s cast, range 12+R 90.000-degree cone
    CorrosiveGale = 1904 // Boss->self, 2.5s cast, range 40+R width 5 rect
}

public enum SID : uint
{
    ScaleFlakes = 429 // RanchWamoura->player, extra=0x2/0x3/0x1/0x4
}

public enum IconID : uint
{
    ScaleFlakes = 1, // player->self
}

sealed class ScaleFlakes(BossModule module) : BossComponent(module)
{
    private static int Stacks(Actor actor) => actor.FindStatus((uint)SID.ScaleFlakes) is ActorStatus s ? Math.Max(1, (int)s.Extra) : 0;

    private int MaxStacks()
    {
        var max = 0;
        var party = Raid.WithoutSlot(false, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var stacks = Stacks(party[i]);
            if (stacks > max)
            {
                max = stacks;
            }
        }
        return max;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var boss = Module.PrimaryActor;
        if (boss.IsTargetable || boss.IsDeadOrDestroyed)
        {
            return;
        }
        var wamouras = Module.Enemies((uint)OID.RanchWamoura);
        var count = wamouras.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!wamouras[i].IsDeadOrDestroyed)
            {
                hints.Add("Kill a Ranch Wamoura to bring Arioch back down!");
                return;
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var mine = Stacks(actor);
        var max = MaxStacks();
        if (actor.Role == Role.Tank)
        {
            if (mine == 0 || mine < max)
            {
                hints.Add("Take Scale Flakes from dying Ranch Wamouras to hold Arioch!", false);
            }
        }
        else if (mine > 0 && mine >= max)
        {
            hints.Add("Most Scale Flakes stacks: Arioch will target you!");
        }
    }
}

sealed class PoisonDust(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PoisonDust, new AOEShapeCone(11f, 60f.Degrees()));
sealed class Stormwind(BossModule module) : Components.Cleave(module, (uint)AID.Stormwind, new AOEShapeCone(16f, 60f.Degrees()));

sealed class Swoop(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle circle = new(10f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void Update()
    {
        if (_aoe.Length != 0)
        {
            _aoe[0].Origin = Module.PrimaryActor.Position;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Climb:
                _aoe = [new(circle, caster.Position, default, WorldState.FutureTime(10d))];
                break;
            case (uint)AID.Swoop:
                _aoe = [];
                ++NumCasts;
                break;
        }
    }
}
sealed class EerieSoundwave(BossModule module) : Components.RaidwideCast(module, (uint)AID.EerieSoundwave);
sealed class PlagueSwipe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PlagueSwipe, new AOEShapeCone(16f, 60f.Degrees()));
sealed class CorrosiveGale(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CorrosiveGale, new AOEShapeRect(40f, 2.5f));

sealed class D202AriochStates : StateMachineBuilder
{
    public D202AriochStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<PoisonDust>()
            .ActivateOnEnter<Swoop>()
            .ActivateOnEnter<Stormwind>()
            .ActivateOnEnter<ScaleFlakes>()
            .ActivateOnEnter<EerieSoundwave>()
            .ActivateOnEnter<PlagueSwipe>()
            .ActivateOnEnter<CorrosiveGale>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 22, NameID = 2560)]
public sealed class D202Arioch(WorldState ws, Actor primary) : BossModule(ws, primary, new(-18f, 72f), new ArenaBoundsCircle(20f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.RanchWamoura));
    }
}
