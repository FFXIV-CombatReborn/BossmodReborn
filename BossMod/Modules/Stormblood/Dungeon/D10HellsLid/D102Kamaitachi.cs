namespace BossMod.Stormblood.Dungeon.D10HellsLid.D102Kamaitachi;

public enum OID : uint
{
    Boss = 0x20BD,
    TsumujiKaze = 0x20BE,
    Northerly = 0x20F1,
    Gale = 0x20F2,
    Helper = 0x18D6
}

public enum AID : uint
{
    AutoAttack = 870,
    WhippingWhittret = 10182,
    ThePatientBlade = 10183,
    CirclingWinds = 10184,
    RollingWinds = 10185,
    WhisperInTheWind = 10186,
    ReapersGale = 10187,
    LateHarvest = 10188,
    Windage = 10189,
    TheStormsGrip = 10190,
    ReapersGaleVisual = 10599,
    Tornado = 9342
}

public enum TetherID : uint
{
    LateHarvest = 72
}

sealed class ThePatientBlade(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThePatientBlade, new AOEShapeCone(44.2f, 90f.Degrees()));
sealed class CirclingWinds(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CirclingWinds, new AOEShapeDonut(10f, 20f));
sealed class RollingWinds(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RollingWinds, new AOEShapeRect(84.2f, 5f));
sealed class ReapersGale(BossModule module) : Components.RaidwideCast(module, (uint)AID.ReapersGale);
sealed class ReapersGaleProximity(BossModule module) : Components.ProximityAOEs(module, (uint)AID.ReapersGaleVisual, 20f);
sealed class Tornado(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Tornado, 6f);

sealed class Windage(BossModule module) : Components.Voidzone(module, 4f, AliveSources)
{
    private static List<Actor> AliveSources(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Northerly);
        var count = enemies.Count;
        var res = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (!e.IsDeadOrDestroyed)
                res.Add(e);
        }
        return res;
    }
}

sealed class TheStormsGrip(BossModule module) : Components.Voidzone(module, 2f, AliveSources)
{
    private static List<Actor> AliveSources(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Gale);
        var count = enemies.Count;
        var res = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (!e.IsDeadOrDestroyed)
                res.Add(e);
        }
        return res;
    }
}

sealed class LateHarvest(BossModule module) : Components.GenericAOEs(module, (uint)AID.LateHarvest)
{
    private struct Dash
    {
        public ulong SourceID;
        public Actor Source;
        public Actor Target;
        public WPos SrcPos;
        public WPos DstPos;
        public bool Tethered;
        public DateTime Activation;
    }

    private readonly List<Dash> _dashes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _dashes.Count;
        if (count == 0)
            return [];
        var aoes = new AOEInstance[count];
        var outCount = 0;
        for (var i = 0; i < count; ++i)
        {
            var d = _dashes[i];
            var start = d.Tethered ? d.Source.Position : d.SrcPos;
            var end = d.Tethered ? d.Target.Position : d.DstPos;
            var diff = end - start;
            var len = diff.Length();
            if (len > 0.1f)
                aoes[outCount++] = new(new AOEShapeRect(len, 5f), start, Angle.FromDirection(diff), d.Activation);
        }
        return aoes.AsSpan(0, outCount);
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.LateHarvest && WorldState.Actors.Find(tether.Target) is { } target)
        {
            _dashes.Add(new()
            {
                SourceID = source.InstanceID,
                Source = source,
                Target = target,
                SrcPos = source.Position,
                DstPos = target.Position,
                Tethered = true,
                Activation = WorldState.FutureTime(6.1d)
            });
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.LateHarvest)
            return;
        for (var i = 0; i < _dashes.Count; ++i)
        {
            var d = _dashes[i];
            if (d.SourceID == source.InstanceID && d.Tethered)
            {
                d.SrcPos = d.Source.Position;
                d.DstPos = d.Target.Position;
                d.Tethered = false;
                d.Activation = WorldState.FutureTime(1.1d);
                _dashes[i] = d;
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.LateHarvest || _dashes.Count == 0)
            return;
        var bestIdx = -1;
        var bestDist = float.MaxValue;
        for (var i = 0; i < _dashes.Count; ++i)
        {
            var d = _dashes[i];
            var s = d.Tethered ? d.Source.Position : d.SrcPos;
            var e = d.Tethered ? d.Target.Position : d.DstPos;
            var dist = (s - caster.Position).LengthSq() + (e - spell.TargetXZ).LengthSq();
            if (dist < bestDist)
            {
                bestDist = dist;
                bestIdx = i;
            }
        }
        if (bestIdx >= 0)
            _dashes.RemoveAt(bestIdx);
    }

    public override void Update()
    {
        for (var i = _dashes.Count - 1; i >= 0; --i)
        {
            if (WorldState.CurrentTime > _dashes[i].Activation.AddSeconds(4d))
                _dashes.RemoveAt(i);
        }
    }
}

sealed class D102KamaitachiStates : StateMachineBuilder
{
    public D102KamaitachiStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<ThePatientBlade>()
            .ActivateOnEnter<CirclingWinds>()
            .ActivateOnEnter<RollingWinds>()
            .ActivateOnEnter<ReapersGale>()
            .ActivateOnEnter<ReapersGaleProximity>()
            .ActivateOnEnter<Tornado>()
            .ActivateOnEnter<Windage>()
            .ActivateOnEnter<TheStormsGrip>()
            .ActivateOnEnter<LateHarvest>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 284, NameID = 6995)]
public sealed class D102Kamaitachi(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaBounds.Center, ArenaBounds)
{
    public static readonly ArenaBoundsCustom ArenaBounds = new(
        [new Polygon(new(59f, -120f), 19.5f, 64)],
        [new Rectangle(new(59f, -139.13f), 10f, 1f), new Rectangle(new(59f, -101.07f), 10f, 1f)]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.TsumujiKaze));
    }
}
