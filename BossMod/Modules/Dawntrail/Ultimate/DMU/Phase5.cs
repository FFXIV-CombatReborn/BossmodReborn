namespace BossMod.Dawntrail.Ultimate.DMU;

sealed class UltimaRepeater(BossModule module) : Components.RaidwideCastDelay(module, (uint)AID.UltimaRepeaterCast, (uint)AID.UltimaRepeaterRaidwide, 1.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            Activation = NumCasts < 4 ? WorldState.FutureTime(0.7d) : default;
        }
    }
}

sealed class FellForces(DMU module) : Components.GenericBaitStack(module)
{
    public bool active = false;
    private bool setup = false;
    public int expectedCasts = 9;
    public double firstHitDelay = 4.65d;
    private readonly Actor boss = module.KefkaP5()!;
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (!active || NumCasts >= expectedCasts || dmuConfig.FinalPhaseStrat != DMUConfig.P5Strategy.KefkaBin)
        {
            return;
        }

        hints.Add(actor.Role switch
        {
            Role.Tank => "Fell Forces: Stack North (A)",
            Role.Healer => "Fell Forces: Stack SW (4)",
            _ => "Fell Forces: Stack SE (3)",
        }, false);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        if (!active || NumCasts >= expectedCasts || dmuConfig.FinalPhaseStrat != DMUConfig.P5Strategy.KefkaBin)
        {
            return;
        }

        var spot = pc.Role switch
        {
            Role.Tank => new WPos(100.0f, 92.0f),
            Role.Healer => new WPos(95.0f, 106.0f),
            _ => new WPos(105.5f, 106.0f),
        };
        Arena.ZoneCircleOutline(spot, 1.5f, Colors.Safe, 2.0f);
    }

    public override void Update()
    {
        if (!active || setup)
        {
            return;
        }

        SetupBaits();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.FellForces) or ((uint)AID.FellForces1) or ((uint)AID.FellForces2))
        {
            ++NumCasts;

            if (NumCasts == expectedCasts)
            {
                CurrentBaits.Clear();
            }

            var activation = WorldState.FutureTime(3.1d);
            var baits = CollectionsMarshal.AsSpan(CurrentBaits);
            var len = baits.Length;
            for (var i = 0; i < len; ++i)
            {
                baits[i].Activation = activation;
            }
        }
    }

    private void SetupBaits()
    {
        var party = Raid.WithSlot(true, true, true);
        BitMask allowedTanks = default;
        BitMask allowedHealers = default;
        BitMask allowedDDs = default;

        var len = party.Length;
        var activation = WorldState.FutureTime(firstHitDelay);
        for (var i = 0; i < len; ++i)
        {
            ref var p = ref party[i];

            if (p.Item2.Role == Role.Tank)
            {
                allowedTanks.Set(p.Item1);
            }
            else if (p.Item2.Role == Role.Healer)
            {
                allowedHealers.Set(p.Item1);
            }
            else if (p.Item2.Role is Role.Melee or Role.Ranged)
            {
                allowedDDs.Set(p.Item1);
            }
        }

        var addedTank = false;
        var addedHealer = false;
        var addedDD = false;

        for (var i = 0; i < len; ++i)
        {
            ref var player = ref party[i];
            var p = player.Item2;

            if (p.IsDead)
            {
                continue;
            }

            if (p.Role == Role.Tank)
            {
                if (!addedTank)
                {
                    CurrentBaits.Add(new(p, boss, new AOEShapeCircle(3f), activation, ~allowedTanks));
                    addedTank = true;
                }
            }
            else if (p.Role == Role.Healer)
            {
                if (!addedHealer)
                {
                    CurrentBaits.Add(new(p, boss, new AOEShapeCircle(5f), activation, ~allowedHealers));
                    addedHealer = true;
                }
            }
            else if (p.Role is Role.Melee or Role.Ranged)
            {
                if (!addedDD)
                {
                    CurrentBaits.Add(new(p, boss, new AOEShapeCircle(5f), activation, ~allowedDDs));
                    addedDD = true;
                }
            }
        }
        setup = true;
    }
}

sealed class ChaoticFlood(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ChaoticFloodAOE, new AOEShapeRect(40.0f, 5.0f))
{
    // These are stored here since many different strategies use different waymarks, but these should work for all
    private readonly WPos waymarkA = new(100.0f, 88.0f);
    private readonly WPos waymarkB = new(112.0f, 100.0f);
    private readonly WPos waymarkC = new(100.0f, 112.0f);
    private readonly WPos waymarkD = new(88.0f, 100.0f);

