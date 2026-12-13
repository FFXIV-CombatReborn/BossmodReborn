namespace BossMod.Heavensward.Raid.A4NManipulator;

public enum OID : uint
{
    Boss = 0xF3E, // R3.600, x1
    Helper = 0xF3F, // R0.500, x7, mixed types
    Actor1e8536 = 0x1E8536, // R2.000, x1, EventObj type
    Exit = 0x1E850B, // R0.500, x1, EventObj type
    Actor1e99f6 = 0x1E99F6, // R2.000, x1, EventObj type
    RightForeleg = 0x100B, // R2.500-2.700, x2, mixed types
    LeftForeleg = 0x100C, // R2.500-2.700, x2, mixed types
    RightHindleg = 0x100D, // R2.700, x1, Part type
    LeftHindleg = 0x100E, // R2.700, x1, Part type
    LaserBit = 0x134D, // R0.600, x1
    SteamGasket = 0xF41, // R1.000, x0 (spawn during fight)
    PanzerDoll = 0xF42, // R1.000, x0 (spawn during fight)
    SteamBit = 0xF40, // R0.600, x0 (spawn during fight)
    JagdDoll = 0xF43 // R0.800, x0 (spawn during fight)
}

public enum AID : uint
{
    AetherochemicalLaser = 3943, // LaserBit->player, no cast, single-target
    HydrothermalMissile = 3936, // Boss->players, no cast, range 3 circle
    Discoid = 3937, // Boss->self, 3.0s cast, single-target
    Explosion = 4922, // SteamGasket->self, no cast, range 4 circle
    PerpetualRay1 = 4920, // Boss->player, no cast, single-target
    EmergencyQuarantine = 3938, // Boss->self, 4.0s cast, single-target
    SeedOfTheSky = 5072, // Helper->location, 3.0s cast, range 5 circle
    AutoAttack = 5008, // PanzerDoll->player, no cast, single-target
    Panzerfaust = 4923, // PanzerDoll->player, no cast, single-target
    MortalRevolution = 4013, // Boss->self, 6.0s cast, range 50 ???
    MortalRevolutionQuarantine = 5096, // Helper->self, 6.0s cast, range 10 circle
    Carnage = 3939, // Boss->self, 5.0s cast, single-target
    LaserAbsorption = 3951, // SteamBit->Boss/SteamBit, no cast, single-target
    LaserDiffusion = 4921, // SteamBit->players, no cast, range 4 circle
    ForwardCannon = 3960, // JagdDoll->player, no cast, single-target
    Exhaust = 3949, // JagdDoll->self, no cast, range 8+R circle
    CarnageZero = 3934, // Boss->self, 3.0s cast, single-target
    JudgmentNisiA = 5053, // Boss->player, 3.0s cast, single-target
    JudgmentNisiB = 5054, // Helper->player, 3.5s cast, single-target
    PerpetualRay2 = 5047, // Boss->player, no cast, single-target
}

public enum SID : uint
{
    Heavy = 1141, // none->SteamGasket, extra=0x50
    StunResistance = 39, // none->LeftForeleg, extra=0x0
    Quarantine = 932, // none->player, extra=0x0
    LuminousAetheroplasm = 706, // JagdDoll->player, extra=0x1/0x2
    DecreeNisiA = 707, // Boss->player, extra=0x5/0x4/0x3/0x2/0x1
    DecreeNisiB = 708, // Helper->player, extra=0x5/0x4/0x3/0x2/0x1
}

public enum IconID : uint
{
    Discoid = 31, // player->self
    NisiA = 37, // player->self
    NisiB = 36, // player->self
}

public enum TetherID : uint
{
    Carnage = 17, // SteamBit->player
}

sealed class MortalRevolution(BossModule module) : Components.RaidwideCast(module, (uint)AID.MortalRevolution);
sealed class SeedOfTheSky(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SeedOfTheSky, 5f);
sealed class MortalRevolutionQuarantine(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MortalRevolutionQuarantine, 10f);
sealed class EmergencyQuarantine(BossModule module) : Components.CastHint(module, (uint)AID.EmergencyQuarantine, "Two players get quarantined");
sealed class CarnageZero(BossModule module) : Components.CastHint(module, (uint)AID.CarnageZero, "Lasers target random players");
sealed class LaserDiffusion(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeCircle(4f), (uint)TetherID.Carnage, centerAtTarget: true);
sealed class ManipulatorAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.PanzerDoll, (uint)OID.JagdDoll], 1);

sealed class SteamGasket(BossModule module) : Components.Voidzone(module, 4f, GetGaskets, 3f)
{
    private static List<Actor> GetGaskets(BossModule module)
    {
        var gaskets = module.Enemies((uint)OID.SteamGasket);
        var count = gaskets.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (!gaskets[i].IsDeadOrDestroyed)
            {
                res.Add(gaskets[i]);
            }
        }

        return res;
    }
}

sealed class Exhaust(BossModule module) : Components.Voidzone(module, 8.8f, GetDolls)
{
    private static List<Actor> GetDolls(BossModule module)
    {
        var dolls = module.Enemies((uint)OID.JagdDoll);
        var count = dolls.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (!dolls[i].IsDeadOrDestroyed)
            {
                res.Add(dolls[i]);
            }
        }

        return res;
    }
}

sealed class JudgmentNisi(BossModule module) : BossComponent(module)
{
    private static uint Nisi(Actor actor) => actor.FindStatus((uint)SID.DecreeNisiA) != null ? (uint)SID.DecreeNisiA : actor.FindStatus((uint)SID.DecreeNisiB) != null ? (uint)SID.DecreeNisiB : default;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var own = Nisi(actor);
        var party = Raid.WithoutSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var p = party[i];
            if (p == actor)
            {
                continue;
            }

            var other = Nisi(p);
            if (other != own && (own | other) != default && p.Position.InCircle(actor.Position, 4f))
            {
                hints.Add("Don't spread Nisi!");
                return;
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
    {
        var other = Nisi(player);
        return other != default && other != Nisi(pc) ? PlayerPriority.Danger : PlayerPriority.Irrelevant;
    }
}

sealed class A4NManipulatorStates : StateMachineBuilder
{
    public A4NManipulatorStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<MortalRevolution>()
            .ActivateOnEnter<SeedOfTheSky>()
            .ActivateOnEnter<MortalRevolutionQuarantine>()
            .ActivateOnEnter<EmergencyQuarantine>()
            .ActivateOnEnter<CarnageZero>()
            .ActivateOnEnter<LaserDiffusion>()
            .ActivateOnEnter<ManipulatorAdds>()
            .ActivateOnEnter<SteamGasket>()
            .ActivateOnEnter<Exhaust>()
            .ActivateOnEnter<JudgmentNisi>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 115, NameID = 3772, SortOrder = 4)]
public sealed class A4NManipulator(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(24f))
{
    private static readonly uint[] _legs = [(uint)OID.RightForeleg, (uint)OID.LeftForeleg];

    protected override bool CheckPull() => base.CheckPull() || IsAnyActorInCombat(_legs);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor, allowDeadAndUntargetable: true);
        Arena.Actors(Enemies(_legs));
    }
}
