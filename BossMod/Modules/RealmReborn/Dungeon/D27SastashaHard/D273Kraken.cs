namespace BossMod.RealmReborn.Dungeon.D27SastashaHard.D273Kraken;

public enum OID : uint
{
    Boss = 0xCC0, // R18.000, x1
    Tentacle = 0xCC1, // R7.500, x0 (spawn during fight)
    KrakensArm = 0xCC2 // R7.200, x0 (spawn during fight)
}

public enum AID : uint
{
    InkJet = 3069, // Boss->self, 3.0s cast, range 16+R 120-degree cone
    InkBlot = 3070, // Boss->location, 2.5s cast, range 5 circle
    WaterCannon = 3075, // Tentacle->player, no cast, single-target
    Wallop = 3076 // KrakensArm->self, no cast, range 20+R width 8 rect
}

sealed class InkJet(BossModule module) : Components.SimpleAOEs(module, (uint)AID.InkJet, new AOEShapeCone(34f, 60f.Degrees()));
sealed class InkBlot(BossModule module) : Components.SimpleAOEs(module, (uint)AID.InkBlot, 5f);
sealed class Wallop(BossModule module) : Components.Cleave(module, (uint)AID.Wallop, new AOEShapeRect(27.2f, 4f), [(uint)OID.KrakensArm]);
sealed class KrakenAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Tentacle, (uint)OID.KrakensArm], 1);

sealed class D273KrakenStates : StateMachineBuilder
{
    public D273KrakenStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<InkJet>()
            .ActivateOnEnter<InkBlot>()
            .ActivateOnEnter<Wallop>()
            .ActivateOnEnter<KrakenAdds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 28u, NameID = 2904u)]
public sealed class D273Kraken(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [
        new(-325.5f, 279.0f), new(-321.0f, 279.0f), new(-318.5f, 280.0f), new(-317.0f, 279.0f), new(-314.0f, 279.0f), new(-312.0f, 280.5f),
        new(-305.5f, 280.5f), new(-303.5f, 279.0f), new(-297.0f, 279.0f), new(-291.5f, 285.0f), new(-291.5f, 307.0f), new(-294.5f, 308.0f),
        new(-298.0f, 312.0f), new(-298.0f, 317.0f), new(-295.5f, 320.5f), new(-293.0f, 322.0f), new(-291.0f, 322.0f), new(-291.0f, 344.0f),
        new(-299.0f, 344.0f), new(-303.0f, 341.5f), new(-306.5f, 342.0f), new(-309.5f, 344.0f), new(-327.5f, 343.5f), new(-328.0f, 341.0f),
        new(-333.0f, 337.0f), new(-338.5f, 338.0f), new(-340.0f, 335.5f), new(-345.0f, 336.0f), new(-346.0f, 337.0f), new(-350.5f, 335.5f),
        new(-350.5f, 334.0f), new(-348.0f, 334.0f), new(-345.0f, 332.5f), new(-336.0f, 332.5f), new(-331.5f, 330.0f), new(-328.5f, 327.0f),
        new(-327.0f, 320.0f), new(-328.5f, 310.5f), new(-330.5f, 307.5f), new(-336.0f, 304.0f), new(-347.0f, 303.5f), new(-349.5f, 304.0f),
        new(-352.0f, 304.0f), new(-352.5f, 302.0f), new(-351.5f, 299.5f), new(-346.5f, 299.8f), new(-342.0f, 299.6f), new(-332.5f, 299.5f),
        new(-330.5f, 299.0f), new(-327.5f, 294.5f), new(-329.0f, 286.5f), new(-328.0f, 285.5f), new(-328.5f, 283.5f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)], [new Polygon(new(-311.5f, 319.3f), 6.8f, 20)], AdjustForHitboxOutwards: true);
}
