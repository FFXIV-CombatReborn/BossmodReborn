namespace BossMod.Stormblood.Dungeon.D12SwallowsCompass.D120RiverHikagiri;

public enum OID : uint
{
    Boss = 0x222A, // R=3.450
    RiverUnkiu = 0x2228, // R=1.100
    Jinmenju = 0x2229, // R=4.550
    RiverRay = 0x222B, // R=3.200
    RiverScorpion = 0x222C, // R=1.750
    SaiTaisui = 0x2221, // R=1.950
    Helper = 0x18D6 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // attack, single-target
    AutoAttackSaiTaisui = 876, // SaiTaisui->player, no cast, single-target
    MaledictionOfWater = 11266, // 224C/SaiTaisui->self, 3.0s cast, single-target
    Upwell = 11270, // Helper->self, 4.0s cast, range 50+R width 20 rect
    BadBreath = 11378, // Jinmenju->self, 3.0s cast, range 12+R 120.000-degree cone
    ScaleRipple = 11380, // Boss->self, 3.0s cast, range 3+R circle
    ElectricWhorl = 11381 // RiverRay->self, 4.0s cast, range ?-60 donut
}

sealed class BadBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BadBreath, new AOEShapeCone(16.55f, 60f.Degrees()));
sealed class ScaleRipple(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ScaleRipple, 6.45f);
sealed class ElectricWhorl(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ElectricWhorl, new AOEShapeDonut(8f, 60f));

sealed class UpwellWave(BossModule module) : Components.GenericAOEs(module, (uint)AID.Upwell)
{
    private readonly List<AOEInstance> _aoes = [];
    private readonly List<AOEInstance> _visible = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _visible.Clear();
        var mod = (D120RiverHikagiri)Module;
        for (var i = 0; i < _aoes.Count; ++i)
        {
            var aoe = _aoes[i];
            if (mod.IsInCurrentHalf(aoe.Origin))
            {
                _visible.Add(aoe);
            }
        }
        return CollectionsMarshal.AsSpan(_visible);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && ((D120RiverHikagiri)Module).InHallway(caster.Position))
        {
            var center = D120RiverHikagiri.HalfCenter(spell.LocXZ);
            var shape = D120RiverHikagiri.BuildUpwellShape(center, spell.LocXZ);
            _aoes.Add(new(shape, center, default, Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var id = caster.InstanceID;
            for (var i = 0; i < _aoes.Count; ++i)
            {
                if (_aoes[i].ActorID == id)
                {
                    _aoes.RemoveAt(i);
                    return;
                }
            }
        }
    }
}

sealed class UpwellKnockback(BossModule module) : Components.GenericKnockback(module, (uint)AID.Upwell, stopAtWall: true)
{
    private readonly List<Knockback> _kbs = [];
    private readonly List<Knockback> _visible = [];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        _visible.Clear();
        var mod = (D120RiverHikagiri)Module;
        for (var i = 0; i < _kbs.Count; ++i)
        {
            var kb = _kbs[i];
            if (mod.IsInCurrentHalf(kb.Origin))
            {
                _visible.Add(kb);
            }
        }
        return CollectionsMarshal.AsSpan(_visible);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction && ((D120RiverHikagiri)Module).InHallway(caster.Position))
        {
            var center = D120RiverHikagiri.HalfCenter(spell.LocXZ);
            var shape = D120RiverHikagiri.BuildUpwellShape(center, spell.LocXZ);
            _kbs.Add(new(center, 30f, Module.CastFinishAt(spell), shape, spell.Rotation, Kind.DirForward, actorID: caster.InstanceID));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var id = caster.InstanceID;
            for (var i = 0; i < _kbs.Count; ++i)
            {
                if (_kbs[i].ActorID == id)
                {
                    _kbs.RemoveAt(i);
                    return;
                }
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints) { }
}

sealed class UpwellHint(BossModule module) : Components.CastHint(module, (uint)AID.Upwell, "Wave knockback - hide behind wall or use knockback immunity!");

sealed class D120RiverHikagiriStates : StateMachineBuilder
{
    public D120RiverHikagiriStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<UpwellWave>()
            .ActivateOnEnter<UpwellKnockback>()
            .ActivateOnEnter<UpwellHint>()
            .ActivateOnEnter<BadBreath>()
            .ActivateOnEnter<ScaleRipple>()
            .ActivateOnEnter<ElectricWhorl>()
            .Raw.Update = () => ((D120RiverHikagiri)module).AllDeadOrDestroyedInHallway();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 536, NameID = 7214)]
public sealed class D120RiverHikagiri : BossModule
{
    public static readonly uint[] Trash = [(uint)OID.Boss, (uint)OID.RiverUnkiu, (uint)OID.Jinmenju, (uint)OID.RiverRay, (uint)OID.RiverScorpion, (uint)OID.SaiTaisui];

