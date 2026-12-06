using Lumina.Extensions;

namespace BossMod.Dawntrail.Ultimate.DMU;

sealed class AeroIIIAssault(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.AeroIIIAssault, 15f);

sealed class TheDecisiveBattle(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _closest = [with(PartyState.MaxPartySize)];
    private Actor? chaosBoss;
    private Actor? exDeathBoss;
    private readonly PartyRolesConfig partyConfig = Service.Config.Get<PartyRolesConfig>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (chaosBoss == null || exDeathBoss == null || partyConfig.SlotsPerAssignment(Raid).Length == 0)
            return;
        if (AssignedBoss(assignment) is { CastInfo: { } cast } boss)
            hints.AddForbiddenZone(new SDInvertedCircle(boss.Position, 1.25f), Module.CastFinishAt(cast));
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (chaosBoss == null || exDeathBoss == null)
        {
            return;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return;
        }

        var assignment = partyConfig[Raid.Members[slot].ContentId];
        hints.Add(AssignedBoss(assignment) == chaosBoss ? "Stand close to Chaos" : "Stand away from Chaos", false);
    }

    private Actor? AssignedBoss(PartyRolesConfig.Assignment assignment)
    {
        if (dmuConfig.YarnPirenStrategy)
            return assignment switch
            {
                PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 => chaosBoss,
                PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2 => exDeathBoss,
                _ => null
            };
        return dmuConfig.P3DecisiveBattleSwapTanks
            ? assignment switch
            {
                PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 => chaosBoss,
                PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2 => exDeathBoss,
                _ => null
            }
            : assignment switch
            {
                PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 => chaosBoss,
                PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2 => exDeathBoss,
                _ => null
            };
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (chaosBoss == null || exDeathBoss == null)
        {
            return;
        }

        var party = Raid.WithoutSlot();
        var players = DMUHelpers.ClosestPlayers(party, chaosBoss.Position, _closest, 4);
        foreach (var player in players)
        {
            Arena.AddLine(chaosBoss.Position, player.Position, Colors.Danger);
        }

        players = DMUHelpers.ClosestPlayers(party, exDeathBoss.Position, _closest, 4);
        foreach (var player in players)
        {
            Arena.AddLine(exDeathBoss.Position, player.Position, Colors.Danger);
        }

        foreach (var (_, player) in Raid.WithSlot(true, true, true))
        {
            Arena.Actor(player, player == pc ? Colors.PC : Colors.PlayerGeneric, true);
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return;
        }

        var assignment = partyConfig[Raid.Members[pcSlot].ContentId];
        if (AssignedBoss(assignment) is { } boss)
            Arena.ZoneCircleOutline(boss.Position, 1.25f, Colors.Safe, 2.0f);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.TheDecisiveBattle)
        {
            chaosBoss = caster;
        }

        if (spell.Action.ID == (uint)AID.TheDecisiveBattle1)
        {
            exDeathBoss = caster;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is ((uint)AID.TheDecisiveBattle) or ((uint)AID.TheDecisiveBattle1))
        {
            chaosBoss = null;
            exDeathBoss = null;
        }
    }
}

sealed class BowelsOfAgony(BossModule module) : Components.RaidwideCast(module, (uint)AID.BowelsOfAgony);

sealed class Crystals(BossModule module) : BossComponent(module)
{
    public List<(Actor actor, uint colour)> crystals = [];
    public List<(Actor actor, uint colour)> crystalsStored = []; // Used as a reference point for where the crystals were for easier hint logic
    public List<(Actor actor, ActorStatus debuff)> debuffPlayers = [];

    public (Actor actor, uint colour) StoredCrystal(uint oid)
    {
        var count = crystalsStored.Count;
        for (var i = 0; i < count; ++i)
        {
            if (crystalsStored[i].actor.OID == oid)
                return crystalsStored[i];
        }
        return default;
    }

    private readonly List<(Actor actor, ActorStatus debuff)> _debuffBuffer = [with(2)];

    public List<(Actor actor, ActorStatus debuff)> DebuffPlayers(uint sid)
    {
        var result = _debuffBuffer;
        result.Clear();
        var count = debuffPlayers.Count;
        for (var i = 0; i < count && result.Count < 2; ++i)
        {
            if (debuffPlayers[i].debuff.ID == sid)
                result.Add(debuffPlayers[i]);
        }
        return result;
    }

    public Element nextElement = Element.None;
    public enum Element { None, Water, Fire, Wind }

    public bool YarnPosition(PartyRolesConfig.Assignment assignment, out WPos position)
    {
        position = default;
        var water = crystalsStored.FirstOrNull(c => c.actor.OID == (uint)OID.WaterP3);
        var wind = crystalsStored.FirstOrNull(c => c.actor.OID == (uint)OID.WindP3);
        if (water == null || wind == null || crystalsStored.Count != 3)
            return false;
        var toWater = (water.Value.actor.Position - Module.Center).Normalized();
        var toWind = (wind.Value.actor.Position - Module.Center).Normalized();
        // Yarn diagrams 134/136 keep these groups fixed for both elements; the crystal axes also handle mirroring.
        position = assignment switch
        {
            PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2 => Module.Center + toWind * 7f,
            PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 => Module.Center + toWind * 19.5f,
            PartyRolesConfig.Assignment.R1 => Module.Center + toWater * 16f - toWind * 7f,
            PartyRolesConfig.Assignment.R2 => Module.Center + toWater * 16f + toWind * 7f,
            _ => default
        };
        return position != default;
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.DynamicFluid)
        {
            debuffPlayers.Add((actor, status));
        }

        if (status.ID == (uint)SID.Entropy)
        {
            debuffPlayers.Add((actor, status));
        }

        if (debuffPlayers.Count == 4)
        {
            debuffPlayers.Sort((a, b) => a.debuff.ExpireAt.CompareTo(b.debuff.ExpireAt));
            if (debuffPlayers[0].debuff.ID == (uint)SID.DynamicFluid)
            {
                nextElement = Element.Water;
            }
            else
            {
                nextElement = Element.Fire;
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is ((uint)SID.DynamicFluid) or ((uint)SID.Entropy))
        {
            debuffPlayers.RemoveAll(d => d.actor == actor);
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.FireP3)
        {
            crystals.Add((actor, Colors.Enemy));
        }

        if (actor.OID == (uint)OID.WaterP3)
        {
            crystals.Add((actor, Color.FromRGBA(0x268BD280).ABGR));
        }

        if (actor.OID == (uint)OID.WindP3)
        {
            crystals.Add((actor, Colors.Safe));
        }

        if (crystals.Count == 3)
        {
            crystalsStored = [.. crystals];
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.FireP3)
        {
            crystals.RemoveAll(c => c.actor == actor);
            nextElement = Element.Water;
        }

        if (actor.OID == (uint)OID.WaterP3)
        {
            crystals.RemoveAll(c => c.actor == actor);
            nextElement = Element.Fire;
        }

        if (actor.OID == (uint)OID.WindP3)
        {
            crystals.RemoveAll(c => c.actor == actor);
            nextElement = Element.None;
        }

        if (crystals.Count == 1)
        {
            nextElement = Element.Wind;
        }
    }

    public WPos ClampToArena(WPos pos)
    {
        var off = pos - Module.Center;
        var maxR = Module.Arena.Bounds.Radius - 1.5f;
        return off.LengthSq() > maxR * maxR ? Module.Center + off.Normalized() * maxR : pos;
    }

    public WPos KefkaBinRangedCrystalSpot(WPos crystalPos, bool isR1)
    {
        var dir = (crystalPos - Module.Center).Normalized();
        var pos = isR1
            ? crystalPos + dir * 4.5f + dir.OrthoR() * 2.5f
            : crystalPos + dir * 3.5f + dir.OrthoL() * 4.5f;
        return ClampToArena(pos);
    }

    public bool HasDebuff(Actor player, uint sid)
    {
        var list = DebuffPlayers(sid);
        for (var i = 0; i < list.Count; ++i)
        {
            if (list[i].actor == player)
                return true;
        }
        return false;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var (actor, colour) in crystals)
        {
            Arena.ZoneCircle(actor.Position, 1, colour);
        }
    }
}

sealed class ThunderIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderIII, new AOEShapeCircle(15.0f));

