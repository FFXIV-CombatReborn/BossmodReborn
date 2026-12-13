namespace BossMod.Global.MaskedCarnivale.Stage03;

public enum OID : uint
{
    Boss = 0x25D4, //R=2.2
    Voidzone = 0x1E8FEA,
}

public enum AID : uint
{
    AutoAttack = 6499, // Boss->player, no cast, single-target

    BoulderClap = 14363, // Boss->self, 3.0s cast, range 14 120-degree cone
    EarthenHeart = 14364, // Boss->location, 3.0s cast, range 6 circle
    Obliterate = 14365 // Boss->self, 6.0s cast, range 60 circle
}

sealed class BoulderClap(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BoulderClap, new AOEShapeCone(14f, 60f.Degrees()));
sealed class EarthenHeart(BossModule module) : Components.VoidzoneAtCastTarget(module, 6f, (uint)AID.EarthenHeart, GetVoidzones, 1.2f)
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
sealed class Obliterate(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Obliterate);

sealed class Stage03States : StateMachineBuilder
{
    public Stage03States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<BoulderClap>()
            .ActivateOnEnter<EarthenHeart>()
            .ActivateOnEnter<Obliterate>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.MaskedCarnivale, GroupID = 613u, NameID = 8084u)]
public sealed class Stage03 : BossModule
{
    public Stage03(WorldState ws, Actor primary) : base(ws, primary, Layouts.ArenaCenter, Layouts.CircleBig)
    {
        var name = PrimaryActor.Name;
        _prePullHints =
        [
            $"{name} is weak against water based spells. Earth based spells are useless against {name}. Flying Sardine is recommended to interrupt raidwide."
        ];
    }

    private readonly string[] _prePullHints;

    public override string[] PrePullHints => _prePullHints;
}
