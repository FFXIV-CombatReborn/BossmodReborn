namespace BossMod.Dawntrail.Raid.M07NBruteAbombinator;

sealed class AbominableBlink(BossModule module) : Components.BaitAwayIcon(module, 24f, (uint)IconID.AbominableBlink, (uint)AID.AbominableBlink, 6.3d, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (CurrentBaits.Count == 0)
        {
            return;
        }

        ref var bait = ref CurrentBaits.Ref(0);
        if (IsBaitTarget(actor))
        {
            hints.AddForbiddenZone(new SDRect(Arena.Center, new WDir(default, 1f), 24f, 24f, 25f), bait.Activation.AddSeconds(1d));
        }

        hints.AddPredictedDamage(Raid.WithSlot(false, true, true).Exclude(bait.Target).Mask(), bait.Activation);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (IsBaitTarget(actor))
        {
            hints.Add("Bait away!");
        }
    }
}