sealed class WaterCrystal(BossModule module) : Components.GenericBaitProximity(module)
{
    private readonly Crystals? crystals = module.FindComponent<Crystals>();
    private readonly List<Actor> _closest = [with(PartyState.MaxPartySize)];
    private readonly PartyRolesConfig partyConfig = Service.Config.Get<PartyRolesConfig>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Tsunami)
        {
            if (crystals == null)
            {
                return;
            }

            NumCasts++;
        }
    }

    public override void Update()
    {
        CurrentBaits.Clear();

        if (crystals == null || crystals.crystals.Count == 0)
        {
            return;
        }

        if (crystals.nextElement != Crystals.Element.Water)
        {
            return;
        }

        var waterCrystal = crystals.crystals.FirstOrNull(c => c.actor.OID == (uint)OID.WaterP3);
        if (waterCrystal == null)
        {
            return;
        }

        var players = DMUHelpers.ClosestPlayers(Raid.WithoutSlot(), waterCrystal.Value.actor.Position, _closest, 2);
        for (var i = 0; i < players.Count; ++i)
        {
            CurrentBaits.Add(new(players[i], DMUShapes.Circle5));
        }

        var debuffPlayers = crystals.DebuffPlayers((uint)SID.DynamicFluid);
        if (debuffPlayers.Count < 2)
        {
            return;
        }

        for (var i = 0; i < 2; ++i)
        {
            CurrentBaits.Add(new(debuffPlayers[i].actor, DMUShapes.Donut4_10));
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        hints.Add($"Element: {crystals?.nextElement}");
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (dmuConfig.YarnPirenStrategy || dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.CrystalsNone || crystals == null || crystals.crystalsStored.Count != 3)
        {
            return;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return;
        }

        var assignment = partyConfig[Raid.Members[slot].ContentId];
        if (dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.KefkaBinLB3)
        {
            hints.Add(assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2
                ? "Bait Water crystal (spread from co-ranged)"
                : "Stack at Wind crystal", false);
        }
        else if (dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.LPDU)
        {
            hints.Add(assignment is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2
                ? "Bait Water crystal"
                : assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2
                    ? "Wait at Fire crystal"
                    : "Stack at Wind crystal", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        DrawSafeSpots(pcSlot, pc, Arena.ZoneCircleOutline);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (dmuConfig.YarnPirenStrategy)
        {
            if (crystals?.nextElement == Crystals.Element.Water && crystals.YarnPosition(assignment, out var position))
                hints.AddForbiddenZone(new SDInvertedCircle(position, 1f), crystals.debuffPlayers.Where(p => p.debuff.ID == (uint)SID.DynamicFluid).Select(p => p.debuff.ExpireAt).DefaultIfEmpty(WorldState.CurrentTime).Min());
            return; // Yarn intentionally takes the elemental hits; generic bait avoidance would prevent the prescribed route.
        }
        base.AddAIHints(slot, actor, assignment, hints);
        if (assignment == PartyRolesConfig.Assignment.Unassigned || crystals?.nextElement != Crystals.Element.Water)
            return;
        List<ShapeDistance> safeSpots = [];
        DrawSafeSpots(slot, actor, (position, radius, color, _) =>
        {
            if (color == Colors.Safe)
                safeSpots.Add(new SDCircle(position, radius));
        });
        if (safeSpots.Count > 0)
            hints.AddForbiddenZone(new SDInvertedUnion([.. safeSpots]), default);
    }

    private void DrawSafeSpots(int pcSlot, Actor pc, Action<WPos, float, uint, float> add)
    {
        if (!dmuConfig.YarnPirenStrategy && dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.CrystalsNone)
        {
            return;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return;
        }
        var assignment = partyConfig[Raid.Members[pcSlot].ContentId];

        if (crystals == null || crystals.crystalsStored.Count != 3)
        {
            return;
        }

        if (dmuConfig.YarnPirenStrategy)
        {
            if (crystals.YarnPosition(assignment, out var position))
                add(position, 1f, Colors.Safe, 2f);
            return;
        }

        var waterCrystal = crystals.StoredCrystal((uint)OID.WaterP3);
        var fireCrystal = crystals.StoredCrystal((uint)OID.FireP3);
        var windCrystal = crystals.StoredCrystal((uint)OID.WindP3);
        if (waterCrystal.actor == null || fireCrystal.actor == null || windCrystal.actor == null)
        {
            return;
        }

        if (dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.KefkaBinLB3)
        {
            if (assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2)
            {
                var spot = crystals.KefkaBinRangedCrystalSpot(waterCrystal.actor.Position, assignment == PartyRolesConfig.Assignment.R1);
                add(spot, 1.5f, Colors.Safe, 2.0f);
            }
            else
            {
                add(windCrystal.actor.Position, 1.5f, Colors.Safe, 2.0f);
            }
            return;
        }

        if (assignment == PartyRolesConfig.Assignment.H1)
        {
            add(waterCrystal.actor.Position, 1.5f, Colors.Safe, 2.0f);
        }

        if (assignment == PartyRolesConfig.Assignment.H2)
        {
            add(Module.Center + (waterCrystal.actor.Position - Module.Center).Normalized() * 3.5f, 1.5f, Colors.Safe, 2.0f);
        }

        if (assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2)
        {
            add(fireCrystal.actor.Position, 1.5f, Colors.Safe, 2.0f);
        }

        if (assignment is PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 or
            PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT)
        {
            add(windCrystal.actor.Position, 1.5f, Colors.Safe, 2.0f);
        }
    }
}

sealed class FireCrystal(BossModule module) : Components.GenericBaitProximity(module)
{
    private readonly Crystals? crystals = module.FindComponent<Crystals>();
    private readonly List<Actor> _closest = [with(PartyState.MaxPartySize)];
    private readonly PartyRolesConfig partyConfig = Service.Config.Get<PartyRolesConfig>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Inferno)
        {
            if (crystals == null)
            {
                return;
            }

            NumCasts++;
        }
    }

    public override void Update()
    {
        CurrentBaits.Clear();

        if (crystals == null || crystals.crystals.Count == 0)
        {
            return;
        }

        if (crystals.nextElement != Crystals.Element.Fire)
        {
            return;
        }

        var fireCrystal = crystals.crystals.FirstOrNull(c => c.actor.OID == (uint)OID.FireP3);
        if (fireCrystal == null)
        {
            return;
        }

        var players = DMUHelpers.ClosestPlayers(Raid.WithoutSlot(), fireCrystal.Value.actor.Position, _closest, 2);
        for (var i = 0; i < players.Count; ++i)
        {
            CurrentBaits.Add(new(players[i], DMUShapes.Donut4_10));
        }

        var debuffPlayers = crystals.DebuffPlayers((uint)SID.Entropy);
        if (debuffPlayers.Count < 2)
        {
            return;
        }

        for (var i = 0; i < 2; ++i)
        {
            CurrentBaits.Add(new(debuffPlayers[i].actor, DMUShapes.Circle5));
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        hints.Add($"Element: {crystals?.nextElement}");
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (dmuConfig.YarnPirenStrategy || dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.CrystalsNone || crystals == null || crystals.crystalsStored.Count != 3)
        {
            return;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return;
        }

        var assignment = partyConfig[Raid.Members[slot].ContentId];
        if (dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.KefkaBinLB3)
        {
            if (assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2)
            {
                hints.Add("Bait Fire crystal (spread from co-ranged)", false);
            }
            else if (crystals.HasDebuff(actor, (uint)SID.Entropy))
            {
                hints.Add("Entropy: Spread ~6y from Wind stack!");
            }
            else
            {
                hints.Add("Stack at Wind crystal", false);
            }
        }
        else if (dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.LPDU)
        {
            hints.Add(assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2
                ? "Bait Fire crystal"
                : assignment is PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.H2
                    ? "Wait at Water crystal"
                    : "Spread near Wind crystal", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        DrawSafeSpots(pcSlot, pc, Arena.ZoneCircleOutline);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (dmuConfig.YarnPirenStrategy)
        {
            if (crystals?.nextElement == Crystals.Element.Fire && crystals.YarnPosition(assignment, out var position))
                hints.AddForbiddenZone(new SDInvertedCircle(position, 1f), crystals.debuffPlayers.Where(p => p.debuff.ID == (uint)SID.Entropy).Select(p => p.debuff.ExpireAt).DefaultIfEmpty(WorldState.CurrentTime).Min());
            return; // Yarn intentionally takes the elemental hits; generic bait avoidance would prevent the prescribed route.
        }
        base.AddAIHints(slot, actor, assignment, hints);
        if (assignment == PartyRolesConfig.Assignment.Unassigned || crystals?.nextElement != Crystals.Element.Fire)
            return;
        List<ShapeDistance> safeSpots = [];
        DrawSafeSpots(slot, actor, (position, radius, color, _) =>
        {
            if (color == Colors.Safe)
                safeSpots.Add(new SDCircle(position, radius));
        });
        if (safeSpots.Count > 0)
            hints.AddForbiddenZone(new SDInvertedUnion([.. safeSpots]), default);
    }

    private void DrawSafeSpots(int pcSlot, Actor pc, Action<WPos, float, uint, float> add)
    {
        if (!dmuConfig.YarnPirenStrategy && dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.CrystalsNone)
        {
            return;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return;
        }
        var assignment = partyConfig[Raid.Members[pcSlot].ContentId];

        if (crystals == null || crystals.crystalsStored.Count != 3)
        {
            return;
        }

        if (dmuConfig.YarnPirenStrategy)
        {
            if (crystals.YarnPosition(assignment, out var position))
                add(position, 1f, Colors.Safe, 2f);
            return;
        }

        var waterCrystal = crystals.StoredCrystal((uint)OID.WaterP3);
        var fireCrystal = crystals.StoredCrystal((uint)OID.FireP3);
        var windCrystal = crystals.StoredCrystal((uint)OID.WindP3);
        if (waterCrystal.actor == null || fireCrystal.actor == null || windCrystal.actor == null)
        {
            return;
        }

        if (dmuConfig.P3Crystals == DMUConfig.P3CrystalsStrategy.KefkaBinLB3)
        {
            if (assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2)
            {
                var spot = crystals.KefkaBinRangedCrystalSpot(fireCrystal.actor.Position, assignment == PartyRolesConfig.Assignment.R1);
                add(spot, 1.5f, Colors.Safe, 2.0f);
                return;
            }

            if (crystals.HasDebuff(pc, (uint)SID.Entropy))
            {
                var toCenter = (Module.Center - windCrystal.actor.Position).Normalized();
                var offset = pc.Class.IsSupport() ? toCenter.OrthoR() * 6.5f : toCenter.OrthoL() * 6.5f;
                add(crystals.ClampToArena(windCrystal.actor.Position + offset), 1.5f, Colors.Safe, 2.0f);
                return;
            }

            add(windCrystal.actor.Position, 1.5f, Colors.Safe, 2.0f);
            return;
        }

        if (assignment == PartyRolesConfig.Assignment.H1)
        {
            add(waterCrystal.actor.Position, 1.5f, Colors.Safe, 2.0f);
        }

        if (assignment == PartyRolesConfig.Assignment.H2)
        {
            add(Module.Center + (waterCrystal.actor.Position - Module.Center).Normalized() * 3.5f, 1.5f, Colors.Safe, 2.0f);
        }

        if (assignment is PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2)
        {
            add(fireCrystal.actor.Position, 1.5f, Colors.Safe, 2.0f);
        }

        if (assignment is PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2)
        {
            add(windCrystal.actor.Position + (windCrystal.actor.Position - Module.Center).Normalized().OrthoL() * 2.5f, 1.0f, Colors.Safe, 2.0f);
        }

        if (assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT)
        {
            add(windCrystal.actor.Position + (windCrystal.actor.Position - Module.Center).Normalized().OrthoR() * 2.5f, 1.0f, Colors.Safe, 2.0f);
        }
    }
}

sealed class LongitudinalLatitudinalImplosion(BossModule module) : Components.GenericAOEs(module, (uint)AID.Shockwave)
{
    private readonly List<AOEInstance> aoes = [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.LongitudinalImplosion)
        {
            aoes.Add(new(new AOEShapeCone(40, 45.Degrees()), spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell)));
            aoes.Add(new(new AOEShapeCone(40, 45.Degrees()), spell.LocXZ, spell.Rotation + 180.Degrees(), Module.CastFinishAt(spell)));
            aoes.Add(new(new AOEShapeCone(40, 45.Degrees()), spell.LocXZ, spell.Rotation + 90.Degrees(), Module.CastFinishAt(spell)));
            aoes.Add(new(new AOEShapeCone(40, 45.Degrees()), spell.LocXZ, spell.Rotation - 90.Degrees(), Module.CastFinishAt(spell)));
        }

        if (spell.Action.ID == (uint)AID.LatitudinalImplosion)
        {
            aoes.Add(new(new AOEShapeCone(40, 45.Degrees()), spell.LocXZ, spell.Rotation + 90.Degrees(), Module.CastFinishAt(spell)));
            aoes.Add(new(new AOEShapeCone(40, 45.Degrees()), spell.LocXZ, spell.Rotation - 90.Degrees(), Module.CastFinishAt(spell)));
            aoes.Add(new(new AOEShapeCone(40, 45.Degrees()), spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell)));
            aoes.Add(new(new AOEShapeCone(40, 45.Degrees()), spell.LocXZ, spell.Rotation + 180.Degrees(), Module.CastFinishAt(spell)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Shockwave)
        {
            ++NumCasts;
            if (aoes.Count > 0)
            {
                aoes.RemoveAt(0);
            }
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        return CollectionsMarshal.AsSpan(aoes)[..Math.Min(2, aoes.Count)];
    }
}

sealed class ThunderIIITB(BossModule module) : Components.BaitAwayCast(module, (uint)AID.ThunderIIITBCast, new AOEShapeCircle(5.0f), true)
{
    private Actor? boss = null;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ThunderIIITBCast)
        {
            boss = caster;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ThunderIIITB)
        {
            NumCasts++;
            if (NumCasts == 2)
            {
                boss = null;
            }
        }
    }

    public override void Update()
    {
        CurrentBaits.Clear();

        if (boss == null)
        {
            return;
        }

        Actor? player = null;
        var bestDistSq = float.MaxValue;
        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            var d = (party[i].Position - boss.Position).LengthSq();
            if (d < bestDistSq)
            {
                bestDistSq = d;
                player = party[i];
            }
        }
        if (player == null)
        {
            return;
        }

        CurrentBaits.Add(new(boss, player, DMUShapes.Circle5));
    }
}

