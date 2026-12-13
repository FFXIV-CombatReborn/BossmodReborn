namespace BossMod.Endwalker.Savage.P12S1Athena;

class EngravementOfSouls1Spread(BossModule module) : Components.UniformStackSpread(module, default, 3f, raidwideOnResolve: false, includeDeadTargets: true)
{
    public enum DebuffType { None, Light, Dark }

    struct PlayerState
    {
        public DebuffType Debuff;
        public WPos CachedSafespot;
    }

    private readonly P12S1AthenaConfig _config = Service.Config.Get<P12S1AthenaConfig>();
    private readonly EngravementOfSoulsTethers? _tethers = module.FindComponent<EngravementOfSoulsTethers>();
    private readonly PlayerState[] _states = new PlayerState[PartyState.MaxPartySize];

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);

        var safespot = CalculateSafeSpot(pcSlot);
        if (safespot != default)
        {
            Arena.ZoneCircleOutline(safespot, 1f, Colors.Safe);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var type = status.ID switch
        {
            (uint)SID.UmbralbrightSoul => DebuffType.Light,
            (uint)SID.AstralbrightSoul => DebuffType.Dark,
            _ => DebuffType.None
        };
        if (type != DebuffType.None && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _states[slot].Debuff = type;
            AddSpread(actor, WorldState.FutureTime(10.1d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.UmbralGlow or (uint)AID.AstralGlow)
        {
            Spreads.Clear();
        }
    }

    private WPos CalculateSafeSpot(int slot)
    {
        if (_states[slot].CachedSafespot == default && _states[slot].Debuff != DebuffType.None && _tethers != null && _tethers.CurrentBaits.Count == 4)
        {
            switch (_config.Engravement1Hints)
            {
                case P12S1AthenaConfig.EngravementOfSouls1Strategy.Default:
                    WDir[] offsets = [new(+1f, -1f), new(+1f, +1f), new(-1f, +1f), new(-1f, -1f)]; // CW from N
                    var relevantTether = _states[slot].Debuff == DebuffType.Light ? EngravementOfSoulsTethers.TetherType.Dark : EngravementOfSoulsTethers.TetherType.Light;
                    List<(WPos pos, bool relevant)> expectedPositions = [];
                    var states = _tethers.States;
                    for (var i = 0; i < states.Length; ++i)
                    {
                        var s = states[i];
                        if (s.Source != null)
                        {
                            expectedPositions.Add((s.Source.Position + 40f * s.Source.Rotation.ToDirection(), s.Tether == relevantTether));
                        }
                    }
                    if (!(Raid[slot]?.Class.IsSupport() ?? false))
                    {
                        Array.Reverse(offsets);
                    }

                    WPos? firstMatch = null;
                    for (var i = 0; i < offsets.Length && firstMatch == null; ++i)
                    {
                        var p = Arena.Center + 7f * offsets[i];
                        var bestDistSq = float.MaxValue;
                        var bestRelevant = false;
                        for (var j = 0; j < expectedPositions.Count; ++j)
                        {
                            var distSq = (expectedPositions[j].pos - p).LengthSq();
                            if (distSq < bestDistSq)
                            {
                                bestDistSq = distSq;
                                bestRelevant = expectedPositions[j].relevant;
                            }
                        }
                        if (bestRelevant)
                        {
                            firstMatch = p;
                        }
                    }
                    if (firstMatch != null)
                    {
                        _states[slot].CachedSafespot = firstMatch.Value;
                    }

                    break;
            }
        }
        return _states[slot].CachedSafespot;
    }
}