    private readonly List<AOEInstance> aoes = [];
    private readonly List<AOEInstance> aoesHints = []; // Used for when the aoes are first cast as hints
    private int aoesHintsDisplayed = 0;

    private readonly List<WPos> safeWaymarks = [];
    private bool? clockwise = null;
    private bool firstWaveResolved = false;
    private bool secondWaveResolved = false;
    private WDir currentDirection;
    private int castsResolved = 0;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ChaoticFloodAOEDisplay)
        {
            aoes.Add(new(new AOEShapeRect(20.0f, 5.0f, 20.0f), caster.Position, caster.Rotation, WorldState.FutureTime(6.05d), actorID: caster.InstanceID));
            aoesHints.Add(new(new AOEShapeRect(20.0f, 5.0f, 20.0f), caster.Position, caster.Rotation, WorldState.FutureTime(6.05d), Colors.Enemy, false, caster.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ChaoticFloodAOEDisplay)
        {
            aoesHintsDisplayed++;
            if (aoesHints.Count > 0)
            {
                aoesHints.RemoveAt(0);
            }
        }

        if (spell.Action.ID == (uint)AID.ChaoticFloodAOE)
        {
            if (++castsResolved == 2)
            {
                castsResolved = 0;
                if (clockwise != null)
                {
                    currentDirection = clockwise.Value ? new WDir(-currentDirection.Z, currentDirection.X) : new WDir(currentDirection.Z, -currentDirection.X);
                }
            }

            NumCasts++;
            if (aoes.Count > 0)
            {
                aoes.RemoveAt(0);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (clockwise != null && NumCasts < 8)
        {
            hints.Add(clockwise.Value ? "Chaotic Flood: Rotate CW" : "Chaotic Flood: Rotate CCW");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!secondWaveResolved || clockwise == null || NumCasts == 8)
        {
            return;
        }

        Arena.ZoneCircleOutline(Module.Center + currentDirection * 2.0f, 1.0f, Colors.Safe, 2.0f);

        if (NumCasts <= 4)
        {
            var nextDirection = clockwise.Value ? new WDir(-currentDirection.Z, currentDirection.X) : new WDir(currentDirection.Z, -currentDirection.X);
            Arena.ZoneCircleOutline(Module.Center + nextDirection * 2.0f, 1.0f, Colors.Danger, 2.0f);
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (aoesHintsDisplayed < 8)
        {
            return CollectionsMarshal.AsSpan(aoesHints)[..Math.Min(2, aoesHints.Count)];
        }

        return CollectionsMarshal.AsSpan(aoes)[..Math.Min(4, aoes.Count)];
    }

    public override void Update()
    {
        if (!firstWaveResolved && aoes.Count >= 2)
        {
            List<WPos> waymarks = [waymarkA, waymarkB, waymarkC, waymarkD];
            foreach (var waymark in waymarks)
            {
                if (!DMUHelpers.AnyContains(aoes, waymark, 0, 2))
                {
                    safeWaymarks.Add(waymark);
                }
            }

            firstWaveResolved = true;
        }

        if (firstWaveResolved && !secondWaveResolved && aoes.Count >= 4)
        {
            foreach (var waymark in safeWaymarks)
            {
                if (!DMUHelpers.AnyContains(aoes, waymark, 2, 2))
                {
                    var other = waymark;
                    for (var i = 0; i < safeWaymarks.Count; ++i)
                    {
                        if (safeWaymarks[i] != waymark)
                        {
                            other = safeWaymarks[i];
                            break;
                        }
                    }
                    if (other == waymark)
                    {
                        continue;
                    }

                    var otherWaymark = other - Module.Center;
                    clockwise = otherWaymark.X * (waymark - Module.Center).Z - otherWaymark.Z * (waymark - Module.Center).X > 0;
                    currentDirection = (waymark - Module.Center).Normalized();
                    break;
                }
            }
            secondWaveResolved = true;
        }
    }
}

sealed class ChaoticFloodStack(BossModule module) : Components.GenericStackSpread(module)
{
    public int NumCasts = 0;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ChaoticFlood)
        {
            var target = WorldState.Actors.Find(caster.TargetID);
            if (target == null)
            {
                return;
            }
            Stacks.Add(new(target, 6.0f, 8, 8, Module.CastFinishAt(spell, 1.05d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ChaoticFloodStack)
        {
            NumCasts++;

            if (NumCasts == 4)
            {
                Stacks.Clear();
            }

            var activation = WorldState.FutureTime(1.0d);
            var stacks = CollectionsMarshal.AsSpan(Stacks);
            var len = stacks.Length;
            for (var i = 0; i < len; ++i)
            {
                stacks[i].Activation = activation;
            }
        }
    }
}

sealed class MaddeningOrchestra(DMU module) : Components.GenericBaitAway(module, centerAtTarget: true, damageType: AIHints.PredictedDamageType.Raidwide)
{
    private readonly List<Actor> _closest = [with(PartyState.MaxPartySize)];
    private bool active = false;
    private DateTime activation;
    private readonly DateTime[] magicVulnerability = new DateTime[PartyState.MaxPartySize];
    private bool firstWave = false;
    private readonly Actor boss = module.KefkaP5()!;
    private readonly PartyRolesConfig partyConfig = Service.Config.Get<PartyRolesConfig>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();
    private readonly List<(int slot, int prio)> _wave2Baiters = [];

    private static readonly WPos[] wave2BaitSpots = [
        new(94.0f, 99.5f),
        new(100.0f, 107.0f),
        new(106.0f, 101.5f),
    ];

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.MagicVulnerabilityUp)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                magicVulnerability[slot] = status.ExpireAt;
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.MaddeningOrchestra)
        {
            active = true;
            activation = Module.CastFinishAt(spell, 0.9d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.Holy) or ((uint)AID.Flare))
        {
            ++NumCasts;
            activation = WorldState.FutureTime(3.17d);

            if (NumCasts >= 5)
            {
                firstWave = true;
            }
        }
    }

    public override void Update()
    {
        CurrentBaits.Clear();
        _wave2Baiters.Clear();

        if (!active)
        {
            return;
        }

        var targets = DMUHelpers.ClosestPlayers(Raid.WithoutSlot(true, true, true), boss.Position, _closest);
        if (!firstWave)
        {
            foreach (var player in targets)
            { // Tanks & rest of party are hit with different spells, but same size AOEs
                CurrentBaits.Add(new(boss.Position, player, DMUShapes.Circle5, activation));
            }

            return;
        }

        if (targets.Count > 3)
        {
            targets.RemoveRange(3, targets.Count - 3);
        }

        BitMask forbiddenPlayers = default;
        var party = Raid.WithSlot(true, true, true);
        var slotsValid = partyConfig.SlotsPerAssignment(Raid).Length > 0;
        var prioValid = dmuConfig.MaddeningOrchestraPriority.Validate();
        for (var i = 0; i < party.Length; ++i)
        {
            var p = party[i];
            if (magicVulnerability[p.Item1] > WorldState.CurrentTime || p.Item2.Role == Role.Tank)
            {
                forbiddenPlayers.Set(p.Item1);
            }
            else if (!p.Item2.IsDead)
            {
                var prio = slotsValid && prioValid
                    ? dmuConfig.MaddeningOrchestraPriority[partyConfig[Raid.Members[p.Item1].ContentId]]
                    : p.Item1;
                _wave2Baiters.Add((p.Item1, prio));
            }
        }
        _wave2Baiters.Sort((a, b) => a.prio.CompareTo(b.prio));
        foreach (var target in targets)
        {
            CurrentBaits.Add(new(boss.Position, target, DMUShapes.Circle5, activation, forbidden: forbiddenPlayers));
        }

        ForbiddenPlayers = forbiddenPlayers;
    }

    private int Wave2BaitIndex(int slot)
    {
        for (var i = 0; i < _wave2Baiters.Count; ++i)
        {
            if (_wave2Baiters[i].slot == slot)
            {
                return i;
            }
        }
        return -1;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        if (!active || dmuConfig.FinalPhaseStrat == DMUConfig.P5Strategy.P5None)
        {
            return;
        }

        if (!firstWave)
        {
            var slots = partyConfig.SlotsPerAssignment(Raid);
            if (slots.Length == 0)
            {
                return;
            }
            var assignment = partyConfig[Raid.Members[pcSlot].ContentId];
            var spot = dmuConfig.FinalPhaseStrat == DMUConfig.P5Strategy.KefkaBin
                ? assignment switch
                {
                    PartyRolesConfig.Assignment.MT => new WPos(95.5f, 92.0f),
                    PartyRolesConfig.Assignment.OT => new WPos(104.5f, 92.0f),
                    PartyRolesConfig.Assignment.H1 => new WPos(96.0f, 109.0f),
                    PartyRolesConfig.Assignment.H2 => new WPos(104.0f, 109.0f),
                    PartyRolesConfig.Assignment.M1 => new WPos(89.0f, 96.5f),
                    PartyRolesConfig.Assignment.R1 => new WPos(91.0f, 103.5f),
                    PartyRolesConfig.Assignment.M2 => new WPos(111.0f, 96.5f),
                    PartyRolesConfig.Assignment.R2 => new WPos(109.0f, 103.5f),
                    _ => default
                }
                : assignment switch
                {
                    PartyRolesConfig.Assignment.MT => new WPos(95.5f, 92.0f),
                    PartyRolesConfig.Assignment.OT => new WPos(104.5f, 92.0f),
                    PartyRolesConfig.Assignment.R1 => new WPos(89.0f, 93.0f),
                    PartyRolesConfig.Assignment.R2 => new WPos(111.0f, 93.0f),
                    PartyRolesConfig.Assignment.H1 => new WPos(88.0f, 101.0f),
                    PartyRolesConfig.Assignment.H2 => new WPos(112.0f, 101.0f),
                    PartyRolesConfig.Assignment.M1 => new WPos(95.0f, 109.0f),
                    PartyRolesConfig.Assignment.M2 => new WPos(105.0f, 109.0f),
                    _ => default
                };
            if (spot != default)
            {
                Arena.ZoneCircleOutline(spot, 1.5f, Colors.Safe, 2.0f);
            }
            return;
        }

        if (pc.Role == Role.Tank)
        {
            Arena.ZoneCircleOutline(new WPos(100.0f, 91.5f), 1.5f, Colors.Safe, 2.0f);
            return;
        }

        if (!ForbiddenPlayers[pcSlot])
        {
            var idx = Wave2BaitIndex(pcSlot);
            if (idx >= 0 && idx < wave2BaitSpots.Length)
            {
                Arena.ZoneCircleOutline(wave2BaitSpots[idx], 1.5f, Colors.Safe, 2.0f);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (!active || dmuConfig.FinalPhaseStrat == DMUConfig.P5Strategy.P5None)
        {
            return;
        }

        if (!firstWave)
        {
            hints.Add("Spread in role position", false);
            return;
        }

        if (actor.Role == Role.Tank)
        {
            hints.Add("Stack North (Shared TB)", false);
            return;
        }

        if (!ForbiddenPlayers[slot])
        {
            var idx = Wave2BaitIndex(slot);
            var side = idx switch { 0 => "Left", 1 => "Mid", 2 => "Right", _ => "Close" };
            hints.Add($"Bait CLOSE ({side})!", !IsBaitTarget(actor));
        }
        else
        {
            hints.Add("Already hit — Move FAR OUT!", false);
        }
    }
}

sealed class ChaoticFlareTB(DMU module) : Components.GenericBaitStack(module, (uint)AID.ChaoticFlareTB)
{
    public bool active = false;
    private readonly Actor boss = module.KefkaP5()!;
    private readonly DateTime activation = module.WorldState.FutureTime(3.17d);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ChaoticFlareTB)
        {
            NumCasts++;
            active = false;
        }
    }

    public override void Update()
    {
        if (!active)
        {
            return;
        }

        CurrentBaits.Clear();

        var party = Raid.WithSlot(true, true, true);
        BitMask allowedTanks = default;
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var p = ref party[i];

            if (p.Item2.Role == Role.Tank)
            {
                allowedTanks.Set(p.Item1);
            }
        }

        var addedTank = false;

        for (var i = 0; i < len; ++i)
        {
            ref var player = ref party[i];
            var p = player.Item2;

            if (p.IsDead)
            {
                continue;
            }

            if (p.Role == Role.Tank)
            {
                if (!addedTank)
                {
                    CurrentBaits.Add(new(p, boss, DMUShapes.Circle5, activation, ~allowedTanks));
                    addedTank = true;
                }
            }
        }
    }
}