sealed class UmbraSmash(BossModule module) : Components.GenericBaitProximity(module)
{
    private readonly Crystals? crystals = module.FindComponent<Crystals>();
    private readonly PartyRolesConfig partyConfig = Service.Config.Get<PartyRolesConfig>();
    private bool castStarted = false;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.UmbraSmash)
        {
            castStarted = true;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.UmbraSmash)
        {
            ++NumCasts;
            CurrentBaits.Clear();
        }
    }

    public override void Update()
    {
        if (crystals == null || crystals.crystals.Count != 1)
        {
            return;
        }

        if (castStarted)
        {
            return;
        }

        CurrentBaits.Clear();

        var chaosBosses = Module.Enemies((uint)OID.Chaos);
        var chaosBoss = chaosBosses.Count != 0 ? chaosBosses[0] : null;
        if (chaosBoss == null)
        {
            return;
        }

        Actor? player = null;
        var worstDistSq = float.MinValue;
        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            var d = (party[i].Position - chaosBoss.Position).LengthSq();
            if (d >= worstDistSq)
            {
                worstDistSq = d;
                player = party[i];
            }
        }
        if (player == null)
        {
            return;
        }

        CurrentBaits.Add(new(player, DMUShapes.Circle15));
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (crystals == null || crystals.crystals.Count != 1)
        {
            return;
        }

        if (castStarted)
        {
            hints.Add("Stack behind Exdeath for Vacuum Wave + Tank LB3", false);
            return;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length > 0 && partyConfig[Raid.Members[slot].ContentId] == PartyRolesConfig.Assignment.R1)
        {
            hints.Add("Bait Umbra Smash opposite Wind crystal", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        DrawSafeSpots(pcSlot, pc, Arena.ZoneCircleOutline);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (assignment == PartyRolesConfig.Assignment.Unassigned)
            return;
        List<ShapeDistance> safeSpots = [];
        DrawSafeSpots(slot, actor, (position, radius, color, _) =>
        {
            if (color == Colors.Safe)
                safeSpots.Add(new SDCircle(position, radius));
        });
        if (safeSpots.Count > 0)
            hints.AddForbiddenZone(new SDInvertedUnion([.. safeSpots]), default);
    }

    private void DrawSafeSpots(int pcSlot, Actor pc, Action<WPos, float, uint, float> add)
    {
        if (crystals == null || crystals.crystals.Count != 1)
        {
            return;
        }

        if (castStarted)
        {
            return;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return;
        }
        var assignment = partyConfig[Raid.Members[pcSlot].ContentId];

        var windCrystal = crystals.StoredCrystal((uint)OID.WindP3);
        if (windCrystal.actor == null)
        {
            return;
        }

        if (assignment == PartyRolesConfig.Assignment.R1)
        {
            add(Arena.Center - (windCrystal.actor.Position - Arena.Center).Normalized() * 19.0f, 1.0f, Colors.Safe, 2.0f);
        }
    }
}