    private static readonly WPos[] _hallway1NorthVertices =
    [
        new(225.28f, 77.50f), new(224.98f, 73.29f), new(225.70f, 71.43f), new(224.92f, 69.88f), new(225.82f, 68.57f),
        new(225.59f, 67.25f), new(223.75f, 66.99f), new(221.84f, 66.04f), new(221.22f, 64.80f), new(221.82f, 63.30f),
        new(223.12f, 63.35f), new(223.86f, 63.94f), new(225.44f, 64.26f), new(225.89f, 59.67f), new(224.83f, 58.21f),
        new(225.07f, 56.88f), new(225.85f, 56.33f), new(226.04f, 54.47f), new(225.66f, 52.38f), new(225.82f, 50.22f),
        new(225.28f, 48.36f), new(225.61f, 47.05f), new(223.26f, 46.72f), new(221.11f, 45.59f), new(220.79f, 44.80f),
        new(221.62f, 43.09f), new(222.43f, 43.02f), new(225.01f, 44.04f), new(225.59f, 43.34f), new(225.69f, 41.23f),
        new(224.76f, 39.63f), new(225.82f, 38.64f), new(225.24f, 35.35f), new(225.55f, 32.07f), new(225.26f, 29.41f),
        new(214.62f, 29.26f), new(214.34f, 38.65f), new(215.08f, 40.24f), new(214.08f, 41.55f), new(214.66f, 45.27f),
        new(213.59f, 47.44f), new(214.28f, 50.41f), new(217.18f, 49.54f), new(218.07f, 50.39f), new(217.36f, 52.17f),
        new(214.31f, 53.53f), new(215.59f, 56.97f), new(215.71f, 59.90f), new(215.01f, 62.60f), new(215.38f, 63.36f),
        new(215.44f, 65.50f), new(215.20f, 67.09f), new(214.38f, 68.72f), new(215.07f, 70.29f), new(214.23f, 71.31f),
        new(215.11f, 73.16f), new(214.88f, 75.51f), new(216.00f, 77.50f)
    ];

    private static readonly WPos[] _hallway1SouthVertices =
    [
        new(225.28f, 77.50f), new(225.20f, 80.13f), new(224.15f, 83.57f), new(225.18f, 85.95f), new(225.32f, 88.58f),
        new(224.62f, 90.67f), new(226.01f, 91.94f), new(226.65f, 95.99f), new(226.06f, 98.48f), new(224.91f, 99.75f),
        new(225.69f, 101.29f), new(225.55f, 102.57f), new(222.70f, 102.00f), new(222.06f, 103.79f), new(222.67f, 104.83f),
        new(225.49f, 105.87f), new(224.52f, 111.46f), new(225.39f, 114.17f), new(225.09f, 117.13f), new(225.71f, 119.27f),
        new(225.25f, 119.80f), new(224.45f, 119.85f), new(220.77f, 118.86f), new(220.07f, 120.24f), new(220.28f, 121.30f),
        new(221.00f, 122.03f), new(223.43f, 122.71f), new(225.49f, 122.73f), new(224.88f, 123.78f), new(224.79f, 125.91f),
        new(224.07f, 126.61f), new(222.72f, 126.99f), new(215.01f, 125.31f), new(215.04f, 123.64f), new(214.34f, 122.03f),
        new(214.77f, 120.94f), new(214.11f, 119.30f), new(214.88f, 118.80f), new(215.35f, 117.44f), new(214.10f, 113.59f),
        new(214.98f, 110.11f), new(214.26f, 108.24f), new(215.26f, 101.73f), new(214.87f, 100.95f), new(215.07f, 99.57f),
        new(217.70f, 98.50f), new(218.18f, 97.45f), new(217.72f, 96.06f), new(217.18f, 95.88f), new(215.10f, 96.75f),
        new(215.20f, 95.00f), new(214.82f, 93.95f), new(215.46f, 91.26f), new(215.15f, 87.54f), new(215.56f, 86.25f),
        new(215.13f, 84.06f), new(216.47f, 83.24f), new(216.00f, 77.50f)
    ];

