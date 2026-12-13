namespace BossMod.Endwalker.Savage.P1SErichthonios;

// we have two cube patterns (symmetrical and asymmetrical) and two explosion orders, which gives us three movement patterns (symmetrical, asymmetrical top-bottom and asymmetrical bottom-top)
// each pattern has four distinct kinds of squares that have identical cubes (N, S, E/W and intercardinals); one of the intercardinals should do special movement to swap with N for asymmetrical patterns
// we use player's position during first explosion to assign their square (and don't try to handle fuckups)
// N position: symmetrical = stay in N during all mechanic; asymmetrical = either stay at N or move to S for second explosion, move to designated corner for last explosion
// S position: symmetrical = move to N for second explosion, then return to S; asymmetrical = move to center for second explosion, then return to S
// E/W positions: symmetrical = move to center for second explosion, then return; asymmetrical = move to S for second explosion, then return
// normal corners: symmetrical = move to S for second explosion, then return; asymmetrical = move to center for second explosion, then return
// designated corner: symmetrical = same as normal corner; asymmetrical = move to N or S for second explosion, move to N for last explosion
sealed class Intemperance(BossModule module) : BossComponent(module)
{
    public enum State { Unknown, TopToBottom, BottomToTop }
    public enum Pattern { Unknown, Symmetrical, Asymmetrical }
    public enum Cube { None, R, B, P }

    public int NumExplosions;
    private State _curState = State.Unknown;
    private Pattern _pattern = Pattern.Unknown;
    private bool _patternModified;
    private readonly Cube[] _cubes = new Cube[24]; // [3*i+j] corresponds to cell i [NW N NE E SE S SW W], cube j [bottom center top]
    private int[]? _playerAssignment; // cell index assigned to player, null if not assigned yet
    private DateTime _nextExplosion;

    private readonly AOEShapeRect _delimiterAOE = new(20f, 1f, 20f);
    private readonly (WPos, Angle)[] _delimiterCenters = [(new(93f, 100f), default), (new(107f, 100f), default), (new(100f, 93f), 90f.Degrees()), (new(100f, 107f), 90f.Degrees())];

    private readonly Cube[] _patternSymm = [
        Cube.R, Cube.P, Cube.R,
        Cube.B, Cube.R, Cube.B,
        Cube.R, Cube.P, Cube.R,
        Cube.R, Cube.P, Cube.B,
        Cube.R, Cube.P, Cube.R,
        Cube.B, Cube.B, Cube.B,
        Cube.R, Cube.P, Cube.R,
        Cube.R, Cube.P, Cube.B,
    ];
    private readonly Cube[] _patternAsymm = [
        Cube.B, Cube.P, Cube.R,
        Cube.R, Cube.R, Cube.B,
        Cube.B, Cube.P, Cube.R,
        Cube.R, Cube.P, Cube.R,
        Cube.B, Cube.P, Cube.R,
        Cube.R, Cube.B, Cube.B,
        Cube.B, Cube.P, Cube.R,
        Cube.R, Cube.P, Cube.R,
    ];
    private readonly WDir[] _offsets = [new(-1f, -1f), new(0f, -1f), new(1f, -1f), new(1f, 0f), new(1f, 1f), new(0f, 1f), new(-1f, 1f), new(-1f, 0f), new(0f, 0f)];

    public override void Update()
    {
        if (_patternModified)
        {
            _pattern = _cubes.SequenceEqual(_patternSymm) ? Pattern.Symmetrical : (_cubes.SequenceEqual(_patternAsymm) ? Pattern.Asymmetrical : Pattern.Unknown);
            _patternModified = false;
        }
    }

