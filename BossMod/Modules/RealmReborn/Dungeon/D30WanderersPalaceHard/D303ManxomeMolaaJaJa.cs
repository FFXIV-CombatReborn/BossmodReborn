namespace BossMod.RealmReborn.Dungeon.D30WanderersPalaceHard.D303ManxomeMolaaJaJa;

public enum OID : uint
{
    Boss = 0xDCE, // R=2.160
    SacredStandard = 0xDCF, // R=1.400
    SacredIdol = 0xDD0, // R=1.000
    SilverscalesZenist = 0xDD1, // R=1.000
    Helper = 0xE78 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    RushingSlash = 3226, // Boss->player, no cast, single-target
    VorpalWheel = 3227, // Boss->player, no cast, single-target
    RotGas = 3228, // Boss->self, 2.5s cast, range 6 circle
    TyrannicBlare = 3229, // Boss->self, 3.5s cast, range 40+R 120.000-degree cone
    SoulDouse = 3230, // Boss->self, 3.0s cast, gaze, Doom
    Groundburst = 3233, // SilverscalesZenist->location, no cast, range 3 circle
    RotGasPlayer = 3440 // Helper->self, no cast, range 6 circle
}

public enum SID : uint
{
    Doom = 210, // Boss->player, extra=0x0
    RottingLungs = 622 // Boss->player, extra=0x0
}

sealed class RotGas(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RotGas, 6f);
sealed class TyrannicBlare(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TyrannicBlare, new AOEShapeCone(42.2f, 60f.Degrees()));
sealed class SoulDouse(BossModule module) : Components.CastHint(module, (uint)AID.SoulDouse, "Applies doom");
sealed class RottingLungs(BossModule module) : Components.GenericStackSpread(module)
{
    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.RottingLungs)
        {
            Spreads.Add(new(actor, 6f, status.ExpireAt));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.RottingLungs)
        {
            for (var i = Spreads.Count - 1; i >= 0; --i)
            {
                if (Spreads[i].Target == actor)
                {
                    Spreads.RemoveAt(i);
                }
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spreads.Count != 0 && Spreads.Ref(0).Activation < WorldState.FutureTime(5d))
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

sealed class MolaaAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.SacredIdol, (uint)OID.SacredStandard, (uint)OID.SilverscalesZenist], 1)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.SacredIdol => 3,
                (uint)OID.SacredStandard => 2,
                (uint)OID.SilverscalesZenist => 1,
                _ => e.Priority
            };
        }
    }
}

sealed class D303ManxomeMolaaJaJaStates : StateMachineBuilder
{
    public D303ManxomeMolaaJaJaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<RotGas>()
            .ActivateOnEnter<TyrannicBlare>()
            .ActivateOnEnter<SoulDouse>()
            .ActivateOnEnter<RottingLungs>()
            .ActivateOnEnter<MolaaAdds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 30, NameID = 3095)]
public sealed class D303ManxomeMolaaJaJa(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(64f, -465f), new(82f, -465f), new(92f, -460f), new(98.5f, -453.5f), new(104f, -439f), new(103.5f, -427.5f), new(98.5f, -417f), new(93f, -412f), new(53f, -412f), new(47.5f, -417f), new(41.5f, -435f), new(47.5f, -453.5f), new(54f, -460f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);
}
