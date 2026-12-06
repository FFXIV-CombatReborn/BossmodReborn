namespace BossMod.Dawntrail.Ultimate.DMU;

sealed class GrandCrossRaidwide(BossModule module) : Components.RaidwideCast(module, (uint)AID.GrandCross);

// GrandCross will be casted three times in a row with a fake or real
sealed class GrandCrossOrder(BossModule module) : BossComponent(module)
{
    private readonly List<(bool? tellingTruth, int set, List<(uint buff, DateTime expireAt)>[] playerBuffs)> grandCross = [];
    private bool tellingTruthCaught = false; // Two orbs spawn per cast, but we only want one
    private int NumCasts = 0;
    public int currentCast = 0; // Used for state machine so it easier to detect when the cast has finished

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.GrandCross)
        {
            ++currentCast;

            if (currentCast < 3)
            {
                tellingTruthCaught = false;
            }
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (actor.OID == (uint)OID.NeoExdeath && status.ID == (uint)SID.TellingTruthBuff)
        {
            if ((status.Extra == 0x461 || status.Extra == 0x462) && !tellingTruthCaught)
            {
                var buffs = new List<(uint buff, DateTime expireAt)>[PartyState.MaxPartySize];

                for (var i = 0; i < PartyState.MaxPartySize; ++i)
                {
                    buffs[i] = [];
                }
                grandCross.Add((status.Extra == 0x462, NumCasts, buffs)); // 0x461 is fake, 0x462 is real
                NumCasts++;
                tellingTruthCaught = true;
            }
        }

        if (status.ID is ((uint)SID.BeyondDeath) or ((uint)SID.BeyondDeath1) or
            ((uint)SID.AllaganField) or
            ((uint)SID.WhiteWound) or ((uint)SID.WhiteWound1) or
            ((uint)SID.BlackWound) or ((uint)SID.BlackWound1))
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                var id = grandCross.FindIndex(e => e.set == NumCasts - 1);
                if (id >= 0)
                {
                    grandCross[id].playerBuffs[slot].Add((status.ID, status.ExpireAt));
                }
            }
        }

        if (status.ID is ((uint)SID.ForkedLightning) or ((uint)SID.CompressedWater) or
            ((uint)SID.AccelerationBomb) or ((uint)SID.CursedShriek))
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                var id = grandCross.FindIndex(e => e.set == NumCasts - 1);
                if (id >= 0)
                {
                    grandCross[id].playerBuffs[slot].Add((status.ID, status.ExpireAt));
                }
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is ((uint)SID.BeyondDeath) or ((uint)SID.BeyondDeath1) or
            ((uint)SID.AllaganField) or
            ((uint)SID.WhiteWound) or ((uint)SID.WhiteWound1) or
            ((uint)SID.BlackWound) or ((uint)SID.BlackWound1) or
            ((uint)SID.ForkedLightning) or ((uint)SID.CompressedWater) or
            ((uint)SID.AccelerationBomb) or ((uint)SID.CursedShriek))
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                var sid = status.ID;
                var expireAt = status.ExpireAt;
                foreach (var entry in grandCross)
                {
                    entry.playerBuffs[slot].RemoveAll(b => b.buff == sid);
                }
            }
        }
    }

    public List<(uint buff, DateTime expireAt)>? GetCurrentPlayerBuffs(int slot, int set)
    {
        var id = grandCross.FindIndex(e => e.set == set);
        if (id < 0 || slot < 0)
        {
            return null;
        }

        return grandCross[id].playerBuffs[slot];
    }

    private readonly List<(int slot, DateTime expireAt, bool? tellingTruth)> _nextBuffBuffer = [];

    public List<(int slot, DateTime expireAt, bool? tellingTruth)> GetNextBuffPlayers(uint status, int count)
    {
        var result = _nextBuffBuffer;
        result.Clear();
        foreach (var index in grandCross)
        {
            for (var slot = 0; slot < index.playerBuffs.Length; slot++)
            {
                foreach (var buff in index.playerBuffs[slot])
                {
                    if (buff.buff == status)
                    {
                        result.Add((slot, buff.expireAt, index.tellingTruth));
                    }
                }
            }
        }
        for (var i = 1; i < result.Count; ++i)
        {
            var cur = result[i];
            var j = i - 1;
            while (j >= 0 && result[j].expireAt > cur.expireAt)
            {
                result[j + 1] = result[j];
                --j;
            }
            result[j + 1] = cur;
        }
        if (result.Count > count)
            result.RemoveRange(count, result.Count - count);
        return result;
    }
}

