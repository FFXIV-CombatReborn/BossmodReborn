namespace BossMod.Endwalker.Ultimate.DSR;

sealed class P2Discomposed(BossModule module) : BossComponent(module)
{
    public bool Applied;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Discomposed)
        {
            Applied = true;
        }
    }
}
