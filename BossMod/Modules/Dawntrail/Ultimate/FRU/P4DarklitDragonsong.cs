namespace BossMod.Dawntrail.Ultimate.FRU;

// tethers & general assignments
sealed class P4DarklitDragonsong(BossModule module) : BossComponent(module)
{
    public BitMask Stacks;
    public BitMask TowerSoakers;
    public BitMask AssignS;
    public BitMask AssignE;
    private readonly List<(Actor from, Actor to)> _tethers = [];

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var southTower = TowerSoakers & AssignS;
        if (southTower.Any())
        {
            hints.Add($"Water in {((southTower & Stacks).Any() ? "S" : "N")} tower");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var t in _tethers)
        {
            Arena.AddLine(t.from.Position, t.to.Position, Colors.Safe); // TODO: min/max break distance
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.SpellInWaitingDarkWater)
        {
            Stacks[Raid.FindSlot(actor.InstanceID)] = true;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.LightRampantChains)
        {
            TowerSoakers[Raid.FindSlot(source.InstanceID)] = true;
            var target = WorldState.Actors.Find(tether.Target);
            if (target != null)
            {
                _tethers.Add((source, target));
            }

            if (_tethers.Count == 4)
            {
                InitAssignments();
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!Service.Config.Get<FRUConfig>().UseNAUR || AssignS.None() && AssignE.None())
        {
            return;
        }

        var corner = $"{(AssignS[slot] ? "S" : "N")}{(AssignE[slot] ? "E" : "W")}";
        hints.Add(TowerSoakers[slot]
            ? $"NAUR: tethered, {corner} corner, soak {(AssignS[slot] ? "S" : "N")} tower on the {(AssignE[slot] ? "E" : "W")} side"
            : $"NAUR: bait protean {corner} close to boss{(Stacks[slot] ? ", water goes " + (AssignS[slot] ? "S" : "N") : "")}", false);
    }

    private void InitAssignments()
    {
        if (Service.Config.Get<FRUConfig>().UseNAUR)
        {
            InitAssignmentsNAUR();
            FixWaters();
            return;
        }

        Span<int> ccwOrderSlots = [-1, -1, -1, -1, -1, -1, -1, -1];
        int[] playerPrios = [-1, -1, -1, -1, -1, -1, -1, -1];
        foreach (var (slot, group) in Service.Config.Get<FRUConfig>().P4DarklitDragonsongAssignments.Resolve(Raid))
        {
            ccwOrderSlots[group] = slot;
            playerPrios[slot] = group;
        }
        if (ccwOrderSlots.Contains(-1))
        {
            return; // assignments are not valid, bail
        }

        // find the anchor (tethered player with lowest prio), players tethered to him on both sides will take S tower
        var anchorSlot = -1;
        var anchorPrio = int.MaxValue;
        foreach (var i in TowerSoakers.SetBits())
        {
            if (playerPrios[i] < anchorPrio)
            {
                anchorPrio = playerPrios[i];
                anchorSlot = i;
            }
        }
        if (anchorSlot < 0)
        {
            return;
        }

        var anchorPlayer = Raid[anchorSlot];
        foreach (var t in _tethers)
        {
            if (t.from == anchorPlayer)
            {
                AssignS[Raid.FindSlot(t.to.InstanceID)] = true;
            }
            else if (t.to == anchorPlayer)
            {
                AssignS[Raid.FindSlot(t.from.InstanceID)] = true;
            }
        }

        // E/W assignments for tower soakers
        AssignE.Set(SelectEastTowerSoaker(TowerSoakers & AssignS, playerPrios));
        AssignE.Set(SelectEastTowerSoaker(TowerSoakers & ~AssignS, playerPrios));

        // assignments for baiters in prio order
        var numAssigned = 0;
        foreach (var slot in ccwOrderSlots)
        {
            if (!TowerSoakers[slot])
            {
                // first and last go N, last two go E
                AssignS[slot] = numAssigned is 1 or 2;
                AssignE[slot] = numAssigned >= 2;
                ++numAssigned;
            }
        }

        FixWaters();
    }

