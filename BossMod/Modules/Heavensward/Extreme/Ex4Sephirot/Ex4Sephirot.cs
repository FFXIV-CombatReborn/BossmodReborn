namespace BossMod.Heavensward.Extreme.Ex4Sephirot;

sealed class P1TripleTrial(BossModule module) : Components.Cleave(module, (uint)AID.TripleTrial, new AOEShapeCone(18.5f, 30f.Degrees()));
sealed class P1Ein(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ein, new AOEShapeRect(50f, 22.5f));
sealed class P2GenesisCochma(BossModule module) : Components.CastCounter(module, (uint)AID.GenesisCochma);
sealed class P2GenesisBinah(BossModule module) : Components.CastCounter(module, (uint)AID.GenesisBinah);
sealed class P3EinSofOhr(BossModule module) : Components.CastCounter(module, (uint)AID.EinSofOhrAOE);
sealed class P3Yesod(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Yesod, 4f);
sealed class P3PillarOfMercyAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PillarOfMercyAOE, 5f);
sealed class P3PillarOfMercyKnockback(BossModule module) : CircleArenaKnockback(module, (uint)AID.PillarOfMercyAOE, 17f);
sealed class P3Malkuth(BossModule module) : CircleArenaKnockback(module, (uint)AID.Malkuth, 25f);

abstract class CircleArenaKnockback(BossModule module, uint aid, float distance) : Components.SimpleKnockbacks(module, aid, distance)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }
        ref readonly var c = ref Casters.Ref(0);
        if (IsImmune(slot, c.Activation))
        {
            return;
        }
        hints.AddForbiddenZone(new SDKnockbackInCircleAwayFromOrigin(Arena.Center, c.Origin, c.Distance, 18.5f), c.Activation);
    }
}
sealed class P3Ascension(BossModule module) : Components.CastCounter(module, (uint)AID.Ascension);
sealed class P3PillarOfSeverity(BossModule module) : Components.CastCounter(module, (uint)AID.PillarOfSeverityAOE);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, PrimaryActorOID = (uint)OID.BossP1, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 135, NameID = 4776)]
public sealed class Ex4Sephirot(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f))
{
    public Actor? BossP1() => PrimaryActor.IsDestroyed ? null : PrimaryActor;

    private Actor? _bossP3;
    public Actor? BossP3() => _bossP3;

    protected override void UpdateModule()
    {
        _bossP3 ??= GetActor((uint)OID.BossP3);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        if (StateMachine.ActivePhaseIndex <= 0)
        {
            Arena.Actor(PrimaryActor);
        }
        else if (StateMachine.ActivePhaseIndex == 2)
        {
            Arena.Actor(_bossP3);
        }
    }
}
