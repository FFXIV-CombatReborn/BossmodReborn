namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class PhagocyteSpotlight(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhagocyteSpotlightPlayer, 5f)
{
    public double FinalBaitDelay = 5d;
    public int NumBaits;
    public bool Finished;
    private DateTime _first;
    private DateTime _last;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        var now = WorldState.CurrentTime;
        if (_first == default)
        {
            _first = now;
        }
        if (_last.AddSeconds(1d) < now)
        {
            ++NumBaits;
        }
        _last = now;
        Finished |= _first.AddSeconds(FinalBaitDelay) < now;
    }
}

sealed class RavenousReach(BossModule module) : Components.GenericAOEs(module, (uint)AID.RavenousReach)
{
    private static readonly AOEShapeCone _cone = new(35f, 60f.Degrees());
    private static readonly AOEShapeCone _coneInverted = new(35f, 60f.Degrees(), invertForbiddenZone: true);
    private AOEInstance[] _aoe = [];
    private BitMask _soakers;

    public bool Active => _aoe.Length != 0;
    public float SafeSide => _aoe.Length != 0 ? Math.Sign(_aoe[0].Origin.X - Arena.Center.X) : 0f;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_aoe.Length == 0)
        {
            return [];
        }

        ref var aoe = ref _aoe[0];
        var soak = _soakers[slot];
        aoe.Shape = soak ? _coneInverted : _cone;
        aoe.Color = soak ? Colors.SafeFromAOE : default;
        aoe.Risky = aoe.Activation.AddSeconds(-5.5d) < WorldState.CurrentTime;
        return _aoe;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!_soakers[slot])
        {
            base.AddHints(slot, actor, hints);
            return;
        }

        var aoes = ActiveAOEs(slot, actor);
        if (aoes.Length != 0 && aoes[0].Risky)
        {
            hints.Add("Get hit by the cone!", !aoes[0].Check(actor.Position));
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.RottingFlesh)
        {
            _soakers.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [new(_cone, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _aoe = [];
        }
    }
}

sealed class Act1Assignments(BossModule module) : BossComponent(module)
{
    public BitMask Spreads;
    public bool Assigned => Spreads != default;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Assigned)
        {
            hints.Add(Spreads[slot] ? "Next: spread" : "Next: stack", false);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.BurstingGrotesquerie)
        {
            Spreads.Set(Raid.FindSlot(actor.InstanceID));
        }
    }
}

sealed class Act1StackSpread(BossModule module) : Components.UniformStackSpread(module, 6f, 6f, 4, 4)
{
    private readonly Act1Assignments _assignments = module.FindComponent<Act1Assignments>()!;
    public int NumCasts;

    public override void Update()
    {
        var stacks = CollectionsMarshal.AsSpan(Stacks);
        var len = stacks.Length;
        for (var i = 0; i < len; ++i)
        {
            stacks[i].ForbiddenPlayers = _assignments.Spreads;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.BurstingGrotesquerie:
                AddSpread(actor, status.ExpireAt);
                break;
            case (uint)SID.SharedGrotesquerie:
                AddStack(actor, status.ExpireAt, _assignments.Spreads);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.BurstingGrotesquerie:
                ++NumCasts;
                Spreads.Clear();
                break;
            case (uint)AID.SharedGrotesquerie:
                ++NumCasts;
                Stacks.Clear();
                break;
        }
    }
}

sealed class DirectedGrotesquerie(BossModule module) : Components.GenericBaitAway(module, (uint)AID.HemorrhagicProjectionP1, centerAtTarget: true)
{
    private const uint Front = 0x40Cu;
    private const uint Left = 0x40Fu;
    private static readonly string[] _sides = ["front", "right", "back", "left"];
    private readonly int[] _side = [-1, -1, -1, -1, -1, -1, -1, -1];

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (_side[slot] is >= 0 and var side)
        {
            hints.Add($"Aim the cone at your {_sides[side]} away!", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (CurrentBaits.Count != 0 && CurrentBaits[0].Activation < WorldState.FutureTime(3d))
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
        if (_side[slot] < 0)
        {
            return;
        }

        var baits = CollectionsMarshal.AsSpan(CurrentBaits);
        var len = baits.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var bait = ref baits[i];
            if (bait.Target != actor)
            {
                continue;
            }

            var offset = Offset(_side[slot]);
            var party = Raid.WithoutSlot(false, true, true);
            var count = party.Length;
            for (var j = 0; j < count; ++j)
            {
                var p = party[j];
                if (p != actor)
                {
                    hints.ForbiddenDirections.Add((actor.AngleTo(p) - offset, 18f.Degrees(), bait.Activation));
                }
            }
            return;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Direction && status.Extra is >= (ushort)Front and <= (ushort)Left && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot && _side[slot] < 0)
        {
            _side[slot] = (int)(status.Extra - Front);
            var activation = actor.FindStatus((uint)SID.DirectedGrotesquerie) is { } directed ? directed.ExpireAt : status.ExpireAt;
            CurrentBaits.Add(new(actor, actor, new AOEShapeCone(60f, 15f.Degrees(), Offset(_side[slot])), activation));
        }
        else if (status.ID == (uint)SID.DirectedGrotesquerie)
        {
            var baits = CollectionsMarshal.AsSpan(CurrentBaits);
            var len = baits.Length;
            for (var i = 0; i < len; ++i)
            {
                if (baits[i].Target == actor)
                {
                    baits[i].Activation = status.ExpireAt;
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            CurrentBaits.Clear();
            Array.Fill(_side, -1);
        }
    }

    private static Angle Offset(int side) => (side * -90f).Degrees();
}

sealed class FourthWallFusion(BossModule module) : Components.StackWithIcon(module, (uint)IconID.FourthWallFusion, (uint)AID.FourthWallFusion, 6f, 5.2d, 6, 6)
{
    private BitMask _tankbusters;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        base.OnEventIcon(actor, iconID, targetID);
        if (iconID == (uint)IconID.VisceralBurst)
        {
            _tankbusters.Set(Raid.FindSlot(actor.InstanceID));
        }
        var stacks = CollectionsMarshal.AsSpan(Stacks);
        var len = stacks.Length;
        for (var i = 0; i < len; ++i)
        {
            stacks[i].ForbiddenPlayers = _tankbusters;
        }
    }
}

sealed class VisceralBurst(BossModule module) : Components.BaitAwayIcon(module, 6f, (uint)IconID.VisceralBurst, (uint)AID.VisceralBurst, 5.2d, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (CurrentBaits.Count == 0)
        {
            return;
        }

        var isTarget = IsBaitTarget(actor);
        var party = Raid.WithoutSlot(false, true, true);
        var len = party.Length;
        var danger = false;
        for (var i = 0; i < len; ++i)
        {
            var p = party[i];
            danger |= p != actor && IsBaitTarget(p) != isTarget && p.Position.InCircle(actor.Position, 6f);
        }
        if (isTarget)
        {
            hints.Add(BaitAwayHint, danger);
        }
        else if (danger)
        {
            hints.Add("GTFO from tankbuster!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (CurrentBaits.Count == 0)
        {
            return;
        }

        var isTarget = IsBaitTarget(actor);
        var activation = CurrentBaits[0].Activation;
        BitMask targets = default;
        var party = Raid.WithSlot(false, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (s, p) = party[i];
            var target = IsBaitTarget(p);
            targets[s] = target;
            if (p != actor && target != isTarget)
            {
                hints.AddForbiddenZone(new SDCircle(p.Position, 7f), activation);
            }
        }
        hints.AddPredictedDamage(targets, activation, DamageType);
    }
}
