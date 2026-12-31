namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class PhagocyteSpotlightFixed(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PhagocyteSpotlightFixed, 5f);

sealed class Act2Assignments(BossModule module) : BossComponent(module)
{
    public readonly int[] Order = new int[PartyState.MaxPartySize];
    public BitMask Alpha;
    public BitMask Beta;

    public bool Assigned(int slot) => Order[slot] != 0 && (Alpha[slot] || Beta[slot]);

    public int FindSlot(int order, bool alpha)
    {
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            if (Order[i] == order && (alpha ? Alpha : Beta)[i])
            {
                return i;
            }
        }
        return -1;
    }

    public int PartnerSlot(int slot) => Assigned(slot) ? FindSlot(Order[slot], !Alpha[slot]) : -1;

    public static int TowerOrder(int chainOrder) => (chainOrder + 1) % 4 + 1;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Assigned(slot))
        {
            var alpha = Alpha[slot];
            hints.Add($"Chain {Order[slot]} {(alpha ? "outside" : "inside")}, {(alpha ? "blob" : "chain")} tower {TowerOrder(Order[slot])}", false);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (Raid.FindSlot(actor.InstanceID) is not (>= 0 and < PartyState.MaxPartySize and var slot))
        {
            return;
        }
        switch (status.ID)
        {
            case (uint)SID.BondsOfFleshAlpha:
                Alpha.Set(slot);
                break;
            case (uint)SID.BondsOfFleshBeta:
                Beta.Set(slot);
                break;
            case (uint)SID.FirstInLine:
                Order[slot] = 1;
                break;
            case (uint)SID.SecondInLine:
                Order[slot] = 2;
                break;
            case (uint)SID.ThirdInLine:
                Order[slot] = 3;
                break;
            case (uint)SID.FourthInLine:
                Order[slot] = 4;
                break;
        }
    }
}

sealed class RoilingMass(BossModule module) : Components.GenericTowers(module)
{
    private const double SoakWindow = 5d;
    private readonly Act2Assignments _assignments = module.FindComponent<Act2Assignments>()!;
    private readonly WPos[] _blobs = new WPos[4];
    private int _spawned;

    public int BlobCasts;
    public int ChainCasts;

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (id != 0x2488 || actor.OID != (uint)OID.BloodVessel || _spawned >= 8)
        {
            return;
        }

        var blob = _spawned < 4;
        var towerOrder = _spawned++ % 4 + 1;
        if (blob)
        {
            _blobs[towerOrder - 1] = actor.Position;
        }
        var activation = blob ? WorldState.FutureTime(23.1d) : WorldState.FutureTime(4d);
        if (blob && Towers.Count != 0)
        {
            activation = Towers[^1].Activation.AddSeconds(5d);
        }
        BitMask forbidden = default;
        if (_assignments.FindSlot(Act2Assignments.TowerOrder(towerOrder), blob) is >= 0 and var soaker)
        {
            forbidden = Raid.WithSlot(true, true, true).Mask();
            forbidden.Clear(soaker);
        }
        Towers.Add(new(actor.Position, 3f, 1, 1, forbidden, activation, actor.InstanceID));
    }

    public WPos? BlobPosition(int order) => order > 0 && order <= Math.Min(_spawned, 4) ? _blobs[order - 1] : null;

    public Tower? TowerFor(int slot)
    {
        var towers = CollectionsMarshal.AsSpan(Towers);
        var len = towers.Length;
        for (var i = 0; i < len; ++i)
        {
            if (!towers[i].ForbiddenSoakers[slot])
            {
                return towers[i];
            }
        }
        return null;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var towers = CollectionsMarshal.AsSpan(Towers);
        var len = towers.Length;
        var soon = WorldState.FutureTime(SoakWindow);
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            if (tower.Activation > soon)
            {
                continue;
            }
            var inside = tower.IsInside(actor);
            if (tower.ForbiddenSoakers[slot])
            {
                if (inside)
                {
                    hints.Add("GTFO from tower!");
                }
            }
            else
            {
                hints.Add("Soak the tower!", !inside);
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var towers = CollectionsMarshal.AsSpan(Towers);
        var len = towers.Length;
        var soon = WorldState.FutureTime(SoakWindow);
        for (var i = 0; i < len; ++i)
        {
            ref var tower = ref towers[i];
            if (tower.Activation > soon)
            {
                continue;
            }
            hints.AddForbiddenZone(tower.ForbiddenSoakers[slot] ? new SDCircle(tower.Position, 3f) : new SDInvertedCircle(tower.Position, 2.5f), tower.Activation);

            var party = Raid.WithSlot(false, true, true);
            var count = party.Length;
            BitMask inside = default;
            for (var j = 0; j < count; ++j)
            {
                var (s, p) = party[j];
                if (!tower.ForbiddenSoakers[s] && tower.IsInside(p))
                {
                    inside.Set(s);
                }
            }
            if (inside != default)
            {
                hints.AddPredictedDamage(inside, tower.Activation, DamageType);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.RoilingMassBlob:
                ++BlobCasts;
                break;
            case (uint)AID.RoilingMassChain:
                ++ChainCasts;
                break;
            default:
                return;
        }

        ++NumCasts;
        for (var i = Towers.Count - 1; i >= 0; --i)
        {
            if (Towers[i].Position.AlmostEqual(caster.Position, 1f))
            {
                Towers.RemoveAt(i);
            }
        }
    }
}

sealed class CellChainSpread(BossModule module) : Components.GenericStackSpread(module, false)
{
    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.CellChain)
        {
            return;
        }
        var activation = WorldState.FutureTime(4d);
        Spreads.Add(new(source, 4f, activation));
        if (WorldState.Actors.Find(tether.Target) is { } target)
        {
            Spreads.Add(new(target, 4f, activation));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.CellChain)
        {
            return;
        }
        for (var i = Spreads.Count - 1; i >= 0; --i)
        {
            var id = Spreads[i].Target.InstanceID;
            if (id == source.InstanceID || id == tether.Target)
            {
                Spreads.RemoveAt(i);
            }
        }
    }
}

