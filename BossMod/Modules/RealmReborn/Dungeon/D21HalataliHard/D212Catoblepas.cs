namespace BossMod.RealmReborn.Dungeon.D21HalataliHard.D212Catoblepas;

public enum OID : uint
{
    Boss = 0xAC9, // R=4.600
    Eye = 0xACA,
    EyePart = 0xACF,
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    DemonEye = 2099, // Boss->self, 8.0s cast, gaze: petrifies (status 435) unless the player has Gloam
    BullCharge = 2101, // Boss->self, no cast, range 4+R width 3 rect
    ColdStare = 2102, // Boss->self, 2.5s cast, range 40+R 90.000-degree cone
    JettaturaVisual = 2103, // Boss->self, 2.0s cast, single-target
    Jettatura = 2104, // Helper->location, 4.0s cast, range 8 circle
    BestialRoar = 2105 // Boss->self, no cast, range 50+R circle
}

public enum SID : uint
{
    Gloam = 476 // none->player, extra=0x0
}

sealed class DemonEye(BossModule module) : Components.RaidwideCast(module, (uint)AID.DemonEye, "Interact with Shadowy Orb for Gloam")
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Module.PrimaryActor.CastInfo?.IsSpell(AID.DemonEye) == true && actor.FindStatus((uint)SID.Gloam) == null)
        {
            hints.Add("Interact with Shadowy Orb for Gloam!");
        }
    }
}

sealed class ColdStare(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ColdStare, new AOEShapeCone(44.6f, 60f.Degrees()));
sealed class Jettatura(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Jettatura, 8f);
sealed class BestialRoar(BossModule module) : Components.RaidwideInstant(module, (uint)AID.BestialRoar, 4.1d)
{
    private bool PartAlive()
    {
        var parts = Module.Enemies((uint)OID.EyePart);
        for (var i = 0; i < parts.Count; ++i)
        {
            var p = parts[i];
            if (!p.IsDead && p.IsTargetable)
            {
                return true;
            }
        }
        return false;
    }

    public override void Update()
    {
        if (Activation != default && !PartAlive())
        {
            Activation = default;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        var id = spell.Action.ID;
        if (id == (uint)AID.JettaturaVisual && PartAlive())
        {
            Activation = WorldState.FutureTime(Delay);
        }
        else if (id == WatchedAction)
        {
            ++NumCasts;
            Activation = PartAlive() ? WorldState.FutureTime(8.1d) : default;
        }
    }
}

sealed class D212CatoblepasStates : StateMachineBuilder
{
    public D212CatoblepasStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DemonEye>()
            .ActivateOnEnter<ColdStare>()
            .ActivateOnEnter<Jettatura>()
            .ActivateOnEnter<BestialRoar>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 21, NameID = 2598)]
public sealed class D212Catoblepas(WorldState ws, Actor primary) : BossModule(ws, primary, new(149f, 225f), new ArenaBoundsCircle(24f));
