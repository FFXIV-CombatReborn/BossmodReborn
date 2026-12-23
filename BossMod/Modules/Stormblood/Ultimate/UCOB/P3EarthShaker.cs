namespace BossMod.Stormblood.Ultimate.UCOB;

// earthshaker cones are baited from bahamut on four icon targets; a second set of icons may arrive before the first set resolves
abstract class P3EarthShaker(UCOB module) : Components.GenericBaitAway(module, (uint)AID.EarthShakerAOE)
{
    protected List<Bait> FutureBaits = [];
    private readonly UCOB _module = module;

    private static readonly AOEShapeCone _shape = new(60f, 45f.Degrees());

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Earthshaker && _module.BahamutPrime() is { } source)
        {
            var list = CurrentBaits.Count < 4 ? CurrentBaits : FutureBaits;
            list.Add(new(source, actor, _shape, WorldState.FutureTime(5.1d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.EarthShaker)
        {
            CurrentBaits.Clear();
            Utils.Swap(ref CurrentBaits, ref FutureBaits);
        }
    }

    protected void AddDamage(AIHints hints)
    {
        BitMask damage = default;
        var baits = CollectionsMarshal.AsSpan(CurrentBaits);
        for (var i = 0; i < baits.Length; ++i)
        {
            var s = Raid.FindSlot(baits[i].Target.InstanceID);
            if (s >= 0)
            {
                damage.Set(s);
            }
        }
        if (damage.Any())
        {
            hints.AddPredictedDamage(damage, baits[0].Activation);
        }
    }

    protected int BaitIndex(Actor actor)
    {
        var baits = CollectionsMarshal.AsSpan(CurrentBaits);
        for (var i = 0; i < baits.Length; ++i)
        {
            if (baits[i].Target == actor)
            {
                return i;
            }
        }
        return -1;
    }
}

// quickmarch trio: healers bait to the sides of relative north, other baiters south-west, everyone else hides north-east
sealed class P3QuickmarchEarthShaker : P3EarthShaker
{
    private P3QuickmarchTrio? _trio;

    public P3QuickmarchEarthShaker(UCOB module) : base(module)
    {
        EnableHints = false; // standard strats have tanks get hit by earthshakers, so hints window will get spammy
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (CurrentBaits.Count == 0)
        {
            return;
        }

        _trio ??= Module.FindComponent<P3QuickmarchTrio>();
        if (_trio == null)
        {
            return;
        }

        var dirNorth = (_trio.RelativeNorth - Arena.Center).ToAngle();
        var baits = CollectionsMarshal.AsSpan(CurrentBaits);
        var baitIndex = BaitIndex(actor);
        var center = Arena.Center;
        if (baitIndex >= 0)
        {
            var safeDir = assignment switch
            {
                PartyRolesConfig.Assignment.H1 => dirNorth + 45f.Degrees(),
                PartyRolesConfig.Assignment.H2 => dirNorth - 45f.Degrees(),
                _ => dirNorth - 135f.Degrees()
            };

            var act = baits[baitIndex].Activation;
            hints.AddForbiddenZone(new SDInvertedRect(center, safeDir, 60f, default, 1f), act);
            hints.AddForbiddenZone(new SDCircle(center, 6f), act);

            // healers should move closer to arena center to be in range of the whole party, in case i.e. R2 gets hit by megaflare
            hints.GoalZones.Add(AIHints.GoalSingleTarget(center, 10f, 0.5f));
        }
        else if (actor.Role != Role.Tank)
        {
            hints.AddForbiddenZone(new SDInvertedRect(center, dirNorth + 135f.Degrees(), 60f, default, 1f), baits[0].Activation);
        }

        AddDamage(hints);
    }
}

// tenstrike trio: baiters spread every 60 degrees from the east (ordered by quickmarch assignments if configured), everyone else waits north
sealed class P3TenstrikeEarthShaker : P3EarthShaker
{
    private int _numHatches;
    private readonly int[] _qmOrder = Utils.MakeArray(PartyState.MaxPartySize, -1);
    private readonly bool _haveOrder;

    public P3TenstrikeEarthShaker(UCOB module) : base(module)
    {
        var assignments = Service.Config.Get<UCOBConfig>().QuickmarchTrioAssignments.Resolve(Raid);
        var count = assignments.Count;
        for (var i = 0; i < count; ++i)
        {
            var (slot, group) = assignments[i];
            _qmOrder[slot] = group;
        }
        _haveOrder = Array.TrueForAll(_qmOrder, static q => q >= 0);
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        base.OnEventIcon(actor, iconID, targetID);

        if (iconID == (uint)IconID.Earthshaker)
        {
            if (CurrentBaits.Count == 4)
            {
                SortBaits(CurrentBaits);
            }
            if (FutureBaits.Count == 4)
            {
                SortBaits(FutureBaits);
            }
        }
    }

    private void SortBaits(List<Bait> baits) => baits.Sort((a, b) => SortKey(a).CompareTo(SortKey(b)));

    private ulong SortKey(Bait b)
    {
        if (_haveOrder)
        {
            var slot = Raid.FindSlot(b.Target.InstanceID);
            return slot >= 0 ? (ulong)_qmOrder[slot] : ulong.MaxValue;
        }
        return b.Target.InstanceID;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        AddDamage(hints);
        if (CurrentBaits.Count == 4)
        {
            var baits = CollectionsMarshal.AsSpan(CurrentBaits);
            var myOrder = BaitIndex(actor);
            if (myOrder >= 0)
            {
                var act = baits[myOrder].Activation;
                var myAngle = (90f - myOrder * 60f).Degrees();
                hints.AddForbiddenZone(new SDInvertedRect(Arena.Center, myAngle, 50f, default, 1f), act);
                hints.AddForbiddenZone(new SDCircle(Arena.Center, NumCasts >= 4 ? 6.5f : 16f), act);
            }
            else
            {
                // non baiters stand north
                hints.AddForbiddenZone(new SDInvertedCircle(new(default, -8f), 4f), baits[0].Activation);
            }
        }
        else if (CurrentBaits.Count == 0)
        {
            if (_numHatches >= 6)
            {
                // after hatches, before baits go off, everyone should hang out around D marker
                hints.GoalZones.Add(AIHints.GoalSingleTarget(new WPos(default, 8f), 5f));
            }
            else if (Module.FindComponent<Hatch>()?.IsUntargeted(slot) == true)
            {
                // during hatch, non hatchers gtfo to edge so they don't clip hatchers with meteor stream, and stay out of the neurolink lanes
                hints.AddForbiddenZone(new SDCircle(Arena.Center, 19f), DateTime.MaxValue);
                var neurolinks = Module.Enemies((uint)OID.Neurolink);
                var count = neurolinks.Count;
                for (var i = 0; i < count; ++i)
                {
                    var dir = neurolinks[i].Position - Arena.Center;
                    hints.AddForbiddenZone(new SDRect(Arena.Center, dir.ToAngle(), 50f, default, 6f));
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);

        if (spell.Action.ID == (uint)AID.Hatch)
        {
            ++_numHatches;
        }
    }
}

sealed class P3EarthShakerVoidzone(BossModule module) : Components.VoidzoneAtCastTarget(module, 4f, (uint)AID.EarthShakerAOE, GetVoidzones, 1.4d) // 1.9d
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.VoidzoneEarthShaker);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }

        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }

    private readonly List<Actor> _targets = [];

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Earthshaker)
        {
            _targets.Add(actor);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction && _targets.Count > 0)
        {
            _predictedByEvent.Add((_targets[0].Position, WorldState.FutureTime(CastEventToSpawn)));
            _targets.RemoveAt(0);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // spawn is quite delayed and doesn't correspond with a targeted AOE, like liquid hell, so we only want to avoid actually spawned zones
        var enemies = Module.Enemies((uint)OID.VoidzoneEarthShaker);
        var count = enemies.Count;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                hints.AddForbiddenZone(Shape, z.Position); // activation: spawn.AddSeconds(ActivationDelay)
            }
        }
    }
}
