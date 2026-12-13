namespace BossMod.Heavensward.Raid.A6NBlaster;

public enum OID : uint
{
    Boss = 0x15CB, // R2.250, x1
    Helper = 0x15D3, // R0.500, x16, mixed types
    Actor1e8536 = 0x1E8536, // R2.000, x1, EventObj type
    Actor1e8f2f = 0x1E8F2F, // R0.500, x2 (spawn during fight), EventObj type
    Actor1e8fb8 = 0x1E8FB8, // R2.000, x4 (spawn during fight), EventObj type
    Actor1e9fcd = 0x1E9FCD, // R2.000, x1, EventObj type
    SteamBomb = 0x15CD, // R1.000, x0 (spawn during fight)
    BlasterMirage = 0x15CC, // R2.250, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 5897, // Boss->player, no cast, single-target
    BruteForce = 5898, // Boss->player, no cast, single-target
    MindBlast = 5899, // Boss->self, no cast, range 80+R circle
    BallisticMissile = 5620, // Boss->self, no cast, single-target
    Minefield = 5901, // Helper->location, 3.0s cast, range 5 circle
    Mirage = 5906, // BlasterMirage->location, no cast, range 5 circle
    Supercharge = 5907, // BlasterMirage->self, 5.0s cast, range 70+R width 5 rect
    Mine = 5902, // SteamBomb->self, no cast, range 12 circle
}

public enum IconID : uint
{
    Mirage = 8, // player->self
}

sealed class Minefield(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Minefield, 5f);
sealed class Supercharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Supercharge, new AOEShapeRect(72.3f, 2.5f));

sealed class SteamBomb(BossModule module) : Components.Voidzone(module, 5f, GetBombs)
{
    private static List<Actor> GetBombs(BossModule module)
    {
        var bombs = module.Enemies((uint)OID.SteamBomb);
        var count = bombs.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (!bombs[i].IsDeadOrDestroyed)
            {
                res.Add(bombs[i]);
            }
        }

        return res;
    }
}

sealed class Mirage(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Mirage, (uint)AID.Mirage, 5f, 5.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Mirage)
        {
            Spreads.Clear();
        }
    }
}

sealed class A6NBlasterStates : StateMachineBuilder
{
    public A6NBlasterStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Minefield>()
            .ActivateOnEnter<Supercharge>()
            .ActivateOnEnter<SteamBomb>()
            .ActivateOnEnter<Mirage>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 137, NameID = 4699, SortOrder = 6)]
public sealed class A6NBlaster(WorldState ws, Actor primary) : BossModule(ws, primary, new(0f, -120f), new ArenaBoundsCircle(19.5f));
