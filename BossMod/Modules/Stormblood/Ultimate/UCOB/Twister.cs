namespace BossMod.Stormblood.Ultimate.UCOB;

abstract class TwisterBase(BossModule module) : Components.CastTwister(module, 1.25f, (uint)OID.VoidzoneTwister, (uint)AID.Twister, 0.3f, 0.8f) // TODO: verify radius
{
    public int NumPredicted => PredictedPositions.Count;
}

sealed class Twister(BossModule module) : TwisterBase(module);

sealed class P1Twister(BossModule module) : TwisterBase(module)
{
    public override bool KeepOnPhaseChange => true;
}

// prevents dropping twisters in our prescribed fireball stack spot (in front of twintania, towards the center)
// once twisters have spawned, the spot is free again
sealed class P1TwisterFireball(BossModule module) : Components.CastCounter(module, (uint)AID.Twister)
{
    private bool _twistersSpawned;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.VoidzoneTwister)
        {
            _twistersSpawned = true;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_twistersSpawned)
        {
            return;
        }
        var twin = Module.PrimaryActor;
        var dropPosition = twin.Position + twin.DirectionTo(Arena.Center) * (twin.HitboxRadius + 3f);
        hints.AddForbiddenZone(new SDCircle(dropPosition, 2.5f), DateTime.MaxValue);
    }
}