sealed class UltimaBlaster(BossModule module) : Components.RaidwideInstant(module, (uint)AID.UltimaBlaster);

sealed class UltimaBlasterLimitCut(BossModule module) : Components.GenericBaitAway(module)
{
    private WPos startPosition;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        foreach (var bait in ActiveBaitsOn(actor))
            hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center + (Arena.Center - bait.Source.Position).Normalized().Rotate(angleRotate * 0.5f) * 19f, 0.75f), bait.Activation);
    }
    private Angle angleRotate;
    private readonly int[] orbNumbers = Utils.MakeArray(8, -1);
    private readonly DateTime[] orbActivations = new DateTime[8];
    private bool baitsBuilt;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.UltimaBlaster)
        {
            if (startPosition == default)
            {
                startPosition = caster.Position;
            }
            else if (angleRotate == default)
            {
                angleRotate = (startPosition - Arena.Center).OrthoL().Dot(caster.Position - Arena.Center) > 0 ? -45.Degrees() : 45.Degrees();
                RebuildBaits();
            }
        }

        if (spell.Action.ID == (uint)AID.UltimaBlasterBait)
        {
            NumCasts++;
            if (CurrentBaits.Count > 0)
            {
                CurrentBaits.RemoveAt(0);
            }
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        var orbNumber = iconID switch
        {
            (uint)IconID.OrbNumber1 => 0,
            (uint)IconID.OrbNumber2 => 1,
            (uint)IconID.OrbNumber3 => 2,
            (uint)IconID.OrbNumber4 => 3,
            (uint)IconID.OrbNumber5 => 4,
            (uint)IconID.OrbNumber6 => 5,
            (uint)IconID.OrbNumber7 => 6,
            (uint)IconID.OrbNumber8 => 7,
            _ => -1
        };

        if (orbNumber >= 0)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                orbNumbers[slot] = orbNumber;
                orbActivations[slot] = WorldState.FutureTime(12.1f + 0.2f * orbNumber);
                RebuildBaits();
            }
        }
    }

    private void RebuildBaits()
    {
        if (baitsBuilt || startPosition == default || angleRotate == default)
        {
            return;
        }

        var count = 0;
        for (var slot = 0; slot < PartyState.MaxPartySize; ++slot)
        {
            if (orbNumbers[slot] >= 0)
            {
                ++count;
            }
        }
        if (count == 0)
        {
            return;
        }

        CurrentBaits.Clear();
        for (var slot = 0; slot < PartyState.MaxPartySize; ++slot)
        {
            var orbNumber = orbNumbers[slot];
            var player = Raid[slot];
            if (orbNumber >= 0 && player != null)
            {
                CurrentBaits.Add(new(Arena.Center + (startPosition - Arena.Center).Rotate(angleRotate * orbNumber), player, new AOEShapeRect(100.0f, 3.0f), orbActivations[slot]));
            }
        }
        CurrentBaits.Sort((a, b) => a.Activation.CompareTo(b.Activation));
        if (count == PartyState.MaxPartySize)
        {
            baitsBuilt = true;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (orbNumbers[slot] >= 0)
        {
            hints.Add($"Limit Cut #{orbNumbers[slot] + 1}: Stand on green spot", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        foreach (var bait in ActiveBaitsOn(pc))
        {
            Arena.ZoneCircleOutline(Arena.Center + (Arena.Center - bait.Source.Position).Normalized().Rotate(angleRotate * 0.5f) * 19.0f, 0.75f, Colors.Safe);
        }
    }
}

sealed class HeadTailWind(BossModule module) : Components.GenericKnockback(module)
{
    public uint[] Direction = new uint[8];
    private (WPos Origin, DateTime Activation, bool EventHappened) wave;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.VacuumWave)
        {
            wave = new(caster.Position, Module.CastFinishAt(spell), false);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.VacuumWave)
        {
            NumCasts++;
            wave.EventHappened = true;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var direction = status.ID switch
        {
            (uint)SID.Headwind => (uint)SID.Headwind,
            (uint)SID.Tailwind => (uint)SID.Tailwind,
            _ => default
        };

        if (direction != default)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                Direction[slot] = direction;
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.Headwind or (uint)SID.Tailwind)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                Direction[slot] = 0;
            }
        }
    }

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (Service.Config.Get<DMUConfig>().YarnPirenStrategy && wave.EventHappened)
            return [];
        if (wave.Origin != default)
        {
            return new[] { new Knockback(wave.Origin, KnockDistance(slot, actor, wave.Origin), wave.Activation) };
        }

        return [];
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (!Service.Config.Get<DMUConfig>().YarnPirenStrategy || wave.Origin == default || wave.EventHappened)
            return;
        var direction = Direction[slot];
        if (direction is not (uint)SID.Headwind and not (uint)SID.Tailwind)
            return;
        var toSource = (wave.Origin - actor.Position).Normalized();
        var safeFacing = (direction == (uint)SID.Headwind ? -toSource : toSource).ToAngle();
        hints.ForbiddenDirections.Add((safeFacing + 180f.Degrees(), 135f.Degrees(), wave.Activation));
        var fromCenter = wave.Origin - Module.Center;
        if (fromCenter.LengthSq() > 100f)
            hints.AddForbiddenZone(new SDInvertedCircle(Module.Center + fromCenter.Normalized() * 10f, 0.5f), wave.Activation);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (wave.Origin != default && Direction[slot] is (uint)SID.Headwind or (uint)SID.Tailwind)
        {
            hints.Add(Direction[slot] == (uint)SID.Headwind
                ? "Headwind: Face AWAY from Exdeath"
                : "Tailwind: Face TOWARD Exdeath", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var direction = Direction[pcSlot];
        if (direction is not (uint)SID.Headwind and not (uint)SID.Tailwind)
        {
            return;
        }

        foreach (var knockback in ActiveKnockbacks(pcSlot, pc))
        {
            var toSource = (knockback.Origin - pc.Position).Normalized();
            var safeFacing = (Direction[pcSlot] == (uint)SID.Headwind ? -toSource : toSource).ToAngle();
            Arena.PathArcTo(pc.Position, 1, (safeFacing + 45f.Degrees()).Rad, (safeFacing - 45f.Degrees()).Rad);
            Arena.PathStroke(false, Colors.Safe);
            Arena.PathArcTo(pc.Position, 1, (safeFacing + 225f.Degrees()).Rad, (safeFacing + 135f.Degrees()).Rad);
            Arena.PathStroke(false, Colors.Danger);
        }
    }

    public override void Update()
    {
        if (wave.EventHappened)
        {
            foreach (var player in Raid.WithoutSlot())
            {
                if (player.LastFrameMovement.Length() / WorldState.Frame.Duration > 15)
                {
                    wave = default;
                    break;
                }
            }
        }
    }

    float KnockDistance(int pcSlot, Actor pc, WPos source)
    {
        var direction = Direction[pcSlot];
        if (direction is not (uint)SID.Headwind and not (uint)SID.Tailwind)
        {
            return 20f;
        }

        var toSource = (source - pc.Position).Normalized();
        var safeFacing = direction == (uint)SID.Headwind ? -toSource : toSource;
        var rel = safeFacing.Normalized().Dot(pc.Rotation.ToDirection());

        if (rel > 0.7071067f)
        {
            return 10f;
        }

        if (rel < -0.7071068f)
        {
            return 40f;
        }

        return 20f;
    }
}

sealed class Cyclone(BossModule module) : Components.GenericStackSpread(module)
{
    private readonly HeadTailWind? windDebuffs = module.FindComponent<HeadTailWind>();
    public int NumCasts = 0;
    private DateTime yarnStackAt;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Service.Config.Get<DMUConfig>().YarnPirenStrategy && NumCasts < 8)
            hints.Add("Tank LB3 at 70% of Vacuum Wave; all eight stack center after knockback");
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.VacuumWave)
            yarnStackAt = WorldState.CurrentTime.AddSeconds(3.9f);
        if (spell.Action.ID == (uint)AID.Cyclone)
        {
            NumCasts++;
        }
    }

    public override void Update()
    {
        Stacks.Clear();

        if (Service.Config.Get<DMUConfig>().YarnPirenStrategy)
        {
            var target = Raid.WithoutSlot().FirstOrDefault();
            if (yarnStackAt != default && NumCasts < 8 && target != null)
                Stacks.Add(new(target, 6f, 8, 8, yarnStackAt));
            return;
        }

        if (windDebuffs == null)
        {
            return;
        }

        var party = Raid.WithSlot(true, true, true);
        for (var i = 0; i < party.Length; ++i)
        {
            var (slot, player) = party[i];
            if (windDebuffs.Direction[slot] is (uint)SID.Headwind or (uint)SID.Tailwind)
                Stacks.Add(new(player, 6.0f));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Service.Config.Get<DMUConfig>().YarnPirenStrategy)
        {
            base.AddAIHints(slot, actor, assignment, hints);
            return;
        }
        if (yarnStackAt != default && NumCasts < 8)
            hints.AddForbiddenZone(new SDInvertedCircle(Module.Center, 1.5f), yarnStackAt);
    }
}

