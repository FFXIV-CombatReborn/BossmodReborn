namespace BossMod.Shadowbringers.Ultimate.TEA;

abstract class TEANaurSpots(BossModule module) : BossComponent(module)
{
    protected readonly TEAConfig Config = Service.Config.Get<TEAConfig>();
    protected readonly (WPos spot, string hint)?[] Spots = new (WPos spot, string hint)?[PartyState.MaxPartySize];

    protected void ClearSpots() => Array.Clear(Spots);

    protected void SetSpot(PartyRolesConfig.Assignment assignment, WPos spot, string hint)
    {
        var slots = Service.Config.Get<PartyRolesConfig>().SlotsPerAssignment(Raid);
        if (slots.Length > (int)assignment && slots[(int)assignment] is var slot && slot < Spots.Length)
        {
            Spots[slot] = (spot, hint);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Config.UseNAUR && Spots[slot] is { } s)
        {
            hints.Add($"NAUR: {s.hint}", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Config.UseNAUR && Spots[slot] is { } s)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(s.spot, 1f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Config.UseNAUR && Spots[pcSlot] is { } s)
        {
            Arena.ZoneCircleOutline(s.spot, 1f, Colors.Safe);
        }
    }
}

sealed class P1NaurProteans(BossModule module) : TEANaurSpots(module)
{
    private int _set;
    private int _stage;
    private int _numFixed;
    private WDir _relNorth;

    private static readonly (PartyRolesConfig.Assignment role, float n, float e, string hint)[] _set1Bait =
    [
        (PartyRolesConfig.Assignment.MT, -2.5f, 2.5f, "bait boss protean south"),
        (PartyRolesConfig.Assignment.OT, -2.5f, -2.5f, "bait boss protean south"),
        (PartyRolesConfig.Assignment.H1, 7.5f, 6.5f, "bait boss protean north"),
        (PartyRolesConfig.Assignment.H2, 7.5f, -6.5f, "bait boss protean north"),
        (PartyRolesConfig.Assignment.M1, 0f, -3.5f, "bait boss protean north"),
        (PartyRolesConfig.Assignment.M2, 0f, 3.5f, "bait boss protean north"),
        (PartyRolesConfig.Assignment.R1, 7.5f, -6.5f, "bait boss protean north"),
        (PartyRolesConfig.Assignment.R2, 7.5f, 6.5f, "bait boss protean north"),
    ];

    private static readonly (PartyRolesConfig.Assignment role, float n, float e, string hint)[] _set1Melee =
    [
        (PartyRolesConfig.Assignment.MT, -2.5f, 2.5f, "bait boss protean southeast"),
        (PartyRolesConfig.Assignment.OT, -2.5f, -2.5f, "bait boss protean southwest"),
        (PartyRolesConfig.Assignment.H1, 7.5f, 6.5f, "out northeast, bait puddle"),
        (PartyRolesConfig.Assignment.H2, 7.5f, -6.5f, "out northwest, bait puddle"),
        (PartyRolesConfig.Assignment.M1, 0f, -3.5f, "bait boss protean west"),
        (PartyRolesConfig.Assignment.M2, 0f, 3.5f, "bait boss protean east"),
        (PartyRolesConfig.Assignment.R1, 7.5f, -6.5f, "out northwest, bait puddle"),
        (PartyRolesConfig.Assignment.R2, 7.5f, 6.5f, "out northeast, bait puddle"),
    ];

    private static readonly (PartyRolesConfig.Assignment role, float n, float e, string hint)[] _set1Ranged =
    [
        (PartyRolesConfig.Assignment.MT, -4.5f, 4.5f, "max melee southeast"),
        (PartyRolesConfig.Assignment.OT, -3.5f, -4f, "max melee southwest"),
        (PartyRolesConfig.Assignment.H1, 1.8f, 1.5f, "bait boss protean northeast"),
        (PartyRolesConfig.Assignment.H2, 2.5f, -2f, "bait boss protean northwest"),
        (PartyRolesConfig.Assignment.M1, -3.5f, -3.5f, "max melee southwest"),
        (PartyRolesConfig.Assignment.M2, -3.5f, 4.5f, "max melee southeast"),
        (PartyRolesConfig.Assignment.R1, 0.5f, -2.8f, "bait boss protean west"),
        (PartyRolesConfig.Assignment.R2, 0f, 3f, "bait boss protean east"),
    ];

