namespace BossMod.Dawntrail.Chaotic.Ch01CloudOfDarkness;

// note: it seems that normally first wave (radius 7) hits people inside, and second wave (radius 5) hits people outside
// however, if some of the players in the mid are dead, some players on the outside will be hit by first wave (up to a total of 12 hits)
// if there are <= 12 players alive, everyone will be hit by the first wave, and the second wave will never happen
// so for safety we just show larger radius around everyone
sealed class DiffusiveForceParticleBeam(BossModule module) : Components.UniformStackSpread(module, default, 7f)
{
    public int NumCasts;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DiffusiveForceParticleBeam)
        {
            AddSpreads(Raid.WithoutSlot(true, false, true), Module.CastFinishAt(spell, 0.7d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.DiffusiveForceParticleBeamAOE1 or (uint)AID.DiffusiveForceParticleBeamAOE2)
        {
            ++NumCasts;
            if (spell.Action.ID == (uint)AID.DiffusiveForceParticleBeamAOE2)
            {
                Spreads.Clear();
                return;
            }
            var spreads = CollectionsMarshal.AsSpan(Spreads);
            var len = spreads.Length;
            var id = spell.MainTargetID;
            for (var i = 0; i < len; ++i)
            {
                if (id == spreads[i].Target.InstanceID)
                {
                    Spreads.RemoveAt(i);
                    break;
                }
            }
            var remaining = CollectionsMarshal.AsSpan(Spreads);
            var count = remaining.Length;
            var act = WorldState.FutureTime(1.6d);
            for (var i = 0; i < count; ++i)
            {
                ref var s = ref remaining[i];
                s.Radius = 5f;
                s.Activation = act;
            }
        }
    }
}
