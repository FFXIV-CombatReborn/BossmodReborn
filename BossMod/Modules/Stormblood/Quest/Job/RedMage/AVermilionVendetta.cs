namespace BossMod.Stormblood.Quest.Job.RedMage.AVermilionVendetta;

public enum OID : uint
{
    ShadowSprite = 0x1AE6,
    Xrhun = 0x1ADF,
    Boss = 0x1AE1, // R3.800
}

public enum AID : uint
{
    ScreamOfTheDead = 7981, // Boss->player/DeepRedXrhunTia, 4.7s cast, range 8 circle stack
    EntropicFlame = 9134, // Boss->self, 2.7s cast, range 50 width 8 rect
}

class ScreamOfTheDead(BossModule module) : StackWithAlly(module, (uint)AID.ScreamOfTheDead, (uint)OID.Xrhun, 8f);
class EntropicFlame(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EntropicFlame, new AOEShapeRect(50, 4));

class FearGortaStates : StateMachineBuilder
{
    public FearGortaStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ScreamOfTheDead>()
            .ActivateOnEnter<EntropicFlame>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Kagekazu (ported from upstream)", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 68116, NameID = 6672)]
public class FearGorta(WorldState ws, Actor primary) : BossModule(ws, primary, new(-312, 670), new ArenaBoundsCircle(20))
{
    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
        => hints.PrioritizeTargetsByOID((uint)OID.ShadowSprite, 1);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var enemy in WorldState.Actors)
        {
            if (!enemy.IsAlly && enemy.IsTargetable)
            {
                Arena.Actor(enemy);
            }
        }
    }
}