sealed class ChaoticHolyFlareDiffusion(BossModule module) : Components.GenericBaitAway(module, centerAtTarget: true, onlyShowOutlines: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();
    private BitMask flareTargets;
    private BitMask holyTargets;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID is var id && id == (uint)SID.SurpriseHoly)
        {
            CurrentBaits.Add(new(actor, actor, new AOEShapeCircle(6.0f), status.ExpireAt));
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                holyTargets.Set(slot);
            }
        }
        else if (id == (uint)SID.SurpriseFlare)
        {
            CurrentBaits.Add(new(actor, actor, new AOEShapeCircle(25.0f), status.ExpireAt));
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                flareTargets.Set(slot);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.FlareDiffusion) or ((uint)AID.ChaoticHoly))
        {
            NumCasts++;

            if (NumCasts == 2)
            {
                CurrentBaits.Clear();
                flareTargets.Reset();
                holyTargets.Reset();
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (dmuConfig.FinalPhaseStrat == DMUConfig.P5Strategy.P5None || CurrentBaits.Count == 0)
        {
            return;
        }

        if (flareTargets[slot])
        {
            hints.Add("Flare: Run to NORTH WALL!", false);
        }
        else if (holyTargets[slot])
        {
            hints.Add("Holy: Max Melee North + Invuln!", false);
        }
        else
        {
            hints.Add("Move South (away from Flare)", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        if (dmuConfig.FinalPhaseStrat == DMUConfig.P5Strategy.P5None || CurrentBaits.Count == 0)
        {
            return;
        }

        if (flareTargets[pcSlot])
        {
            Arena.ZoneCircleOutline(new WPos(100.0f, 81.5f), 1.5f, Colors.Safe, 2.0f);
        }
        else if (holyTargets[pcSlot])
        {
            Arena.ZoneCircleOutline(new WPos(100.0f, 91.5f), 1.5f, Colors.Safe, 2.0f);
        }
    }
}

// Towers sets ~7.5 seconds apart, towers explosions and tower glows happen at the same time, so remove the tower instance from the list
// No clue why I decided to make a list and everything and check the angle of towers to get an order, you can just get the WPos of towers since it always the same
// and just set the order like that instead, but oh well
sealed class Celestriad(BossModule module) : Components.GenericTowers(module)
{
    private readonly List<(Actor actor, Elements element)> allTowers = []; // Used for the initial setup of the component
    private enum Elements { NONE, ICE, FIRE, THUNDER, NO_ELEMENT }
    private readonly List<Elements> towerOrder = [Elements.NONE, Elements.NONE, Elements.NONE];
    // Starting debuff is the one we care about; it will disappear by the time we get to final tower set so we will just save it forever as it's only necessary for towers
    private readonly Elements[] debuffs = Utils.MakeArray(PartyState.MaxPartySize, Elements.NONE);
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID is var id && id == (uint)OID.IceTower)
        {
            allTowers.Add((actor, Elements.ICE));
        }
        else if (id == (uint)OID.FireTower)
        {
            allTowers.Add((actor, Elements.FIRE));
        }
        else if (id == (uint)OID.ThunderTower)
        {
            allTowers.Add((actor, Elements.THUNDER));
        }

        if (allTowers.Count == 9)
        {
            allTowers.Sort(delegate ((Actor actor, Elements element) a, (Actor actor, Elements element) b)
            {
                var north = Angle.AnglesCardinals[2];
                var xAngle = (a.actor.Position - Arena.Center).ToAngle();
                var yAngle = (b.actor.Position - Arena.Center).ToAngle();

                var xDeg = xAngle.AlmostEqual(north, 0.01f) ? 180f : xAngle.Deg;
                var yDeg = yAngle.AlmostEqual(north, 0.01f) ? 180f : yAngle.Deg;

                return xDeg < yDeg ? 1 : -1;
            });

            // We can use simple logic to solve the order, since elements spawn together in 3s
            towerOrder[0] = allTowers[0].element;
            towerOrder[1] = allTowers[3].element;
            towerOrder[2] = allTowers[6].element;
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID is ((uint)OID.IceTower) or ((uint)OID.FireTower) or ((uint)OID.ThunderTower))
        {
            if (state == (uint)Animations.TowerGlow)
            {
                Towers.Add(new(actor.Position, 3.0f, 2, 2, activation: WorldState.FutureTime(6.1d), actorID: actor.InstanceID));

                if (Towers.Count >= 4)
                {
                    Towers.Sort(delegate (Tower a, Tower b)
                    {
                        var north = Angle.AnglesCardinals[2];
                        var xAngle = (a.Position - Arena.Center).ToAngle();
                        var yAngle = (b.Position - Arena.Center).ToAngle();

                        var xDeg = xAngle.AlmostEqual(north, 0.01f) ? 180f : xAngle.Deg;
                        var yDeg = yAngle.AlmostEqual(north, 0.01f) ? 180f : yAngle.Deg;

                        return xDeg < yDeg ? 1 : -1;
                    });
                }
            }

            if (state == (uint)Animations.TowerExplosion)
            {
                ++NumCasts;
                Towers.RemoveAll(p => p.ActorID == actor.InstanceID);
            }
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var slot = Raid.FindSlot(actor.InstanceID);
        if (slot < 0)
        {
            return;
        }

        if (debuffs[slot] != Elements.NONE)
        {
            return;
        }

        if (status.ID == (uint)SID.IceResistanceDownII)
        {
            debuffs[slot] = Elements.ICE;
        }

        if (status.ID == (uint)SID.FireResistanceDownII)
        {
            debuffs[slot] = Elements.FIRE;
        }

        if (status.ID == (uint)SID.LightningResistanceDownII)
        {
            debuffs[slot] = Elements.THUNDER;
        }

        // If all 6 players have debuffs, we know the final two are the non-debuff players
        var numDebuffs = 0;
        for (var i = 0; i < debuffs.Length; ++i)
        {
            if (debuffs[i] != Elements.NONE)
            {
                ++numDebuffs;
            }
        }
        if (numDebuffs == 6)
        {
            for (var i = 0; i < debuffs.Length; ++i)
            {
                if (debuffs[i] == Elements.NONE)
                {
                    debuffs[i] = Elements.NO_ELEMENT;
                }
            }
        }
    }

    // Used for setting the forbidden soakers to the towers:
    // Example: towerOrder is ICE, FIRE, THUNDER
    // So we know thunder will go to Ice -> Fire -> Thunder
    // So we know fire will go to Thunder -> Ice -> Fire
    // So we know ice will go to Fire -> Thunder -> Ice
    // So every wave of towers is just +1 to their element, and they will end back at their original element
    public override void Update()
    {
        if (towerOrder.Contains(Elements.NONE) || Towers.Count == 0)
        {
            return;
        }

        // Assign each tower to an element index
        var towerElements = new Elements[Towers.Count];
        for (var i = 0; i < Towers.Count; ++i)
        {
            var index = allTowers.Find(t => t.actor.InstanceID == Towers[i].ActorID);
            towerElements[i] = index == default ? Elements.NONE : index.element;
        }

        // Find the dupe element and resolve 1st CCW (= 2nd CW) vs 1st CW without North wrap-around bug
        var dupeElement = Elements.NONE;
        var firstIdx = -1;
        var secondIdx = -1;
        for (var i = 0; i < towerElements.Length && dupeElement == Elements.NONE; ++i)
        {
            for (var k = i + 1; k < towerElements.Length; ++k)
            {
                if (towerElements[i] == towerElements[k])
                {
                    dupeElement = towerElements[i];
                    firstIdx = i;
                    secondIdx = k;
                    break;
                }
            }
        }
        var dupeIndex = -1;
        if (firstIdx >= 0 && secondIdx > firstIdx)
        {
            var a1 = (Towers[firstIdx].Position - Arena.Center).ToAngle();
            var a2 = (Towers[secondIdx].Position - Arena.Center).ToAngle();
            var cw12 = (a1 - a2).Normalized().Deg;
            if (cw12 < 0f)
            {
                cw12 += 360f;
            }

            var cwFirst = cw12 < 180f ? firstIdx : secondIdx;
            var cwSecond = cw12 < 180f ? secondIdx : firstIdx;
            dupeIndex = dmuConfig.FinalPhaseStrat == DMUConfig.P5Strategy.LPDU ? cwFirst : cwSecond;
        }

        // Set up the forbidden players for each tower
        var set = NumCasts / 4;
        for (var i = 0; i < Towers.Count; ++i)
        {
            var tower = Towers[i];
            BitMask forbiddenPlayers = default;

            for (var k = 0; k < debuffs.Length; ++k)
            {
                var playerDebuff = debuffs[k];
                if (i == dupeIndex)
                {
                    if (playerDebuff != Elements.NO_ELEMENT)
                    {
                        forbiddenPlayers.Set(k);
                    }
                }
                else
                {
                    if (playerDebuff == Elements.NO_ELEMENT)
                    {
                        forbiddenPlayers.Set(k);
                        continue;
                    }

                    var targetElement = towerOrder[(towerOrder.IndexOf(playerDebuff) + set + 1) % 3];
                    if (targetElement != towerElements[i])
                    {
                        forbiddenPlayers.Set(k);
                    }
                }
            }
            tower.ForbiddenSoakers = forbiddenPlayers;
            Towers[i] = tower;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (Towers.Count == 0 || towerOrder.Contains(Elements.NONE))
        {
            return;
        }

        var debuff = debuffs[slot];
        if (debuff == Elements.NONE)
        {
            return;
        }

        if (debuff == Elements.NO_ELEMENT)
        {
            hints.Add(dmuConfig.FinalPhaseStrat == DMUConfig.P5Strategy.LPDU
                ? "No Debuff -> 1st CW of double element"
                : "No Debuff -> 2nd CW (1st CCW) of double element", false);
        }
        else
        {
            var set = NumCasts / 4;
            var targetElement = towerOrder[(towerOrder.IndexOf(debuff) + set + 1) % 3];
            hints.Add($"Soak {targetElement} tower (1st CW if doubled)", false);
        }
    }
}

sealed class CatastrophicChoice(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> aoes = [];
    private bool? isOut;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.CatastrophicChoiceQuake)
        {
            aoes.Add(new(new AOEShapeCircle(10.0f), caster.Position, default, Module.CastFinishAt(spell, 0.8d)));
            isOut = true;
        }

        if (spell.Action.ID == (uint)AID.CatastrophicChoiceTornado)
        {
            aoes.Add(new(new AOEShapeDonut(10.0f, 40.0f), caster.Position, default, Module.CastFinishAt(spell, 0.8d)));
            isOut = false;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.Quake) or ((uint)AID.Tornado))
        {
            NumCasts++;
            if (aoes.Count > 0)
            {
                aoes.RemoveAt(0);
            }
            if (aoes.Count == 0)
            {
                isOut = null;
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (isOut != null)
        {
            hints.Add(isOut.Value
                ? "Catastrophic Choice: OUT (outer edge of tower)"
                : "Catastrophic Choice: IN (inner edge of tower)");
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        return CollectionsMarshal.AsSpan(aoes);
    }
}

sealed class StrayApocalypse(BossModule module) : Components.Exaflare(module, 6f)
{
    private readonly List<AOEInstance> currentAOEs = [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.StrayApocalypseExaFlareCast)
        {
            Lines.Add(new(caster.Position, 7.071f * spell.Rotation.ToDirection(), Module.CastFinishAt(spell), 0.5f, 7, 7));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.StrayApocalypseExaFlareCast) or
            ((uint)AID.StrayApocalypseExaFlare))
        {
            ++NumCasts;
            var count = Lines.Count;
            var pos = caster.Position;

            for (var i = 0; i < count; ++i)
            {
                var line = Lines[i];
                if (line.Next.AlmostEqual(pos, 1f))
                {
                    AdvanceLine(line, pos);
                    if (line.ExplosionsLeft == 0)
                    {
                        Lines.RemoveAt(i);
                    }

                    return;
                }
            }
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        currentAOEs.Clear();

        var numLines = Math.Min(4, Lines.Count);
        for (var i = 0; i < numLines; ++i)
        {
            var line = Lines[i];
            var pos = line.Next;
            var time = line.NextExplosion;

            for (var k = 0; k < line.ExplosionsLeft; ++k)
            {
                currentAOEs.Add(new(Shape, pos.Quantized(), line.Rotation, time, k == 0 ? ImminentColor : FutureColor));
                pos += line.Advance;
                time = time.AddSeconds(line.TimeToMove);
            }
        }

        return CollectionsMarshal.AsSpan(currentAOEs);
    }
}

sealed class StrayEntropy(BossModule module) : Components.UniformStackSpread(module, 0f, 5.0f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.StrayEntropyCast)
        {
            foreach (var p in Raid.WithoutSlot())
            {
                Spreads.Add(new(p, 5.0f, Module.CastFinishAt(spell, 0.9d)));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.StrayEntropySpread)
        {
            Spreads.Clear();
        }
    }
}