// TODO merge both raid wides together
sealed class TsunamiRaidwide(BossModule module) : Components.RaidwideCast(module, (uint)AID.P4Tsunami);
sealed class InfernoRaidwide(BossModule module) : Components.RaidwideCast(module, (uint)AID.P4Inferno);

// Elements will be casted two times in a row with a fake or real
sealed class TsunamiInfernoOrder(BossModule module) : BossComponent(module)
{
    public List<(bool? tellingTruth, int set, List<(uint buff, DateTime expireAt)>[] playerBuffs)> tsunamiInferno = [];
    private bool tellingTruthCaught = false; // Two orbs spawn per cast, but we only want one
    private int NumCasts = 0;
    public int currentCast = 0; // Used for state machine so it easier to detect when the cast has finished

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is ((uint)AID.P4Inferno) or ((uint)AID.P4Tsunami))
        {
            tellingTruthCaught = false;
            ++currentCast;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (actor.OID == (uint)OID.ChaosP4 && status.ID == (uint)SID.TellingTruthBuff)
        {
            if ((status.Extra == 0x45F || status.Extra == 0x460) && !tellingTruthCaught)
            {
                var buffs = new List<(uint buff, DateTime expireAt)>[PartyState.MaxPartySize];
                for (var i = 0; i < buffs.Length; ++i)
                {
                    buffs[i] = [];
                }
                tsunamiInferno.Add((status.Extra == 0x460, NumCasts, buffs)); // 0x45F is fake, 0x460 is real
                NumCasts++;
                tellingTruthCaught = true;
            }
        }

        if (status.ID is ((uint)SID.DynamicFluidP4) or ((uint)SID.EntropyP4))
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                var id = tsunamiInferno.FindIndex(e => e.set == NumCasts - 1);
                if (id >= 0)
                {
                    tsunamiInferno[id].playerBuffs[slot].Add((status.ID, status.ExpireAt));
                }
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is ((uint)SID.DynamicFluidP4) or ((uint)SID.EntropyP4))
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                var sid = status.ID;
                var expireAt = status.ExpireAt;
                foreach (var entry in tsunamiInferno)
                {
                    entry.playerBuffs[slot].RemoveAll(b => b.buff == sid && b.expireAt == expireAt);
                }
            }
        }
    }

    public List<(uint buff, DateTime expireAt)>? GetCurrentPlayerBuffs(int slot, int set)
    {
        var id = tsunamiInferno.FindIndex(e => e.set == set);
        if (id < 0 || slot < 0)
        {
            return null;
        }

        return tsunamiInferno[id].playerBuffs[slot];
    }

    private readonly List<(int slot, DateTime expireAt, bool? tellingTruth)> _nextBuffBuffer = [];

    public List<(int slot, DateTime expireAt, bool? tellingTruth)> GetNextBuffPlayers(uint status, int count)
    {
        var result = _nextBuffBuffer;
        result.Clear();
        foreach (var index in tsunamiInferno)
        {
            for (var slot = 0; slot < index.playerBuffs.Length; ++slot)
            {
                foreach (var buff in index.playerBuffs[slot])
                {
                    if (buff.buff == status)
                    {
                        result.Add((slot, buff.expireAt, index.tellingTruth));
                    }
                }
            }
        }
        for (var i = 1; i < result.Count; ++i)
        {
            var cur = result[i];
            var j = i - 1;
            while (j >= 0 && result[j].expireAt > cur.expireAt)
            {
                result[j + 1] = result[j];
                --j;
            }
            result[j + 1] = cur;
        }
        if (result.Count > count)
            result.RemoveRange(count, result.Count - count);
        return result;
    }
}

// Kefka will cast truth and lies throughout the encounter which need to be tracked
sealed class KefkaOrder(BossModule module) : BossComponent(module)
{
    public List<(bool tellingTruth, Element element)> tellingTruthOrder = [];
    public enum Element { Thunder, Blizzard }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (actor.OID == (uint)OID.KefkaP4)
        {
            if (iconID == (uint)IconID.PurpleRingBlueOrb)
            {
                tellingTruthOrder.Add((true, Element.Thunder));
            }

            if (iconID == (uint)IconID.PurpleRingQuestionMark)
            {
                tellingTruthOrder.Add((false, Element.Thunder));
            }

            if (iconID == (uint)IconID.BlueRingBlueOrb)
            {
                tellingTruthOrder.Add((true, Element.Blizzard));
            }

            if (iconID == (uint)IconID.BlueRingQuestionMark)
            {
                tellingTruthOrder.Add((false, Element.Blizzard));
            }
        }
    }
}

