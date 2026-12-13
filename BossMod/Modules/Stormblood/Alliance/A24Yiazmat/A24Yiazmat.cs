namespace BossMod.Stormblood.Alliance.A24Yiazmat;

class RakeTB(BossModule module) : Components.SingleTargetCast(module, (uint)AID.RakeTB);
class RakeSpread(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.RakeSpread, 5);
class StoneBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.StoneBreath, new AOEShapeCone(60f, 60f.Degrees()));
class DustStorm2(BossModule module) : Components.RaidwideCast(module, (uint)AID.DustStorm2);
class WhiteBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhiteBreath, new AOEShapeDonut(8f, 60f));
class GustFront(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GustFront, 8f);
class MagneticLysis(BossModule module) : Components.RaidwideCast(module, (uint)AID.MagneticLysis);
class Cyclone1(BossModule module) : Components.RaidwideCast(module, (uint)AID.Cyclone1);
class DeathStrike(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Icon62, (uint)AID.DeathStrike1, 5f, 5.4d);
class AncientAero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AncientAero, new AOEShapeRect(40.8f, 3f));
class Karma(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Karma, new AOEShapeCone(30, 45.Degrees()));
class UnholyDarkness(BossModule module) : Components.SimpleAOEs(module, (uint)AID.UnholyDarkness, 8);
class SolarStorm1(BossModule module) : Components.RaidwideCast(module, (uint)AID.SolarStorm1);
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.HeartOfTheDragon, (uint)OID.Archaeodemon, (uint)OID.WindAzer], 1);

class MagneticLysisPolarity(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _shape = new(30f, 90f.Degrees());
    private readonly uint[] _polarity = new uint[PartyState.MaxAllianceSize];
    private readonly HashSet<ulong> _endedFields = [];
    private Actor? _field;
    private AOEInstance[] _aoe = [];

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.MagneticLysis1 or (uint)SID.MagneticLysis2 && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < _polarity.Length)
        {
            _polarity[slot] = status.ID;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.MagneticLysis1 or (uint)SID.MagneticLysis2 && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < _polarity.Length && _polarity[slot] == status.ID)
        {
            _polarity[slot] = 0;
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.Actor1ea961 && state == 0x00040008u)
        {
            _endedFields.Add(actor.InstanceID);
            if (_field == actor)
            {
                _field = null;
            }
        }
    }

    public override void Update()
    {
        Actor? field = null;
        var actors = Module.Enemies((uint)OID.Actor1ea961);
        var count = actors.Count;
        for (var i = 0; i < count; ++i)
        {
            var a = actors[i];
            if (!a.IsDead && a.EventState != 7 && !_endedFields.Contains(a.InstanceID))
            {
                field = a;
                break;
            }
        }
        _field = field;
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_field == null || slot < 0 || slot >= _polarity.Length)
        {
            return default;
        }

        var pol = _polarity[slot];
        if (pol == 0)
        {
            return default;
        }

        var badDir = pol == (uint)SID.MagneticLysis1 ? _field.Rotation : _field.Rotation + 180f.Degrees();
        if (_aoe.Length == 0)
        {
            _aoe = new AOEInstance[1];
        }

        _aoe[0] = new(_shape, Module.Center, badDir, WorldState.FutureTime(1d));
        return _aoe;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var aoes = ActiveAOEs(slot, actor);
        if (aoes.Length > 0 && aoes[0].Check(actor.Position))
        {
            hints.Add("Move to opposite polarity!");
        }
    }
}

class CycloneTornadoes(BossModule module) : Components.Voidzone(module, 4f, GetTornadoes, 5f)
{
    private static List<Actor> GetTornadoes(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Cyclone);
        var count = enemies.Count;
        List<Actor> active = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var c = enemies[i];
            if (!c.IsDead && c.EventState != 7)
            {
                active.Add(c);
            }
        }
        return active;
    }
}

class WindAzerTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor source, Actor target)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether4 || source.OID != (uint)OID.WindAzer)
        {
            return;
        }

        if (WorldState.Actors.Find(tether.Target) is not { } target)
        {
            return;
        }

        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_tethers[i].source == source)
            {
                _tethers[i] = (source, target);
                return;
            }
        }
        _tethers.Add((source, target));
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether4)
        {
            return;
        }

        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            if (_tethers[i].source == source)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (source, target) = _tethers[i];
            if (source.IsDeadOrDestroyed || target.IsDeadOrDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (source, target) = _tethers[i];
            Arena.AddLine(source.Position, target.Position, Colors.Danger);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_tethers[i].target == actor)
            {
                hints.Add("Bait Wind Azer away from raid!", false);
                return;
            }
        }
    }
}

class ArchaeodemonTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor a, Actor b)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether1 || source.OID != (uint)OID.Archaeodemon)
        {
            return;
        }

        if (WorldState.Actors.Find(tether.Target) is not { } target || target.OID != (uint)OID.Archaeodemon)
        {
            return;
        }

        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a == source && b == target || a == target && b == source)
            {
                return;
            }
        }
        _tethers.Add((source, target));
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.Tether1)
        {
            return;
        }

        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a == source || b == source)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (a, b) = _tethers[i];
            if (a.IsDeadOrDestroyed || b.IsDeadOrDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            Arena.AddLine(a.Position, b.Position, Colors.Danger);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (a, b) = _tethers[i];
            if (a.TargetID == actor.InstanceID || b.TargetID == actor.InstanceID)
            {
                hints.Add("Separate tethered adds!");
                return;
            }
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 550, NameID = 7070, SortOrder = 4)]
public class A24Yiazmat(WorldState ws, Actor primary) : BossModule(ws, primary, new(800, -400), new ArenaBoundsCircle(30))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.HeartOfTheDragon));
        Arena.Actors(Enemies((uint)OID.Archaeodemon));
        Arena.Actors(Enemies((uint)OID.WindAzer));
    }
}