    private void InitAssignmentsNAUR()
    {
        var roleSlots = Service.Config.Get<PartyRolesConfig>().SlotsPerAssignment(Raid);
        if (roleSlots.Length != (int)PartyRolesConfig.Assignment.Unassigned)
        {
            return;
        }

        void set(PartyRolesConfig.Assignment role, bool south, bool east)
        {
            var slot = roleSlots[(int)role];
            AssignS[slot] = south;
            AssignE[slot] = east;
        }
        set(PartyRolesConfig.Assignment.H1, false, false);
        set(PartyRolesConfig.Assignment.H2, false, false);
        set(PartyRolesConfig.Assignment.MT, false, true);
        set(PartyRolesConfig.Assignment.OT, false, true);
        set(PartyRolesConfig.Assignment.R1, true, false);
        set(PartyRolesConfig.Assignment.R2, true, false);
        set(PartyRolesConfig.Assignment.M1, true, true);
        set(PartyRolesConfig.Assignment.M2, true, true);

        var meleeTethers = (TowerSoakers[roleSlots[(int)PartyRolesConfig.Assignment.M1]] ? 1 : 0) + (TowerSoakers[roleSlots[(int)PartyRolesConfig.Assignment.M2]] ? 1 : 0);
        var rangedTethers = (TowerSoakers[roleSlots[(int)PartyRolesConfig.Assignment.R1]] ? 1 : 0) + (TowerSoakers[roleSlots[(int)PartyRolesConfig.Assignment.R2]] ? 1 : 0);
        if (meleeTethers == 2 || rangedTethers == 2)
        {
            set(PartyRolesConfig.Assignment.M1, true, false);
            set(PartyRolesConfig.Assignment.R1, true, true);
        }

        int[] corners = [-1, -1, -1, -1];
        foreach (var i in TowerSoakers.SetBits())
        {
            var corner = (AssignS[i] ? 2 : 0) + (AssignE[i] ? 1 : 0);
            if (corners[corner] >= 0)
            {
                ReportError("NAUR darklit: two tethers in one quadrant");
                return;
            }
            corners[corner] = i;
        }
        if (Array.IndexOf(corners, -1) >= 0)
        {
            return;
        }

        bool linked(int a, int b)
        {
            var pa = Raid[a];
            var pb = Raid[b];
            foreach (var t in _tethers)
            {
                if (t.from == pa && t.to == pb || t.from == pb && t.to == pa)
                {
                    return true;
                }
            }

            return false;
        }
        void swap(int a, int b)
        {
            var sa = corners[a];
            var sb = corners[b];
            (AssignS[sa], AssignS[sb]) = (AssignS[sb], AssignS[sa]);
            (AssignE[sa], AssignE[sb]) = (AssignE[sb], AssignE[sa]);
        }
        if (linked(corners[0], corners[1]))
        {
            if (linked(corners[1], corners[2]))
            {
                swap(1, 2);
            }
            else
            {
                swap(1, 3);
            }
        }
    }

    private void FixWaters()
    {
        if (AssignS.None() && AssignE.None())
        {
            return;
        }

        // finally, if both stacks are on the same N/S side, bait needs to swap with other bait on same E/W side
        if ((AssignS & Stacks).NumSetBits() != 1)
        {
            var flexStack = Stacks & ~TowerSoakers; // mask containing one set bit, corresponding to non-soaker stack - he will need to flex
            var flexE = AssignE[flexStack.LowestSetBit()];
            var flexMask = (AssignE ^ new BitMask(flexE ? 0u : 0xFF)) & ~TowerSoakers; // mask containing both flexers
            if (flexStack.NumSetBits() != 1 || flexMask.NumSetBits() != 2 || (flexStack & flexMask) != flexStack)
            {
                ReportError("Some error with swap logic, investigate");
            }

            AssignS ^= flexMask;
        }
    }

    private int SelectEastTowerSoaker(BitMask soakers, ReadOnlySpan<int> prios)
    {
        if (soakers.NumSetBits() != 2)
        {
            return -1;
        }

        var s1 = soakers.LowestSetBit();
        var s2 = soakers.HighestSetBit();
        var p1 = prios[s1];
        var p2 = prios[s2];
        return p1 < 4 && p2 < 4 ? (p1 < p2 ? s1 : s2) // both 'western' (one is anchor) - lower (more cw) is east
            : p1 >= 4 && p2 >= 4 ? (p1 > p2 ? s1 : s2) // both 'eastern' (neither is anchor) - higher (more cw) is east
            : p1 < 4 ? s2 : s1; // whoever is more eastern
    }
}

sealed class P4DarklitDragonsongBrightHunger(BossModule module) : Components.GenericTowers(module, (uint)AID.BrightHunger)
{
    private readonly P4DarklitDragonsong? _darklit = module.FindComponent<P4DarklitDragonsong>();
    private int _numTethers;

    private const float TowerOffset = 8f;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        FRUPredictedDamage.AddTowers(hints, Module, this);
        if (_darklit == null || Towers.Count == 0 || _darklit.AssignS.None() || !_darklit.TowerSoakers[slot])
        {
            return; // we only provide hints for soakers
        }