// TODO fix AOE middle line - small aoe line where you cant stand at all, but can be done later there is a lot of free space
sealed class EdgeOfDeath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EdgeOfDeath, new AOEShapeRect(47.0f, 1.0f));

// TODO fix AOE middle line - small aoe line where you cant stand at all, but can be done later there is a lot of free space
// TODO change to simple AOEs at some point maybe - so it has built-in NumCasts
// You can most likely actually figure out which debuffs go with which cast and make it simpler, but unsure
sealed class AntiLight(BossModule module) : BossComponent(module)
{
    private Actor? whiteAntiLight = null;
    private Actor? blackAntiLight = null;
    private bool? tellingTruth = null;
    private uint? spellID = null;
    private bool swapped = false;
    private readonly GrandCrossOrder? grandCrossOrder = module.FindComponent<GrandCrossOrder>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();
    public int NumCasts = 0;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.WhiteAntilight)
        {
            whiteAntiLight = caster;
        }

        if (spell.Action.ID == (uint)AID.BlackAntilight)
        {
            blackAntiLight = caster;
        }

        if (spell.Action.ID is ((uint)AID.FloodOfNaught) or ((uint)AID.FloodOfNaught1) or
            ((uint)AID.FloodOfNaught2) or ((uint)AID.FloodOfNaught3))
        {
            spellID = spell.Action.ID;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.WhiteAntilight)
        {
            whiteAntiLight = null;
            NumCasts++;
        }

        if (spell.Action.ID == (uint)AID.BlackAntilight)
        {
            blackAntiLight = null;
            NumCasts++;
        }

        if (spell.Action.ID is ((uint)AID.FloodOfNaught) or ((uint)AID.FloodOfNaught1) or
            ((uint)AID.FloodOfNaught2) or ((uint)AID.FloodOfNaught3) or
            ((uint)AID.EdgeOfDeath))
        {
            NumCasts++;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        // Real
        if (status.ID == (uint)SID.TellingTruthBuff && status.Extra == 0x462)
        {
            tellingTruth = true;
        }

        // Fake
        if (status.ID == (uint)SID.TellingTruthBuff && status.Extra == 0x461)
        {
            tellingTruth = false;
        }
    }

    public override void Update()
    {
        if (whiteAntiLight == null || blackAntiLight == null || spellID == null)
        {
            return;
        }

        // Depending on the flood ID cast, the orbs will cast the opposite of what they actually are
        if ((spellID == (uint)AID.FloodOfNaught || spellID == (uint)AID.FloodOfNaught2) && !swapped)
        {
            (whiteAntiLight, blackAntiLight) = (blackAntiLight, whiteAntiLight);
            swapped = true;
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Sides(pcSlot) is not { } sides)
            return;
        var shape = new AOEShapeRect(47f, 10.5f);
        shape.Draw(Arena, sides.correct.Position, sides.correct.Rotation, Colors.SafeFromAOE);
        shape.Draw(Arena, sides.wrong.Position, sides.wrong.Rotation, Colors.AOE);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!dmuConfig.P4KefkaSaysHints || Sides(slot) is not { } sides)
            return;

        hints.Add(sides.correct == whiteAntiLight
            ? "Stand in WHITE side (avoid mid line)"
            : "Stand in BLACK side (avoid mid line)", false);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Sides(slot) is not { } sides || sides.correct.CastInfo is not { } cast)
            return;
        var shape = new AOEShapeRect(47f, 10.5f);
        var deadline = Module.CastFinishAt(cast);
        // This beam is a required hit: death/field and wound color decide which half is safe.
        hints.AddForbiddenZone(new SDInvertedUnion([shape.Distance(sides.correct.Position, sides.correct.Rotation)]), deadline);
        hints.AddForbiddenZone(shape, sides.wrong.Position, sides.wrong.Rotation, deadline);
    }

    private (Actor correct, Actor wrong)? Sides(int slot)
    {
        if (grandCrossOrder == null || whiteAntiLight == null || blackAntiLight == null || tellingTruth == null || spellID == null)
        {
            return null;
        }

        var buffs = grandCrossOrder.GetCurrentPlayerBuffs(slot, 2); // Sets are 0, 1, 2, and AntiLight is always the final set
        if (buffs == null)
        {
            return null;
        }

        if (!HasBuff(buffs, (uint)SID.BeyondDeath) && !HasBuff(buffs, (uint)SID.BeyondDeath1) &&
            !HasBuff(buffs, (uint)SID.AllaganField))
        {
            return null;
        }

        Actor? correctSide = null;
        Actor? wrongSide = null;

        if (HasBuff(buffs, (uint)SID.BeyondDeath) || HasBuff(buffs, (uint)SID.BeyondDeath1))
        {
            var requireWhite = HasBuff(buffs, (uint)SID.BlackWound) || HasBuff(buffs, (uint)SID.BlackWound1);
            correctSide = requireWhite ? whiteAntiLight : blackAntiLight;
            wrongSide = requireWhite ? blackAntiLight : whiteAntiLight;
        }

        if (HasBuff(buffs, (uint)SID.AllaganField))
        {
            var requireWhite = HasBuff(buffs, (uint)SID.BlackWound) || HasBuff(buffs, (uint)SID.BlackWound1);
            correctSide = requireWhite ? blackAntiLight : whiteAntiLight;
            wrongSide = requireWhite ? whiteAntiLight : blackAntiLight;
        }

        if (correctSide == null || wrongSide == null)
        {
            return null;
        }

        // Fake = swap
        if (tellingTruth == false)
        {
            (correctSide, wrongSide) = (wrongSide, correctSide);
        }

        return (correctSide, wrongSide);
    }

    private bool HasBuff(List<(uint buff, DateTime expireAt)> buffs, uint status)
    {
        var count = buffs.Count;
        for (var i = 0; i < count; ++i)
        {
            if (buffs[i].buff == status)
                return true;
        }
        return false;
    }
}

