namespace BossMod.RealmReborn.Extreme.Ex1Ultima;

// note: I don't know any good way to associate kiter to orb; markers and orb actor creation can happen in arbitrary order
// so currently I do the following hack:
// - assume any created orb will eventually explode; whenever explosion counter matches kiter count, reset both
// - any existing orb that hasn't exploded yet is assumed to target kiter with smallest angular distance
sealed class Aetheroplasm(BossModule module) : BossComponent(module)
{
    private BitMask _kiters;
    private readonly HashSet<ulong> _explodedOrbs = [];

    private const float _explosionRadius = 6f;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_kiters[slot])
        {
            hints.Add("Kite the orb!", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var orbs = Module.Enemies((uint)OID.Aetheroplasm);
        for (var i = 0; i < orbs.Count; ++i)
        {
            var orb = orbs[i];
            if (_explodedOrbs.Contains(orb.InstanceID))
            {
                continue;
            }
            // TODO: + line to kiter
            hints.AddForbiddenZone(new SDCircle(orb.Position, _explosionRadius + 1));
            var kiter = MostLikelyKiter(orb);
            if (kiter != null && kiter != actor)
            {
                hints.AddForbiddenZone(new SDRect(orb.Position, kiter.Position, 2));
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => _kiters[playerSlot] ? PlayerPriority.Danger : PlayerPriority.Irrelevant;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var orbs = Module.Enemies((uint)OID.Aetheroplasm);
        for (var i = 0; i < orbs.Count; ++i)
        {
            var orb = orbs[i];
            if (_explodedOrbs.Contains(orb.InstanceID))
            {
                continue;
            }

            Arena.Actor(orb, Colors.Object, true);
            Arena.ZoneCircleOutline(orb.Position, _explosionRadius, Colors.Danger);
            var kiter = MostLikelyKiter(orb);
            if (kiter != null)
            {
                Arena.AddLine(orb.Position, kiter.Position, Colors.Danger);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.OrbFixate:
                _kiters.Set(Raid.FindSlot(spell.MainTargetID));
                break;
            case (uint)AID.AetheroplasmFixated:
                _explodedOrbs.Add(caster.InstanceID);
                if (_explodedOrbs.Count == _kiters.NumSetBits())
                {
                    _kiters.Reset();
                    _explodedOrbs.Clear();
                }
                break;
        }
    }

    private Actor? MostLikelyKiter(Actor orb)
    {
        if (_kiters.None())
        {
            return null;
        }
        // the kiter is whoever lies closest to the orb's facing direction
        var orbDir = orb.Rotation.ToDirection();
        var party = Raid.WithSlot(false, true, true);
        Actor? best = null;
        var bestDot = float.MinValue;
        for (var i = 0; i < party.Length; ++i)
        {
            var (slot, p) = party[i];
            if (!_kiters[slot])
            {
                continue;
            }

            var dot = (p.Position - orb.Position).Normalized().Dot(orbDir);
            if (dot > bestDot)
            {
                bestDot = dot;
                best = p;
            }
        }
        return best;
    }
}