        // stay on the far side of assigned tower, on the correct E/W side
        var towerPos = Arena.Center + new WDir(0, _darklit.AssignS[slot] ? +TowerOffset : -TowerOffset);
        hints.AddForbiddenZone(new SDInvertedCircle(towerPos, 3f), Towers[0].Activation);
        hints.AddForbiddenZone(new SDCircle(Arena.Center, TowerOffset), Towers[0].Activation);
        hints.AddForbiddenZone(new SDHalfPlane(Arena.Center, new(_darklit.AssignE[slot] ? +1 : -1, default)), Towers[0].Activation);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (Service.Config.Get<FRUConfig>().UseNAUR && _darklit != null && Towers.Count != 0 && _darklit.TowerSoakers[pcSlot] && (_darklit.AssignS | _darklit.AssignE).Any())
        {
            FRUNaur.DrawSpot(Arena, Arena.Center + new WDir(_darklit.AssignE[pcSlot] ? 2f : -2f, _darklit.AssignS[pcSlot] ? TowerOffset + 2f : -TowerOffset - 2f));
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.LightRampantChains && ++_numTethers == 4 && _darklit != null)
        {
            var allowedN = _darklit.TowerSoakers & ~_darklit.AssignS;
            var allowedS = _darklit.TowerSoakers & _darklit.AssignS;
            if (_darklit.AssignS.None())
            {
                allowedN = allowedS = _darklit.TowerSoakers; // no assignments, just mark both towers as good
            }

            var towerOffset = new WDir(default, TowerOffset);
            var act = WorldState.FutureTime(10.4d);
            Towers.Add(new(Arena.Center - towerOffset, 4f, 2, 2, new BitMask(0xFF) ^ allowedN, act));
            Towers.Add(new(Arena.Center + towerOffset, 4f, 2, 2, new BitMask(0xFF) ^ allowedS, act));
        }
    }
}

sealed class P4DarklitDragonsongPathOfLight(BossModule module) : Components.GenericBaitAway(module, (uint)AID.PathOfLightAOE)
{
    private readonly P4DarklitDragonsong? _darklit = module.FindComponent<P4DarklitDragonsong>();
    private Actor? _source;
    private DateTime _activation;

    private static readonly AOEShapeCone _shape = new(60f, 30f.Degrees());

    public override void Update()
    {
        CurrentBaits.Clear();
        if (_source != null && ForbiddenPlayers.Any())
        {
            var taken = 0;
            foreach (var p in Raid.WithoutSlot(false, true, true).SortedByRange(_source.Position))
            {
                if (taken++ == 4)
                {
                    break;
                }

                CurrentBaits.Add(new(_source, p, _shape, _activation));
            }
        }
    }

