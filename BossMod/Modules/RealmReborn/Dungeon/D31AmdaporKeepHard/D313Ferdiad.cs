namespace BossMod.RealmReborn.Dungeon.D31AmdaporKeepHard.D313Ferdiad;

public enum OID : uint
{
    Boss = 0xD68, // R=2.550
    AbyssalScythe = 0xD69, // R=1.000
    AbyssalLance = 0xD6A, // R=1.000
    WickedJester = 0xD6B, // R=0.900
    Suppuration = 0xD6C, // R=1.200
    CankerousGobbet = 0xD6D, // R=1.750
    Troubadour = 0xD6E // R=2.000
}

public enum AID : uint
{
    AutoAttack = 3180, // Boss->players, no cast, range 8+R ?-degree cone
    SleightJump = 3178, // Boss->location, no cast, single-target
    JongleursX = 3181, // Boss->player, no cast, single-target
    Blackout = 3182, // Boss->self, 3.0s cast, range 60+R circle
    WildCard = 3183, // Boss->self, 24.0s cast, range 2+R circle
    BlackWind = 3184, // Boss->location, no cast, range 5 circle
    Sleight = 3185, // Sleight, single-target
    JestersReap = 3186, // Boss->self, 9.0s cast, range 12+R 120.000-degree cone
    DeathScythe = 3187, // AbyssalScythe->self, no cast, range 4+R circle
    AbyssalCharge = 3188 // AbyssalLance->self, 3.0s cast, range 45+R width 4 rect
}

public enum TetherID : uint
{
    Tether1 = 1, // WickedJester/Troubadour->Boss
}

public enum SID : uint
{
    StoneskinPhysical = 152, // none->Boss, extra=0x0
    StoneskinMagical = 153, // none->Boss, extra=0x0
    AreaOfInfluenceUp = 618, // none->Boss, extra=0x1/0x2/0x3/0x4/0x5/0x6/0x7/0x8/0x9
}

sealed class AutoAttack(BossModule module) : Components.Cleave(module, (uint)AID.AutoAttack, new AOEShapeCone(10.6f, 45f.Degrees()));
sealed class Blackout(BossModule module) : Components.RaidwideCast(module, (uint)AID.Blackout);
sealed class JestersReap(BossModule module) : Components.SimpleAOEs(module, (uint)AID.JestersReap, new AOEShapeCone(14.6f, 60f.Degrees()));
sealed class AbyssalCharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AbyssalCharge, new AOEShapeRect(46f, 2f));
sealed class WildCard(BossModule module) : Components.CastHint(module, (uint)AID.WildCard, "Kill the adds to remove the boss shield!", true);
sealed class FerdiadAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.WickedJester, (uint)OID.Suppuration, (uint)OID.CankerousGobbet, (uint)OID.Troubadour], 1);

sealed class DeathScythe(BossModule module) : Components.VoidzoneAtCastTarget(module, 5f, (uint)AID.BlackWind, GetVoidzones, 2.2d)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var scythes = module.Enemies((uint)OID.AbyssalScythe);
        var count = scythes.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (!scythes[i].IsDeadOrDestroyed)
            {
                res.Add(scythes[i]);
            }
        }

        return res;
    }
}

sealed class D313FerdiadStates : StateMachineBuilder
{
    public D313FerdiadStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<AutoAttack>()
            .ActivateOnEnter<Blackout>()
            .ActivateOnEnter<JestersReap>()
            .ActivateOnEnter<AbyssalCharge>()
            .ActivateOnEnter<WildCard>()
            .ActivateOnEnter<FerdiadAdds>()
            .ActivateOnEnter<DeathScythe>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 29, NameID = 3280)]
public sealed class D313Ferdiad(WorldState ws, Actor primary) : BossModule(ws, primary, new(200f, 230f), new ArenaBoundsCircle(19.5f));
