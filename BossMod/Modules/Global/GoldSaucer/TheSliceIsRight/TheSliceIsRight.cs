namespace BossMod.Global.GoldSaucer.SliceIsRight;

public enum OID : uint
{
    Boss = 0x25AB, //R=1.8
    Daigoro = 0x25AC, //R=2.5
    Bamboo = 0x25AD, //R=0.5
    Helper = 0x1EAEDF, // R=0.500
    VisualOutsideArena = 0x2BC8, // R=0.500
    HelperCupPhase1 = 0x1EAEB7, // R=0.500
    HelperCupPhase2 = 0x1EAEB6, // R=0.500
    HelperCupPhase3 = 0x1EAE9D, // R=0.500
    HelperSingleRect = 0x1EAE99, // R=0.500
    HelperDoubleRect = 0x1EAE9A, // R=0.500
    HelperCircle = 0x1EAE9B, // R=0.500
    Pileofgold = 0x1EAE9C // R=0.500
}

public enum AID : uint
{
    YojimboVisual1 = 19070, // Boss->self, no cast, single-target
    YojimboVisual2 = 18331, // Boss->self, no cast, single-tat
    YojimboVisual3 = 18329, // Boss->self, no cast, single-target
    YojimboVisual4 = 18332, // Boss->self, no cast, single-target
    YojimboVisual5 = 18328, // Boss->location, no cast, single-target
    YojimboVisual6 = 18326, // Boss->self, 3.0s cast, single-target
    YojimboVisual7 = 18339, // Boss->self, 3.0s cast, single-target
    YojimboVisual8 = 18340, // Boss->self, no cast, single-target
    YojimboVisual9 = 19026, // Boss->self, no cast, single-target
    VisualOutsideArena = 18338, // VisualOutsideArena->self, no cast, single-target

    BambooSplit = 18333, // Bamboo->self, 0.7s cast, range 28 width 5 rect
    BambooCircleFall = 18334, // Bamboo->self, 0.7s cast, range 11 circle 
    BambooSpawn = 18327, // Bamboo->self, no cast, range 3 circle
    FirstGilJump = 18335, // Daigoro->location, 2.5s cast, width 7 rect charge
    NextGilJump = 18336, // Daigoro->location, 1.5s cast, width 7 rect charge
    BadCup = 18337 // Daigoro->self, 1.0s cast, range 15+R 120-degree cone
}

sealed class BambooSplits(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(8)];
    private readonly AOEShapeRect rect = new(28f, 2.5f);
    private readonly AOEShapeCircle circle = new(11f);
    private readonly AOEShapeCircle bamboospawn = new(3f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID is (uint)OID.HelperCircle or (uint)OID.HelperDoubleRect or (uint)OID.HelperSingleRect)
        {
            _aoes.Add(new(bamboospawn, actor.Position.Quantized(), default, WorldState.FutureTime(2.7d)));
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (state == 0x00010002u)
        {
            void AddAOE(AOEShape shape, Angle offset) => _aoes.Add(new(shape, actor.Position.Quantized(), actor.Rotation + offset, WorldState.FutureTime(7d)));
            switch (actor.OID)
            {
                case (uint)OID.HelperCircle:
                    AddAOE(circle, default);
                    break;
                case (uint)OID.HelperSingleRect:
                    AddAOE(rect, 90f.Degrees());
                    break;
                case (uint)OID.HelperDoubleRect:
                    AddAOE(rect, 90f.Degrees());
                    AddAOE(rect, -90f.Degrees());
                    break;
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var count = _aoes.Count;
        if (count != 0)
        {
            void RemoveAOE(AOEShape shape)
            {
                var pos = caster.Position.Quantized();
                var aoes = CollectionsMarshal.AsSpan(_aoes);
                for (var i = 0; i < count; ++i)
                {
                    ref var aoe = ref aoes[i];
                    if (aoe.Origin == pos && aoe.Shape == shape)
                    {
                        _aoes.RemoveAt(i);
                        return;
                    }
                }
            }
            switch (spell.Action.ID)
            {
                case (uint)AID.BambooSpawn:
                    RemoveAOE(bamboospawn);
                    break;
                case (uint)AID.BambooSplit:
                    RemoveAOE(rect);
                    break;
                case (uint)AID.BambooCircleFall:
                    RemoveAOE(circle);
                    break;
            }
        }
    }
}

sealed class DaigoroGilJump(BossModule module) : Components.SimpleChargeAOEGroups(module, [(uint)AID.FirstGilJump, (uint)AID.NextGilJump], 3.5f, extraLengthFront: 5f);

sealed class TheSliceIsRightStates : StateMachineBuilder
{
    public TheSliceIsRightStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BambooSplits>()
            .ActivateOnEnter<DaigoroGilJump>()
            .Raw.Update = () => Module.PrimaryActor.IsDeadOrDestroyed || !Module.Arena.InBounds(Module.Raid.Player()!.Position);
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.GoldSaucer, GroupID = 181u, NameID = 9066u)]
public sealed class TheSliceIsRight : BossModule
{
    public TheSliceIsRight(WorldState ws, Actor primary) : this(ws, primary, BuildArena()) { }

    private TheSliceIsRight(WorldState ws, Actor primary, (WPos center, ArenaBoundsCustom arena) a) : base(ws, primary, a.center, a.arena) { }

    private static (WPos center, ArenaBoundsCustom arena) BuildArena()
    {
        var arena = new ArenaBoundsCustom([new Polygon(new(70.56401f, -35.954f), 15.257507f, 28, 1.3f.Degrees())]) { WorldProjectionHeight = 0f, Y = -4.48f, BorderY = -4.48f };
        return (arena.Center, arena);
    }

    protected override bool CheckPull() => Arena.InBounds(Raid.Player()!.Position); // only activate module if player is taking part in the event
}
