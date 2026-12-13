namespace BossMod.RealmReborn.Quest.MSQ.TheHereticAmongUs;

public enum OID : uint
{
    Boss = 0x6D2,
    Guillaime = 0x6D3,
    Wyrmhound = 0x6D4,
    Wyvern = 0x6D5
}

public enum AID : uint
{
    DragonsBlood = 1162, // Dragon's Blood, 4.0s base cast, single-target
    RottenMeat = 1163, // Rotten Meat, 3.0s base cast, single-target
    Lunge = 737, // Lunge, single-target
    ElectricVelitation = 738, // 5y circle
    SpiritDart = 1164, // Spirit Dart, 4.0s base cast, single-target
    BodySlam = 497, // 5.2y circle
    StoneGaze = 499 // 8.2y 90° cone
}

sealed class ElectricVelitation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ElectricVelitation, 5f);
sealed class BodySlam(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BodySlam, 5.2f);
sealed class StoneGaze(BossModule module) : Components.SimpleAOEs(module, (uint)AID.StoneGaze, new AOEShapeCone(8.2f, 45f.Degrees()));
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Guillaime, (uint)OID.Wyrmhound, (uint)OID.Wyvern]);

sealed class TheHereticAmongUsStates : StateMachineBuilder
{
    public TheHereticAmongUsStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ElectricVelitation>()
            .ActivateOnEnter<BodySlam>()
            .ActivateOnEnter<StoneGaze>()
            .ActivateOnEnter<Adds>()
            .Raw.Update = () =>
            {
                var guillaime = module.Enemies((uint)OID.Guillaime);
                return guillaime.Count != 0 ? guillaime[0].IsDeadOrDestroyed : module.PrimaryActor.IsDestroyed;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 66477, NameID = 2083)]
public sealed class TheHereticAmongUs(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    public override bool CheckReset() => false;
}
