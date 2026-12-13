namespace BossMod.Endwalker.Savage.P1SErichthonios;

// state related to aether explosion mechanics, done as part of aetherflails, aetherchain and shackles of time abilities
sealed class AetherExplosion(BossModule module) : BossComponent(module)
{
    private enum Cell { None, Red, Blue }

    private Actor? _memberWithSOT; // if not null, then every update exploding cells are recalculated based on this raid member's position
    private Cell _explodingCells = Cell.None;
    private DateTime _sotExpire;
    private ShapeDistance? _shapeRed;
    private ShapeDistance? _shapeBlue;

    public bool SOTActive => _memberWithSOT != null;

    public override void Update()
    {
        if (_memberWithSOT != null)
        {
            _explodingCells = CellFromOffset(_memberWithSOT.Position - Arena.Center);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor != _memberWithSOT && _explodingCells != Cell.None && _explodingCells == CellFromOffset(actor.Position - Arena.Center))
        {
            hints.Add("Hit by aether explosion!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_explodingCells == Cell.None || actor == _memberWithSOT || Arena.Bounds is not ArenaBoundsCircle)
        {
            return;
        }

        var activation = _memberWithSOT != null ? _sotExpire : Module.CastFinishAt(Module.PrimaryActor.CastInfo, 0.8d);
        hints.AddForbiddenZone(CellsShape(_explodingCells), activation);
    }

    private ShapeDistance CellsShape(Cell cell)
    {
        ref var cached = ref cell == Cell.Blue ? ref _shapeBlue : ref _shapeRed;
        if (cached != null)
        {
            return cached;
        }

        var start = cell == Cell.Blue ? 0f.Degrees() : 45f.Degrees();
        var zones = new ShapeDistance[8];
        var a22 = 22.5f.Degrees();
        for (var i = 0; i < 4; ++i)
        {
            zones[2 * i] = new SDCone(Arena.Center, P1S.InnerCircleRadius, start + a22, a22);
            zones[2 * i + 1] = new SDDonutSector(Arena.Center, P1S.InnerCircleRadius, Arena.Bounds.Radius + 1f, start + 67.5f.Degrees(), a22);
            start += 90f.Degrees();
        }
        return cached = new SDUnion(zones);
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_explodingCells == Cell.None || pc == _memberWithSOT)
        {
            return; // nothing to draw
        }

        if (Arena.Bounds is not ArenaBoundsCircle)
        {
            ReportError("Trying to draw aether AOE when cells mode is not active...");
            return;
        }

        var start = _explodingCells == Cell.Blue ? 0.Degrees() : 45.Degrees();
        for (var i = 0; i < 4; ++i)
        {
            Arena.ZoneCone(Arena.Center, 0, P1S.InnerCircleRadius, start + 22.5f.Degrees(), 22.5f.Degrees(), Colors.AOE);
            Arena.ZoneCone(Arena.Center, P1S.InnerCircleRadius, Arena.Bounds.Radius, start + 67.5f.Degrees(), 22.5f.Degrees(), Colors.AOE);
            start += 90.Degrees();
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_memberWithSOT != pc)
        {
            Arena.Actor(_memberWithSOT, Colors.Other2, drawWorld: true);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.AetherExplosion:
                // we rely on parameter of an invisible status on boss to detect red/blue
                _explodingCells = status.Extra switch
                {
                    0x14C => Cell.Red,
                    0x14D => Cell.Blue,
                    _ => Cell.None
                };
                if (_explodingCells == Cell.None)
                {
                    ReportError($"Unexpected aether explosion param {status.Extra:X2}");
                }

                if (_memberWithSOT != null)
                {
                    ReportError("Unexpected forced explosion while SOT is active");
                    _memberWithSOT = null;
                }
                break;

            case (uint)SID.ShacklesOfTime:
                if (_memberWithSOT != null)
                {
                    ReportError("Unexpected ShacklesOfTime: another is already active!");
                }

                _memberWithSOT = actor;
                _sotExpire = status.ExpireAt;
                _explodingCells = Cell.None;
                break;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.ShacklesOfTime:
                if (_memberWithSOT == actor)
                {
                    _memberWithSOT = null;
                }

                _explodingCells = Cell.None;
                break;
        }
    }

    private static Cell CellFromOffset(WDir offsetFromCenter)
    {
        var phi = Angle.FromDirection(offsetFromCenter) + 180f.Degrees();
        var coneIndex = (int)(4f * phi.Rad / MathF.PI); // phi / (pi/4); range [0, 8]
        var oddCone = (coneIndex & 1) != 0;
        var outerCone = offsetFromCenter.LengthSq() > P1S.InnerCircleRadius * P1S.InnerCircleRadius;
        return (oddCone == outerCone) ? Cell.Blue : Cell.Red; // outer odd = inner even = blue
    }
}
