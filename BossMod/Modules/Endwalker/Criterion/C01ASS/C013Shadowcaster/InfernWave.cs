namespace BossMod.Endwalker.VariantCriterion.C01ASS.C013Shadowcaster;

abstract class InfernWave(BossModule module, bool savage, bool showHints, int maxActive) : Components.CastCounter(module, savage ? (uint)AID.SInfernWaveAOE : (uint)AID.NInfernWaveAOE)
{
    private class Beacon(Actor source, DateTime activation)
    {
        public Actor Source = source;
        public DateTime Activation = activation;
        public List<(Actor target, Angle dir)> Targets = [];
    }

    public bool ShowHints = showHints;
    private readonly bool _savage = savage;
    private readonly int _maxActive = maxActive;
    private readonly List<Beacon> _beacons = [];

    private static readonly AOEShapeCone _shape = new(60f, 45f.Degrees());

    public override void Update()
    {
        // create entries for newly activated beacons
        foreach (var s in Module.Enemies(_savage ? (uint)OID.SBeacon : (uint)OID.NBeacon))
        {
            if (s.ModelState.AnimState1 != 1)
            {
                continue;
            }

            var known = false;
            for (var i = 0; i < _beacons.Count; ++i)
            {
                if (_beacons[i].Source == s)
                {
                    known = true;
                    break;
                }
            }
            if (known)
            {
                continue;
            }

            _beacons.Add(new(s, WorldState.FutureTime(17.1d)));
        }

        // update beacon targets
        if (ShowHints)
        {
            foreach (var b in ActiveBeacons())
            {
                b.Targets.Clear();
                Raid.WithoutSlot(false, true, true).SortedByRange(b.Source.Position, _sorted);
                for (var i = 0; i < _sorted.Count && i < 2; ++i)
                {
                    var t = _sorted[i];
                    b.Targets.Add((t, Angle.FromDirection(t.Position - b.Source.Position)));
                }
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!ShowHints)
        {
            return;
        }

        bool clipping = false, clipped = false;
        var numBaits = 0;
        foreach (var b in ActiveBeacons())
        {
            foreach (var t in b.Targets)
            {
                if (t.target == actor)
                {
                    ++numBaits;
                    clipping |= Raid.WithoutSlot(false, true, true).AnyInShape(_shape, b.Source.Position, t.dir, actor);
                }
                else
                {
                    clipped |= _shape.Check(actor.Position, b.Source.Position, t.dir);
                }
            }
        }

        if (numBaits > 1)
        {
            hints.Add("Baiting mulitple cones!");
        }

        if (clipping)
        {
            hints.Add("GTFO from raid!");
        }

        if (clipped)
        {
            hints.Add("GTFO from other bait!");
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (!ShowHints)
        {
            return;
        }

        foreach (var b in ActiveBeacons())
        {
            foreach (var t in b.Targets)
            {
                _shape.Draw(Arena, b.Source.Position, t.dir);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var b in ActiveBeacons())
        {
            Arena.Actor(b.Source, Colors.Object, true);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            var beacon = _beacons.Find(b => b.Source.Position.AlmostEqual(caster.Position, 1f));
            beacon?.Activation = default;
        }
    }

    private readonly List<Actor> _sorted = [];
    private readonly List<Beacon> _active = [];

    private List<Beacon> ActiveBeacons()
    {
        _active.Clear();
        for (var i = 0; i < _beacons.Count && _active.Count < _maxActive; ++i)
        {
            if (_beacons[i].Activation != default)
            {
                _active.Add(_beacons[i]);
            }
        }
        return _active;
    }
}

sealed class NInfernWave1(BossModule module) : InfernWave(module, false, false, 2);
sealed class SInfernWave1(BossModule module) : InfernWave(module, true, false, 2);
sealed class NInfernWave2(BossModule module) : InfernWave(module, false, true, 1);
sealed class SInfernWave2(BossModule module) : InfernWave(module, true, true, 1);
