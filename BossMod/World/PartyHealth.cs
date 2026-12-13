namespace BossMod.Autorotation;

public sealed class TrackPartyHealth(WorldState World)
{
    public record struct PartyMemberState
    {
        public int Slot;
        public int PredictedHP;
        public int PredictedHPMissing;
        public float AttackerStrength;
        // predicted ratio including pending HP loss and current attacker strength
        public float PredictedHPRatio;
        // current ratio execluding pending HP loss
        public float CurrentHPRatio;
        // remaining time on cleansable status, to avoid casting it on a target that will lose the status by the time we finish
        public float EsunableStatusRemaining;
        // tank invulns go here, but also statuses like Excog that give burst heal below a certain HP threshold
        // no point in spam healing a tank in an area with high mob density (like Sirensong Sea pull after second boss) until their excog falls off
        public float NoHealStatusRemaining;
        // Doom (1769 and possibly other statuses) is only removed once a player reaches full HP, must be healed asap
        public float DoomRemaining;
        public Vector2 AveragePosition;
        public float MoveDelta;
        public DateTime LastCombat;
    }

    public record struct PartyHealthState
    {
        public int LowestHPSlotCurrent;
        public int LowestHPSlotPredicted;
        public int Count;
        public float AvgCurrent;
        public float StdDevCurrent;
        public float AvgPredicted;
        public float StdDevPredicted;
    }

    public const float AOEBreakpointHPVariance = 0.25f;

    public readonly PartyMemberState[] PartyMemberStates = new PartyMemberState[PartyState.MaxAllies];
    public PartyHealthState PartyHealth = new();

    private bool _haveRealPartyMembers;
    private BitMask _trackedActors;

    public IEnumerable<(int, Actor)> TrackedMembers => World.Party.WithSlot().IncludedInMask(_trackedActors);

    private static bool IsNoHealStatus(uint id) => id is
        82 or
        409 or
        810 or
        811 or
        1220 or
        1836 or
        2685 or
        (uint)WAR.SID.BloodwhettingDefenseLong or
        3902 or
        2852 or
        2977 or
        2978 or
        3967 or
        1604;

    private float StatusDuration(DateTime expireAt) => Math.Max((float)(expireAt - World.CurrentTime).TotalSeconds, 0.0f);

    private PartyHealthState CalculatePartyHealthState(bool filterArea = false, WPos center = default, float radius = 0f)
    {
        var count = 0;
        var meanPred = 0f;
        var meanPred2 = 0f;
        var minPred = float.MaxValue;
        var minSlotPred = -1;
        var meanCur = 0f;
        var meanCur2 = 0f;
        var minCur = float.MaxValue;
        var minSlotCur = -1;
        var invCount = 0f;
        var bits = _trackedActors.Raw;
        while (bits != 0)
        {
            var slot = BitOperations.TrailingZeroCount(bits);
            bits &= bits - 1;
            var p = PartyMemberStates[slot];
            var act = World.Party[p.Slot];
            if (act == null || filterArea && !act.Position.InCircle(center, radius))
            {
                continue;
            }

            // player has tank invuln/excog/etc, skip them
            if (p.NoHealStatusRemaining > 1.5f && p.DoomRemaining == 0)
            {
                continue;
            }

            // no amount of healing can save player, skip them
            var diffs = CollectionsMarshal.AsSpan(act.PendingHPDifferences);
            var lenD = diffs.Length;
            for (var j = 0; j < lenD; ++j)
            {
                if (-diffs[j].Value >= act.HPMP.MaxHP)
                {
                    goto skip;
                }
            }

            ++count;

            var valCurrent = p.DoomRemaining > 0f ? 0.01f : p.CurrentHPRatio;
            if (valCurrent < minCur)
            {
                minCur = valCurrent;
                minSlotCur = p.Slot;
            }

            invCount = 1f / count;
            var deltaCur = valCurrent - meanCur;
            meanCur += deltaCur * invCount;
            var deltaCur2 = valCurrent - meanCur;
            meanCur2 += deltaCur * deltaCur2;

            var valPredicted = p.PredictedHPRatio;
            if (valPredicted < minPred)
            {
                minPred = valPredicted;
                minSlotPred = p.Slot;
            }
            var deltaPred = valPredicted - meanPred;
            meanPred += deltaPred * invCount;
            var deltaPred2 = valPredicted - meanPred;
            meanPred2 += deltaPred * deltaPred2;

        skip:
            ;
        }

        var variancePred = meanPred2 * invCount;
        var varianceCur = meanCur2 * invCount;
        return new PartyHealthState()
        {
            LowestHPSlotCurrent = minSlotCur,
            LowestHPSlotPredicted = minSlotPred,
            AvgCurrent = meanCur,
            AvgPredicted = meanPred,
            StdDevCurrent = MathF.Sqrt(varianceCur),
            StdDevPredicted = MathF.Sqrt(variancePred),
            Count = count
        };
    }

    private PartyHealthState CalcPartyHealthInArea(WPos center, float radius) => CalculatePartyHealthState(true, center, radius);

    public (Actor Target, PartyMemberState State)? BestSTHealTarget => PartyHealth.StdDevCurrent > AOEBreakpointHPVariance || PartyHealth.Count == 1 ? (World.Party[PartyHealth.LowestHPSlotCurrent]!, PartyMemberStates[PartyHealth.LowestHPSlotCurrent]) : null;

