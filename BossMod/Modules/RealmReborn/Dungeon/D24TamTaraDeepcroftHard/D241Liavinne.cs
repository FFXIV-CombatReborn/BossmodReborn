namespace BossMod.RealmReborn.Dungeon.D24TamTaraDeepcroftHard.D241Liavinne;

public enum OID : uint
{
    Boss = 0xBEA, // R=0.500
    BestMan = 0xBE8, // R=0.500
    Bridesmaid = 0xBE9 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 873, // Boss->player, no cast, single-target
    AutoAttackAdd = 872, // BestMan->player, no cast, single-target

    QuickNock = 2389, // Boss->player, no cast, range 8+R ?-degree cone
    Inhumanity = 2390, // Boss->player, no cast, single-target
    RottingArrow = 2391, // Boss->players, no cast, range 10 circle
    Tantrum = 2393, // Boss->self, 2.5s cast, range 60+R circle
    SpontaneousCombustion = 2394, // BestMan->self, no cast, range 60+R circle
    DeathThroes = 2395 // Bridesmaid->player, no cast, single-target
}

public enum SID : uint
{
    VulnerabilityUp = 202, // Damage taken is increased.
    DeathThroes = 378 // Bridesmaid->player, extra=0x0
}

public enum IconID : uint
{
    RottingArrow = 189 // player->self
}

sealed class QuickNock(BossModule module) : Components.Cleave(module, (uint)AID.QuickNock, new AOEShapeCone(8.5f, 45f.Degrees()));
sealed class Tantrum(BossModule module) : Components.RaidwideCast(module, (uint)AID.Tantrum);

sealed class Guests(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _bestMen = module.Enemies((uint)OID.BestMan);
    private readonly List<Actor> _bridesmaids = module.Enemies((uint)OID.Bridesmaid);

    private bool AnyAlive()
    {
        var count = _bestMen.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!_bestMen[i].IsDead)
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
            hints.Add("Don't kill the zombies, lure them into the arrow!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = _bestMen.Count;
        for (var i = 0; i < count; ++i)
        {
            hints.SetPriority(_bestMen[i], AIHints.Enemy.PriorityForbidden);
        }
        hints.PrioritizeTargetsByOID((uint)OID.Bridesmaid, 1);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        Arena.Actors(_bestMen, Colors.Object);
        Arena.Actors(_bridesmaids);
    }
}

sealed class RottingArrow(BossModule module) : BossComponent(module)
{
    private Actor? _target;
    private DateTime _activation;
    private readonly List<Actor> _bestMen = module.Enemies((uint)OID.BestMan);
    private static readonly AOEShapeCircle circle = new(10f);

    private WPos? Horde()
    {
        var count = _bestMen.Count;
        var sum = new WDir();
        var n = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = _bestMen[i];
            if (!z.IsDead)
            {
                sum += z.Position.ToWDir();
                ++n;
            }
        }
        return n == 0 ? null : (sum / n).ToWPos();
    }

    public override void Update()
    {
        if (_target != null && (_target.IsDead || WorldState.CurrentTime > _activation.AddSeconds(3d)))
        {
            _target = null;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.RottingArrow)
        {
            _target = actor;
            _activation = WorldState.FutureTime(5.1d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.RottingArrow)
        {
            _target = null;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_target == actor && Horde() != null)
        {
            hints.Add("Take the arrow into the zombies!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_target == actor && Horde() is WPos horde)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(horde, 3f, 10f));
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor) => player == _target ? PlayerPriority.Danger : PlayerPriority.Irrelevant;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_target != null)
        {
            circle.Outline(Arena, _target.Position, default, Colors.Danger);
        }
    }
}

sealed class D241LiavinneStates : StateMachineBuilder
{
    public D241LiavinneStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<QuickNock>()
            .ActivateOnEnter<Tantrum>()
            .ActivateOnEnter<Guests>()
            .ActivateOnEnter<RottingArrow>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 24, NameID = 2852)]
public sealed class D241Liavinne(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(30.4f, 117.9f), new(60.6f, 93.26f), new(36.02f, 63.06f), new(26.79f, 70.54f), new(27.51f, 71.43f), new(15.51f, 81.24f),
        new(14.78f, 80.35f), new(5.77f, 87.67f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}
