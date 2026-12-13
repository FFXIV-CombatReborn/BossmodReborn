namespace BossMod.RealmReborn.Dungeon.D25StoneVigilHard.D253Giruveganaus;

public enum OID : uint
{
    Boss = 0xBBF, // R=3.400
    Giruveganaus = 0xBC0, // R=3.400
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    RipperClaw = 2310, // Boss->self, 2.2s cast, range 5+R ?-degree cone
    Fireball = 2311, // Boss/Clone->location, 3.2s cast, range 6 circle
    HeatBreath = 2312, // Boss/Clone->self, no cast, range 8+R ~90-degree cone, only once the clone is up
    TailSmash = 2313, // Boss/Giruveganaus->self, 3.0s cast, range 12+R ?-degree cone
    WildCharge = 2314, // Boss/Clone->Actor1B2, 3.5s cast, width 8 rect charge
    Bloodboil = 2315, // Boss/Clone->self, 3.0s cast, single-target, Damage Up (61) for ~15s
    BoneShaker = 2316 // Boss->self, no cast, single-target, as the clone appears
}

sealed class RipperClaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RipperClaw, new AOEShapeCone(8.4f, 45f.Degrees()));
sealed class Fireball(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fireball, 6f);
sealed class HeatBreath(BossModule module) : Components.Cleave(module, (uint)AID.HeatBreath, new AOEShapeCone(11.4f, 45f.Degrees()), [(uint)OID.Boss, (uint)OID.Giruveganaus]);
sealed class TailSmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailSmash, new AOEShapeCone(15.4f, 45f.Degrees()));
sealed class WildCharge(BossModule module) : Components.ChargeAOEs(module, (uint)AID.WildCharge, 4f);
sealed class Bloodboil(BossModule module) : Components.CastHint(module, (uint)AID.Bloodboil, "Boss gains damage up", true);

sealed class D253GiruveganausStates : StateMachineBuilder
{
    public D253GiruveganausStates(BossModule module) : base(module)
    {
        SimplePhase(default, id => SimpleState(id, 10000f, "Enrage")
            .ActivateOnEnter<RipperClaw>()
            .ActivateOnEnter<Fireball>()
            .ActivateOnEnter<HeatBreath>()
            .ActivateOnEnter<TailSmash>()
            .ActivateOnEnter<WildCharge>()
            .ActivateOnEnter<Bloodboil>(), "Single phase")
            .Raw.Update = () =>
            {
                if (!module.PrimaryActor.IsDeadOrDestroyed)
                {
                    return false;
                }

                var second = module.Enemies((uint)OID.Giruveganaus);
                var count = second.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (!second[i].IsDeadOrDestroyed)
                    {
                        return false;
                    }
                }

                return true;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 25, NameID = 2774)]
public sealed class D253Giruveganaus(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-144f, -79f), new(-112f, -79f), new(-105f, -72f), new(-105f, -39.5f), new(-112f, -32.5f), new(-144f, -32.5f), new(-151f, -40f), new(-151f, -72f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Giruveganaus));
    }
}
