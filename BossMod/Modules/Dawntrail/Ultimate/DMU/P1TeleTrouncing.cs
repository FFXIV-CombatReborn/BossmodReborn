
using Direction = BossMod.Dawntrail.Ultimate.DMU.P1TeleTrouncingData.Direction;

namespace BossMod.Dawntrail.Ultimate.DMU;

sealed class TeleTrouncing : Components.GenericAOEs
{
    private readonly record struct ArrowDebuff(Direction Direction, DateTime Activation);
    private readonly List<List<ArrowDebuff>> debuffs = [];
    private readonly List<List<(WPos safeSpot, DateTime activation)>> arrowHints = [];
    private readonly List<AOEInstance> arrows = [];
    private readonly AOEShapeCircle shape = new(2.0f);
    private readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();

    public TeleTrouncing(BossModule module) : base(module)
    {
        for (var i = 0; i < PartyState.MaxPartySize; i++)
        {
            debuffs.Add([
                new ArrowDebuff(),
                new ArrowDebuff()
            ]);

            arrowHints.Add([]);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var direction = (SID)status.ID switch
        {
            SID.TelePortentUP or SID.TelePortentUP2 => Direction.UP,
            SID.TelePortentDOWN or SID.TelePortentDOWN2 => Direction.DOWN,
            SID.TelePortentLEFT or SID.TelePortentLEFT2 => Direction.LEFT,
            SID.TelePortentRIGHT or SID.TelePortentRIGHT2 => Direction.RIGHT,
            _ => Direction.NONE
        };

        if (direction == Direction.NONE)
        {
            return;
        }

        if (Raid.FindSlot(actor.InstanceID) is var slot && slot < 0)
        {
            return;
        }

        var duration = (status.ExpireAt - WorldState.CurrentTime).TotalSeconds;
        if (duration > 8)
        {
            debuffs[slot][1] = new ArrowDebuff(direction, status.ExpireAt);
        }
        else
        {
            debuffs[slot][0] = new ArrowDebuff(direction, status.ExpireAt);
        }

        var firstArrow = debuffs[slot][0];
        var secondArrow = debuffs[slot][1];

        if (firstArrow.Direction == Direction.NONE || secondArrow.Direction == Direction.NONE)
        {
            return;
        }

        if (!P1TeleTrouncingData.TryGetSafeSpots(dmuConfig.TeleTrouncing, firstArrow.Direction, secondArrow.Direction, out var safeSpots))
        {
            return;
        }

        if (safeSpots.Arrow1.Direction == firstArrow.Direction)
        {
            arrowHints[slot].Add((safeSpots.Arrow1.SafeSpot, firstArrow.Activation));
            arrowHints[slot].Add((safeSpots.Arrow2.SafeSpot, secondArrow.Activation));
        }
        else
        {
            arrowHints[slot].Add((safeSpots.Arrow2.SafeSpot, firstArrow.Activation));
            arrowHints[slot].Add((safeSpots.Arrow1.SafeSpot, secondArrow.Activation));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        var direction = (SID)status.ID switch
        {
            SID.TelePortentUP or SID.TelePortentUP2 => Direction.UP,
            SID.TelePortentDOWN or SID.TelePortentDOWN2 => Direction.DOWN,
            SID.TelePortentLEFT or SID.TelePortentLEFT2 => Direction.LEFT,
            SID.TelePortentRIGHT or SID.TelePortentRIGHT2 => Direction.RIGHT,
            _ => Direction.NONE
        };

        if (direction == Direction.NONE)
        {
            return;
        }

        if (Raid.FindSlot(actor.InstanceID) is var slot && slot < 0)
        {
            return;
        }

        if (arrowHints[slot].Count >= 2 && debuffs[slot][0].Direction == debuffs[slot][1].Direction)
        {
            // Both arrows share the same direction, so either spot can be dropped first.
            // Remove whichever spot Arrow 1 was actually dropped on and keep the remaining empty spot for Arrow 2.
            var d0 = (actor.Position - arrowHints[slot][0].safeSpot).LengthSq();
            var d1 = (actor.Position - arrowHints[slot][1].safeSpot).LengthSq();
            var remainingSpot = d1 < d0 ? arrowHints[slot][0].safeSpot : arrowHints[slot][1].safeSpot;
            var secondActivation = arrowHints[slot][1].activation;
            arrowHints[slot].Clear();
            arrowHints[slot].Add((remainingSpot, secondActivation));
        }
        else if (arrowHints[slot].Count != 0)
        {
            arrowHints[slot].RemoveAt(0);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.TeleTrouncing1)
        {
            NumCasts++;
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.TeleTrouncingArrow)
        {
            arrows.Add(new(shape, actor.Position, actor.Rotation, actorID: actor.InstanceID));
        }
    }

    public override void OnActorEventStateChange(Actor actor, byte value)
    {
        if (actor.OID == (uint)OID.TeleTrouncingArrow && value == 7)
        {
            arrows.RemoveAll(aoe => aoe.ActorID == actor.InstanceID);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (dmuConfig.TeleTrouncing == DMUConfig.P1TeleTrouncingStrategy.TeleTrouncingNone || arrowHints[slot].Count == 0)
        {
            return;
        }

        hints.Add(arrowHints[slot].Count >= 2 ? "Arrow 1 (green) -> Arrow 2 (red)" : "Arrow 2 (green)", false);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (dmuConfig.TeleTrouncing == DMUConfig.P1TeleTrouncingStrategy.TeleTrouncingNone)
        {
            return;
        }

        if (arrowHints[pcSlot].Count == 0)
        {
            return;
        }

        if (arrowHints[pcSlot].Count >= 2)
        {
            Arena.AddLine(arrowHints[pcSlot][0].safeSpot, arrowHints[pcSlot][1].safeSpot, Colors.Safe);
        }

        for (var i = 0; i < arrowHints[pcSlot].Count; i++)
        {
            Arena.ZoneCircleOutline(arrowHints[pcSlot][i].safeSpot, PositionDrawSize.NORMAL, i == 0 ? Colors.Safe : Colors.Danger, 2.0f);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        base.DrawArenaBackground(pcSlot, pc);

        if (arrows.Count == 0)
        {
            return;
        }

        foreach (var arrow in arrows)
        {
            Arena.AddLine(arrow.Origin + arrow.Rotation.ToDirection(), arrow.Origin + (arrow.Rotation + 90.Degrees()).ToDirection(), Colors.Background);
            Arena.AddLine(arrow.Origin + arrow.Rotation.ToDirection(), arrow.Origin + (arrow.Rotation - 90.Degrees()).ToDirection(), Colors.Background);
            Arena.AddLine(arrow.Origin + arrow.Rotation.ToDirection(), arrow.Origin + (arrow.Rotation + 180.Degrees()).ToDirection(), Colors.Background);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (dmuConfig.TeleTrouncing == DMUConfig.P1TeleTrouncingStrategy.TeleTrouncingNone)
        {
            return;
        }

        if (arrowHints[slot].Count == 0 || debuffs[slot].Count == 0)
        {
            return;
        }

        hints.AddForbiddenZone(new SDInvertedCircle(arrowHints[slot][0].safeSpot, PositionAIRadius.PRECISE), arrowHints[slot][0].activation);
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(arrows);
}

sealed class TeleTrouncingTethers(BossModule module) : Components.UniformStackSpread(module, 5.0f, 5.0f)
{
    private readonly WPos tetherSleepSource = new(107.000f, 43.000f);
    //private readonly WPos tetherConfusionSource = new WPos(95.000f, 25.000f); - keep for the position as it might be needed later on
    public bool? supportHasSleep = null;
    private static readonly PartyRolesConfig partyConfig = Service.Config.Get<PartyRolesConfig>();
    private static readonly DMUConfig dmuConfig = Service.Config.Get<DMUConfig>();
    private readonly DoubleTroubleTrapStacksTeleTrouncing? doubleTroubleTrapStacksTeleTrouncing = module.FindComponent<DoubleTroubleTrapStacksTeleTrouncing>();
    public bool debuffActive = false; // There is a slight delay between the tethers being removed & applying the debuff, so we want for a player to actually get the debuff
    public BitMask debuffPlayers = default; // Used to count how many have the debuffs since players can die, and we don't want to exit the component early

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.Sleep or (uint)SID.Confused && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            debuffActive = true;
            debuffPlayers.Set(slot);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.Sleep or (uint)SID.Confused && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            debuffPlayers.Clear(slot);
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID.GravenImageTether || Raid.FindSlot(tether.Target) is var slot && slot < 0)
        {
            return;
        }

        var target = WorldState.Actors.Find(tether.Target);
        if (target == null)
        {
            return;
        }

        if (source.Position.AlmostEqual(tetherSleepSource, 5.0f))
        {
            supportHasSleep = target.Class.IsSupport();
            AddSpread(target, WorldState.FutureTime(5.7f));
            return;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.IdyllicWill)
        {
            Spreads.RemoveAll(actor => actor.Target.InstanceID == spell.MainTargetID);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);

        if (dmuConfig.TeleTrouncing == DMUConfig.P1TeleTrouncingStrategy.TeleTrouncingNone || debuffPlayers[slot])
        {
            return;
        }

        if (doubleTroubleTrapStacksTeleTrouncing is { Active: true })
        {
            return;
        }

        if (!dmuConfig.TeleTrouncingStaticSpots && supportHasSleep == null)
        {
            return;
        }

        hints.Add(dmuConfig.TeleTrouncing == DMUConfig.P1TeleTrouncingStrategy.Filipino_Box
            ? "Go to static spot (G1 West, G2 East; Tank/Ranged North, Healer/Melee South)"
            : dmuConfig.TeleTrouncingStaticSpots
            ? "Go to static tether spot (Tank/Melee inside, Healer/Ranged outside)"
            : "Go to tether spot", false);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        if (dmuConfig.TeleTrouncing == DMUConfig.P1TeleTrouncingStrategy.TeleTrouncingNone)
        {
            return;
        }

        if (doubleTroubleTrapStacksTeleTrouncing is { Active: true })
        {
            return;
        }

        if (!dmuConfig.TeleTrouncingStaticSpots && supportHasSleep == null)
        {
            return;
        }

        var slots = partyConfig.SlotsPerAssignment(Raid);
        if (slots.Length == 0)
        {
            return;
        }
        var assignment = partyConfig[Raid.Members[pcSlot].ContentId];

        P1TeleTrouncingTethersData.TryGetSafeSpots(dmuConfig.TeleTrouncing, assignment, dmuConfig.TeleTrouncingStaticSpots, supportHasSleep.GetValueOrDefault(), out var safeSpot);
        if (safeSpot == default)
        {
            return;
        }

        if (debuffPlayers[pcSlot])
        {
            return;
        }

        Arena.ZoneCircleOutline(safeSpot, PositionDrawSize.NORMAL, Colors.Safe, 2.0f);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (dmuConfig.TeleTrouncing == DMUConfig.P1TeleTrouncingStrategy.TeleTrouncingNone)
        {
            base.AddAIHints(slot, actor, assignment, hints);
            return;
        }

        if (Spreads.Count != 0)
        {
            hints.AddPredictedDamage(Raid.WithSlot(false, true, true).Mask(), Spreads[0].Activation, AIHints.PredictedDamageType.Raidwide);
        }

        if (!dmuConfig.TeleTrouncingStaticSpots && supportHasSleep == null)
        {
            return;
        }

        // Case: if knockbacks are active, we resolve them first then move to our position
        if (doubleTroubleTrapStacksTeleTrouncing is { Active: true })
        {
            return;
        }

        P1TeleTrouncingTethersData.TryGetSafeSpots(dmuConfig.TeleTrouncing, assignment, dmuConfig.TeleTrouncingStaticSpots, supportHasSleep.GetValueOrDefault(), out var safeSpot);
        if (safeSpot == default)
        {
            return;
        }

        if (debuffPlayers[slot])
        {
            return;
        }

        // There is a gap between the spread being removed & the debuff being applied
        var activation = Spreads.Count > 0 ? Spreads[0].Activation : default;
        hints.AddForbiddenZone(new SDInvertedCircle(safeSpot, PositionAIRadius.PRECISE), activation);
    }
}

sealed class DoubleTroubleTrapStacksTeleTrouncing(BossModule module) : DoubleTroubleTrapStacks(module)
{
    private WPos GetSafeSpot(Actor actor)
    {
        var spots = dmuConfig.TeleTrouncing switch
        {
            DMUConfig.P1TeleTrouncingStrategy.Freaky_Arrow => P1DoubleTroubleKnockBackData.TeleTrouncingDoubleTroubleSpots,
            DMUConfig.P1TeleTrouncingStrategy.Static_Freaky => P1DoubleTroubleKnockBackData.StaticFreakyDoubleTroubleSpots,
            DMUConfig.P1TeleTrouncingStrategy.Filipino_Box => P1DoubleTroubleKnockBackData.FilipinoBoxDoubleTroubleSpots,
            DMUConfig.P1TeleTrouncingStrategy.Modified_Xolo => P1DoubleTroubleKnockBackData.StackSafeSpots,
            _ => null
        };
        if (spots == null || !spots.TryGetValue(actor.Role, out var roleSpots))
        {
            return default;
        }

        return IsStackTarget(actor) ? roleSpots.stackDebuff : roleSpots.stackHelper;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!resolving || !Active || Stacks.Count == 0)
        {
            return;
        }

        AddStackPrediction(hints);

        if (dmuConfig.DoubleTrouble == DMUConfig.P1DoubleTroubleStrategy.DoubleTroubleNone)
        {
            return;
        }

        var safeSpot = GetSafeSpot(actor);
        if (safeSpot == default)
        {
            return;
        }

        hints.AddForbiddenZone(new SDInvertedCircle(safeSpot, PositionAIRadius.PRECISE), Stacks[0].Activation);
    }

    protected override void DrawForegroundHints(int pcSlot, Actor pc)
    {
        var safeSpot = GetSafeSpot(pc);
        if (safeSpot == default)
        {
            return;
        }

        Arena.ZoneCircleOutline(safeSpot, PositionDrawSize.NORMAL, Colors.Safe, 2.0f);
    }
}