    private bool AnyoneElseInCell(Actor actor, int cell)
    {
        var party = Raid.WithoutSlot(false, true, true);
        for (var i = 0; i < party.Length; ++i)
        {
            if (party[i] != actor && PositionFromCoords(party[i].Position) == cell)
            {
                return true;
            }
        }
        return false;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var inDelimiter = false;
        for (var i = 0; i < _delimiterCenters.Length; ++i)
        {
            if (_delimiterAOE.Check(actor.Position, _delimiterCenters[i].Item1, _delimiterCenters[i].Item2))
            {
                inDelimiter = true;
                break;
            }
        }
        if (inDelimiter)
        {
            hints.Add("GTFO from delimiter!");
        }
        else
        {
            var actorCell = PositionFromCoords(actor.Position);
            if (_playerAssignment != null)
            {
                var expectedCell = NumExplosions == 1 ? Position2(_playerAssignment[slot]) : Position3(_playerAssignment[slot]);
                if (actorCell != expectedCell)
                {
                    hints.Add("Go to assigned cell!");
                }
            }
            else if (AnyoneElseInCell(actor, actorCell))
            {
                hints.Add("Stand in own cell!");
            }
        }
    }

    public override void AddMovementHints(int slot, Actor actor, MovementHints movementHints)
    {
        if (_playerAssignment != null)
        {
            foreach (var (from, to, color) in EnumMovementHints(actor.Position, _playerAssignment[slot]))
            {
                movementHints.Add(from, to, color);
            }
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        hints.Add($"Order: {_curState}, pattern: {_pattern}.");
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        for (var i = 0; i < _delimiterCenters.Length; ++i)
        {
            var (center, rot) = _delimiterCenters[i];
            hints.AddForbiddenZone(new SDRect(center, rot, 20f, 20f, 1.5f));
        }

        if (NumExplosions > 2 || _curState == State.Unknown)
        {
            return;
        }

        if (_playerAssignment != null)
        {
            var expected = NumExplosions == 1 ? Position2(_playerAssignment[slot]) : Position3(_playerAssignment[slot]);
            var halfSize = expected == 8 ? 5f : 5.5f;
            var center = expected == 8 ? Arena.Center : Arena.Center + 13.5f * _offsets[expected];
            hints.AddForbiddenZone(new SDInvertedRect(center, new WDir(default, 1f), halfSize, halfSize, halfSize), _nextExplosion);
            return;
        }

        var cubeIndex = _curState == State.BottomToTop ? NumExplosions : 2 - NumExplosions;
        var avoid = actor.FindStatus((uint)SID.HotSpell) != null ? Cube.R : actor.FindStatus((uint)SID.ColdSpell) != null ? Cube.B : Cube.None;
        for (var i = 0; i < 8; ++i)
        {
            var cube = _cubes[3 * i + cubeIndex];
            if (cube == Cube.P || (cube != Cube.None && cube == avoid))
            {
                hints.AddForbiddenZone(new SDRect(Arena.Center + 13.5f * _offsets[i], new WDir(default, 1f), 6.5f, 6.5f, 6.5f), _nextExplosion);
            }
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        foreach (var c in _delimiterCenters)
        {
            _delimiterAOE.Draw(Arena, c.Item1, c.Item2);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_playerAssignment != null)
        {
            foreach (var (from, to, color) in EnumMovementHints(pc.Position, _playerAssignment[pcSlot]))
            {
                Arena.AddLine(from, to, color);
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (caster != Module.PrimaryActor)
        {
            return;
        }

        var state = spell.Action.ID switch
        {
            (uint)AID.IntemperateTormentUp => State.BottomToTop,
            (uint)AID.IntemperateTormentDown => State.TopToBottom,
            _ => State.Unknown
        };
        if (state != State.Unknown)
        {
            _curState = state;
            _nextExplosion = Module.CastFinishAt(spell, 1.1d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.PainfulFlux) // this is convenient to rely on, since exactly 1 cast happens right after every explosion
        {
            _nextExplosion = WorldState.FutureTime(11d);
            if (++NumExplosions == 1 && _pattern != Pattern.Unknown && _curState != State.Unknown && Raid.WithoutSlot(true, true, true).Length == PartyState.MaxPartySize)
            {
                // on first explosion, assign players to cubes
                _playerAssignment = new int[PartyState.MaxPartySize];
                var occupiedMask = 0;
                foreach (var (slot, player) in Raid.WithSlot(true, true, true))
                {
                    var pos = _playerAssignment[slot] = PositionFromCoords(player.Position);
                    occupiedMask |= 1 << pos;
                }

                if (occupiedMask != 0xFF)
                {
                    ReportError("Failed to determine player assignments");
                    _playerAssignment = null;
                }
            }
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        // we get the following env-control messages:
        // 1. ~2.8s after 26142 cast, we get 25 EnvControl messages with directorID 800375A0
        // 2. first 24 correspond to cubes, in groups of three (bottom->top), in order: NW N NE E SE S SW W
        //    the last one (index 26) can be ignored, probably corresponds to oneshot border
        //    state corresponds to cube type (00020001 for red, 00800040 for blue, 20001000 for purple)
        //    so asymmetrical pattern is: BPR RRB BPR RPR BPR RBB BPR RPR
        //    and symmetrical pattern is: RPR BRB RPR RPB RPR BBB RPR RPB
        // 3. on each explosion, we get 8 191s, with type 00080004 for exploded red, 04000004 for exploded blue, 08000004 for exploded purple
        // 4. 3 sec before second & third explosion, we get 8 191s, with type 00200020 for preparing red, 02000200 for preparing blue, 80008000 for preparing purple
        if (index < 24)
        {
            var cube = state switch
            {
                0x00020001u => Cube.R,
                0x00800040u => Cube.B,
                0x20001000u => Cube.P,
                _ => Cube.None
            };
            if (cube != Cube.None)
            {
                _cubes[index] = cube;
                _patternModified = true;
            }
        }
    }

    private int PositionFromCoords(WPos coords)
    {
        return (coords - Arena.Center) switch
        {
            { X: < -7, Z: < -7 } => 0,
            { X: > +7, Z: < -7 } => 2,
            { Z: < -7 } => 1,
            { X: < -7, Z: > +7 } => 6,
            { X: > +7, Z: > +7 } => 4,
            { Z: > +7 } => 5,
            { X: < -7 } => 7,
            { X: > +7 } => 3,
            _ => 8
        };
    }

    private int SwapCorner()
    {
        return 2 * (int)Service.Config.Get<P1SConfig>().IntemperanceAsymmetricalSwapCorner;
    }

    private WPos PosCenter(int pos)
    {
        return Arena.Center + 14f * _offsets[pos];
    }

    private int Position2(int pos1)
    {
        if (_pattern == Pattern.Symmetrical)
        {
            return pos1 switch
            {
                1 => 1, // N stays
                5 => 1, // S goes N
                3 or 7 => 8, // E/W go center
                _ => 5, // corners go S
            };
        }

        if (pos1 == SwapCorner())
        {
            return _curState == State.TopToBottom ? 5 : 1; // swap-corner goes N or S
        }

        return pos1 switch
        {
            1 => _curState == State.TopToBottom ? 1 : 5, // N either stays or goes S
            5 => 8, // S goes center
            3 or 7 => 5, // E/W go S
            _ => 8, // corners go center
        };
    }

    private int Position3(int pos1)
    {
        if (_pattern == Pattern.Symmetrical)
        {
            return pos1; // everyone returns to initial spot
        }

        var swapCorner = SwapCorner();
        if (pos1 == swapCorner)
        {
            return 1; // swap-corner goes N
        }
        else if (pos1 == 1)
        {
            return swapCorner; // N goes to swap-corner
        }
        else
        {
            return pos1; // others return to initial spot
        }
    }

    private IEnumerable<(WPos, WPos, uint)> EnumMovementHints(WPos startingPosition, int assignment)
    {
        switch (NumExplosions)
        {
            case 1:
                var mid = PosCenter(Position2(assignment));
                yield return (mid, PosCenter(Position3(assignment)), Colors.Danger);
                yield return (startingPosition, mid, Colors.Safe);
                break;
            case 2:
                yield return (startingPosition, PosCenter(Position3(assignment)), Colors.Safe);
                break;
        }
    }
}
