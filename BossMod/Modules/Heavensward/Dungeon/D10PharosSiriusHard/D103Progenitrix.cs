namespace BossMod.Heavensward.Dungeon.D10PharosSiriusHard.D103Progenitrix;

public enum OID : uint
{
    Boss = 0x1447, // R=3.750
    Progenitor = 0x1448, // R=3.750
    LargeBombIncubator = 0x1449, // R=2.000
    GreyBomb1 = 0x144A, // R=0.600
    GreyBomb2 = 0x14C9, // R=0.900
    LavaBomb = 0x144C, // R=0.900
    RemedyBomb = 0x144B // R=0.900
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/LavaBomb/Progenitor->player, no cast, single-target

    ScaldingScolding = 5322, // Boss/Progenitor->self, no cast, range 8+R ?-degree cone
    Sap = 5323, // Boss/Progenitor->location, 5.0s cast, range 8 circle
    BombshellDrop = 5324, // Boss->self, 3.0s cast, single-target
    BigBurstGrey = 5326, // GreyBomb2->self, 10.0s cast, range 50 circle
    BigBurstLava = 5327, // LavaBomb->self, 4.0s cast, range 6+R circle
    BigBurstLongVisual = 5328, // Boss->self, 15.0s cast, single-target
    BigBurstLong = 5371, // Boss->self, no cast, range 50 circle
    BigBurst = 5331, // Progenitor->self, 5.0s cast, range 50 circle
    BigBurstRemedy = 5474, // RemedyBomb->self, no cast, range 50 circle
    BlueFlame = 5329, // Progenitor->self, 3.0s cast, range 50 circle
    ScorchedEarth = 5399, // LargeBombIncubator->self, no cast, range 50 circle
    Incubation = 5321, // LargeBombIncubator->self, no cast, single-target
    SelfDestruct = 5330 // RemedyBomb->self, no cast, range 2+R circle
}

public enum SID : uint
{
    FireResistanceDown = 621 // Fire resistance is reduced.
}

public enum TetherID : uint
{
    RemedyBomb = 46 // RemedyBomb->GreyBomb2
}

sealed class ScaldingScolding(BossModule module) : Components.Cleave(module, (uint)AID.ScaldingScolding, new AOEShapeCone(11.75f, 60f.Degrees()), [(uint)OID.Boss, (uint)OID.Progenitor]);
sealed class Sap(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Sap, 8f);
sealed class BigBurst(BossModule module) : Components.RaidwideCast(module, (uint)AID.BigBurst);
sealed class BigBurstLava(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BigBurstLava, 6.9f);
sealed class BigBurstGrey(BossModule module) : Components.RaidwideCast(module, (uint)AID.BigBurstGrey);
sealed class BlueFlame(BossModule module) : Components.RaidwideCast(module, (uint)AID.BlueFlame);
sealed class LavaBomb(BossModule module) : Components.Adds(module, (uint)OID.LavaBomb, 1);

sealed class RemedyBomb(BossModule module) : Components.Adds(module, (uint)OID.RemedyBomb, 2)
{
    private readonly List<(Actor Source, Actor Target)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.RemedyBomb && WorldState.Actors.Find(tether.Target) is Actor target)
        {
            _tethers.Add((source, target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.RemedyBomb)
        {
            for (var i = _tethers.Count - 1; i >= 0; --i)
            {
                if (_tethers[i].Source == source)
                {
                    _tethers.RemoveAt(i);
                }
            }
        }
    }

    public override void OnActorDeath(Actor actor)
    {
        RemoveActor(actor);
    }

    public override void OnActorDestroyed(Actor actor)
    {
        RemoveActor(actor);
    }

    private void RemoveActor(Actor actor)
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            if (_tethers[i].Source == actor || _tethers[i].Target == actor)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_tethers.Count != 0)
        {
            hints.Add("Knock Remedy Bombs away from Grey Bombs!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var t = _tethers[i];
            if (!t.Source.IsDeadOrDestroyed && !t.Target.IsDeadOrDestroyed)
            {
                Arena.AddLine(t.Source.Position, t.Target.Position, Colors.Danger);
            }
        }
    }
}

sealed class GreyBombs(BossModule module) : Components.AddsMulti(module, [(uint)OID.GreyBomb1, (uint)OID.GreyBomb2], 3)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActors.Count != 0)
        {
            hints.Add("Kill the Grey Bombs first!");
        }
    }
}

sealed class D103ProgenitrixStates : StateMachineBuilder
{
    public D103ProgenitrixStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ScaldingScolding>()
            .ActivateOnEnter<Sap>()
            .ActivateOnEnter<BigBurst>()
            .ActivateOnEnter<BigBurstLava>()
            .ActivateOnEnter<BigBurstGrey>()
            .ActivateOnEnter<BlueFlame>()
            .ActivateOnEnter<LavaBomb>()
            .ActivateOnEnter<RemedyBomb>()
            .ActivateOnEnter<GreyBombs>()
            .Raw.Update = () =>
            {
                var progenitor = module.Enemies((uint)OID.Progenitor);
                var count = progenitor.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (progenitor[i].IsDead)
                    {
                        return true;
                    }
                }
                return false;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 40, NameID = 4575)]
public sealed class D103Progenitrix(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-95.4f, -272.3f), new(-89.8f, -272.2f), new(-88f, -272.7f), new(-84.7f, -274.4f), new(-81.7f, -276.7f), new(-79.3f, -279.5f),
        new(-77.4f, -282.6f), new(-76.1f, -286f), new(-75.4f, -291.3f), new(-76.7f, -298f), new(-78f, -301.1f), new(-81f, -305.1f), new(-83.4f, -307.2f), new(-87.6f, -309.7f),
        new(-90.7f, -310.7f), new(-95.4f, -311.3f), new(-100.1f, -310.7f), new(-103.2f, -309.7f), new(-107.4f, -307.3f), new(-109.8f, -305.1f), new(-112.8f, -301.1f), new(-114.2f, -298f),
        new(-115.4f, -291.2f), new(-114.7f, -286f), new(-113.4f, -282.6f), new(-111.5f, -279.5f), new(-109.1f, -276.7f), new(-106.1f, -274.4f), new(-102.8f, -272.7f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Progenitor));
    }
}