    private static readonly WPos[] _hallway2SouthVertices =
    [
        new(292.87f, -50.16f), new(294.05f, -51.49f), new(293.52f, -53.08f), new(291.94f, -53.23f), new(290.33f, -54.06f),
        new(289.68f, -55.36f), new(289.96f, -56.45f), new(290.76f, -56.89f), new(292.65f, -56.02f), new(294.84f, -56.23f),
        new(294.06f, -56.42f), new(293.59f, -57.20f), new(293.62f, -62.03f), new(292.97f, -69.62f), new(292.23f, -71.23f),
        new(293.38f, -73.97f), new(291.75f, -74.14f), new(289.91f, -75.10f), new(289.35f, -76.43f), new(290.09f, -77.82f),
        new(291.78f, -77.89f), new(292.58f, -77.04f), new(292.92f, -80.19f), new(293.86f, -82.29f), new(293.88f, -83.08f),
        new(293.06f, -84.42f), new(292.77f, -87.31f), new(293.35f, -89.17f), new(292.46f, -90.74f), new(292.59f, -92.08f),
        new(293.18f, -93.15f), new(293.04f, -95.56f), new(293.51f, -97.89f), new(294.57f, -99.99f), new(294.75f, -101.62f),
        new(293.86f, -103.20f), new(281.75f, -103.20f), new(282.59f, -101.36f), new(282.67f, -98.50f), new(283.43f, -97.44f),
        new(283.50f, -96.64f), new(283.35f, -95.55f), new(282.65f, -94.82f), new(282.15f, -89.94f), new(282.27f, -83.84f),
        new(283.08f, -79.79f), new(282.17f, -78.46f), new(282.25f, -74.47f), new(281.75f, -73.71f), new(281.90f, -70.25f),
        new(281.96f, -69.97f), new(282.78f, -70.03f), new(285.46f, -70.87f), new(286.26f, -69.72f), new(285.97f, -68.48f),
        new(283.29f, -67.21f), new(282.76f, -65.91f), new(283.35f, -64.84f), new(282.98f, -63.00f), new(283.37f, -60.64f),
        new(282.75f, -59.34f), new(283.64f, -56.67f), new(282.34f, -51.35f), new(283.08f, -50.08f)
    ];

    private static readonly WPos[] _hallway2NorthVertices =
    [
        new(293.86f, -103.20f), new(293.28f, -104.88f), new(293.56f, -108.61f), new(292.92f, -109.96f), new(293.43f, -111.27f),
        new(293.43f, -113.94f), new(292.01f, -116.20f), new(292.95f, -117.82f), new(293.24f, -125.76f), new(289.94f, -127.19f),
        new(289.36f, -128.45f), new(289.82f, -129.83f), new(292.71f, -129.09f), new(293.46f, -130.53f), new(293.74f, -135.41f),
        new(292.92f, -139.98f), new(293.38f, -141.03f), new(293.10f, -143.00f), new(292.37f, -144.02f), new(292.16f, -146.20f),
        new(294.03f, -150.76f), new(294.02f, -153.10f), new(282.48f, -152.89f), new(282.52f, -149.99f), new(281.69f, -147.09f),
        new(281.74f, -146.04f), new(282.63f, -145.32f), new(282.86f, -144.27f), new(282.02f, -141.90f), new(283.08f, -139.81f),
        new(282.07f, -138.10f), new(283.21f, -134.18f), new(282.90f, -133.37f), new(283.21f, -130.88f), new(282.81f, -127.31f),
        new(281.96f, -126.31f), new(282.29f, -123.41f), new(282.69f, -123.08f), new(284.82f, -123.96f), new(286.25f, -122.58f),
        new(285.30f, -121.24f), new(283.15f, -120.26f), new(282.61f, -119.47f), new(282.23f, -114.43f), new(282.72f, -112.29f),
        new(282.34f, -111.20f), new(282.85f, -110.87f), new(283.08f, -109.80f), new(282.29f, -108.77f), new(281.75f, -103.20f)
    ];

    private static readonly ArenaBoundsCustom _hallway1North = new([new PolygonCustom(_hallway1NorthVertices)]);
    private static readonly ArenaBoundsCustom _hallway1South = new([new PolygonCustom(_hallway1SouthVertices)]);
    private static readonly ArenaBoundsCustom _hallway2South = new([new PolygonCustom(_hallway2SouthVertices)]);
    private static readonly ArenaBoundsCustom _hallway2North = new([new PolygonCustom(_hallway2NorthVertices)]);

    private readonly bool _isFirstHallway;
    private bool _isNorthHalf;

    public D120RiverHikagiri(WorldState ws, Actor primary) : this(ws, primary, primary.Position.Z > 0f, IsNorthHalfFor(primary.Position.Z > 0f, ws.Party.Player())) { }

    private D120RiverHikagiri(WorldState ws, Actor primary, bool isFirstHallway, bool isNorthHalf) : this(ws, primary, isFirstHallway, isNorthHalf, HalfBounds(isFirstHallway, isNorthHalf)) { }

    private D120RiverHikagiri(WorldState ws, Actor primary, bool isFirstHallway, bool isNorthHalf, ArenaBoundsCustom bounds) : base(ws, primary, bounds.Center, bounds)
    {
        _isFirstHallway = isFirstHallway;
        _isNorthHalf = isNorthHalf;
    }

