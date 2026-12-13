namespace BossMod.Heavensward.FATE.Darkscale1;

public enum OID : uint
{
    Boss = 0x13E9, // R12.500, x1
    Helper = 0x233C,
    Vedrfolnir = 0x12F5
}

public enum AID : uint
{
    EvilEye = 5041, // Boss->self, 3.0s cast, range 8+R 90-degree cone
    AutoAttack = 870, // Boss->Vedrfolnir, no cast, single-target
    SheetOfIce = 5042, // Boss->location, 3.0s cast, range 5 circle
    SalivousSnap = 5040, // Boss->Vedrfolnir, no cast, single-target
    Roast = 5043, // Boss->self, no cast, range 30+R width 8 rect
    GraniteRain = 5045 // Boss->self, 3.5s cast, range 10+R circle
}

// the gaze only affects players inside its cone
sealed class EvilEye(BossModule module) : Components.GenericGaze(module, (uint)AID.EvilEye)
{
    private readonly List<Actor> _casters = [];
    private readonly List<Eye> _eyes = [];

    public override ReadOnlySpan<Eye> ActiveEyes(int slot, Actor actor)
    {
        _eyes.Clear();
        foreach (var c in _casters)
        {
            if (c.CastInfo is ActorCastInfo ci && actor.Position.InCircleCone(ci.LocXZ, 20.5f, ci.Rotation.ToDirection(), 45f.Degrees()))
            {
                _eyes.Add(new(ci.LocXZ, Module.CastFinishAt(ci)));
            }
        }
        return CollectionsMarshal.AsSpan(_eyes);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _casters.Add(caster);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _casters.Remove(caster);
        }
    }
}

sealed class SheetOfIce(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SheetOfIce, 5f);
sealed class GraniteRain(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GraniteRain, 22.5f);

// the fate fails if vedrfolnir drops too low; shared with the other darkscale fates
sealed class DragonBabysitter(BossModule module) : BossComponent(module)
{
    private Actor? Vedrfolnir()
    {
        var e = Module.Enemies((uint)OID.Vedrfolnir);
        return e.Count != 0 ? e[0] : null;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Vedrfolnir() is Actor ved)
        {
            hints.Add($"Vedrfolnir HP: {ved.PendingHPRatio * 100f:f1}% (minimum 20)", ved.PendingHPRatio < 0.3f);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Vedrfolnir() is Actor ved && ved.PendingHPRatio < 0.25f)
        {
            hints.ActionsToExecute.Push(ActionID.MakeSpell(WHM.AID.Benediction), ved, ActionQueue.Priority.Medium);
        }
    }
}

sealed class Darkscale1States : StateMachineBuilder
{
    public Darkscale1States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<EvilEye>()
            .ActivateOnEnter<SheetOfIce>()
            .ActivateOnEnter<GraniteRain>()
            .ActivateOnEnter<DragonBabysitter>()
            .Raw.Update = () => module.PrimaryActor is { IsTargetable: false, HPRatio: <= 0.01f } or { IsDestroyed: true };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.Fate, GroupID = 868, NameID = 3983)]
public sealed class Darkscale1(WorldState ws, Actor primary) : BossModule(ws, primary, new(-202.19f, -504.73f), new ArenaBoundsCircle(25f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        base.DrawEnemies(pcSlot, pc);
        Arena.Actors(Enemies((uint)OID.Vedrfolnir), Colors.Object);
    }
}