    public (Actor Target, PartyMemberState State)? BestSTHealTargetPredicted => PartyHealth.StdDevPredicted > AOEBreakpointHPVariance || PartyHealth.Count == 1 ? (World.Party[PartyHealth.LowestHPSlotPredicted]!, PartyMemberStates[PartyHealth.LowestHPSlotPredicted]) : null;

    public bool ShouldHealInArea(WPos center, float radius, float hpThreshold)
    {
        var st = CalcPartyHealthInArea(center, radius);
        return st.Count > 1 && st.StdDevCurrent <= AOEBreakpointHPVariance && st.AvgCurrent <= hpThreshold;
    }

    public bool PredictShouldHealInArea(WPos center, float radius, float hpThreshold)
    {
        var st = CalcPartyHealthInArea(center, radius);
        return st.Count > 1 && st.StdDevPredicted <= AOEBreakpointHPVariance && st.AvgPredicted <= hpThreshold;
    }

    public void Update(AIHints Hints)
    {
        // copied from veyn's HealerActions in EW bossmod - i am a thief
        BitMask esunas = default;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            var caster = World.Party[i];
            if (caster != null && !caster.IsDead && caster.CastInfo?.IsSpell(WHM.AID.Esuna) == true)
            {
                esunas.Set(World.Party.FindSlot(caster.CastInfo.TargetID));
            }
        }
        for (var i = PartyState.MaxAllianceSize; i < PartyState.MaxAllies; ++i)
        {
            var caster = World.Party[i];
            if (caster != null && !caster.IsDead && caster.CastInfo?.IsSpell(WHM.AID.Esuna) == true)
            {
                esunas.Set(World.Party.FindSlot(caster.CastInfo.TargetID));
            }
        }

        _haveRealPartyMembers = false;

        _trackedActors.Reset();

        for (var i = 0; i < PartyState.MaxAllies; ++i)
        {
            var shouldSkip = false;
            if (i >= PartyState.MaxPartySize)
            {
                // if we are running content with normal party, either duty support or human players, NPC allies should be ignored entirely
                if (_haveRealPartyMembers)
                {
                    shouldSkip = true;
                }

                // otherwise alliance should be skipped since healing actions generally can't target them
                if (i < PartyState.MaxAllianceSize)
                {
                    shouldSkip = true;
                }
            }

            var actor = World.Party[i];
            if (i > 0)
            {
                _haveRealPartyMembers |= actor?.Type == ActorType.Player;
            }

            if (actor == null || actor.IsDead || actor.HPMP.MaxHP == 0 || actor.FateID > 0 || shouldSkip)
            {
                PartyMemberStates[i] = new() { Slot = i };
                continue;
            }

            _trackedActors[i] = true;

            ref var state = ref PartyMemberStates[i];
            state.Slot = i;
            state.PredictedHP = actor.PendingHPRaw;
            state.PredictedHPMissing = (int)actor.HPMP.MaxHP - actor.PendingHPRaw;
            state.PredictedHPRatio = actor.PendingHPRatio;
            // include pending heals, but not pending damage - used for stuff like essential dignity, where the actor's actual HP ratio is important
            state.CurrentHPRatio = Math.Max(actor.HPRatio, actor.PendingHPRatio);
            state.AttackerStrength = 0;
            state.EsunableStatusRemaining = 0;
            state.DoomRemaining = 0;
            state.NoHealStatusRemaining = 0;
            var canEsuna = actor.IsTargetable && !esunas[i];
            foreach (ref readonly var s in actor.Statuses.AsSpan())
            {
                if (s.ID == 0)
                {
                    continue;
                }
                if (canEsuna && Utils.StatusIsRemovable(s.ID))
                {
                    state.EsunableStatusRemaining = Math.Max(StatusDuration(s.ExpireAt), state.EsunableStatusRemaining);
                }

                if (IsNoHealStatus(s.ID))
                {
                    state.NoHealStatusRemaining = StatusDuration(s.ExpireAt);
                }

                if (s.ID == 1769u)
                {
                    state.DoomRemaining = StatusDuration(s.ExpireAt);
                }
            }

            if (actor.InCombat)
            {
                state.LastCombat = World.CurrentTime;
            }

            var pos = actor.Position.ToVec2();
            if (state.AveragePosition == default)
            {
                state.AveragePosition = pos;
            }
            else
            {
                state.AveragePosition -= state.AveragePosition * World.Frame.Duration;
                state.AveragePosition += pos * World.Frame.Duration;
            }
            state.MoveDelta = (state.AveragePosition - pos).Length();
        }

        foreach (var enemy in Hints.PotentialTargets)
        {
            var targetSlot = World.Party.FindSlot(enemy.Actor.TargetID);
            if (_trackedActors[targetSlot])
            {
                ref var state = ref PartyMemberStates[targetSlot];
                state.AttackerStrength += enemy.AttackStrength;
                if (state.PredictedHPRatio < 0.99f)
                {
                    state.PredictedHPRatio -= enemy.AttackStrength;
                }
            }
        }

        foreach (var predicted in Hints.PredictedDamage)
        {
            var bits = predicted.Players.Raw;
            while (bits != 0)
            {
                var bit = BitOperations.TrailingZeroCount(bits);
                bits &= bits - 1;
                PartyMemberStates[bit].PredictedHPRatio -= 0.30f;
            }
        }

        PartyHealth = CalculatePartyHealthState();
    }
}
