namespace BossMod.Heavensward.Dungeon.D16GreatGubalLibraryHard.D161DemonOfTheTome;

public enum OID : uint
{
    Boss = 0x1767, // R=3.640
    TopShelfTome = 0x1768, // R=13.440
    MiddleShelfTome = 0x1769, // R=9.600
    UnboundTome = 0x176A, // R=5.280
    Helper = 0x19A // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    Triclip = 6458, // Boss->player, no cast, single-target
    FrightfulRoar = 6459, // Boss->self, 3.0s cast, range 4+R circle
    Folio = 6460, // Folio, 3.0s base cast
    IssueTop = 6461, // Helper->self, 4.0s cast, range 21+R width 14 rect
    IssueTopPush = 6462, // Helper->player, no cast, single-target
    IssueMiddle = 6463, // Helper->self, 3.0s cast, range 3+R width 20 rect
    DiscontinueMiddle = 6464, // Helper->self, 4.0s cast, range 18+R width 20 rect
    IssueUnbound = 6465, // Helper->self, 3.0s cast, range 2+R width 10 rect
    DiscontinueUnbound = 6466, // Helper->self, 4.0s cast, range 20+R width 10 rect
    DiscontinueTop = 6467 // Discontinue, single-target
}

sealed class FrightfulRoar(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FrightfulRoar, 7.7f);
sealed class IssueTop(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IssueTop, new AOEShapeRect(21.5f, 7f));
sealed class IssueMiddle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IssueMiddle, new AOEShapeRect(3.5f, 10f));
sealed class DiscontinueMiddle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiscontinueMiddle, new AOEShapeRect(18.5f, 10f));
sealed class IssueUnbound(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IssueUnbound, new AOEShapeRect(2.5f, 5f));
sealed class DiscontinueUnbound(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DiscontinueUnbound, new AOEShapeRect(20.5f, 5f));

sealed class IssueTopPush(BossModule module) : Components.GenericKnockback(module, (uint)AID.IssueTopPush, stopAtWall: true)
{
    private DateTime _activation;
    private IssueMiddle? _middle;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.IssueTop)
        {
            _activation = Module.CastFinishAt(spell, 0.6d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _activation = default;
        }
    }

    public override void Update()
    {
        if (_activation != default && WorldState.CurrentTime > _activation.AddSeconds(1d))
        {
            _activation = default;
        }
    }

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_activation == default)
        {
            return [];
        }
        return new Knockback[1] { new(actor.Position, 5f, _activation, direction: (actor.Position.X < Arena.Center.X ? -90f : 90f).Degrees(), kind: Kind.DirForward) };
    }

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        _middle ??= Module.FindComponent<IssueMiddle>();
        if (_middle != null)
        {
            var casters = _middle.ActiveCasters;
            var len = casters.Length;
            for (var i = 0; i < len; ++i)
            {
                if (casters[i].Check(pos))
                {
                    return true;
                }
            }
        }
        return false;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation == default || IsImmune(slot, _activation))
        {
            return;
        }
        _middle ??= Module.FindComponent<IssueMiddle>();
        if (_middle != null)
        {
            var casters = _middle.ActiveCasters;
            var len = casters.Length;
            for (var i = 0; i < len; ++i)
            {
                ref readonly var aoe = ref casters[i];
                hints.AddForbiddenZone(new SDRect(aoe.Origin, aoe.Rotation, 8.5f, 0f, 10f), _activation);
            }
        }
    }
}

sealed class D161DemonOfTheTomeStates : StateMachineBuilder
{
    public D161DemonOfTheTomeStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<FrightfulRoar>()
            .ActivateOnEnter<IssueTop>()
            .ActivateOnEnter<IssueTopPush>()
            .ActivateOnEnter<IssueMiddle>()
            .ActivateOnEnter<DiscontinueMiddle>()
            .ActivateOnEnter<IssueUnbound>()
            .ActivateOnEnter<DiscontinueUnbound>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 196, NameID = 5216)]
public sealed class D161DemonOfTheTome(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsRect(19.6f, 9.5f));