sealed class KefkaMax(BossModule module) : BossComponent(module)
{
    public Actor? boss = null;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.KefkaMax)
        {
            boss = actor;
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (boss == null)
        {
            return;
        }

        // Taken from actor source file, but with the option of adding a scale
        var actorPos = boss.Position - boss.Rotation.ToDirection() * 20.0f;
        var scale = 2.5f;
        var dir = boss.Rotation.ToDirection();
        var scale07 = scale * 0.7f * dir;
        var scale035 = scale * 0.35f * dir;
        var scale0433 = scale * 0.433f * dir.OrthoR();
        var positionscale035 = actorPos - scale035;
        Arena.AddTriangleFilled(actorPos + scale07, positionscale035 + scale0433, positionscale035 - scale0433, Colors.Object);
    }
}

sealed class SlapHappy(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> aoes = [];

    // Big Hands AOEs are 10y apart
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SlapHappyRightHand)
        {
            aoes.Add(new(new AOEShapeCircle(13.0f), Arena.Center + spell.Rotation.ToDirection().OrthoR() * 10.0f + (spell.Rotation.ToDirection().OrthoR() * 10.0f).OrthoR()));
            aoes.Add(new(new AOEShapeCircle(13.0f), Arena.Center + spell.Rotation.ToDirection().OrthoR() * 10.0f));
            aoes.Add(new(new AOEShapeCircle(13.0f), Arena.Center + spell.Rotation.ToDirection().OrthoR() * 10.0f + (spell.Rotation.ToDirection().OrthoR() * 10.0f).OrthoL()));
            aoes.Add(new(new AOEShapeCircle(6.0f), Arena.Center));
        }

        if (spell.Action.ID == (uint)AID.SlapHappyLeftHand)
        {
            aoes.Add(new(new AOEShapeCircle(13.0f), Arena.Center + spell.Rotation.ToDirection().OrthoL() * 10.0f + (spell.Rotation.ToDirection().OrthoL() * 10.0f).OrthoL()));
            aoes.Add(new(new AOEShapeCircle(13.0f), Arena.Center + spell.Rotation.ToDirection().OrthoL() * 10.0f));
            aoes.Add(new(new AOEShapeCircle(13.0f), Arena.Center + spell.Rotation.ToDirection().OrthoL() * 10.0f + (spell.Rotation.ToDirection().OrthoL() * 10.0f).OrthoR()));
            aoes.Add(new(new AOEShapeCircle(6.0f), Arena.Center));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.SlapHappyBigAOE) or ((uint)AID.SlapHappySmallAOE))
        {
            NumCasts++;
            if (aoes.Count > 0)
            {
                aoes.RemoveAt(0);
            }
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        return CollectionsMarshal.AsSpan(aoes);
    }
}

sealed class SlapHappyBaits(BossModule module) : Components.GenericBaitStack(module)
{
    private bool isPartyStack;
    private bool isRoleStack;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SlapHappyLeftHand)
        {
            isRoleStack = true;
            isPartyStack = false;
            var party = Raid.WithSlot(true, true, true);
            BitMask allowedTanks = default;
            BitMask allowedHealers = default;
            BitMask allowedDDs = default;

            for (var i = 0; i < party.Length; ++i)
            {
                ref var p = ref party[i];

                if (p.Item2.Role == Role.Tank)
                {
                    allowedTanks.Set(p.Item1);
                }

                if (p.Item2.Role == Role.Healer)
                {
                    allowedHealers.Set(p.Item1);
                }

                if (p.Item2.Role is Role.Melee or Role.Ranged)
                {
                    allowedDDs.Set(p.Item1);
                }
            }

            var addedTank = false;
            var addedHealer = false;
            var addedDD = false;

            for (var i = 0; i < party.Length; ++i)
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
                        CurrentBaits.Add(new(caster, p, new AOEShapeCone(100, 22.5f.Degrees()), forbidden: ~allowedTanks));
                        addedTank = true;
                    }
                }

                if (p.Role == Role.Healer)
                {
                    if (!addedHealer)
                    {
                        CurrentBaits.Add(new(caster, p, new AOEShapeCone(100, 22.5f.Degrees()), forbidden: ~allowedHealers));
                        addedHealer = true;
                    }
                }

                if (p.Role is Role.Melee or Role.Ranged)
                {
                    if (!addedDD)
                    {
                        CurrentBaits.Add(new(caster, p, new AOEShapeCone(100, 22.5f.Degrees()), forbidden: ~allowedDDs));
                        addedDD = true;
                    }
                }
            }
        }

        if (spell.Action.ID == (uint)AID.SlapHappyRightHand)
        {
            isPartyStack = true;
            isRoleStack = false;
            var target = WorldState.Actors.Find(caster.TargetID) ?? (Raid.WithoutSlot() is [var first, ..] ? first : null);
            if (target == null)
            {
                return;
            }

            CurrentBaits.Add(new(caster, target, new AOEShapeCone(100, 30.0f.Degrees())));
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (CurrentBaits.Count == 0)
        {
            return;
        }

        if (isPartyStack)
        {
            hints.Add("Slap Happy: Party Stack on safe side");
        }
        else if (isRoleStack)
        {
            hints.Add("Slap Happy: Role Stacks (Tanks Front / Healers Mid / DPS Back)");
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.SlapHappyShockingImpactStack) or ((uint)AID.SlapHappyShockwaveRole))
        {
            if (CurrentBaits.Count > 0)
            {
                NumCasts++;
                CurrentBaits.RemoveAt(0);
            }
            if (CurrentBaits.Count == 0)
            {
                isPartyStack = false;
                isRoleStack = false;
            }
        }
    }
}

sealed class DamningEdict(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DamningEdict, new AOEShapeRect(60.0f, 40.0f));

sealed class LookUponMeAndDespairAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LookUponMeAndDespairAOE, new AOEShapeRect(100.0f, 8.0f));

sealed class WhiteHole(BossModule module) : Components.RaidwideCast(module, (uint)AID.WhiteHole);

sealed class EarthquakeRaidwide(BossModule module) : Components.RaidwideCast(module, (uint)AID.EarthquakeRaidwide);

sealed class P3Firewall(BossModule module) : Components.GenericInvincible(module)
{
    private enum Side { None, Epic, Fated }
    private readonly Side[] _sides = new Side[PartyState.MaxPartySize];
    private readonly Actor[] _forbidden = new Actor[1];
    private Actor? _epicBoss;
    private Actor? _fatedBoss;

    protected override ReadOnlySpan<Actor> ForbiddenTargets(int slot, Actor actor)
    {
        if (slot < 0 || slot >= _sides.Length)
            return [];
        var otherBoss = _sides[slot] switch
        {
            Side.Epic => _fatedBoss,
            Side.Fated => _epicBoss,
            _ => null
        };
        if (otherBoss == null)
            return [];
        _forbidden[0] = otherBoss;
        return _forbidden;
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.EpicHero:
            case (uint)SID.FatedHero:
                var slot = Raid.FindSlot(actor.InstanceID);
                if (slot >= 0)
                    _sides[slot] = status.ID == (uint)SID.EpicHero ? Side.Epic : Side.Fated;
                break;
            case (uint)SID.EpicVillain:
                _epicBoss = actor;
                break;
            case (uint)SID.FatedVillain:
                _fatedBoss = actor;
                break;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.EpicHero:
            case (uint)SID.FatedHero:
                var slot = Raid.FindSlot(actor.InstanceID);
                if (slot >= 0)
                    _sides[slot] = Side.None;
                break;
            case (uint)SID.EpicVillain:
                _epicBoss = null;
                break;
            case (uint)SID.FatedVillain:
                _fatedBoss = null;
                break;
        }
    }
}

sealed class BlackHoleActors(BossModule module) : Components.Voidzone(module, 2.0f, enemies => enemies.Enemies((uint)OID.BlackHole));

sealed class BlackHole(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeRect(125.0f, 3.0f), (uint)TetherID.BlackHoleTether)
{
    private readonly DMUConfig config = Service.Config.Get<DMUConfig>();
    private readonly List<(Actor blackHole, ulong target)> Tethers = [];
    private readonly KefkaMax? kefkaMax = module.FindComponent<KefkaMax>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();

