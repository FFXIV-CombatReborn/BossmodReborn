namespace BossMod.Heavensward.FATE.Darkscale3;

public enum OID : uint
{
    Boss = 0x12BB, // R12.500
    DarkLevinCrystal = 0x1351, // R0.500-1.500, x0 (spawn during fight)
    Vedrfolnir = 0x12F5
}

public enum AID : uint
{
    SheetOfIce = 5042, // Boss->location, 3.0s cast, range 5 circle
    AutoAttack = 870, // Boss->player/Vedrfolnir, no cast, single-target
    EvilEye = 5041, // Boss->self, 3.0s cast, range 8+R 90-degree cone
    SalivousSnap = 5040, // Boss->Vedrfolnir, no cast, single-target
    GraniteRain = 5045, // Boss->self, 3.5s cast, range 10+R circle
    Roast = 5043, // Boss->self, no cast, range 30+R width 8 rect
    PlasmaRelease = 5044 // Boss->self, 2.0s cast, range 30 circle
}

public enum SID : uint
{
    Frostbite = 268, // Boss->player, extra=0x0
    Poison = 18, // Boss->Vedrfolnir, extra=0x0
    VulnerabilityDown = 350, // none->Boss, extra=0x0
    Infirmity = 172, // Vedrfolnir->Boss, extra=0x0
    VulnerabilityUp = 202 // Boss->player/Vedrfolnir, extra=0x1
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
sealed class PlasmaRelease(BossModule module) : Components.RaidwideCast(module, (uint)AID.PlasmaRelease, "Raidwide + vulnerability up");
sealed class DarkLevinCrystal(BossModule module) : Components.Adds(module, (uint)OID.DarkLevinCrystal);
sealed class VulnerabilityDown(BossModule module) : Components.InvincibleStatus(module, (uint)SID.VulnerabilityDown, priority: -1);

sealed class Darkscale3States : StateMachineBuilder
{
    public Darkscale3States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<EvilEye>()
            .ActivateOnEnter<SheetOfIce>()
            .ActivateOnEnter<GraniteRain>()
            .ActivateOnEnter<PlasmaRelease>()
            .ActivateOnEnter<DarkLevinCrystal>()
            .ActivateOnEnter<VulnerabilityDown>()
            .ActivateOnEnter<Darkscale1.DragonBabysitter>()
            .Raw.Update = () => module.PrimaryActor is { HPRatio: < 0.01f, IsTargetable: false } or { IsDestroyed: true };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.Fate, GroupID = 870, NameID = 3983)]
public sealed class Darkscale3(WorldState ws, Actor primary) : BossModule(ws, primary, new(-218.0157f, -684.3176f), new ArenaBoundsCircle(40f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        base.DrawEnemies(pcSlot, pc);
        Arena.Actors(Enemies((uint)OID.Vedrfolnir), Colors.Object);
    }
}
