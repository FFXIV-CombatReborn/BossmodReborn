namespace BossMod.Heavensward.Alliance.A34Scathach;

public enum OID : uint
{
    Boss = 0x194F, // R=5.000
    Connla = 0x19A, // R=0.500
    Connla2 = 0x1952, // R=2.700
    ShadowLimb = 0x1950, // R=2.000
    ShadowcourtJester = 0x1953, // R=0.600
    ChimeraPoppet = 0x1954, // R=2.250
    ShadowcourtHound = 0x1955, // R=4.440
    MeteorTower = 0x1EA24E, // R=0.500
}

public enum AID : uint
{
    AutoAttack = 7760, // Boss->player, no cast, single-target
    AutoAttack2 = 870, // ChimeraPoppet/ShadowcourtHound->player, no cast, single-target
    AutoAttack3 = 871, // Connla2->player, no cast, single-target

    BigHug = 7631, // ChimeraPoppet->self, 2.5s cast, range 3+R width 3 rect
    BlindingShadow1 = 7476, // Boss->self, 5.0s cast, range 60 circle
    BlindingShadow2 = 7598, // Connla->self, no cast, range 30 circle

    Blizzard = 7777, // ShadowcourtJester->player, 1.0s cast, single-target
    Manos = 7379, // Boss->self, no cast, single-target
    MarrowDrain1 = 3342, // CulturedChimera->self, 3.0s cast, range 6+R 120-degree cone
    MarrowDrain2 = 3340, // ShadowcourtHound->self, 3.0s cast, range 6+R 120.000-degree cone
    MarrowDrain3 = 3341, // ShadowcourtHound->self, 3.0s cast, range 6+R 120.000-degree cone

    NoxAOEFirst = 7458, // Connla->location, 5.0s cast, range 10 circle
    NoxAOERest = 7457, // Connla->location, no cast, range 10 circle

    ParticleBeam1 = 7463, // 19A->location, no cast, range 60 circle
    ParticleBeam2 = 7464, // Connla->location, no cast, range 5 circle
    Pitfall = 7377, // Connla->self, 5.0s cast, range 60 circle
    FullSwing = 7378, // Connla2->self, 7.0s cast, range 60 circle

    Shadesmite1 = 7453, // Connla->self, 1.5s cast, range 15 circle
    Shadesmite2 = 7636, // Connla->self, 1.5s cast, range 3 circle
    Shadesmite3 = 7637, // Connla->self, 1.5s cast, range 3 circle

    Shadespin = 7455, // Boss->self, 4.0s cast, single-target
    Shadespin1 = 7454, // Boss->self, 4.0s cast, single-target
    Shadespin2 = 7456, // Connla->self, 1.2s cast, range 30+R 90.000-degree cone

    Shadethrust = 7459, // Boss->location, 3.0s cast, range 40+R width 5 rect
    ShadowRelease = 7380, // Boss->self, no cast, single-target
    Shred = 7460, // ShadowLimb->player, no cast, single-target
    Snuggle = 7630, // ChimeraPoppet->player, no cast, single-target
    Soar = 7451, // Boss->location, no cast, ???, dash, followed by 7453
    TheDragonsVoice = 3344, // ShadowcourtHound->self, 4.5s cast, range 30 circle
    TheRamsVoice = 3343, // ShadowcourtHound->self, 3.0s cast, range 6+R circle

    ThirtyArrows1 = 7471, // Boss->location, 3.0s cast, range 8 circle
    ThirtyArrows2 = 7472, // Connla->self, 2.5s cast, range 35+R width 8 rect

    ThirtyCries = 7475, // Boss->players, no cast, range 12 circle
    ThirtySickles = 7473, // Boss->self, no cast, range 15 circle
    ThirtySouls = 7474, // Boss->self, 4.0s cast, range 60 circle

    ThirtyThorns1 = 7467, // Boss->self, no cast, range 7+R width 3 rect
    ThirtyThorns2 = 7468, // Connla->self, no cast, range 12+R width 3 rect
    ThirtyThorns3 = 7469, // Connla->self, no cast, range 12+R width 3 rect
    ThirtyThorns4 = 7470, // Connla->self, 1.5s cast, range 8 circle
    Unhand = 7461, // Unhand, 5.0s base cast, 60y circle

    Unknown = 7452, // Boss->self, no cast, range 15 circle
    Unknown2 = 7376, // Connla2->self, no cast, single-target

    VoidBlizzard = 7778, // ShadowcourtJester->player, 2.5s cast, single-target
}

public enum SID : uint
{
    VulnerabilityUp = 202, // 19A/Boss->player, extra=0x1/0x2/0x3/0x4
    ShadowLimb = 1148, // Boss->Boss, extra=0x0
    ShadowLinks = 1147, // none->player, extra=0x3C
    Weakness = 43, // none->player, extra=0x0
    Transcendent = 418, // none->player, extra=0x0
    Riled = 1146, // Damage dealt is increased and restoring HP over time.
    Petrification = 610, // none->ShadowLimb, extra=0x0
    EvasionDown = 32, // none->ShadowLimb, extra=0x0
}

public enum IconID : uint
{
    Nox = 197, // player->self
    Icon62 = 62, // player->self
}

public enum TetherID : uint
{
    Tether2 = 2, // ShadowLimb->player
    Tether1 = 1, // ShadowLimb->player
}