    private enum Roles { NONE, DPS, SUPPORT, ACCRETION }
    private readonly (Roles role, int order)[] orderedRoles = Utils.MakeArray(8, (Roles.NONE, 0));
    private (Roles role, int order)[] currentSet = [];

    // Yarn's observed attack/bind/stop markers define the four swaps; no role-priority guess is needed.
    private Sign[] YarnRecipients() => NumCasts switch
    {
        0 => [Sign.Attack1],
        1 => [Sign.Attack1, Sign.Attack2],
        3 => [Sign.Attack1, Sign.Attack2, Sign.Attack3],
        6 => [Sign.Bind1, Sign.Attack2, Sign.Attack3],
        9 => [Sign.Bind1, Sign.Bind2, Sign.Attack3],
        12 => [Sign.Bind1, Sign.Bind2, Sign.Bind3],
        15 => [Sign.Ignore1, Sign.Bind2, Sign.Bind3],
        18 => [Sign.Ignore1, Sign.Ignore2, Sign.Bind3],
        21 => [Sign.Ignore1, Sign.Ignore2],
        23 => [Sign.Ignore2],
        _ => []
    };

    private bool YarnMarkersKnown()
    {
        Sign[] signs = [Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Bind1, Sign.Bind2, Sign.Bind3, Sign.Ignore1, Sign.Ignore2];
        var recipients = new HashSet<ulong>();
        foreach (var sign in signs)
        {
            var id = WorldState.Waymarks[sign];
            var slot = Raid.FindSlot(id);
            var order = sign <= Sign.Attack3 ? 1 : sign <= Sign.Bind3 ? 2 : 3;
            if (id == 0 || slot < 0 || Raid[slot] is not { IsDead: false } || orderedRoles[slot].order != order || !recipients.Add(id))
                return false;
        }
        return true;
    }

    private int YarnAssignedTether(Actor actor)
    {
        var recipients = YarnRecipients();
        var index = config.YarnPirenStrategy && YarnMarkersKnown() && kefkaMax?.boss != null
            && Tethers.Count == recipients.Length && Tethers.Select(t => t.blackHole.InstanceID).Distinct().Count() == Tethers.Count
            ? Array.FindIndex(recipients, s => WorldState.Waymarks[s] == actor.InstanceID) : -1;
        if (index < 0)
            return -1;
        var radial = Tethers[index].blackHole.Position - Module.Center;
        return radial.LengthSq() >= 64f && Math.Min(Math.Abs(radial.X), Math.Abs(radial.Z)) <= 0.5f ? index : -1;
    }


    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var index = YarnAssignedTether(actor);
        if (index < 0)
        {
            base.AddAIHints(slot, actor, assignment, hints);
            return;
        }
        var (source, holderID) = Tethers[index];
        var radial = source.Position - Module.Center;
        var radius = radial.Length();
        if (holderID == actor.InstanceID)
        {
            base.AddAIHints(slot, actor, assignment, hints);
            var outward = radial / radius;
            var tangent = NumCasts == 0 ? outward.OrthoL() : outward.OrthoR();
            // The first standby is CCW; later beams point CW. Margins use beam width/hole radius, not diagram pixels.
            hints.AddForbiddenZone(new SDHalfPlane(Module.Center + tangent * 4f, tangent));
            hints.AddForbiddenZone(new SDHalfPlane(source.Position - outward * 3f, -outward));
            return;
        }
        var holder = WorldState.Actors.Find(holderID);
        if (holder == null || (holder.Position - source.Position).LengthSq() < 25f)
        {
            base.AddAIHints(slot, actor, assignment, hints);
            return;
        }
        // Cross the observed tether outside the hole; exempt only that beam while approaching its pickup.
        var line = holder.Position - source.Position;
        var length = line.Length();
        var direction = line / length;
        var pickup = source.Position + direction * Math.Clamp((actor.Position - source.Position).Dot(direction), 4f, length - 1f);
        var saved = CurrentBaits;
        try
        {
            CurrentBaits = saved.Where(b => b.Source.InstanceID != source.InstanceID).ToList();
            base.AddAIHints(slot, actor, assignment, hints);
        }
        finally
        {
            CurrentBaits = saved;
        }
        hints.AddForbiddenZone(new SDInvertedCircle(pickup, 0.75f));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BlackHole)
        {
            CurrentSetSolver();
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        base.OnTethered(source, tether);

        if (tether.ID == (uint)TetherID.BlackHoleTether)
        {
            Tethers.RemoveAll(t => t.blackHole.InstanceID == source.InstanceID);
            Tethers.Add((source, tether.Target));
            SortTethersCW();
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        base.OnUntethered(source, tether);

        if (tether.ID == (uint)TetherID.BlackHoleTether)
        {
            Tethers.RemoveAll(t => t.blackHole.InstanceID == source.InstanceID);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var order = status.ID switch
        {
            (uint)SID.FirstInLine => 1,
            (uint)SID.SecondInLine => 2,
            (uint)SID.ThirdInLine => 3,
            _ => 0
        };

        if (order != 0)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                orderedRoles[slot].order = order;
                if (orderedRoles[slot].role == Roles.NONE)
                {
                    orderedRoles[slot].role = actor.Class.IsSupport() ? Roles.SUPPORT : Roles.DPS;
                }
            }
        }

        if (status.ID == (uint)SID.Accretion)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                orderedRoles[slot].role = Roles.ACCRETION;
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Nothingness)
        {
            NumCasts++;
            CurrentSetSolver();
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
    {
        var baits = ActiveBaitsOn(pc);
        foreach (var bait in baits)
        {
            var currentBait = bait;
            if (IsClippedBy(player, ref currentBait))
            {
                customColor = Colors.Danger;
                return PlayerPriority.Danger;
            }
        }

        return base.CalcPriority(pcSlot, pc, playerSlot, player, ref customColor);
    }

    private void CurrentSetSolver()
    {
        if (dmuConfig.P3BlackHole == DMUConfig.P3BlackHoleStrategy.BlackHoleNone)
        {
            currentSet = [];
            return;
        }

        var firstRole = dmuConfig.P3BlackHole == DMUConfig.P3BlackHoleStrategy.SDA ? Roles.SUPPORT : Roles.DPS;
        var secondRole = dmuConfig.P3BlackHole == DMUConfig.P3BlackHoleStrategy.SDA ? Roles.DPS : Roles.SUPPORT;

        currentSet = NumCasts switch
        {
            0 => [new(firstRole, 1)], // Set 1-1
            1 => [new(firstRole, 1), new(secondRole, 1)], // Set 1-2
            3 => [new(firstRole, 1), new(secondRole, 1), new(Roles.ACCRETION, 1)], // Set 2-1
            6 => [new(firstRole, 2), new(secondRole, 1), new(Roles.ACCRETION, 1)], // Set 2-2
            9 => [new(firstRole, 2), new(secondRole, 2), new(Roles.ACCRETION, 1)], // Set 2-3
            12 => [new(firstRole, 2), new(secondRole, 2), new(Roles.ACCRETION, 2)], // Set 3-1
            15 => [new(firstRole, 3), new(secondRole, 2), new(Roles.ACCRETION, 2)], // Set 3-2
            18 => [new(firstRole, 3), new(secondRole, 3), new(Roles.ACCRETION, 2)], // Set 3-3
            21 => [new(firstRole, 3), new(secondRole, 3)], // Set 4-1
            23 => [new(secondRole, 3)], // Set 4-2
            _ => []
        };
    }

    private int AssignedTetherIndex(int slot)
    {
        var count = Math.Min(Tethers.Count, currentSet.Length);
        for (var i = 0; i < count; ++i)
        {
            if (orderedRoles[slot].role == currentSet[i].role && orderedRoles[slot].order == currentSet[i].order)
            {
                return i;
            }
        }
        return -1;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (config.YarnPirenStrategy)
        {
            var index = YarnAssignedTether(actor);
            if (index >= 0)
                hints.Add(Tethers[index].target != actor.InstanceID ? "Take your marked Black Hole tether!"
                    : NumCasts == 0 ? "Bait Black Hole counterclockwise!" : "Bait Black Hole clockwise!", Tethers[index].target != actor.InstanceID);
            return;
        }

        if (dmuConfig.P3BlackHole == DMUConfig.P3BlackHoleStrategy.BlackHoleNone || currentSet.Length == 0 || Tethers.Count == 0)
        {
            return;
        }

        var assignedIdx = AssignedTetherIndex(slot);
        var holdingAny = false;
        for (var i = 0; i < Tethers.Count; ++i)
        {
            if (Tethers[i].target == actor.InstanceID)
            {
                holdingAny = true;
                break;
            }
        }

        if (assignedIdx >= 0)
        {
            var holdingMine = Tethers[assignedIdx].target == actor.InstanceID;
            hints.Add(holdingMine
                ? $"HOLD tether #{assignedIdx + 1} — aim {dmuConfig.P3BlackHoleAim}!"
                : $"TAKE tether #{assignedIdx + 1}!", !holdingMine);
        }
        else if (holdingAny)
        {
            hints.Add("PASS tether -> go Mid!");
        }
        else
        {
            hints.Add("Stay Mid (Idle)", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        for (var i = 0; i < Tethers.Count; ++i)
        {
            var (blackHoleActor, targetID) = Tethers[i];
            var target = WorldState.Actors.Find(targetID);
            if (target == null)
            {
                continue;
            }

            var assignedToMe = config.YarnPirenStrategy ? i == YarnAssignedTether(pc)
                : i < currentSet.Length && orderedRoles[pcSlot].role == currentSet[i].role && orderedRoles[pcSlot].order == currentSet[i].order;
            Arena.AddLine(blackHoleActor.Position, target.Position, assignedToMe ? Colors.Safe : Colors.Danger, 3.0f);
        }

        if (dmuConfig.P3BlackHole != DMUConfig.P3BlackHoleStrategy.BlackHoleNone && currentSet.Length > 0 && Tethers.Count > 0)
        {
            var assignedIdx = AssignedTetherIndex(pcSlot);
            if (assignedIdx >= 0)
            {
                var dir = (Tethers[assignedIdx].blackHole.Position - Module.Center).Normalized();
                var aimSpot = dmuConfig.P3BlackHoleAim switch
                {
                    DMUConfig.P3BlackHoleAimStrategy.Clockwise => Module.Center + dir.Rotate(-75f.Degrees()) * 10.0f,
                    DMUConfig.P3BlackHoleAimStrategy.CounterClockwise => Module.Center + dir.Rotate(75f.Degrees()) * 10.0f,
                    _ => Module.Center + dir * 14.0f,
                };
                Arena.ZoneCircleOutline(aimSpot, 1.0f, Colors.Safe, 2.0f);
            }
            else
            {
                Arena.ZoneCircleOutline(Module.Center, 1.0f, Colors.Safe, 2.0f);
            }
        }
    }

    // TODO move into data actor at some point called CWWith
    private void SortTethersCW()
    {
        if (kefkaMax == null || kefkaMax.boss == null)
        {
            return;
        }

        var startingPos = kefkaMax.boss.Position - kefkaMax.boss.Rotation.ToDirection() * 20.0f;
        var startingAngle = (startingPos - Module.Center).ToAngle().Rad + 5 * MathF.PI / 180;

        var list = new List<((Actor BlackHoleActor, ulong PlayerID) item, float angle)>();
        foreach (var tether in Tethers)
        {
            var thisAngle = (tether.blackHole.Position - Module.Center).ToAngle().Rad;
            if (thisAngle > startingAngle)
            {
                thisAngle -= Angle.DoublePI;
            }
            list.Add((tether, thisAngle));
        }
        list.Sort(static (a, b) => b.angle.CompareTo(a.angle));
        Tethers.Clear();
        for (var i = 0; i < list.Count; ++i)
        {
            Tethers.Add(list[i].item);
        }
    }
}

sealed class P3BlizzardBaits(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlizzardIIIBaitCast, new AOEShapeCircle(6.0f))
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.BlizzardIIIBaitCast)
        {
            NumCasts++;
        }
    }
}

