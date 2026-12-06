namespace BossMod.Stormblood.Ultimate.UWU;

// searing wind: repeated 14y spreads on inferno howl targets; spread is removed once the debuff is about to expire
abstract class SearingWind(BossModule module) : Components.StrictUniformStackSpread(module, default, 14f, includeDeadTargets: true)
{
    public int NumCasts;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.InfernoHowl && WorldState.Actors.Find(spell.TargetID) is { } target)
        {
            AddSpread(target, WorldState.FutureTime(8d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.SearingWind)
        {
            return;
        }

        var spreads = CollectionsMarshal.AsSpan(Spreads);
        var len = spreads.Length;
        var index = -1;
        var minDistSq = float.MaxValue;
        for (var i = 0; i < len; ++i)
        {
            var distSq = (spell.TargetXZ - spreads[i].Target.Position).LengthSq();
            if (distSq < minDistSq)
            {
                minDistSq = distSq;
                index = i;
            }
        }
        if (index < 0)
        {
            return;
        }

        ref var spread = ref spreads[index];
        var status = spread.Target.FindStatus((uint)SID.SearingWind);
        if (status == null || (status.Value.ExpireAt - WorldState.CurrentTime).TotalSeconds < 6d)
        {
            ++NumCasts;
            Spreads.RemoveAt(index);
        }
        else
        {
            spread.Activation = WorldState.FutureTime(6d);
        }
    }
}

sealed class P2SearingWind(BossModule module) : SearingWind(module)
{
    public override (WPos, float)? GetSpreadDestination(int order, Actor target)
    {
        if (Module.FindComponent<P2AwakenedCharges>() != null)
        {
            return default;
        }

        // first set: single target goes opposite of the nail cluster
        if (order == 0 && NumCasts == 0 && Module.FindComponent<P2Nails>() is { RelativeNorth: var rel })
        {
            return (Arena.Center - rel.ToDirection() * 19f, 1f);
        }

        // later: both targets go to the edge left/right of relative north
        if (NumCasts > 0 && Module.FindComponent<BossPositioning>() is { DesiredRotation: { } relNorth })
        {
            var spot = (relNorth + (order == 0 ? 80f : -80f).Degrees()).ToDirection() * 19f;
            return (Arena.Center + spot, 1f);
        }

        return default;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        if (((UWU)Module).Ifrit() is { } ifrit)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(ifrit.Position, 5f, 0.1f));
        }
    }
}

// annihilation: searing wind target first dodges the ifrit dashes along the edge, then waits in front of the eye of the storm
sealed class P4SearingWind(BossModule module) : SearingWind(module)
{
    private readonly ArcList _safeAngles = new(default, default);
    private bool _dashMode = true;
    private int _numEyeOfTheStormCasts;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        switch (spell.Action.ID)
        {
            case (uint)AID.InfernoHowl:
                _safeAngles.Center = Arena.Center;
                _safeAngles.Radius = 18.5f;
                _safeAngles.Forbidden.Clear();
                var side = caster.Rotation.ToDirection().OrthoR() * 20f;
                _safeAngles.ForbidInfiniteRect(caster.Position, caster.Rotation, 9f);
                _safeAngles.ForbidInfiniteRect(caster.Position + side, caster.Rotation, 9f);
                _safeAngles.ForbidInfiniteRect(caster.Position - side, caster.Rotation, 9f);
                _safeAngles.ForbidInfiniteCone(Arena.Center, 180f.Degrees(), 135f.Degrees());
                break;
            case (uint)AID.EyeOfTheStorm:
                ++_numEyeOfTheStormCasts;
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.EyeOfTheStorm && _numEyeOfTheStormCasts > 0)
        {
            --_numEyeOfTheStormCasts;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.CrimsonCycloneCross)
        {
            _dashMode = false;
        }
    }

    public override (WPos, float)? GetSpreadDestination(int order, Actor target)
    {
        if (_dashMode)
        {
            var (min, max) = _safeAngles.NextAllowed(180f.Degrees(), false);
            var closest = min.Abs().Rad > max.Abs().Rad ? min : max;
            return (Arena.Center + closest.ToDirection() * 18.5f, 1.5f);
        }
        else if (_numEyeOfTheStormCasts > 0)
        {
            return (Arena.Center + new WDir(default, 11f), 0f);
        }
        else
        {
            return (Arena.Center + new WDir(default, 14f), 4f);
        }
    }
}