// 2x water & 2x Forked Lightning will go at the same time, these all share the same set
sealed class ForkedWater(BossModule module) : Components.UniformStackSpread(module, 8.0f, 8.0f, 3, 3)
{
    private readonly GrandCrossOrder? grandCrossOrder = module.FindComponent<GrandCrossOrder>();
    private readonly DMUConfig config = Service.Config.Get<DMUConfig>();
    public bool FirstSet;
    public int NumCasts = 0; // 4 casts will always go off, better to watch this to know if the aoes are active or not
    public bool active = true; // Used to hide everything until it need to be shown if overlap with other mechancis

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.ForkedLightningFake) or ((uint)AID.ForkedLightningReal) or
            ((uint)AID.CompressedWaterFake) or ((uint)AID.CompressedWaterReal))
        {
            ++NumCasts;
        }
    }

    public override void Update()
    {
        Stacks.Clear();
        Spreads.Clear();

        if (grandCrossOrder == null || NumCasts >= 4)
        {
            return;
        }

        var compressedPlayers = grandCrossOrder.GetNextBuffPlayers((uint)SID.CompressedWater, 2);
        foreach (var (slot, expireAt, tellingTruth) in compressedPlayers)
        {
            // Real
            if (tellingTruth == true)
            {
                var player = Raid[slot];
                if (player != null)
                {
                    AddStack(player, expireAt);
                }
            }

            // Fake
            if (tellingTruth == false)
            {
                var player = Raid[slot];
                if (player != null)
                {
                    AddSpread(player, expireAt);
                }
            }
        }

        var forkedPlayers = grandCrossOrder.GetNextBuffPlayers((uint)SID.ForkedLightning, 2);
        foreach (var (slot, expireAt, tellingTruth) in forkedPlayers)
        {
            // Real
            if (tellingTruth == true)
            {
                var player = Raid[slot];
                if (player != null)
                {
                    AddSpread(player, expireAt);
                }
            }

            // Fake
            if (tellingTruth == false)
            {
                var player = Raid[slot];
                if (player != null)
                {
                    AddStack(player, expireAt);
                }
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (active)
            base.DrawArenaForeground(pcSlot, pc);
        if (config.YarnPirenStrategy || config.P4KefkaSaysHints)
            DrawSafeSpots(pcSlot, pc, Arena.ZoneCircleOutline);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var firstZone = hints.ForbiddenZones.Count;
        if (active)
            base.AddAIHints(slot, actor, assignment, hints);
        if (assignment == PartyRolesConfig.Assignment.Unassigned || !active || NumCasts >= 4 || Stacks.Count + Spreads.Count == 0)
            return;
        List<ShapeDistance> safeSpots = [];
        DrawSafeSpots(slot, actor, (position, radius, color, _) =>
        {
            if (color == Colors.Safe)
                safeSpots.Add(new SDCircle(position, radius));
        });
        if (safeSpots.Count == 0)
            return;
        // The assigned group moves together; generic attraction to its old location would veto that move.
        hints.ForbiddenZones.RemoveRange(firstZone, hints.ForbiddenZones.Count - firstZone);
        foreach (var spread in ActiveSpreads)
        {
            if (spread.Target != actor)
                hints.AddForbiddenZone(new SDCircle(spread.Target.Position, spread.Radius + ExtraAISpreadThreshold), spread.Activation);
            else
                foreach (var player in Raid.WithoutSlot(includeDead: IncludeDeadTargets))
                    if (player != actor && !ActiveSpreads.Any(s => s.Target == player))
                        hints.AddForbiddenZone(new SDCircle(player.Position, spread.Radius + ExtraAISpreadThreshold), spread.Activation);
        }
        hints.AddForbiddenZone(new SDInvertedUnion([.. safeSpots]));
    }

    private void DrawSafeSpots(int pcSlot, Actor pc, Action<WPos, float, uint, float> add)
    {
        WDir north = new(0f, -1f);
        if (config.YarnPirenStrategy && FirstSet)
        {
            var neo = ((DMU)Module).NeoExdeath();
            if (neo == null || neo.IsDeadOrDestroyed || (neo.Position - Arena.Center).LengthSq() < 1f)
                return;
            north = (neo.Position - Arena.Center).Normalized();
        }
        var spread = Spreads.Any(s => s.Target == pc);
        var direction = spread ? (pc.Class.IsSupport() ? north.OrthoL() : north.OrthoR()) : (pc.Class.IsSupport() ? north : -north);
        add(Arena.Center + direction * 12f, 1f, active ? Colors.Safe : Colors.Danger, 2f);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (active)
        {
            base.AddHints(slot, actor, hints);
        }

        if (config.YarnPirenStrategy || !config.P4KefkaSaysHints || Stacks.Count == 0 && Spreads.Count == 0)
        {
            return;
        }

        var isSpread = false;
        for (var i = 0; i < Spreads.Count; ++i)
        {
            if (Spreads[i].Target == actor)
            {
                isSpread = true;
                break;
            }
        }
        if (isSpread)
        {
            var side = actor.Class.IsSupport() ? "West" : "East";
            hints.Add(active ? $"SPREAD {side} (Max Melee)!" : $"Next: SPREAD {side} (Max Melee)", active);
        }
        else
        {
            var side = actor.Class.IsSupport() ? "North" : "South";
            hints.Add(active ? $"STACK {side}!" : $"Next: STACK {side}", false);
        }
    }
}

// 4x accleration bombs where two are from 1st set and the other 2 are from the 2nd set, so it can a mix of truth and lie
// TODO move the StatusLose here for acceleration bomb to reset the playerStates since it follows the standard way to do it - wont change anything tho
// TODO improve timeline for the mechanic make the component deactivate itself, can most likely do it base on the number of buffs gone by increasing it StatusLose
sealed class AccelerationBomb(BossModule module) : Components.StayMove(module)
{
    private readonly GrandCrossOrder? grandCrossOrder = module.FindComponent<GrandCrossOrder>();
    public int NumCasts = 0;

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.AccelerationBomb)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                PlayerStates[slot] = default;
                ++NumCasts;
            }
        }
    }

    public override void Update()
    {
        foreach (var (slot, _) in Raid.WithSlot(true, true, true))
        {
            PlayerStates[slot] = default;
        }

        if (grandCrossOrder == null)
        {
            return;
        }

        foreach (var (slot, expireAt, tellingTruth) in grandCrossOrder.GetNextBuffPlayers((uint)SID.AccelerationBomb, 4))
        {
            if ((expireAt - WorldState.CurrentTime).TotalSeconds > 7d)
            {
                continue;
            }

            if (tellingTruth == true)
            {
                PlayerStates[slot] = new(Requirement.Stay, expireAt);
            }

            if (tellingTruth == false)
            {
                PlayerStates[slot] = new(Requirement.Move, expireAt);
            }
        }
    }
}

