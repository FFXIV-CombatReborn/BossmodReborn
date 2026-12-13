namespace BossMod.Heavensward.Dungeon.D07Neverreap.D071Nunyenunc;

public enum OID : uint
{
    Boss = 0xF6B, // R=2.800
    NunyenuncsShadow = 0xF80, // R=2.800
    NunyenuncsFeather = 0xF81, // R=0.500
    Helper = 0x19A // R=0.500
}

public enum AID : uint
{
    AutoAttack = 871, // Boss/NunyenuncsShadow->player, no cast, single-target

    Countershade = 3882, // Boss->self, no cast, range 40 circle
    Filoplumes = 3883, // Boss->self, no cast, range 6+R width 3 rect
    FeatherSquallVisual = 3884, // Boss->self, 2.0s cast, single-target
    FeatherSquall = 3885, // Helper->location, 3.0s cast, range 6 circle
    Sideslip = 3886, // Boss->self, no cast, range 40 circle
    Pellet = 4181, // NunyenuncsFeather->self, no cast, range 40 circle
    Mist = 4652 // Helper->self, no cast, range 40 circle
}

public enum SID : uint
{
    Dropsy = 531, // Sustaining water damage over time.
    Concealed = 676 // none->NunyenuncsShadow, extra=0x3
}

sealed class Filoplumes(BossModule module) : Components.Cleave(module, (uint)AID.Filoplumes, new AOEShapeRect(8.8f, 1.5f));
sealed class FeatherSquall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FeatherSquall, 6f);

sealed class NunyenuncsShadow(BossModule module) : Components.Adds(module, (uint)OID.NunyenuncsShadow, 2, allowUntargetable: true)
{
    private Actor? _shadow;

    private Actor? ActiveShadow() => _shadow != null && !_shadow.IsDeadOrDestroyed ? _shadow : null;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.NunyenuncsShadow)
        {
            _shadow = actor;
        }
    }

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor == _shadow && animState1 == 0)
        {
            _shadow = null;
        }
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (actor == _shadow && id == 0x008C)
        {
            _shadow = null;
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor == _shadow)
        {
            _shadow = null;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveShadow() != null)
        {
            hints.Add("Find and kill Nunyenunc's Shadow!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (ActiveShadow() is Actor shadow && !shadow.IsTargetable)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(shadow.Position, 5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (ActiveShadow() is Actor shadow)
        {
            Arena.Actor(shadow, Colors.Enemy, true);
            if (!shadow.IsTargetable)
            {
                Arena.AddCircleUnfilled(shadow.Position, shadow.HitboxRadius, Colors.Danger, 2f);
                Arena.AddLine(pc.Position, shadow.Position, Colors.Safe);
            }
        }
    }
}

sealed class NunyenuncsFeather(BossModule module) : Components.Adds(module, (uint)OID.NunyenuncsFeather, 3)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill the feathers before they explode!");
        }
    }
}

sealed class D071NunyenuncStates : StateMachineBuilder
{
    public D071NunyenuncStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Filoplumes>()
            .ActivateOnEnter<FeatherSquall>()
            .ActivateOnEnter<NunyenuncsShadow>()
            .ActivateOnEnter<NunyenuncsFeather>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 33, NameID = 3726)]
public sealed class D071Nunyenunc(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(53f, 241.9f), new(58.2f, 241.3f), new(61.5f, 240.1f), new(64.3f, 238.2f), new(70.2f, 231.9f), new(71.8f, 228.8f), new(73.2f, 222f),
        new(73.1f, 218.5f), new(69.1f, 210.7f), new(67f, 208f), new(64.3f, 205.8f), new(58.1f, 203.2f), new(53f, 202.3f), new(44.5f, 203.7f), new(40.2f, 206.7f), new(37.8f, 209.2f),
        new(35.4f, 213.8f), new(33.3f, 222f), new(35.9f, 231.9f), new(39.2f, 235.8f), new(46.3f, 240.5f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}