sealed class P3Blizzard(DMU module) : Components.GenericBaitAway(module, centerAtTarget: true, onlyShowOutlines: true)
{
    private Actor? boss = null;
    private readonly PartyRolesConfig partyConfig = Service.Config.Get<PartyRolesConfig>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();
    private readonly Actor kefkaBoss = module.BossP3()!;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BlizzardIIICast)
        {
            boss = caster;
        }

        if (spell.Action.ID == (uint)AID.BlizzardIIIBaitCast)
        {
            NumCasts++;

            if (NumCasts == 16)
            {
                boss = null;
            }
        }
    }

    public override void Update()
    {
        CurrentBaits.Clear();

        if (boss == null)
        {
            return;
        }

        foreach (var player in Raid.WithoutSlot())
        {
            CurrentBaits.Add(new(boss, player, DMUShapes.Circle6));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (NumCasts >= 16 || boss == null || dmuConfig.P3StompAMole == DMUConfig.P3StompAMoleStrategy.StompAMoleNone)
        {
            return;
        }

        hints.Add(NumCasts < 8 ? "Blizzard Bait 1 (green) -> Bait 2 (red)" : "Blizzard Bait 2 (green)", false);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        if (NumCasts >= 16 || dmuConfig.P3StompAMole == DMUConfig.P3StompAMoleStrategy.StompAMoleNone)
        { // TODO remove this when adding hints array
            return;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return;
        }
        var assignment = partyConfig[Raid.Members[pcSlot].ContentId];

        if (pc.Class.IsDD())
        {
            if (NumCasts < 8)
            {
                Arena.ZoneCircleOutline(kefkaBoss.Position + 10.0f * kefkaBoss.Rotation.ToDirection(), 1.0f, Colors.Safe);
            }

            if (assignment is PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1)
            {
                if (NumCasts < 8)
                {
                    Arena.ZoneCircleOutline(kefkaBoss.Position + 10.0f * kefkaBoss.Rotation.ToDirection() - 8.0f * kefkaBoss.Rotation.ToDirection().OrthoL(), 1.0f, Colors.Danger);
                }
                else
                {
                    Arena.ZoneCircleOutline(kefkaBoss.Position + 10.0f * kefkaBoss.Rotation.ToDirection() - 8.0f * kefkaBoss.Rotation.ToDirection().OrthoL(), 1.0f, Colors.Safe);
                }
            }

            if (assignment is PartyRolesConfig.Assignment.M2 or PartyRolesConfig.Assignment.R2)
            {
                if (NumCasts < 8)
                {
                    Arena.ZoneCircleOutline(kefkaBoss.Position + 10.0f * kefkaBoss.Rotation.ToDirection() + 8.0f * kefkaBoss.Rotation.ToDirection().OrthoL(), 1.0f, Colors.Danger);
                }
                else
                {
                    Arena.ZoneCircleOutline(kefkaBoss.Position + 10.0f * kefkaBoss.Rotation.ToDirection() + 8.0f * kefkaBoss.Rotation.ToDirection().OrthoL(), 1.0f, Colors.Safe);
                }
            }
        }

        if (pc.Class.IsSupport())
        {
            if (NumCasts < 8)
            {
                Arena.ZoneCircleOutline(kefkaBoss.Position - 10.0f * kefkaBoss.Rotation.ToDirection(), 1.0f, Colors.Safe);
            }

            if (assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1)
            {
                if (NumCasts < 8)
                {
                    Arena.ZoneCircleOutline(kefkaBoss.Position - 10.0f * kefkaBoss.Rotation.ToDirection() - 8.0f * kefkaBoss.Rotation.ToDirection().OrthoL(), 1.0f, Colors.Danger);
                }
                else
                {
                    Arena.ZoneCircleOutline(kefkaBoss.Position - 10.0f * kefkaBoss.Rotation.ToDirection() - 8.0f * kefkaBoss.Rotation.ToDirection().OrthoL(), 1.0f, Colors.Safe);
                }
            }

            if (assignment is PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H2)
            {
                if (NumCasts < 8)
                {
                    Arena.ZoneCircleOutline(kefkaBoss.Position - 10.0f * kefkaBoss.Rotation.ToDirection() + 8.0f * kefkaBoss.Rotation.ToDirection().OrthoL(), 1.0f, Colors.Danger);
                }
                else
                {
                    Arena.ZoneCircleOutline(kefkaBoss.Position - 10.0f * kefkaBoss.Rotation.ToDirection() + 8.0f * kefkaBoss.Rotation.ToDirection().OrthoL(), 1.0f, Colors.Safe);
                }
            }
        }
    }
}

sealed class P3BlizzardMove(BossModule module) : Components.StayMove(module, 5d)
{
    public int NumCasts = 0;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BlizzardIIIRaidwide)
        {
            foreach (var (slot, _) in Raid.WithSlot(true, true, true))
            {
                PlayerStates[slot] = new(Requirement.Move, WorldState.FutureTime(spell.RemainingTime));
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BlizzardIIIRaidwide)
        {
            Array.Clear(PlayerStates);
            ++NumCasts;
        }
    }
}

