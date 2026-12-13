namespace BossMod.RealmReborn.Extreme.Ex4Ifrit;

sealed class Incinerate(BossModule module) : Components.Cleave(module, (uint)AID.Incinerate, CleaveShape)
{
    public static readonly AOEShapeCone CleaveShape = new(21f, 60f.Degrees());
}

sealed class RadiantPlume(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RadiantPlumeAOE, 8f);

// TODO: consider showing next charge before its cast starts...
sealed class CrimsonCyclone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrimsonCyclone, new AOEShapeRect(49f, 9f));

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 63u, NameID = 1185u)]
public sealed class Ex4Ifrit : BossModule
{
    public readonly List<Actor> SmallNails;

    public static bool AnyTargetableAlive(List<Actor> actors)
    {
        for (var i = 0; i < actors.Count; ++i)
        {
            if (actors[i].IsTargetable && !actors[i].IsDead)
            {
                return true;
            }
        }
        return false;
    }
    public readonly List<Actor> LargeNails;

    public Ex4Ifrit(WorldState ws, Actor primary) : base(ws, primary, default, Trial.T01IfritN.T01IfritN.IfritArena)
    {
        SmallNails = Enemies((uint)OID.InfernalNailSmall);
        LargeNails = Enemies((uint)OID.InfernalNailLarge);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(SmallNails, Colors.Object);
        Arena.Actors(LargeNails, Colors.Object);
    }
}
