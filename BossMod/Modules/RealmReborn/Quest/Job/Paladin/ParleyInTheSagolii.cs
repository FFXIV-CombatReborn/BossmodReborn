namespace BossMod.RealmReborn.Quest.Job.ParleyInTheSagolii;

public enum OID : uint
{
    Boss = 0x67F,
    SultanswornElite = 0x680,
    SultanswornSquire = 0x681
}

public enum AID : uint
{
    AutoAttack = 870, // attack, single-target

    Inspirit = 1056, // FranzTheFair->self, 3.7s cast, buffs himself (Skill Speed Up 293, Spell Speed Up 294)
    SpiritsWithout = 1098, // 3.5y line, 3y wide
    Bloodstain = 1099 // 5y circle
}

sealed class Inspirit(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Inspirit);
sealed class SpiritsWithout(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpiritsWithout, new AOEShapeRect(3.5f, 1.5f));
sealed class Bloodstain(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Bloodstain, 5f);

sealed class ParleyInTheSagoliiStates : StateMachineBuilder
{
    public ParleyInTheSagoliiStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Inspirit>()
            .ActivateOnEnter<SpiritsWithout>()
            .ActivateOnEnter<Bloodstain>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 66595, NameID = 1421)]
public sealed class ParleyInTheSagolii(WorldState ws, Actor primary) : SimpleBossModule(ws, primary)
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.SultanswornElite));
        Arena.Actors(Enemies((uint)OID.SultanswornSquire));
    }
}
