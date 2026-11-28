namespace BossMod.Stormblood.Ultimate.UWU;

abstract class VulcanBurst(BossModule module, uint aid, Actor? source) : Components.GenericKnockback(module, aid)
{
    protected Actor? SourceActor = source;

    private readonly Knockback[] _oneKnockback = new Knockback[1];
    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (SourceActor != null)
        {
            _oneKnockback[0] = new(SourceActor.Position, 15f); // TODO: activation
            return _oneKnockback;
        }
        return [];
    }
}

sealed class P2VulcanBurst(UWU module) : VulcanBurst(module, (uint)AID.VulcanBurst, module.Ifrit());
sealed class P4VulcanBurst(UWU module) : VulcanBurst(module, (uint)AID.VulcanBurstUltima, module.Ultima());
