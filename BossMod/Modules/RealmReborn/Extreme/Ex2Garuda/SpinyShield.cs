namespace BossMod.RealmReborn.Extreme.Ex2Garuda;

sealed class SpinyShield(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _shield = module.Enemies((uint)OID.SpinyShield);
    public Actor? ActiveShield
    {
        get
        {
            var count = _shield.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_shield[i].EventState != 7)
                {
                    return _shield[i];
                }
            }
            return null;
        }
    }

    private const float _radius = 6; // TODO: verify

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var shield = ActiveShield;
        if (shield != null && !actor.Position.InCircle(shield.Position, _radius))
        {
            hints.Add("Go inside shield");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var shield = ActiveShield;
        if (shield != null)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(shield.Position, _radius));
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var shield = ActiveShield;
        if (shield != null)
        {
            Arena.ZoneCircle(shield.Position, _radius, Colors.SafeFromAOE);
        }
    }
}