// 2x CursedShriek from the same set always
sealed class CursedShriek(BossModule module) : Components.GenericGaze(module)
{
    private readonly GrandCrossOrder? grandCrossOrder = module.FindComponent<GrandCrossOrder>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();
    private readonly List<(int slot, DateTime expireAt, bool inverted, Actor player)> pendingGazes = [];

    private bool HasPendingGaze(Actor pc)
    {
        var count = pendingGazes.Count;
        for (var i = 0; i < count; ++i)
        {
            if (pendingGazes[i].player == pc)
                return true;
        }
        return false;
    }
    readonly LightningSafeSpots? lightningSafeSpots = module.FindComponent<LightningSafeSpots>();
    private readonly List<Eye> eyes = [];

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.CursedShriekReal) or ((uint)AID.CursedShriekFake))
        {
            ++NumCasts;
        }
    }

    public override ReadOnlySpan<Eye> ActiveEyes(int pcSlot, Actor pcActor)
    {
        eyes.Clear();

        foreach (var (slot, expireAt, inverted, _) in pendingGazes)
        {
            if (slot == pcSlot)
            {
                continue;
            }

            var actor = Raid[slot];
            if (actor == null)
            {
                continue;
            }
            var loc = actor.Position.Quantized();
            eyes.Add(new(loc, expireAt, inverted: inverted, eyeCenter: loc));
        }

        return CollectionsMarshal.AsSpan(eyes);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (grandCrossOrder == null || NumCasts >= 2)
        {
            return;
        }

        if (pendingGazes.Count > 0)
        {
            var lookDir = pendingGazes[0].inverted ? "Look AT" : "Look AWAY";
            var side = actor.Class.IsSupport() ? "North" : "South";
            hints.Add(HasPendingGaze(actor)
                ? $"YOU ARE GAZE: Inside hitbox ({side}) — {lookDir}"
                : $"Party: Outside hitbox ({side}) — {lookDir}", false);
            return;
        }

        var players = grandCrossOrder.GetNextBuffPlayers((uint)SID.CursedShriek, 2);
        if (players.Count != 2)
        {
            return;
        }

        foreach (var player in players)
        {
            if (player.slot == slot)
            {
                hints.Add("You're Gaze", false);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (pendingGazes.Count == 0)
        {
            return;
        }

        hints.Add(pendingGazes[0].inverted ? "Look at gaze players" : "Look away from gaze players");
    }

    public override void Update()
    {
        pendingGazes.Clear();

        if (grandCrossOrder == null || NumCasts >= 2)
        {
            return;
        }

        var players = grandCrossOrder.GetNextBuffPlayers((uint)SID.CursedShriek, 2);
        if (players.Count != 2)
        {
            return;
        }

        for (var i = 0; i < players.Count; ++i)
        {
            if ((players[i].expireAt - WorldState.CurrentTime).TotalSeconds > 8d)
            {
                continue;
            }

            var player = Raid[players[i].slot];
            if (player == null)
            {
                continue;
            }

            pendingGazes.Add((players[i].slot, players[i].expireAt, players[i].tellingTruth == false, player));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        DrawSafeSpots(pcSlot, pc, Arena.ZoneCircleOutline);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (assignment == PartyRolesConfig.Assignment.Unassigned || pendingGazes.Count == 0)
            return;
        List<ShapeDistance> safeSpots = [];
        DrawSafeSpots(slot, actor, (position, radius, color, _) =>
        {
            if (color == Colors.Safe)
                safeSpots.Add(new SDCircle(position, radius));
        });
        if (safeSpots.Count > 0)
            hints.AddForbiddenZone(new SDInvertedUnion([.. safeSpots]), pendingGazes.Min(g => g.expireAt));
    }

    private void DrawSafeSpots(int pcSlot, Actor pc, Action<WPos, float, uint, float> add)
    {

        if (!dmuConfig.P4KefkaSaysHints || pendingGazes.Count == 0)
        {
            return;
        }

        // Special case: If lightning safe spots is null it means we are on the 2nd gaze which are just north and south spots instead
        if (lightningSafeSpots == null)
        {

            // Support gaze player
            if (HasPendingGaze(pc) && pc.Class.IsSupport())
            {
                add(Module.Center - new WDir(0, 2.0f), 1f, Colors.Safe, 2f);
            }

            // DD gaze player
            if (HasPendingGaze(pc) && pc.Class.IsDD())
            {
                add(Module.Center - new WDir(0, -2.0f), 1f, Colors.Safe, 2f);
            }

            // Support players
            if (!HasPendingGaze(pc) && pc.Class.IsSupport())
            {
                add(Module.Center - new WDir(0, 6.0f), 1f, Colors.Safe, 2f);
            }

            // DD players
            if (!HasPendingGaze(pc) && pc.Class.IsDD())
            {
                add(Module.Center - new WDir(0, -6.0f), 1f, Colors.Safe, 2f);
            }

            return;
        }

        var aoes = lightningSafeSpots.Casters;
        if (aoes.Count == 0)
        {
            return;
        }

        // For easier logic, we will just use where the actor casters are to handle the safe spots
        foreach (var aoe in aoes)
        {
            var rect = (AOEShapeRect)aoe.Shape;
            var forward = (aoe.Rotation + rect.DirectionOffset).ToDirection();
            var safeSpot = new WPos(0.0f, 0.0f);
            var matched = false;

            // Case 1: Either of these coordinates means we figure out the bad spot and go left of it
            //         so the lightning aoe will be around [117.662, 89.372] or [89.372, 82.292]
            if (aoe.Origin.AlmostEqual(new WPos(117.662f, 89.372f), 1.0f) ||
                aoe.Origin.AlmostEqual(new WPos(89.372f, 82.292f), 1.0f))
            {
                var edgeCenter = aoe.Origin - forward.OrthoL() * rect.HalfWidth;
                safeSpot = edgeCenter + forward * (Module.Center - edgeCenter).Dot(forward) - forward.OrthoL();
                matched = true;
            }

            // Case 2: The safe spots are in the question mark areas, this means we figure out the bad spot and go right of it
            //         so the lightning aoe will be around [110.582, 82.292] or [82.292, 89.372]
            if (aoe.Origin.AlmostEqual(new WPos(110.582f, 82.292f), 1.0f) ||
                aoe.Origin.AlmostEqual(new WPos(82.292f, 89.372f), 1.0f))
            {
                var edgeCenter = aoe.Origin + forward.OrthoL() * rect.HalfWidth;
                safeSpot = edgeCenter + forward * (Module.Center - edgeCenter).Dot(forward) + forward.OrthoL();
                matched = true;
            }

            if (!matched)
            {
                continue;
            }

            if (safeSpot == default)
                continue;

            // Support gaze player
            if (HasPendingGaze(pc) && pc.Class.IsSupport())
            {
                add(safeSpot - forward * 2f, 1f, Colors.Safe, 2f);
            }

            // DD gaze player
            if (HasPendingGaze(pc) && pc.Class.IsDD())
            {
                add(safeSpot + forward * 2f, 1f, Colors.Safe, 2f);
            }

            // Support players
            if (!HasPendingGaze(pc) && pc.Class.IsSupport())
            {
                add(safeSpot - forward * 6f, 1f, Colors.Safe, 2f);
            }

            // DD players
            if (!HasPendingGaze(pc) && pc.Class.IsDD())
            {
                add(safeSpot + forward * 6f, 1f, Colors.Safe, 2f);
            }
        }
    }
}

sealed class InfernoBaits(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> aoes = [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.StrayFlamesP4Puddle)
        {
            aoes.Add(new(new AOEShapeCircle(6.0f), caster.Position, caster.Rotation, actorID: caster.InstanceID));
        }

        if (spell.Action.ID == (uint)AID.StrayFlamesP4Donut)
        {
            aoes.Add(new(new AOEShapeDonut(6.0f, 40.0f), caster.Position, caster.Rotation, actorID: caster.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.StrayFlamesP4Puddle) or ((uint)AID.StrayFlamesP4Donut))
        {
            aoes.RemoveAll(aoe => aoe.ActorID == caster.InstanceID);
            ++NumCasts;
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        return CollectionsMarshal.AsSpan(aoes);
    }
}

sealed class Inferno(BossModule module) : Components.GenericBaitProximity(module, onlyShowOutlines: true)
{
    private readonly TsunamiInfernoOrder? tsunamiInfernoOrder = module.FindComponent<TsunamiInfernoOrder>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();
    public bool active = false;
    private bool? isPuddle;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (!active && CurrentBaits.Count > 0)
            hints.AddForbiddenZone(new SDInvertedCircle(Module.Center, 1f), CurrentBaits.Min(b => b.Activation));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is ((uint)AID.StrayFlamesP4Puddle) or ((uint)AID.StrayFlamesP4Donut))
        {
            CurrentBaits.Clear();
            active = true;
            isPuddle = spell.Action.ID == (uint)AID.StrayFlamesP4Puddle;
        }
    }

    public override void Update()
    {
        if (tsunamiInfernoOrder == null || active)
        {
            return;
        }

        var players = tsunamiInfernoOrder.GetNextBuffPlayers((uint)SID.EntropyP4, 8);
        if (players.Count == 0)
        {
            return;
        }

        isPuddle = players[0].tellingTruth == true;
        CurrentBaits.Clear();

        foreach (var (slot, expireAt, tellingTruth) in players)
        {
            var player = Raid[slot];
            if (player == null)
            {
                continue;
            }

            // Real
            if (tellingTruth == true)
            {
                CurrentBaits.Add(new(player.Position, DMUShapes.Circle6, expireAt));
            }

            // Fake
            if (tellingTruth == false)
            {
                CurrentBaits.Add(new(player.Position, DMUShapes.Donut6_40, expireAt));
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (dmuConfig.P4KefkaSaysHints && isPuddle != null)
        {
            hints.Add(isPuddle.Value
                ? "Inferno: REAL (Puddle) — Bait Mid then MOVE OUT"
                : "Inferno: FAKE (Donut) — Bait Mid & STAY IN");
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (dmuConfig.P4KefkaSaysHints && isPuddle != null)
        {
            hints.Add(isPuddle.Value
                ? "Inferno: Puddle — Bait Mid then MOVE OUT"
                : "Inferno: Donut — Bait Mid & STAY IN", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        if (!active && dmuConfig.P4KefkaSaysHints)
        {
            Arena.ZoneCircleOutline(new WPos(100.0f, 100.0f), 1.0f, Colors.Safe, 2.0f);
        }
    }
}

sealed class TsunamiBaits(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> aoes = [];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.StraySprayP4Puddle)
        {
            aoes.Add(new(new AOEShapeCircle(6.0f), caster.Position, caster.Rotation, actorID: caster.InstanceID));
        }

        if (spell.Action.ID == (uint)AID.StraySprayP4Donut)
        {
            aoes.Add(new(new AOEShapeDonut(6.0f, 40.0f), caster.Position, caster.Rotation, actorID: caster.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is ((uint)AID.StraySprayP4Puddle) or ((uint)AID.StraySprayP4Donut))
        {
            aoes.RemoveAll(aoe => aoe.ActorID == caster.InstanceID);
            NumCasts++;
        }
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        return CollectionsMarshal.AsSpan(aoes);
    }
}

sealed class Tsunami(BossModule module) : Components.GenericBaitProximity(module, onlyShowOutlines: true)
{
    private readonly TsunamiInfernoOrder? tsunamiInfernoOrder = module.FindComponent<TsunamiInfernoOrder>();
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();
    public bool active = false;
    private bool? isPuddle;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (!active && CurrentBaits.Count > 0)
            hints.AddForbiddenZone(new SDInvertedCircle(Module.Center, 1f), CurrentBaits.Min(b => b.Activation));
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is ((uint)AID.StraySprayP4Puddle) or ((uint)AID.StraySprayP4Donut))
        {
            CurrentBaits.Clear();
            active = true;
            isPuddle = spell.Action.ID == (uint)AID.StraySprayP4Puddle;
        }
    }

    public override void Update()
    {
        if (tsunamiInfernoOrder == null || active)
        {
            return;
        }

        var players = tsunamiInfernoOrder.GetNextBuffPlayers((uint)SID.DynamicFluidP4, 8);
        if (players.Count == 0)
        {
            return;
        }

        isPuddle = players[0].tellingTruth == false;
        CurrentBaits.Clear();

        foreach (var (slot, expireAt, tellingTruth) in players)
        {
            var player = Raid[slot];
            if (player == null)
            {
                continue;
            }

            // Real
            if (tellingTruth == true)
            {
                CurrentBaits.Add(new(player.Position, DMUShapes.Donut6_40, expireAt));
            }

            // Fake
            if (tellingTruth == false)
            {
                CurrentBaits.Add(new(player.Position, DMUShapes.Circle6, expireAt));
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (dmuConfig.P4KefkaSaysHints && isPuddle != null)
        {
            hints.Add(isPuddle.Value
                ? "Tsunami: FAKE (Puddle) — Bait Mid then MOVE OUT"
                : "Tsunami: REAL (Donut) — Bait Mid & STAY IN");
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (dmuConfig.P4KefkaSaysHints && isPuddle != null)
        {
            hints.Add(isPuddle.Value
                ? "Tsunami: Puddle — Bait Mid then MOVE OUT"
                : "Tsunami: Donut — Bait Mid & STAY IN", false);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        if (!active && dmuConfig.P4KefkaSaysHints)
        {
            Arena.ZoneCircleOutline(new WPos(100.0f, 100.0f), 1.0f, Colors.Safe, 2.0f);
        }
    }
}

sealed class UltimaUpsurge(BossModule module) : Components.RaidwideCast(module, (uint)AID.UltimaUpsurge);

// Customize version of P1 lightning safe spots function that uses the truth and lies stored throughout the phase instead
sealed class P4LightningSafeSpotsOLD(BossModule module) : LightningSafeSpots(module)
{
    private readonly KefkaOrder? kefkaOrder = module.FindComponent<KefkaOrder>();

    public override void Update()
    {
        if (kefkaOrder == null)
        {
            return;
        }

        var lightningCount = 0;
        var order = kefkaOrder.tellingTruthOrder;
        for (var i = 0; i < order.Count; ++i)
        {
            if (order[i].element == KefkaOrder.Element.Thunder)
                ++lightningCount;
        }
        if (lightningCount != 2)
        {
            return;
        }

        //questionMark = lightning[0].tellingTruth != lightning[1].tellingTruth;
    }
}