    private static readonly (PartyRolesConfig.Assignment role, float n, float e, string hint)[] _set2Bait =
    [
        (PartyRolesConfig.Assignment.MT, 2f, 2f, "bait boss protean north"),
        (PartyRolesConfig.Assignment.OT, 0f, -3f, "bait boss protean north"),
        (PartyRolesConfig.Assignment.H1, -10.5f, -7.5f, "bait boss protean south"),
        (PartyRolesConfig.Assignment.H2, 8f, -7f, "bait boss protean north"),
        (PartyRolesConfig.Assignment.M1, -3f, 0f, "bait boss protean south"),
        (PartyRolesConfig.Assignment.M2, 0f, 3f, "bait boss protean south"),
        (PartyRolesConfig.Assignment.R1, 5.5f, -8f, "bait boss protean north"),
        (PartyRolesConfig.Assignment.R2, -9.5f, 9.5f, "bait boss protean south"),
    ];

    private static readonly (PartyRolesConfig.Assignment role, float n, float e, string hint)[] _set2Melee =
    [
        (PartyRolesConfig.Assignment.MT, 2f, 2f, "bait boss protean northeast"),
        (PartyRolesConfig.Assignment.OT, 0f, -3f, "bait boss protean west"),
        (PartyRolesConfig.Assignment.H1, -10.5f, -7.5f, "out southwest, bait puddles + south tornado"),
        (PartyRolesConfig.Assignment.H2, 8f, -7f, "out northwest, bait puddles + west tornado"),
        (PartyRolesConfig.Assignment.M1, -3f, 0f, "bait boss protean south"),
        (PartyRolesConfig.Assignment.M2, 0f, 3f, "bait boss protean east"),
        (PartyRolesConfig.Assignment.R1, 5.5f, -8f, "out northwest, bait puddles + west tornado"),
        (PartyRolesConfig.Assignment.R2, -9.5f, 9.5f, "out southeast, bait puddles + east tornado"),
    ];

    private static readonly (PartyRolesConfig.Assignment role, float n, float e, string hint)[] _set2Ranged =
    [
        (PartyRolesConfig.Assignment.MT, 4f, 4f, "max melee northeast"),
        (PartyRolesConfig.Assignment.OT, -4f, -4f, "max melee southwest, get ready for west tornado"),
        (PartyRolesConfig.Assignment.H1, -2.5f, 0f, "bait boss protean south"),
        (PartyRolesConfig.Assignment.H2, 2f, -2f, "bait boss protean northwest"),
        (PartyRolesConfig.Assignment.M1, -4f, 4f, "max melee southeast, get ready for south tornado"),
        (PartyRolesConfig.Assignment.M2, 4f, 4f, "max melee northeast, get ready for east tornado"),
        (PartyRolesConfig.Assignment.R1, 0f, -2.5f, "bait boss protean west"),
        (PartyRolesConfig.Assignment.R2, 0f, 2.5f, "bait boss protean east"),
    ];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ProteanWaveLiquidVisBoss)
        {
            ++_set;
            _stage = 1;
            _numFixed = 0;
            var facing = spell.Rotation.ToDirection();
            _relNorth = _set == 1 ? -facing : facing;
            Refresh();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ProteanWaveLiquidVisBoss:
                _stage = 2;
                Refresh();
                break;
            case (uint)AID.ProteanWaveLiquidInvisBoss when _stage > 0:
                ++_numFixed;
                _stage = _set == 1 ? (_numFixed >= 2 ? 0 : 3) : (_numFixed >= 2 ? 3 : 2);
                Refresh();
                break;
            case (uint)AID.HandOfParting or (uint)AID.HandOfPrayer when _set == 2:
                _stage = 0;
                Refresh();
                break;
        }
    }

    private void Refresh()
    {
        ClearSpots();
        var table = (_set, _stage) switch
        {
            (1, 1) => _set1Bait,
            (1, 2) => _set1Melee,
            (1, 3) => _set1Ranged,
            (2, 1) => _set2Bait,
            (2, 2) => _set2Melee,
            (2, 3) => _set2Ranged,
            _ => null
        };
        if (table == null)
        {
            return;
        }

        var next = _stage == 1 ? (_set == 1 ? _set1Melee : _set2Melee) : null;
        var boss = Module.PrimaryActor.Position;
        var relEast = _relNorth.OrthoR();
        for (var i = 0; i < table.Length; ++i)
        {
            var (role, n, e, hint) = table[i];
            SetSpot(role, boss + n * _relNorth + e * relEast, next != null ? $"{hint}, then {next[i].hint}" : hint);
        }
    }
}