sealed class CellChains(BossModule module) : Components.Chains(module, (uint)TetherID.CellChain, default, 14f)
{
    private readonly Act2Assignments _assignments = module.FindComponent<Act2Assignments>()!;
    private readonly CruelCoil _coil = module.FindComponent<CruelCoil>()!;
    private readonly DateTime[] _chainedAt = new DateTime[PartyState.MaxPartySize];
    private BitMask _chained;
    private BitMask _broken;

    public int NumChains;

    public bool AllBroken => _chained == default;

    public bool Chained(int slot) => _chained[slot];
    public bool Broken(int slot) => _broken[slot];

    public Actor? Partner(int slot, double window) => _chainedAt[slot] is var at && at > WorldState.CurrentTime && at < WorldState.FutureTime(window) && _assignments.PartnerSlot(slot) is >= 0 and var partner ? Raid[partner] : null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Partner(slot, 4d) is { } partner)
        {
            hints.Add("Stack with partner!", !actor.Position.InCircle(partner.Position, 2f));
        }
        else if (_chained[slot])
        {
            hints.Add(_assignments.Alpha[slot] ? "Break the chain: run out of the coil!" : "Break the chain: stay inside, opposite of the opening!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Partner(slot, 2.5d) is { } partner)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(partner.Position, 2f), _chainedAt[slot]);
        }
        else if (_chained[slot] && _coil.Gap is { } gap)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(BreakSpot(gap, _assignments.Alpha[slot]), 1.5f), WorldState.FutureTime(3d));
        }
    }

    public WPos BreakSpot(Angle gap, bool outside) => Arena.Center + (outside ? 14.2f : -8f) * gap.ToDirection();

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (Partner(pcSlot, 4d) is { } partner)
        {
            Arena.ZoneCircleOutline(partner.Position, 2f, Colors.Safe);
        }
        else if (_chained[pcSlot] && _coil.Gap is { } gap)
        {
            Arena.ZoneCircleOutline(BreakSpot(gap, _assignments.Alpha[pcSlot]), 1.5f, Colors.Safe);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.BondsOfFleshAlpha or (uint)SID.BondsOfFleshBeta && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            _chainedAt[slot] = status.ExpireAt;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        base.OnTethered(source, tether);
        if (tether.ID == TID)
        {
            ++NumChains;
            SetChained(source.InstanceID, true);
            SetChained(tether.Target, true);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        base.OnUntethered(source, tether);
        if (tether.ID == TID)
        {
            SetChained(source.InstanceID, false);
            SetChained(tether.Target, false);
        }
    }

    private void SetChained(ulong id, bool chained)
    {
        if (Raid.FindSlot(id) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            _broken[slot] |= !chained;
            _chained[slot] = chained;
            _chainedAt[slot] = default;
        }
    }
}
