namespace BossMod.Dawntrail.Hunt.RankS.AtticusThePrimogenitor;

public enum OID : uint
{
    Boss = 0x416D // R4.7
}

public enum AID : uint
{
    AutoAttack = 39015, // Boss->player, no cast, single-target

    HeadSpeaks = 39883, // Boss->self, no cast, single-target
    HeadSpeaks2 = 39884, // Boss->self, no cast, single-target
    BreathSequenceFirstFront = 39003, // Boss->self, 5.0s cast, range 60 120-degree cone
    BreathSequenceFirstRight = 39004, // Boss->self, 5.0s cast, range 60 120-degree cone
    BreathSequenceFirstLeft = 39005, // Boss->self, 5.0s cast, range 60 120-degree cone
    BreathSequenceRestFront = 39009, // Boss->self, no cast, range 60 120-degree cone
    BreathSequenceRestRight = 39010, // Boss->self, no cast, range 60 120-degree cone
    BreathSequenceRestLeft = 39011, // Boss->self, no cast, range 60 120-degree cone
    Intimidation = 39014, // Boss->self, 4.0s cast, range 40 circle
    Brutality = 39012, // Boss->self, 3.0s cast, single-target, applies Haste
    PyricBlast = 39013 // Boss->players, 5.0s cast, range 6 circle, stack
}

public enum IconID : uint
{
    PyricBlast = 161, // player
}

public enum NPCYell : ushort
{
    AttackThreeTimes1 = 16904, // Call announcing a three-breath sequence
    AttackSixTimes1 = 16905, // Call announcing a six-breath sequence
    Brutality = 16906, // Call announcing Brutality, which applies Haste
    FrontHead1 = 16874, // Call identifying the front head as the next breath source
    FrontHead2 = 16881, // Call identifying the front head as the next breath source
    FrontHead3 = 16882, // Call identifying the front head as the next breath source
    FrontHead4 = 16885, // Call identifying the front head as the next breath source
    FrontHead5 = 16888, // Call identifying the front head as the next breath source
    FrontHead6 = 16889, // Call identifying the front head as the next breath source
    FrontHead7 = 16896, // Call identifying the front head as the next breath source
    FrontHead8 = 16897, // Call identifying the front head as the next breath source
    FrontHead9 = 16900, // Call identifying the front head as the next breath source
    FrontHead10 = 16903, // Call identifying the front head as the next breath source
    RightHead1 = 16875, // Call identifying the right head as the next breath source
    RightHead2 = 16878, // Call identifying the right head as the next breath source
    RightHead3 = 16879, // Call identifying the right head as the next breath source
    RightHead4 = 16886, // Call identifying the right head as the next breath source
    RightHead5 = 16887, // Call identifying the right head as the next breath source
    RightHead6 = 16890, // Call identifying the right head as the next breath source
    RightHead7 = 16893, // Call identifying the right head as the next breath source
    RightHead8 = 16894, // Call identifying the right head as the next breath source
    RightHead9 = 16901, // Call identifying the right head as the next breath source
    RightHead10 = 16902, // Call identifying the right head as the next breath source
    LeftHead1 = 16876, // Call identifying the left head as the next breath source
    LeftHead2 = 16877, // Call identifying the left head as the next breath source
    LeftHead3 = 16880, // Call identifying the left head as the next breath source
    LeftHead4 = 16883, // Call identifying the left head as the next breath source
    LeftHead5 = 16884, // Call identifying the left head as the next breath source
    LeftHead6 = 16891, // Call identifying the left head as the next breath source
    LeftHead7 = 16892, // Call identifying the left head as the next breath source
    LeftHead8 = 16895, // Call identifying the left head as the next breath source
    LeftHead9 = 16898, // Call identifying the left head as the next breath source
    LeftHead10 = 16899 // Call identifying the left head as the next breath source
}

sealed class PyricBlast(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.PyricBlast, 6f, 8);
sealed class Intimidation(BossModule module) : Components.RaidwideCast(module, (uint)AID.Intimidation);
sealed class Brutality(BossModule module) : Components.CastHint(module, (uint)AID.Brutality, "Applies Haste");

