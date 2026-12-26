namespace BossMod.Dawntrail.Savage.M11STheTyrant;

sealed class Cometite : Components.SimpleAOEs
{
    public Cometite(BossModule module) : base(module, (uint)AID.Cometite, 6f, 24)
    {
        MaxDangerColor = 8;
    }
}
sealed class Comet(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.CometIcon, (uint)AID.Comet, 6f, 5d);
sealed class CrushingComet(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.CrushingComet, 6f, 8, 8);
sealed class EyeOfTheHurricane(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.EyeOfTheHurricane, 6f, 2, 2);
sealed class Explosion(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Explosion1, (uint)AID.Explosion2], new AOEShapeRect(60f, 5f));
sealed class FireAndFury(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.FireAndFuryFront, (uint)AID.FireAndFuryBack], new AOEShapeCone(60f, 45f.Degrees()));
sealed class GreatWallOfFireExplosion(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GreatWallOfFireExplosion, new AOEShapeRect(60f, 3f));
sealed class OrbitalOmen : Components.SimpleAOEs
{
    public OrbitalOmen(BossModule module) : base(module, (uint)AID.OrbitalOmen_Lines, new AOEShapeRect(60f, 5f), 4)
    {
        MaxDangerColor = 2;
    }
}

sealed class GreatWallOfFire(BossModule module) : Components.GenericWildCharge(module, 3f, (uint)AID.GreatWallOfFire1, 60f)
{
    private readonly DateTime[] _fireVuln = new DateTime[PartyState.MaxPartySize];

    public override void Update()
    {
        Array.Clear(PlayerRoles);
        if (Source == null)
        {
            return;
        }

        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, p) = party[i];
            var vulnerable = slot < PartyState.MaxPartySize && _fireVuln[slot] > Activation;
            PlayerRoles[slot] = p.InstanceID == Module.PrimaryActor.TargetID ? vulnerable ? PlayerRole.TargetNotFirst : PlayerRole.Target
                : p.Role != Role.Tank ? PlayerRole.Avoid : vulnerable ? PlayerRole.ShareNotFirst : PlayerRole.Share;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.GreatWallOfFire)
        {
            Source = Module.PrimaryActor;
            Activation = Module.CastFinishAt(spell, 0.3d);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.FireResistanceDownII && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            _fireVuln[slot] = status.ExpireAt;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            if (++NumCasts == 1)
            {
                Activation = WorldState.FutureTime(3.2d);
            }
            else
            {
                Activation = default;
                Source = null;
            }
        }
    }
}

sealed class MaelstromVoidZones(BossModule module) : Components.GenericAOEs(module, default, "GTFO from tornado!")
{
    private static readonly AOEShapeCircle _circle = new(4f);
    private readonly List<AOEInstance> _aoes = [with(4)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var maelstroms = Module.Enemies((uint)OID.Maelstrom);
        var count = maelstroms.Count;
        for (var i = 0; i < count; ++i)
        {
            _aoes.Add(new(_circle, maelstroms[i].Position));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }
}

sealed class PowerfulGust : Components.GenericBaitAway
{
    private DateTime _activation;
    private static readonly AOEShapeCone _cone = new(60f, 45f.Degrees());

    public PowerfulGust(BossModule module) : base(module, (uint)AID.PowerfulGust, damageType: AIHints.PredictedDamageType.Raidwide)
    {
        _activation = WorldState.FutureTime(6.3d);
    }

    public override void Update()
    {
        CurrentBaits.Clear();
        if (_activation == default)
        {
            return;
        }

        var maelstroms = Module.Enemies((uint)OID.Maelstrom);
        var count = maelstroms.Count;
        var party = Raid.WithoutSlot();
        var len = party.Length;
        for (var i = 0; i < count; ++i)
        {
            var origin = maelstroms[i].Position;
            Actor? first = null;
            Actor? second = null;
            var firstDist = float.MaxValue;
            var secondDist = float.MaxValue;
            for (var j = 0; j < len; ++j)
            {
                var dist = (party[j].Position - origin).LengthSq();
                if (dist < firstDist)
                {
                    second = first;
                    secondDist = firstDist;
                    first = party[j];
                    firstDist = dist;
                }
                else if (dist < secondDist)
                {
                    second = party[j];
                    secondDist = dist;
                }
            }
            if (first != null)
            {
                CurrentBaits.Add(new(maelstroms[i], first, _cone, _activation));
            }
            if (second != null)
            {
                CurrentBaits.Add(new(maelstroms[i], second, _cone, _activation));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _activation = default;
        }
    }
}

sealed class MaelstromBaitSafeSpots(BossModule module) : BossComponent(module)
{
    private readonly M11STheTyrantConfig _config = Service.Config.Get<M11STheTyrantConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    public WPos? Spot(PartyRolesConfig.Assignment assignment)
    {
        var (side, angle) = assignment switch
        {
            PartyRolesConfig.Assignment.MT => (180f, 135f),
            PartyRolesConfig.Assignment.R1 => (180f, -135f),
            PartyRolesConfig.Assignment.H1 => (-90f, -135f),
            PartyRolesConfig.Assignment.M1 => (-90f, -45f),
            PartyRolesConfig.Assignment.R2 => (90f, 135f),
            PartyRolesConfig.Assignment.H2 => (90f, 45f),
            PartyRolesConfig.Assignment.M2 => (0f, 45f),
            _ => (0f, -45f)
        };
        var direction = side.Degrees().ToDirection();
        var maelstroms = Module.Enemies((uint)OID.Maelstrom);
        var count = maelstroms.Count;
        for (var i = 0; i < count; ++i)
        {
            var offset = maelstroms[i].Position - Arena.Center;
            if (offset.Dot(direction) > 0.8f * offset.Length())
            {
                return maelstroms[i].Position + 6.5f * angle.Degrees().ToDirection();
            }
        }
        return null;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_config.UseWTFDIG || _roles[Raid.Members[pcSlot].ContentId] is var assignment && assignment == PartyRolesConfig.Assignment.Unassigned || Spot(assignment) is not { } spot)
        {
            return;
        }

        Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        Arena.AddLine(pc.Position, spot, Colors.Safe);
    }
}
