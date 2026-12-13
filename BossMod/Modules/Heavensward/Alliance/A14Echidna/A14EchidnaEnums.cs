namespace BossMod.Heavensward.Alliance.A14Echidna;

public enum OID : uint
{
    Boss = 0x13F3, // R=5.000
    EchidnaHelper = 0x1B2, // R=0.500
    Dexter = 0x1464, // R=2.400
    Sinister = 0x13F5, // R=2.400
    Echidna = 0x13F4, // R=2.400
    Bloodguard = 0x13F6, // R=2.000
}

public enum AID : uint
{
    AutoAttack1 = 870, // Boss/Bloodguard->player, no cast, single-target
    AutoAttack2 = 1207, // attack, 6y cone + hitbox
    AutoAttack3 = 5148, // attack, 8y cone + hitbox

    AbyssalReaper = 5144, // Boss->self, 4.0s cast, range 14 circle
    BloodyHarvest = 5147, // EchidnaHelper->location, 4.0s cast, range 12 circle
    Deathstrike = 5195, // Bloodguard->self, 3.0s cast, range 60+R width 6 rect
    DemonicDescent = 5146, // Boss->self, no cast, range 10 circle
    FlameWreath = 5149, // Echidna->location, 6.0s cast, range 18 circle
    Gehenna = 5152, // Boss->self, no cast, range 100 circle
    NemesisBurst = 5145, // Boss->self, no cast, range 6+R circle
    Petrifaction1 = 5154, // Boss->self, 3.0s cast, range 100 circle
    Petrifaction2 = 5374, // Echidna->self, 3.0s cast, range 60 circle
    SerpentineStrike = 5150, // Sinister/Dexter->self, 3.0s cast, range 20 circle
    SickleSlashVisual = 5142, // Boss->self, 4.0s cast, single-target
    SickleSlash1 = 5143, // EchidnaHelper->self, 4.0s cast, range 18+R width 60 rect
    SickleSlash2 = 5341, // EchidnaHelper->self, 4.0s cast, range 18+R width 60 rect
    SickleStrike = 5153, // Boss->player, 3.5s cast, single-target
    Unknown = 5151, // EchidnaHelper->EchidnaHelper, no cast, single-target
}

public enum SID : uint
{
    TheRoadTo80 = 1411, // Experience earned while below level is dramatically increased.
    ReducedRates = 364, // none->player, extra=0x1E
    TheHeatOfBattle = 365, // none->player, extra=0xA
    Invincibility = 1570, // none->player, extra=0x0
    VulnerabilityUp = 202, // Damage taken is increased.
    VulnerabilityDown = 406, // Damage taken is reduced.
    MagicVulnerabilityUp = 60, // Sinister/Dexter->player, extra=0x0
    Petrification = 610, // Stone-like rigidity is preventing the execution of actions.
}

public enum IconID : uint
{
    Icon63 = 63, // player->self
}

public enum TetherID : uint
{
    Tether2 = 2, // Sinister->Dexter
}
