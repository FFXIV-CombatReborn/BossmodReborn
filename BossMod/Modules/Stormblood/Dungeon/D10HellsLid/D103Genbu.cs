namespace BossMod.Stormblood.Dungeon.D10HellsLid.D103Genbu;

public enum OID : uint
{
    Boss = 0x20BF, // R=3.500
    ChelonianGate = 0x2116, // R=9.000
    Helper = 0x18D6, // R=0.500
    ChelonianGateCollision = 0x1EA1A1, // R=2.000
    SinisterTideEAnim1 = 0x1EA922, // R=0.500
    SinisterTideEAnim2 = 0x1EA923, // R=0.500
    SinisterTideEAnim3 = 0x1EA924, // R=0.500
    SinisterTideEAnim4 = 0x1EA925, // R=0.500
    SinisterTideEAnim5 = 0x1EA926, // R=0.500
    ShellShowerEAnim = 0x1EA927 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // attack, single-target
    Caduceus = 10191, // Boss->player, no cast, single-target
    HellOfWater = 10192, // Boss->self, 3.0s cast, range 50 width 7 cross
    HellOfWaste = 10193, // Boss->self, 3.0s cast, single-target
    HellOfWasteAOE = 10194, // spread marker
    HellOfWaves = 10195, // Boss->self, 3.0s cast, range 40+R circle
    SinisterTide = 10196, // Boss->self, 1.0s cast, single-target
    SinisterTideAOE = 10197,
    DivineCataract = 10199, // Boss->self, no cast, range 40+R circle
    ShellShower = 10320,
    HellOfWavesVisual = 10878 // Boss->self, 3.0s cast, range 40+R circle
}

public enum IconID : uint
{
    HellOfWaste = 43 // player->self
}

sealed class HellOfWater(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HellOfWater, new AOEShapeCross(50f, 3.5f));
sealed class HellOfWaste(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.HellOfWaste, (uint)AID.HellOfWasteAOE, 8f, 3.1d);
sealed class HellOfWaves(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.HellOfWaves, (uint)AID.HellOfWavesVisual]);
sealed class HellOfWavesKnockback(BossModule module) : Components.SimpleKnockbackGroups(module, [(uint)AID.HellOfWaves, (uint)AID.HellOfWavesVisual], 10f, stopAtWall: true);

sealed class ChelonianGateObstacle(BossModule module) : BossComponent(module)
{
    private bool _active;

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.ChelonianGateCollision || (actor.Position - D103Genbu.TileCenters[0]).LengthSq() >= 1f)
        {
            return;
        }

        if (state == 0x00010002u && !_active)
        {
            _active = true;
            Arena.Bounds = D103Genbu.GateBounds;
            Arena.Center = D103Genbu.GateBounds.Center;
        }
        else if (state == 0x00040008u && _active)
        {
            _active = false;
            Arena.Bounds = D103Genbu.ArenaBounds;
            Arena.Center = D103Genbu.ArenaBounds.Center;
        }
    }

    public override void Update()
    {
        if (_active && Module.PrimaryActor.IsTargetable)
        {
            _active = false;
            Arena.Bounds = D103Genbu.ArenaBounds;
            Arena.Center = D103Genbu.ArenaBounds.Center;
        }
    }
}