    private static ArenaBoundsCustom HalfBounds(bool isFirstHallway, bool isNorthHalf)
        => isFirstHallway ? (isNorthHalf ? _hallway1North : _hallway1South) : (isNorthHalf ? _hallway2North : _hallway2South);

    public static WPos HalfCenter(WPos origin)
        => origin.Z > 0f ? (origin.Z < 50f ? _hallway1North.Center : _hallway1South.Center) : (origin.Z <= -130f ? _hallway2North.Center : _hallway2South.Center);

    public static AOEShapeCustom BuildUpwellShape(WPos center, WPos origin)
    {
        ReadOnlySpan<(float TipX, float TipZ, float SouthZ, bool IsEast)> walls = origin.Z > 0f
            ? (origin.Z < 50f
                ? [(221.0f, 45.0f, 46.6f, true), (217.8f, 51.0f, 52.6f, false), (221.4f, 65.0f, 66.6f, true)]
                : [(217.9f, 97.5f, 98.6f, false), (222.2f, 103.8f, 104.9f, true), (220.2f, 120.5f, 122.4f, true)])
            : (origin.Z <= -130f
                ? [(289.5f, -128.4f, -126.1f, true), (286.0f, -122.5f, -120.8f, false)]
                : [(289.5f, -76.4f, -74.3f, true), (286.0f, -69.5f, -67.8f, false), (289.9f, -55.4f, -53.3f, true)]);

        var endZ = origin.Z + 50f;
        var shadows = new Shape[walls.Length];
        for (var i = 0; i < walls.Length; ++i)
        {
            var w = walls[i];
            var slope = (w.TipX - origin.X) / (w.TipZ - origin.Z);
            var x1 = origin.X + slope * (w.SouthZ - origin.Z);
            var x2 = origin.X + slope * (endZ - origin.Z);
            var outerX = w.IsEast ? origin.X + 10f : origin.X - 10f;
            shadows[i] = new PolygonCustom([new(x1, w.SouthZ), new(outerX, w.SouthZ), new(outerX, endZ), new(x2, endZ)]);
        }
        return new(center, [new Rectangle(origin + new WDir(0f, 25f), 10f, 25f)], shadows);
    }

    private static bool IsNorthHalfFor(bool isFirstHallway, Actor? player)
        => player != null && (isFirstHallway ? player.Position.Z < 77.5f : player.Position.Z < -103.2f);

    private void UpdateHalfArena()
    {
        if (Raid.Player() is Actor player)
        {
            var north = IsNorthHalfFor(_isFirstHallway, player);
            if (north != _isNorthHalf)
            {
                _isNorthHalf = north;
                var bounds = HalfBounds(_isFirstHallway, north);
                Arena.Bounds = bounds;
                Arena.Center = bounds.Center;
            }
        }
    }

    protected override void UpdatePreModuleActivation() => UpdateHalfArena();
    protected override void UpdateModule() => UpdateHalfArena();

    public override bool ShouldLoad(WPos playerPos)
        => _isFirstHallway ? playerPos.X is >= 200f and <= 240f && playerPos.Z is >= 20f and <= 148f : playerPos.X >= 272f && playerPos.Z <= -38f;

    public bool InHallway(WPos pos)
        => _isFirstHallway ? pos.X is >= 210f and <= 230f && pos.Z is >= 25f and <= 130f : pos.X is >= 278f and <= 298f && pos.Z is >= -156f and <= -48f;

    public bool IsInCurrentHalf(WPos pos)
        => _isFirstHallway ? (_isNorthHalf ? pos.Z < 77.5f : pos.Z >= 77.5f) : (_isNorthHalf ? pos.Z < -103.2f : pos.Z >= -103.2f);

    public bool AllDeadOrDestroyedInHallway()
    {
        var enemies = Enemies(Trash);
        for (var i = 0; i < enemies.Count; ++i)
        {
            var e = enemies[i];
            if (InHallway(e.Position) && !e.IsDeadOrDestroyed)
            {
                return false;
            }
        }
        return true;
    }

    protected override bool CheckPull()
    {
        var enemies = Enemies(Trash);
        for (var i = 0; i < enemies.Count; ++i)
        {
            var e = enemies[i];
            if (InHallway(e.Position) && e.InCombat)
            {
                return true;
            }
        }
        var helpers = Enemies((uint)OID.Helper);
        for (var i = 0; i < helpers.Count; ++i)
        {
            var h = helpers[i];
            if (InHallway(h.Position) && h.CastInfo?.Action.ID == (uint)AID.Upwell)
            {
                return true;
            }
        }
        return false;
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        var enemies = Enemies(Trash);
        for (var i = 0; i < enemies.Count; ++i)
        {
            var e = enemies[i];
            if (InHallway(e.Position))
            {
                Arena.Actor(e);
            }
        }
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            hints.PotentialTargets[i].Priority = 0;
        }
    }
}