    private bool IsClippedByOthers(Actor actor)
    {
        var baits = CollectionsMarshal.AsSpan(ActiveBaitsNotOn(actor));
        for (var i = 0; i < baits.Length; ++i)
        {
            if (IsClippedBy(actor, ref baits[i]))
            {
                return true;
            }
        }
        return false;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (CurrentBaits.Count == 0)
        {
            return;
        }

        var baitIndex = CurrentBaits.FindIndex(b => b.Target == actor);
        if (ForbiddenPlayers[slot])
        {
            if (baitIndex >= 0)
            {
                hints.Add("Stay farther away!");
            }
        }
        else
        {
            if (baitIndex < 0)
            {
                hints.Add("Stay closer to bait!");
            }
            else if (PlayersClippedBy(ref CurrentBaits.Ref(baitIndex)).Count != 0)
            {
                hints.Add("Bait cone away from raid!");
            }
        }

        if (IsClippedByOthers(actor))
        {
            hints.Add("GTFO from baited cone!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        FRUPredictedDamage.AddBaits(hints, Module, this, AIHints.PredictedDamageType.Raidwide);
        if (_darklit == null || _source == null || _darklit.AssignS.None() || ForbiddenPlayers[slot])
        {
            return; // we only provide hints for baiters
        }

        // do not clip either tower (it's visible at half-angle = asin(4/8) = 30) or each other
        var dir = (_darklit.AssignE[slot] ? +1 : -1) * (_darklit.AssignS[slot] ? 60f : 120f).Degrees();
        hints.AddForbiddenZone(new SDPrecisePosition(Arena.Center + 4f * dir.ToDirection(), new(default, 1f), Arena.Bounds.MapResolution, actor.Position, 0.1f), _activation);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (Service.Config.Get<FRUConfig>().UseNAUR && _darklit != null && _source != null && !ForbiddenPlayers[pcSlot] && (_darklit.AssignS | _darklit.AssignE).Any())
        {
            var dir = (_darklit.AssignE[pcSlot] ? +1 : -1) * (_darklit.AssignS[pcSlot] ? 60f : 120f).Degrees();
            FRUNaur.DrawSpot(Arena, Arena.Center + 4f * dir.ToDirection());
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DarklitDragonsongUsurper)
        {
            _source = caster;
            _activation = Module.CastFinishAt(spell, 12f);
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.LightRampantChains)
        {
            ForbiddenPlayers[Raid.FindSlot(source.InstanceID)] = true;
        }
    }
}

sealed class P4DarklitDragonsongSpiritTaker(BossModule module) : SpiritTaker(module)
{
    //private readonly P4DarklitDragonsong? _darklit = module.FindComponent<P4DarklitDragonsong>();

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        //if (_darklit != null && _darklit.AssignS.Any() && Spreads.Count > 0 && Spreads[0].Activation > WorldState.FutureTime(1))
        //{
        //    // preposition
        //    hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center + PrepositionOffset(_darklit, slot, actor), 1)), Spreads[0].Activation);
        //}
        //else
        {
            // just adjust and dodge...
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    // TODO: this is very arbitrary...
    //private WDir PrepositionOffset(P4DarklitDragonsong darklit, int slot, Actor actor)
    //{
    //    if (darklit.TowerSoakers[slot])
    //    {
    //        // tower soakers go to fixed spots, skewed not to hit the fragment
    //        var dir = (darklit.AssignE[slot] ? 1 : -1) * (darklit.AssignS[slot] ? 25 : 135).Degrees();
    //        return 9 * dir.ToDirection();
    //    }
    //    else
    //    {
    //        // baiting healer goes far west, tank goes near west, northern dd goes center, southern dd goes near east
    //        var off = actor.Role switch
    //        {
    //            Role.Healer => -12,
    //            Role.Tank => -6,
    //            _ => darklit.AssignS[slot] ? 6 : 0
    //        };
    //        return new(off, 0);
    //    }
    //}
}

sealed class P4DarklitDragonsongDarkWater(BossModule module) : Components.UniformStackSpread(module, 6f, default, 4, includeDeadTargets: true)
{
    private readonly P4DarklitDragonsong? _assignments = module.FindComponent<P4DarklitDragonsong>();
    private bool _resolveImminent;

    private static readonly AOEShapeRect _wingsShape = new(80f, 20f);

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (!Service.Config.Get<FRUConfig>().UseNAUR || !_resolveImminent || _assignments == null || _assignments.AssignS.None() || Stacks.Count == 0)
        {
            return;
        }

        Actor? wings = null;
        foreach (var u in Module.Enemies((uint)OID.UsurperOfFrostP4))
        {
            if (u.CastInfo?.Action.ID is (uint)AID.HallowedWingsL or (uint)AID.HallowedWingsR)
            {
                wings = u;
            }
        }

        var off = 9f * (_assignments.AssignS[pcSlot] ? 20f : 130f).Degrees().ToDirection();
        Span<WPos> spots = [Arena.Center + off, Arena.Center + new WDir(-off.X, off.Z)];
        foreach (var spot in spots)
        {
            if (wings == null || !_wingsShape.Check(spot, wings.Position, wings.CastInfo!.Rotation))
            {
                FRUNaur.DrawSpot(Arena, spot);
            }
        }
    }

    public void Show()
    {
        _resolveImminent = true;
        if (_assignments != null && _assignments.AssignS.Any())
        {
            foreach (ref var s in Stacks.AsSpan())
            {
                var isSouth = _assignments.AssignS[Raid.FindSlot(s.Target.InstanceID)];
                s.ForbiddenPlayers = _assignments.AssignS ^ new BitMask(isSouth ? 0xFF : 0u);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_resolveImminent)
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        FRUPredictedDamage.AddStackSpread(hints, Module, this);
        if (!_resolveImminent || _assignments == null || _assignments.AssignS.None())
        {
            return;
        }

        var stacks = CollectionsMarshal.AsSpan(Stacks);
        var len = stacks.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var s = ref stacks[i];
            if (!s.ForbiddenPlayers[slot])
            {
                if (s.Target == actor || s.Activation > WorldState.FutureTime(1.5d))
                {
                    // preposition
                    var off = 9 * (_assignments.AssignS[slot] ? 20f : 130f).Degrees().ToDirection();
                    var center = Arena.Center;
                    hints.AddForbiddenZone(new SDInvertedUnion([new SDCircle(center + off, 1f), new SDCircle(center + new WDir(-off.X, off.Z), 1f)]), s.Activation);
                }
                else
                {
                    // otherwise just stack tightly with our target, and avoid other
                    for (var j = 0; j < len; ++j)
                    {
                        ref var st = ref stacks[i];
                        hints.AddForbiddenZone(st.ForbiddenPlayers[slot] ? new SDCircle(st.Target.Position, st.Radius) : new SDInvertedCircle(st.Target.Position, 2f), st.Activation);
                    }
                }
            }
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.SpellInWaitingDarkWater)
        {
            AddStack(actor, status.ExpireAt);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DarkWater)
        {
            Stacks.Clear();
        }
    }
}

sealed class P4SomberDance(BossModule module) : Components.GenericBaitAway(module, centerAtTarget: true)
{
    private readonly FRUConfig _config = Service.Config.Get<FRUConfig>();
    private Actor? _source;
    private DateTime _activation;

    private static readonly AOEShapeCircle _shape = new(8);

    public override void Update()
    {
        CurrentBaits.Clear();
        if (_source == null)
        {
            return;
        }

        var targets = Raid.WithoutSlot(false, true, true);
        var target = NumCasts == 0 ? targets.Farthest(_source.Position) : targets.Closest(_source.Position);
        if (target != null)
        {
            CurrentBaits.Add(new(_source, target, _shape, _activation));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        FRUPredictedDamage.AddBaits(hints, Module, this, AIHints.PredictedDamageType.Tankbuster);
        if (assignment == (_config.SomberDanceOTBait ? PartyRolesConfig.Assignment.OT : PartyRolesConfig.Assignment.MT))
        {
            // go far east/west
            var pos = Arena.Center + new WDir(actor.PosRot.X > Arena.Center.X ? 19f : -19f, default);
            hints.AddForbiddenZone(new SDInvertedCircle(pos, 1f), _activation);
        }
        else
        {
            base.AddAIHints(slot, actor, assignment, hints);
            if (_config.SomberDanceInvuln && actor.Role == Role.Tank && Array.Find(Raid.WithoutSlot(false, true, true), p => p.Role == Role.Tank && p != actor) is { } invulnTank)
            {
                hints.AddForbiddenZone(new SDCircle(invulnTank.Position, 10f), _activation);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (!_config.UseNAUR || _source == null || pc.Role != Role.Tank)
        {
            return;
        }

        var baiter = FRUNaur.Assignment(Module, pcSlot) == (_config.SomberDanceOTBait ? PartyRolesConfig.Assignment.OT : PartyRolesConfig.Assignment.MT);
        if (baiter && (NumCasts == 0 || _config.SomberDanceInvuln))
        {
            FRUNaur.DrawSpot(Arena, Arena.Center + new WDir(pc.PosRot.X > Arena.Center.X ? 19f : -19f, default));
        }
        else if (!baiter && !_config.SomberDanceInvuln && NumCasts == 1)
        {
            FRUNaur.DrawSpot(Arena, _source.Position);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (_config.UseNAUR && _source != null && actor.Role == Role.Tank)
        {
            var baiter = FRUNaur.Assignment(Module, slot) == (_config.SomberDanceOTBait ? PartyRolesConfig.Assignment.OT : PartyRolesConfig.Assignment.MT);
            if (_config.SomberDanceInvuln)
            {
                hints.Add(baiter ? NumCasts == 0 ? "NAUR: invuln, bait the far hit E/W away from Gaia, then stay for the close hit" : "NAUR: stay put, take the close hit too" : "NAUR: other tank invulns both hits, stay away from them", false);
            }
            else
            {
                hints.Add(NumCasts == 0
                    ? baiter ? "NAUR: bait far hit, go E/W away from Gaia" : "NAUR: stay close to Gaia for the second hit"
                    : baiter ? "NAUR: stay out, don't take the close hit" : "NAUR: take the close hit", false);
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SomberDance)
        {
            ForbiddenPlayers = Raid.WithSlot(true, true, true).WhereActor(p => p.Role != Role.Tank).Mask();
            _source = caster;
            _activation = Module.CastFinishAt(spell, 0.4d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.SomberDanceAOE1 or (uint)AID.SomberDanceAOE2)
        {
            ++NumCasts;
            _activation = WorldState.FutureTime(3.2d);
            if (!_config.SomberDanceInvuln)
            {
                foreach (var t in spell.Targets)
                {
                    ForbiddenPlayers.Set(Raid.FindSlot(t.ID));
                }
            }
        }
    }
}
