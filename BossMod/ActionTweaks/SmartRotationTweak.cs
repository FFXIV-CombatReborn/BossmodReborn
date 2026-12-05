namespace BossMod;

[ConfigDisplay(Name = "Smart character orientation", Parent = typeof(ActionTweaksConfig), Order = -20)]
class SmartRotationConfig : ConfigNode
{
    [PropertyDisplay("Enabled", tooltip: "Replace in-game 'auto face target' option with a smarter alternative.\nWhen using an action, changes direction only if target is not in frontal cone.\nDuring cast, keep character facing the target.")]
    public bool Enabled = true;

    [PropertyDisplay("Automatically avoid gazes")]
    public bool AvoidGazes = true;

    [PropertyDisplay("Time before gaze activation to start avoiding")]
    [PropertySlider(0, 10, Speed = 0.01f)]
    public float MinTimeToAvoid = 0.5f;
}

// Tweak to automatically rotate a character to avoid gazes and similar mechanics.
// - when gaze is expected and attack is initiated, if it's possible to rotate so that target is in frontal cone and avoid gaze, do so
// - when gaze is expected (with some configurable leeway) and would hit player with current facing, rotate away
// - when gaze is imminent (with some configurable short leeway) and it's not possible to hit target without being hit by a gaze, block casts and attacks
public sealed class SmartRotationTweak(WorldState ws, AIHints hints)
{
    private readonly record struct SpellOrientationFlags(bool NeedFace, bool TargetArea, bool SelfOnly);

    private static readonly SmartRotationConfig _config = Service.Config.Get<SmartRotationConfig>();
    private static readonly Dictionary<uint, SpellOrientationFlags> _spellOrientationCache = [];
    private readonly DisjointSegmentList _forbidden = new();
    private static readonly Angle _minWindow = 5f.Degrees();
    public static bool Enabled => _config.Enabled;

    // return 'ideal orientation' for a spell, or null if spell is not oriented (self-targeted or does not require facing)
    public Angle? GetSpellOrientation(uint spellId, WPos playerPos, bool targetIsSelf, WPos? targetPos, WPos targetLoc)
    {
        if (!_spellOrientationCache.TryGetValue(spellId, out var flags))
        {
            var data = Service.LuminaRow<Lumina.Excel.Sheets.Action>(spellId);
            if (data == null || !data.Value.NeedToFaceTarget || data.Value.Range == 0)
            {
                flags = default;
            }
            else
            {
                flags = new(true, data.Value.TargetArea, ActionDefinitions.Instance.SpellAllowedTargets(data.Value) == ActionTargets.Self);
            }
            _spellOrientationCache[spellId] = flags;
        }

        if (!flags.NeedFace)
        {
            return null;
        }

        if (flags.TargetArea)
        {
            return Angle.FromDirection(targetLoc - playerPos);
        }
        targetIsSelf |= flags.SelfOnly;
        return targetIsSelf || targetPos == null ? null : Angle.FromDirection(targetPos.Value - playerPos);
    }

    public Angle? GetSafeRotation(Angle currentDirection, Angle? preferredDirection, Angle preferredHalfWidth)
    {
        var aiEnabled = AI.AIManager.Instance?.Beh != null || Autorotation.MiscAI.NormalMovement.Instance != null;
        if (!_config.Enabled && !aiEnabled)
        {
            return null;
        }

        var midpoint = preferredDirection ?? default; // center angles in forbidden list around this midpoint, to simplify preferred check later
        var currentOffset = (currentDirection - midpoint).Normalized();

        if (hints.ForbiddenDirections.Count == 0 || !(_config.AvoidGazes || aiEnabled))
        {
            return preferredDirection != null && currentOffset.Abs().Rad >= preferredHalfWidth.Rad ? midpoint : null;
        }

        _forbidden.Clear();
        if (_config.AvoidGazes || aiEnabled)
        {
            var deadline = ws.FutureTime(_config.MinTimeToAvoid);
            foreach (var d in hints.ForbiddenDirections)
            {
                if (d.activation > deadline)
                {
                    continue;
                }

                var center = (d.center - midpoint).Normalized();
                var min = center - d.halfWidth;
                if (min.Rad < -MathF.PI)
                {
                    _forbidden.Add(min.Rad + Angle.DoublePI, MathF.PI);
                    min = -MathF.PI.Radians();
                }
                var max = center + d.halfWidth;
                if (max.Rad > MathF.PI)
                {
                    _forbidden.Add(-MathF.PI, max.Rad - Angle.DoublePI);
                    max = MathF.PI.Radians();
                }
                _forbidden.Add(min.Rad, max.Rad);
            }
        }

        if (preferredDirection != null && currentOffset.Abs().Rad >= preferredHalfWidth.Rad)
        {
            // current direction is bad, we want to rotate to preferred, if possible
            // note that midpoint is equal to preferred, and corresponds to 0 in forbidden list
            if (!_forbidden.Contains(0))
            {
                return midpoint;
            }
        }
        else
        {
            // current direction is ok, do nothing if it's safe
            if (!_forbidden.Contains(currentOffset.Rad))
            {
                return null;
            }
        }

        // ok, we need to rotate to safety
        // see if we can find a safe direction within preferred window
        static (float width, float mid) initBest(float min, float max) => (max - min, 0.5f * (min + max));
        static void updateBest(ref (float width, float mid) best, float min, float max)
        {
            var width = max - min;
            if (width > best.width)
            {
                best.width = width;
                best.mid = 0.5f * (min + max);
            }
        }

        if (preferredDirection != null)
        {
            var rad = preferredHalfWidth.Rad;
            var coneMin = -rad;
            var coneMax = rad;
            var intersection = _forbidden.Intersect(coneMin, coneMax);
            var count = intersection.count;
            if (count == 0)
            {
                return midpoint; // entire frontal cone is safe, rotate to preferred
            }

            // find widest safe range in a cone around preferred direction
            var first = intersection.first;
            var best = initBest(coneMin, Math.Max(_forbidden[first].Min, coneMin));

            for (var i = 1; i < count; ++i)
            {
                updateBest(ref best, _forbidden[first + i - 1].Max, _forbidden[first + i].Min);
            }

            updateBest(ref best, Math.Min(_forbidden[first + count - 1].Max, coneMax), coneMax);

            if (best.width >= _minWindow.Rad)
            {
                return midpoint + best.mid.Radians();
            }
        }

        // find widest safe range in the whole circle
        {
            var best = initBest(_forbidden[^1].Max, _forbidden[0].Min + Angle.DoublePI);
            var countF = _forbidden.Count;
            for (var i = 1; i < countF; ++i)
            {
                updateBest(ref best, _forbidden[i - 1].Max, _forbidden[i].Min);
            }

            return midpoint + best.mid.Radians();
        }
    }
}