sealed class SinisterTide(BossModule module) : Components.GenericAOEs(module, (uint)AID.SinisterTideAOE)
{
    private readonly List<(int Tile, AOEInstance AOE)> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var max = Math.Min(count, 2);
        var res = new AOEInstance[max];
        for (var i = 0; i < max; ++i)
        {
            var aoe = _aoes[i].AOE;
            if (count > 1 && i == 0)
            {
                aoe.Color = Colors.Danger;
            }

            res[i] = aoe;
        }
        return res;
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.SinisterTideEAnim1 && state == 0x00800010u)
        {
            QueueTiles([3, 2, 1]);
        }
        else if (actor.OID == (uint)OID.SinisterTideEAnim2 && state == 0x00800010u)
        {
            QueueTiles([3, 4, 5]);
        }
        else if (actor.OID == (uint)OID.SinisterTideEAnim2 && state == 0x00400008u)
        {
            QueueTiles([2, 0, 5]);
        }
        else if (actor.OID == (uint)OID.SinisterTideEAnim3 && state == 0x00100004u)
        {
            QueueTiles([5, 6, 0, 4, 3]);
        }
        else if (actor.OID == (uint)OID.SinisterTideEAnim3 && state == 0x00200008u)
        {
            QueueTiles([2, 1, 0, 4, 3]);
        }
        else if (actor.OID == (uint)OID.SinisterTideEAnim5 && state == 0x00100004u)
        {
            QueueTiles([1, 2, 0, 5, 6]);
        }
        else if (actor.OID == (uint)OID.SinisterTideEAnim5 && state == 0x00200008u)
        {
            QueueTiles([4, 3, 0, 5, 6]);
        }
    }

    private void QueueTiles(ReadOnlySpan<int> tiles)
    {
        for (var i = 0; i < tiles.Length; ++i)
        {
            var tile = tiles[i];
            _aoes.Add((tile, new AOEInstance(D103Genbu.TileShapes[tile], D103Genbu.ArenaBounds.Center, default, WorldState.FutureTime(5.2d + i))));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.SinisterTideAOE || _aoes.Count == 0)
        {
            return;
        }

        var tile = D103Genbu.NearestTile(caster.Position);
        for (var i = 0; i < _aoes.Count; ++i)
        {
            if (_aoes[i].Tile == tile)
            {
                _aoes.RemoveAt(i);
                return;
            }
        }
        _aoes.RemoveAt(0);
    }

    public override void Update()
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (WorldState.CurrentTime > _aoes[i].AOE.Activation.AddSeconds(2d))
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class ShellShower(BossModule module) : Components.GenericAOEs(module, (uint)AID.ShellShower)
{
    private readonly List<(int Tile, AOEInstance AOE)> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var res = new AOEInstance[count];
        for (var i = 0; i < count; ++i)
        {
            res[i] = _aoes[i].AOE;
        }

        return res;
    }

    public override void OnActorEState(Actor actor, ushort state)
    {
        if (actor.OID != (uint)OID.ShellShowerEAnim)
        {
            return;
        }

        switch (state)
        {
            case 0x0200:
                _aoes.Clear();
                QueueTiles([5, 1, 3, 2]);
                break;
            case 0x0008:
                _aoes.Clear();
                QueueTiles([5, 1, 3, 4]);
                break;
            case 0x0080:
                _aoes.Clear();
                QueueTiles([5, 2, 4, 6]);
                break;
            case 0x0001:
                _aoes.Clear();
                break;
        }
    }

    private void QueueTiles(ReadOnlySpan<int> tiles)
    {
        var act = WorldState.FutureTime(5.0d);
        for (var i = 0; i < tiles.Length; ++i)
        {
            var tile = tiles[i];
            _aoes.Add((tile, new AOEInstance(D103Genbu.TileShapes[tile], D103Genbu.ArenaBounds.Center, default, act)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.ShellShower || _aoes.Count == 0)
        {
            return;
        }

        var tile = D103Genbu.NearestTile(caster.Position);
        for (var i = 0; i < _aoes.Count; ++i)
        {
            if (_aoes[i].Tile == tile)
            {
                _aoes.RemoveAt(i);
                return;
            }
        }
    }

    public override void Update()
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (WorldState.CurrentTime > _aoes[i].AOE.Activation.AddSeconds(1.5d))
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class D103GenbuStates : StateMachineBuilder
{
    public D103GenbuStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<HellOfWater>()
            .ActivateOnEnter<HellOfWaste>()
            .ActivateOnEnter<HellOfWaves>()
            .ActivateOnEnter<HellOfWavesKnockback>()
            .ActivateOnEnter<ChelonianGateObstacle>()
            .ActivateOnEnter<SinisterTide>()
            .ActivateOnEnter<ShellShower>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 284, NameID = 6996)]
public sealed class D103Genbu(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaBounds.Center, ArenaBounds)
{
    public const float HexRadius = 7.70f;
    private const float HexApothem = 6.668395f;
    private const float HexDX = 11.55f;

    public static readonly WPos[] TileCenters =
    [
        new(62f, -475f),
        new(62f, -475f - 2f * HexApothem),
        new(62f + HexDX, -475f - HexApothem),
        new(62f + HexDX, -475f + HexApothem),
        new(62f, -475f + 2f * HexApothem),
        new(62f - HexDX, -475f + HexApothem),
        new(62f - HexDX, -475f - HexApothem)
    ];

    private static readonly Shape[] _baseArena =
    [
        new PolygonCustom([
            new(62f - 0.5f * HexRadius, -475f - 3f * HexApothem),
            new(62f + 0.5f * HexRadius, -475f - 3f * HexApothem),
            new(62f + HexRadius, -475f - 2f * HexApothem),
            new(62f + 2f * HexRadius, -475f - 2f * HexApothem),
            new(62f + 2.5f * HexRadius, -475f - HexApothem),
            new(62f + 2f * HexRadius, -475f),
            new(62f + 2.5f * HexRadius, -475f + HexApothem),
            new(62f + 2f * HexRadius, -475f + 2f * HexApothem),
            new(62f + HexRadius, -475f + 2f * HexApothem),
            new(62f + 0.5f * HexRadius, -475f + 3f * HexApothem),
            new(62f - 0.5f * HexRadius, -475f + 3f * HexApothem),
            new(62f - HexRadius, -475f + 2f * HexApothem),
            new(62f - 2f * HexRadius, -475f + 2f * HexApothem),
            new(62f - 2.5f * HexRadius, -475f + HexApothem),
            new(62f - 2f * HexRadius, -475f),
            new(62f - 2.5f * HexRadius, -475f - HexApothem),
            new(62f - 2f * HexRadius, -475f - 2f * HexApothem),
            new(62f - HexRadius, -475f - 2f * HexApothem)
        ])
    ];

    public static readonly ArenaBoundsCustom ArenaBounds = new(
        _baseArena,
        [new Rectangle(new(62f, -454.99f), 8f, 1f)],
        AdjustForHitboxInwards: true);

    public static readonly ArenaBoundsCustom GateBounds = new(
        _baseArena,
        [new Rectangle(new(62f, -454.99f), 8f, 1f), new Polygon(TileCenters[0], HexRadius, 6, 30f.Degrees())],
        AdjustForHitboxInwards: true);

    public static readonly AOEShapeCustom[] TileShapes =
    [
        new(ArenaBounds.Center, [new Polygon(TileCenters[0], HexRadius, 6, 30f.Degrees())]),
        new(ArenaBounds.Center, [new Polygon(TileCenters[1], HexRadius, 6, 30f.Degrees())]),
        new(ArenaBounds.Center, [new Polygon(TileCenters[2], HexRadius, 6, 30f.Degrees())]),
        new(ArenaBounds.Center, [new Polygon(TileCenters[3], HexRadius, 6, 30f.Degrees())]),
        new(ArenaBounds.Center, [new Polygon(TileCenters[4], HexRadius, 6, 30f.Degrees())]),
        new(ArenaBounds.Center, [new Polygon(TileCenters[5], HexRadius, 6, 30f.Degrees())]),
        new(ArenaBounds.Center, [new Polygon(TileCenters[6], HexRadius, 6, 30f.Degrees())])
    ];

    public static int NearestTile(WPos pos)
    {
        var best = 0;
        var bestDistSq = float.MaxValue;
        for (var i = 0; i < TileCenters.Length; ++i)
        {
            var dSq = (TileCenters[i] - pos).LengthSq();
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                best = i;
            }
        }
        return best;
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID == (uint)OID.ChelonianGate ? 2 : 1;
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.ChelonianGate));
    }
}
