namespace BossMod.Stormblood.Savage.O5SPhantomTrain;

public enum OID : uint
{
    Boss = 0x2141, // R15.750, x1
    WrothGhost = 0x21AB, // R1.800, x0 (spawn during fight)
    MelancholyGhost = 0x2160, // R2.500, x0 (spawn during fight)
    Helper = 0x18D6 // R0.500, x33
}

public enum AID : uint
{
    AutoAttack = 10402, // Boss->player, no cast, single-target

    HeadOnVisual = 10404, // Boss->self, 7.0s cast, single-target
    HeadOn = 10423, // Helper->location, 7.8s cast, range 50 circle, proximity
    DiabolicWhistle = 10405, // Boss->self, 1.5s cast, single-target
    AllInTheMind = 10413, // MelancholyGhost->self, 2.5s cast, range 25 width 40 rect
    DoomStrike = 10417, // Boss->player, 3.5s cast, single-target, tankbuster
    SaintlyBeam = 10420, // Helper->self, no cast, range 6 circle
    SaintlyBeamVisual = 10431, // Boss->self, no cast, single-target
    Encumber = 10422 // WrothGhost->self, 4.0s cast, range 8 width 10 rect
}

public enum IconID : uint
{
    SaintlyBeam = 1 // player->self
}

sealed class HeadOn(BossModule module) : Components.ProximityAOEs(module, (uint)AID.HeadOn, 30f);
sealed class DoomStrike(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DoomStrike);
sealed class Encumber(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Encumber, new AOEShapeRect(8f, 5f));
sealed class AllInTheMind(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AllInTheMind, new AOEShapeRect(25f, 20f));

sealed class SaintlyBeam(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.SaintlyBeam, (uint)AID.SaintlyBeam, 6f, 11.2d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == SpreadAction && Spreads.Count != 0)
        {
            ++NumFinishedSpreads;
            Spreads.RemoveAt(0);
        }
    }
}

sealed class O5SPhantomTrainStates : StateMachineBuilder
{
    public O5SPhantomTrainStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<HeadOn>()
            .ActivateOnEnter<DoomStrike>()
            .ActivateOnEnter<Encumber>()
            .ActivateOnEnter<AllInTheMind>()
            .ActivateOnEnter<SaintlyBeam>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 292u, NameID = 7127u)]
public sealed class O5SPhantomTrain(WorldState ws, Actor primary) : BossModule(ws, primary, new(default, 4f), new ArenaBoundsRect(10f, 20f));
