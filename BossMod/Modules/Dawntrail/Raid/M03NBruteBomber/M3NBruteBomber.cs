namespace BossMod.Dawntrail.Raid.M03NBruteBomber;

sealed class BrutalImpact(BossModule module) : Components.RaidwideInstant(module, (uint)AID.BrutalImpactRest, 1.1d)
{
    private int _remaining;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BrutalImpactFirst)
        {
            _remaining = caster.FindStatus((uint)SID.Doped) != null ? 6 : 4;
            Activation = Module.CastFinishAt(spell);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.BrutalImpactFirst or (uint)AID.BrutalImpactRest)
        {
            ++NumCasts;
            Activation = --_remaining > 0 ? WorldState.FutureTime(Delay) : default;
        }
    }

    public override void Update()
    {
        if (Activation != default && Activation.AddSeconds(2d) < WorldState.CurrentTime)
        {
            Activation = default;
        }
    }
}

sealed class KnuckleSandwich(BossModule module) : Components.CastSharedTankbuster(module, (uint)AID.KnuckleSandwich, 6f);
sealed class BrutalLariat(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.BrutalLariat1, (uint)AID.BrutalLariat2], new AOEShapeRect(50f, 17f));

sealed class MurderousMist(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MurderousMist, new AOEShapeCone(40f, 135f.Degrees()));
sealed class BrutalBurn(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.BrutalBurn, 6f, 8, 8);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "The Combat Reborn Team (Malediktus, LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 989, NameID = 13356)]
public sealed class M03NBruteBomber(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsSquare(15f));
