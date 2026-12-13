namespace BossMod.RealmReborn.Extreme.Ex2Garuda;

abstract class MistralSong : Components.GenericLineOfSightAOE
{
    private readonly WPos _predictedPosition;

    public MistralSong(BossModule module, WPos predictedPosition) : base(module, (uint)AID.MistralSong, 31.7f, true)
    {
        _predictedPosition = predictedPosition;
        Modify(_predictedPosition, ActiveBlockers());
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Modify(caster.Position, ActiveBlockers());
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Modify(null, ActiveBlockers());
        }
    }

    private (WPos, float)[] ActiveBlockers()
    {
        var monoliths = Module.Enemies((uint)OID.Monolith);
        var count = monoliths.Count;
        var blockers = new (WPos, float)[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var a = monoliths[i];
            if (!a.IsDead)
            {
                blockers[index++] = (a.Position, a.HitboxRadius - 0.5f);
            }
        }
        return index == count ? blockers : blockers[..index];
    }
}
sealed class MistralSong1(BossModule module) : MistralSong(module, new(0f, -13f));
sealed class MistralSong2(BossModule module) : MistralSong(module, new(13f, 0f));
