namespace BossMod.Dawntrail.Raid.M10NDaringDevils;

// ---------
// Constants
// ---------
static class InsaneAirData
{
    public static readonly AOEShapeCone SnapCone = new(60f, 20f.Degrees()); // total 40 degrees
}

// -----------------------
// Baited conal telegraphs
// -----------------------

// Dynamic tracking cones during Insane Air: origin = closest surfboard marker, aim = marked player (updates every frame).

sealed class InsaneAirSnaps(BossModule module) : Components.GenericBaitAway(module, damageType: AIHints.PredictedDamageType.Raidwide)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID is (uint)IconID._Gen_Icon_m0982trg_d0c or (uint)IconID._Gen_Icon_m0982trg_f0c && actor.OID == (uint)OID._Gen_ && WorldState.Actors.Find(targetID) is Actor target)
        {
            CurrentBaits.Add(new(actor, target, InsaneAirData.SnapCone, WorldState.FutureTime(2.4d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.PlungingSnap1:
            case (uint)AID.BlastingSnap1:
                for (var i = CurrentBaits.Count - 1; i >= 0; --i)
                {
                    if (CurrentBaits[i].Source.Position.AlmostEqual(caster.Position, 1f))
                    {
                        CurrentBaits.RemoveAt(i);
                    }
                }
                break;
            case (uint)AID.DiversDare:
            case (uint)AID.DiversDare1:
                CurrentBaits.Clear();
                break;
        }
    }
}

// -----------------------------
// Persistent fire cone "puddles"
// -----------------------------
sealed class BlastingSnapPersistent(BossModule module) : TrackedVoidzones(module, InsaneAirData.SnapCone, (uint)OID.BlastingSnapVoidzone)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        // fire snap resolves -> persistent cone at the helper's pos/rot
        if (spell.Action.ID == (uint)AID.BlastingSnap1)
        {
            Predict(caster.Position, caster.Rotation, WorldState.CurrentTime);
        }
    }
}