sealed class KnockDown(BossModule module) : Components.GenericStackSpread(module)
{
    public List<WPos> stackLocations = [];
    public Class stackClass = Class.None;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.StackShare)
        {
            var target = WorldState.Actors.Find(targetID);
            if (target == null)
            {
                return;
            }

            stackClass = target.Class;

            BitMask allowedPlayers = default;
            if (target.Class.IsSupport())
            {
                foreach (var (slot, player) in Raid.WithSlot(true, true, true))
                {
                    if (player.Class.IsSupport())
                    {
                        allowedPlayers.Set(slot);
                    }
                }
            }

            if (target.Class.IsDD())
            {
                foreach (var (slot, player) in Raid.WithSlot(true, true, true))
                {
                    if (player.Class.IsDD())
                    {
                        allowedPlayers.Set(slot);
                    }
                }
            }

            Stacks.Add(new(target, 6.0f, 4, 4, forbiddenPlayers: ~allowedPlayers));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.KnockDown)
        {
            if (Stacks.Count > 0)
            {
                stackLocations.Add(Stacks[0].Target.Position);
                Stacks.RemoveAt(0);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (Stacks.Count > 0 && (stackClass.IsSupport() && actor.Class.IsSupport() || stackClass.IsDD() && actor.Class.IsDD()))
        {
            hints.Add("Stack MID (4-man)!", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        if (Stacks.Count > 0 && (stackClass.IsSupport() && pc.Class.IsSupport() || stackClass.IsDD() && pc.Class.IsDD()))
        {
            Arena.ZoneCircleOutline(Module.Center, 1.5f, Colors.Safe, 2.0f);
        }
    }
}

sealed class BigBang(BossModule module) : Components.GenericAOEs(module)
{
    private readonly KnockDown? stacks = module.FindComponent<KnockDown>();
    private readonly List<AOEInstance> aoes = [];
    private bool active = false;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.BigBangCast)
        {
            active = true;
        }
    }

    public override void Update()
    {
        aoes.Clear();

        if (!active)
        {
            return;
        }

        if (stacks != null && stacks.stackLocations.Count > 0)
        {
            foreach (var stack in stacks.stackLocations)
            {
                aoes.Add(new(DMUShapes.Circle6, stack));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.BigBang)
        {
            NumCasts++;
            if (stacks != null)
            {
                if (stacks.stackLocations.Count > 0)
                {
                    stacks.stackLocations.RemoveAt(0);
                }
            }
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        return CollectionsMarshal.AsSpan(aoes);
    }
}

sealed class StompAMole(BossModule module) : Components.GenericTowers(module)
{
    private readonly DMUConfig config = Service.Config.Get<DMUConfig>();
    private Actor? boss = null;
    private readonly KnockDown? stacks = module.FindComponent<KnockDown>();
    private enum TowerSide { LEFT, RIGHT }
    private readonly List<(Tower tower, TowerSide side, int wave)> towers = [];
    private readonly PartyRolesConfig partyConfig = Service.Config.Get<PartyRolesConfig>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();

    private int CurrentWave => NumCasts < 2 ? 0 : 1;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (!config.YarnPirenStrategy || partyConfig.SlotsPerAssignment(Raid).Length == 0)
            return;
        var role = partyConfig[Raid.Members[slot].ContentId];
        TowerSide? side = role switch
        {
            PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1 => TowerSide.LEFT,
            PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.M2 or PartyRolesConfig.Assignment.R2 => TowerSide.RIGHT,
            _ => null
        };
        var wave = CurrentWave;
        var assigned = towers.Where(t => t.wave == wave && t.side == side && !t.tower.ForbiddenSoakers[slot]).ToArray();
        if (assigned.Length == 1)
            hints.AddForbiddenZone(new SDInvertedCircle(assigned[0].tower.Position, 4f));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.StompAMoleCast)
        {
            boss = caster;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.StompAMoleTower)
        {
            var wave = NumCasts < 2 ? 0 : 1;
            towers.RemoveAll(t => t.wave == wave && t.tower.Position.AlmostEqual(caster.Position, 1.0f));
            NumCasts++;
        }
    }

    public override void Update()
    {
        if (boss == null)
        {
            return;
        }

        if (stacks == null || stacks.stackClass == Class.None)
        {
            return;
        }

        BitMask towerSoakers = default;

        if (stacks.stackClass.IsSupport())
        {
            foreach (var (slot, player) in Raid.WithSlot(true, true, true))
            {
                if (player.Class.IsDD())
                {
                    towerSoakers.Set(slot);
                }
            }
        }

        if (stacks.stackClass.IsDD())
        {
            foreach (var (slot, player) in Raid.WithSlot(true, true, true))
            {
                if (player.Class.IsSupport())
                {
                    towerSoakers.Set(slot);
                }
            }
        }

        towers.Add(new(new Tower(boss.Position + boss.Rotation.ToDirection().OrthoL() * 10.0f, 5.0f, 2, 2, forbiddenSoakers: ~towerSoakers), TowerSide.RIGHT, 0));
        towers.Add(new(new Tower(boss.Position + boss.Rotation.ToDirection().OrthoR() * 10.0f, 5.0f, 2, 2, forbiddenSoakers: ~towerSoakers), TowerSide.LEFT, 0));
        towers.Add(new(new Tower(boss.Position + boss.Rotation.ToDirection().OrthoL() * 10.0f, 5.0f, 2, 2, forbiddenSoakers: towerSoakers), TowerSide.RIGHT, 1));
        towers.Add(new(new Tower(boss.Position + boss.Rotation.ToDirection().OrthoR() * 10.0f, 5.0f, 2, 2, forbiddenSoakers: towerSoakers), TowerSide.LEFT, 1));
        boss = null; // Prevents towers constantly getting added
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var wave = CurrentWave;
        foreach (var (tower, _, w) in towers)
        {
            if (w != wave)
                continue;
            if (tower.ForbiddenSoakers[pcSlot] || !tower.IsInside(pc) && tower.NumInside(Module) >= tower.MaxSoakers)
            {
                tower.Shape.Draw(Arena, tower.Position, tower.Rotation);
            }
        }
    }

    private TowerSide? AssignedTowerSide(int slot)
    {
        if (dmuConfig.P3StompAMole == DMUConfig.P3StompAMoleStrategy.StompAMoleNone)
        {
            return null;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return null;
        }

        var assignment = partyConfig[Raid.Members[slot].ContentId];
        if (dmuConfig.P3StompAMole == DMUConfig.P3StompAMoleStrategy.LPDURole)
        {
            return assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT or
                PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2
                ? TowerSide.LEFT
                : TowerSide.RIGHT;
        }

        return assignment is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or
            PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1
            ? TowerSide.LEFT
            : TowerSide.RIGHT;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var wave = CurrentWave;
        var assignedSide = AssignedTowerSide(slot);
        foreach (var (tower, side, w) in towers)
        {
            if (w != wave || tower.ForbiddenSoakers[slot])
            {
                continue;
            }

            if (assignedSide != null && assignedSide != side)
            {
                continue;
            }

            if (!tower.IsInside(actor))
            {
                hints.Add($"Soak assigned tower ({(side == TowerSide.LEFT ? "Left" : "Right")})!");
            }
            return;
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var assignmentTower = AssignedTowerSide(pcSlot);

        var wave = CurrentWave;
        foreach (var (tower, side, w) in towers)
        {
            if (w != wave || tower.ForbiddenSoakers[pcSlot])
            {
                continue;
            }

            if (assignmentTower != null && assignmentTower != side)
            {
                if (tower.NumInside(Module) < tower.MaxSoakers)
                {
                    tower.Shape.Outline(Arena, tower.Position, tower.Rotation, Colors.Danger, 2f);
                }
                continue;
            }

            var isInside = tower.IsInside(pc);
            var numInside = tower.NumInside(Module);
            var safe = numInside < tower.MaxSoakers || isInside && numInside <= tower.MaxSoakers;

            if (safe)
            {
                tower.Shape.Outline(Arena, tower.Position, tower.Rotation, Colors.Safe, 2f);
            }
            else if (isInside && numInside > tower.MaxSoakers)
            {
                tower.Shape.Outline(Arena, tower.Position, tower.Rotation, default, 2f);
            }
        }
    }
}

sealed class P3Enrage(BossModule module) : BossComponent(module)
{
    public bool enrage;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is ((uint)AID.BowelsOfAgonyEnrage) or ((uint)AID.MeteorEnrage))
        {
            enrage = true;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is ((uint)AID.BowelsOfAgonyEnrage) or ((uint)AID.MeteorEnrage))
        {
            enrage = false;
        }
    }
}