sealed class P5ForsakenRaidWide(BossModule module) : Components.RaidwideCast(module, (uint)AID.ForsakenCast);

sealed class P5ForsakenRepeat(BossModule module) : Components.RaidwideInstant(module, (uint)AID._Ability_Forsaken2)
{
    private int stacks;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.ForsakenBonds && ++stacks < 4)
        {
            Activation = WorldState.FutureTime(3.05d);
        }
    }
}

sealed class P5Enrage(BossModule module) : Components.RaidwideCast(module, (uint)AID._Ability_ForsakenNull, "Enrage");

// TODO update to use MapEffects maybe?
sealed class P5ForsakenGround(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ForsakenGround, new AOEShapeCircle(8.0f))
{
    private readonly List<AOEInstance> aoes = [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ForsakenGround)
        {
            aoes.Add(new(new AOEShapeCircle(8.0f), caster.Position, default, Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ForsakenGround)
        {
            NumCasts++;
            if (aoes.Count > 0)
            {
                var aoeIndex = aoes.FindIndex(a => a.ActorID == caster.InstanceID && a.Color != Colors.Danger);
                if (aoeIndex >= 0)
                {
                    var aoe = aoes[aoeIndex];
                    aoe.Color = Colors.Danger;
                    aoe.Activation = default;
                    aoes[aoeIndex] = aoe;
                }
            }
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (state == 0x00080004u)
        {
            aoes.Clear();
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        return CollectionsMarshal.AsSpan(aoes);
    }
}

sealed class P5ForsakenBait(BossModule module) : Components.GenericAOEs(module, (uint)AID.ForsakenAOEBait)
{
    private readonly List<AOEInstance> aoes = [];
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();
    private readonly P5ForsakenGround? ground = module.FindComponent<P5ForsakenGround>();
    private int castingCount;

    private static readonly WPos[] cwStackSpots = [
        new(94.0f, 106.0f),  // SW (4)
        new(94.0f, 94.0f),   // NW (1)
        new(106.0f, 94.0f),  // NE (2)
        new(106.0f, 106.0f), // SE (3)
    ];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ForsakenAOEBait)
        {
            aoes.Add(new(DMUShapes.Circle8, caster.Position, default, Module.CastFinishAt(spell), actorID: caster.InstanceID));
            ++castingCount;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ForsakenAOEBait)
        {
            ++NumCasts;
            if (castingCount > 0)
            {
                --castingCount;
            }
            var idx = aoes.FindIndex(a => a.ActorID == caster.InstanceID && a.Color != Colors.Danger);
            if (idx >= 0)
            {
                aoes[idx] = aoes[idx] with { Color = Colors.Danger, Activation = default };
            }
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (state == 0x00080004u)
        {
            aoes.Clear();
            castingCount = 0;
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(aoes);

    private WPos CurrentSafeSpot()
    {
        if (NumCasts == 0 && castingCount == 0)
        {
            return new WPos(100.0f, 113.5f);
        }

        var idx = castingCount > 0 ? Math.Min(NumCasts, cwStackSpots.Length - 1) : Math.Clamp(NumCasts - 1, 0, cwStackSpots.Length - 1);
        for (var step = 0; step < cwStackSpots.Length; ++step)
        {
            var candidate = cwStackSpots[(idx + step) % cwStackSpots.Length];
            var blocked = DMUHelpers.AnyContains(aoes, candidate);
            if (!blocked && ground != null)
            {
                var gAoes = ground.ActiveAOEs(0, default!);
                for (var g = 0; g < gAoes.Length; ++g)
                {
                    if (gAoes[g].Check(candidate))
                    {
                        blocked = true;
                        break;
                    }
                }
            }
            if (!blocked)
            {
                return candidate;
            }
        }

        return cwStackSpots[idx];
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (dmuConfig.FinalPhaseStrat != DMUConfig.P5Strategy.KefkaBin || NumCasts >= 4 && castingCount == 0)
        {
            return;
        }

        if (NumCasts == 0 && castingCount == 0)
        {
            hints.Add("Bait 1st AoE South (C)", false);
        }
        else if (castingCount > 0)
        {
            hints.Add("Move to green (CW) & stack!", false);
        }
        else
        {
            hints.Add("STAY here to bait next AoE!", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (dmuConfig.FinalPhaseStrat != DMUConfig.P5Strategy.KefkaBin || NumCasts >= 4 && castingCount == 0)
        {
            return;
        }

        Arena.ZoneCircleOutline(CurrentSafeSpot(), 1.5f, Colors.Safe, 2.0f);
    }
}

sealed class P5ForsakenStack(BossModule module) : Components.StackWithIcon(module, (uint)IconID.StackShare, (uint)AID.ForsakenBonds, 6.0f, 5.1f, 8, 8);

/*
    ForsakenAOEBait = 47928, // Helper->self, 5.0s cast, range 8 circle - Bait puddle
    ForsakenBonds = 47929, // Helper->players, no cast, range 6 circle - Stack
 */

// TODO
//  7. Fix timeline upon entering P5
