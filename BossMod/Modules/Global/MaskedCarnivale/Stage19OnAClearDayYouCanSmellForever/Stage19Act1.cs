namespace BossMod.Global.MaskedCarnivale.Stage19.Act1;

public enum OID : uint
{
    Boss = 0x2727, //R=5.775
    Voidzone = 0x1EA9F9 //R=0.5
}

public enum AID : uint
{
    AutoAttack = 6499, // Boss->player, no cast, single-target

    Reflect = 15073, // Boss->self, 3.0s cast, single-target, boss starts reflecting all melee attacks
    BadBreath = 15074, // Boss->self, 3.5s cast, range 12+R 120-degree cone
    VineProbe = 15075, // Boss->self, 2.5s cast, range 6+R width 8 rect
    OffalBreath = 15076 // Boss->location, 3.5s cast, range 6 circle, interruptible, voidzone
}

public enum SID : uint
{
    Reflect = 518, // Boss->Boss, extra=0x0
    Paralysis = 17, // Boss->player, extra=0x0
    Silence = 7, // Boss->player, extra=0x0
    Blind = 15, // Boss->player, extra=0x0
    Slow = 9, // Boss->player, extra=0x0
    Heavy = 14, // Boss->player, extra=0x32
    Nausea = 2388, // Boss->player, extra=0x0
    Poison = 18, // Boss->player, extra=0x0
    Leaden = 67, // none->player, extra=0x3C
    Pollen = 19, // none->player, extra=0x0
    Stun = 149, // 2729->player, extra=0x0
}

sealed class BadBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BadBreath, new AOEShapeCone(17.775f, 60f.Degrees()));
sealed class VineProbe(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VineProbe, new AOEShapeRect(11.775f, 4f));
sealed class OffalBreath(BossModule module) : Components.CastInterruptHint(module, (uint)AID.OffalBreath);
sealed class OffalBreathVoidzone(BossModule module) : Components.VoidzoneAtCastTarget(module, 6f, (uint)AID.OffalBreath, GetVoidzones, 1.6d)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Voidzone);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }

        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

sealed class Reflect(BossModule module) : BossComponent(module)
{
    private bool reflect;
    private bool casting;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Reflect)
        {
            casting = true;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Reflect)
        {
            reflect = true;
            casting = false;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (casting)
        {
            hints.Add("Boss will reflect all magic damage!");
        }
        else if (reflect)
        {
            hints.Add("Boss reflects all magic damage!"); // TODO: could use an AI hint to never use magic abilities after this is casted
        }
    }
}

sealed class Stage19Act1States : StateMachineBuilder
{
    public Stage19Act1States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Reflect>()
            .ActivateOnEnter<BadBreath>()
            .ActivateOnEnter<VineProbe>()
            .ActivateOnEnter<OffalBreath>()
            .ActivateOnEnter<OffalBreathVoidzone>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.MaskedCarnivale, GroupID = 629u, NameID = 8117u, SortOrder = 1)]
public sealed class Stage19Act1(WorldState ws, Actor primary) : BossModule(ws, primary, Layouts.ArenaCenter, Layouts.CircleSmall)
{
    private readonly string[] _prePullHints =
    [
        "At the start of the fight Rebekkah will cast Reflect. This will reflect all magic damage back to you.",
        "Useful skills: Sharpened Knife, Flying Sardine, Ink Jet (Act 2), Exuviation (Act 2), potentially a Final Sting combo. (Off-guard->Bristle->Moonflute->Final Sting)"
    ];

    public override string[] PrePullHints => _prePullHints;
}
