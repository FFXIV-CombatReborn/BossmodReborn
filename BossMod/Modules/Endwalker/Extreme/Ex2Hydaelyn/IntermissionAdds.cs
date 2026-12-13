namespace BossMod.Endwalker.Extreme.Ex2Hydaelyn;

// component for intermission adds (crystals & echoes)
sealed class IntermissionAdds(BossModule module) : BossComponent(module)
{
    private readonly HashSet<ulong> _activeCrystals = [];

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var echo in Module.Enemies((uint)OID.Echo))
        {
            Arena.Actor(echo);
        }

        // note that there are two crystals per position, one targetable and one not - untargetable one can be tethered to second echo
        foreach (var crystal in Module.Enemies((uint)OID.CrystalOfLight))
        {
            if (crystal.IsTargetable && !crystal.IsDead)
            {
                var isActive = _activeCrystals.Contains(crystal.InstanceID);
                Arena.Actor(crystal, isActive ? Colors.Danger : Colors.PlayerGeneric);
            }

            var tether = WorldState.Actors.Find(crystal.Tether.Target);
            if (tether != null)
            {
                Arena.AddLine(crystal.Position, tether.Position, Colors.Danger);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.IncreaseConviction)
        {
            _activeCrystals.Add(caster.InstanceID);
        }
    }
}