sealed class P2NaurHints(BossModule module) : TEANaurSpots(module)
{
    private enum Mechanic { None, Clock, Missiles, SuperJump }
    private Mechanic _mechanic;

    private static readonly (PartyRolesConfig.Assignment role, float angle, string hint)[] _clock =
    [
        (PartyRolesConfig.Assignment.MT, 180f, "clock spot north"),
        (PartyRolesConfig.Assignment.OT, 0f, "clock spot south"),
        (PartyRolesConfig.Assignment.H1, 90f, "clock spot east"),
        (PartyRolesConfig.Assignment.H2, -90f, "clock spot west"),
        (PartyRolesConfig.Assignment.M1, 135f, "clock spot northeast"),
        (PartyRolesConfig.Assignment.M2, -135f, "clock spot northwest"),
        (PartyRolesConfig.Assignment.R1, 45f, "clock spot southeast"),
        (PartyRolesConfig.Assignment.R2, -45f, "clock spot southwest"),
    ];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.LinkUp:
                Set(Mechanic.Clock);
                break;
            case (uint)AID.MissileCommand:
                Set(Mechanic.Missiles);
                break;
            case (uint)AID.SuperJump:
                Set(Mechanic.SuperJump);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.EyeOfTheChakram when _mechanic == Mechanic.Clock:
            case (uint)AID.HiddenMinefield when _mechanic == Mechanic.Missiles:
            case (uint)AID.SuperJumpAOE when _mechanic == Mechanic.SuperJump:
                Set(Mechanic.None);
                break;
        }
    }

    private void Set(Mechanic mechanic)
    {
        _mechanic = mechanic;
        ClearSpots();
        var center = Arena.Center;
        switch (mechanic)
        {
            case Mechanic.Clock:
                foreach (var (role, angle, hint) in _clock)
                {
                    SetSpot(role, center + 17f * angle.Degrees().ToDirection(), hint);
                }
                break;
            case Mechanic.Missiles:
                SetSpot(PartyRolesConfig.Assignment.OT, center + new WDir(-3.5f, 18.2f), "south wall, west of phys ranged: bait missile, then step north for the mine");
                SetSpot(PartyRolesConfig.Assignment.R2, center + new WDir(3f, 18.3f), "south wall, east of OT: bait missile, then step north for the mine");
                break;
            case Mechanic.SuperJump:
                foreach (var role in Enum.GetValues<PartyRolesConfig.Assignment>())
                {
                    if (role == PartyRolesConfig.Assignment.R2)
                    {
                        SetSpot(role, center + new WDir(18.5f, default), "bait Super Jump on the east wall");
                    }
                    else if (role != PartyRolesConfig.Assignment.Unassigned)
                    {
                        SetSpot(role, center + new WDir(-12f, default), "stay west until Apocalyptic Ray ends");
                    }
                }
                break;
        }
    }
}
