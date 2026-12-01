namespace BossMod.Heavensward.Dungeon.D16GreatGubalLibraryHard.D161DemonOfTheTome;

public enum OID : uint
{
    Boss = 0x1767,
    TopShelfTome = 0x1768,
    MiddleShelfTome = 0x1769,
    UnboundTome = 0x176A,
    Helper = 0x19A
}

public enum AID : uint
{
    AutoAttack = 870,
    Triclip = 6458,
    FrightfulRoar = 6459,
    Folio = 6460,
    IssueTop = 6461,
    IssueTopPush = 6462,
    IssueMiddle = 6463,
    DiscontinueMiddle = 6464,
    IssueUnbound = 6465,
    DiscontinueUnbound = 6466,
    DiscontinueTop = 6467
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