sealed class BreathSequence(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(6)];
    private static readonly Angle angle = 120f.Degrees();
    private static readonly AOEShapeCone cone = new(40f, 60f.Degrees());

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var max = count > 2 ? 2 : count;
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        if (count > 1)
        {
            ref var aoe0 = ref aoes[0];
            aoe0.Color = Colors.Danger;
        }
        return aoes[..max];
    }

    public override void OnActorNpcYell(Actor actor, ushort id)
    {
        if (id > 16903)
        {
            return;
        }

        void AddAOE(Angle offset = default) => _aoes.Add(new(cone, actor.Position, actor.Rotation + offset, WorldState.FutureTime(10.5d))); // activation is a placeholder, gets replaced when sequence starts
        switch (id)
        {
            case (ushort)NPCYell.FrontHead1:
            case (ushort)NPCYell.FrontHead2:
            case (ushort)NPCYell.FrontHead3:
            case (ushort)NPCYell.FrontHead4:
            case (ushort)NPCYell.FrontHead5:
            case (ushort)NPCYell.FrontHead6:
            case (ushort)NPCYell.FrontHead7:
            case (ushort)NPCYell.FrontHead8:
            case (ushort)NPCYell.FrontHead9:
            case (ushort)NPCYell.FrontHead10:
                AddAOE();
                break;
            case (ushort)NPCYell.LeftHead1:
            case (ushort)NPCYell.LeftHead2:
            case (ushort)NPCYell.LeftHead3:
            case (ushort)NPCYell.LeftHead4:
            case (ushort)NPCYell.LeftHead5:
            case (ushort)NPCYell.LeftHead6:
            case (ushort)NPCYell.LeftHead7:
            case (ushort)NPCYell.LeftHead8:
            case (ushort)NPCYell.LeftHead9:
            case (ushort)NPCYell.LeftHead10:
                AddAOE(angle);
                break;
            case (ushort)NPCYell.RightHead1:
            case (ushort)NPCYell.RightHead2:
            case (ushort)NPCYell.RightHead3:
            case (ushort)NPCYell.RightHead4:
            case (ushort)NPCYell.RightHead5:
            case (ushort)NPCYell.RightHead6:
            case (ushort)NPCYell.RightHead7:
            case (ushort)NPCYell.RightHead8:
            case (ushort)NPCYell.RightHead9:
            case (ushort)NPCYell.RightHead10:
                AddAOE(-angle);
                break;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var count = _aoes.Count;
        if (count != 0)
        {
            switch (spell.Action.ID)
            {
                case (uint)AID.BreathSequenceFirstFront:
                case (uint)AID.BreathSequenceFirstLeft:
                case (uint)AID.BreathSequenceFirstRight:
                    var aoes = CollectionsMarshal.AsSpan(_aoes);
                    for (var i = 0; i < count; ++i)
                    {
                        aoes[i].Activation = Module.CastFinishAt(spell, 2.3d * i);
                    }
                    break;
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (_aoes.Count != 0)
        {
            switch (spell.Action.ID)
            {
                case (uint)AID.BreathSequenceFirstFront:
                case (uint)AID.BreathSequenceFirstLeft:
                case (uint)AID.BreathSequenceFirstRight:
                case (uint)AID.BreathSequenceRestFront:
                case (uint)AID.BreathSequenceRestLeft:
                case (uint)AID.BreathSequenceRestRight:
                    _aoes.RemoveAt(0);
                    break;
            }
        }
    }
}

sealed class AtticusThePrimogenitorStates : StateMachineBuilder
{
    public AtticusThePrimogenitorStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BreathSequence>()
            .ActivateOnEnter<Brutality>()
            .ActivateOnEnter<Intimidation>()
            .ActivateOnEnter<PyricBlast>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "The Combat Reborn Team (Malediktus)", GroupType = BossModuleInfo.GroupType.Hunt, GroupID = (uint)BossModuleInfo.HuntRank.S, NameID = 13156)]
public sealed class AtticusThePrimogenitor(WorldState ws, Actor primary) : SimpleBossModule(ws, primary);
