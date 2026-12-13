namespace BossMod.RealmReborn.Trial.T16Gilgamesh;

public enum OID : uint
{
    Boss = 0xB07, // R2.000, x1
    Enkidu = 0xB08, // R0.600, x1-6
    Bomb = 0xB09, // R0.400, x0 (spawn during fight)
    Whirlwind = 0xB72, // R1.000, x0 (spawn during fight)
}

public enum AID : uint
{
    AutoAttack = 871, // Boss/Enkidu->player, no cast, single-target
    WhirlwindSlash = 2108, // Boss->self, no cast, range 6+R circle
    WhirlwindSlashCast = 2109, // Boss->self, 3.0s cast, range 6+R circle
    BitterEnd = 2110, // Boss->self, no cast, range 8+R ?-degree cone
    BitterEndCast = 2111, // Boss->self, 3.0s cast, range 8+R 90.000-degree cone
    Pradamante = 2112, // Boss->location, no cast, range 6 circle
    PradamanteCast = 2159, // Boss->location, 3.0s cast, range 6 circle
    FrogSong = 2114, // Boss->self, no cast, range 0 ???
    TinySong = 2115, // Boss->self, no cast, range 0 ???
    RocketPunch = 2116, // Boss->player, no cast, single-target
    Grovel = 2117, // Boss->self, 17.0s cast, range 8 circle
    WindSlash = 2118, // Whirlwind->self, no cast, range 6 circle
    Burst = 2119, // Bomb->self, 3.0s cast, range 8 circle
}

public enum SID : uint
{
    Confused = 11, // Boss->player, extra=0x0
    Minimum = 438, // Boss->player, extra=0x32
    Toad = 439, // Boss->player, extra=0x1
    Haste = 8, // none->Boss, extra=0x0
    PhysicalVulnerabilityDown = 55, // none->Boss, extra=0x0
    MagicVulnerabilityDown = 59, // none->Boss, extra=0x0
}

public enum IconID : uint
{
    GigaJump = 1, // player
}

sealed class WhirlwindSlash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhirlwindSlashCast, 8f);
sealed class BitterEnd(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BitterEndCast, new AOEShapeCone(10f, 45f.Degrees()));
sealed class BitterEndCleave(BossModule module) : Components.Cleave(module, (uint)AID.BitterEnd, new AOEShapeCone(10f, 45f.Degrees()));
sealed class Pradamante(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PradamanteCast, 6f);
sealed class Grovel(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Grovel, 8f);
sealed class Burst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Burst, 8f);

sealed class Whirlwinds(BossModule module) : Components.Voidzone(module, 6f, GetWhirlwinds)
{
    private static List<Actor> GetWhirlwinds(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Whirlwind);
        var count = enemies.Count;
        var res = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (!e.IsDeadOrDestroyed)
            {
                res.Add(e);
            }
        }
        return res;
    }
}

sealed class Toad(BossModule module) : BossComponent(module)
{
    private const float KiteRadius = 5f;
    private readonly List<Actor> _enkidus = module.Enemies((uint)OID.Enkidu);

    private static bool IsToad(Actor actor) => actor.FindStatus((uint)SID.Toad) != null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (IsToad(actor))
        {
            hints.Add("Toad: kite Enkidu until it wears off!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!IsToad(actor))
        {
            return;
        }
        var count = _enkidus.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = _enkidus[i];
            if (!e.IsDeadOrDestroyed)
            {
                hints.AddForbiddenZone(new SDCircle(e.Position, KiteRadius));
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => IsToad(player) ? PlayerPriority.Interesting : PlayerPriority.Irrelevant;

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!IsToad(pc))
        {
            return;
        }
        var count = _enkidus.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = _enkidus[i];
            if (!e.IsDeadOrDestroyed)
            {
                Arena.Actor(e, Colors.Danger, true);
                Arena.AddCircleUnfilled(e.Position, KiteRadius, Colors.Danger);
            }
        }
    }
}

sealed class Minimum(BossModule module) : BossComponent(module)
{
    private const float KiteRadius = 10.5f;

    private static bool IsMini(Actor actor) => actor.FindStatus((uint)SID.Minimum) != null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (IsMini(actor))
        {
            hints.Add("Minimum: keep away from Gilgamesh's Bitter End!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var boss = Module.PrimaryActor;
        if (IsMini(actor) && !boss.IsDeadOrDestroyed)
        {
            hints.AddForbiddenZone(new SDCircle(boss.Position, KiteRadius));
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => IsMini(player) ? PlayerPriority.Interesting : PlayerPriority.Irrelevant;
}

sealed class RocketPunch(BossModule module) : BossComponent(module)
{
    private BitMask _confused;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Confused)
        {
            _confused.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Confused)
        {
            _confused.Clear(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_confused[slot])
        {
            hints.Add("Confused: a full heal will cure it!", false);
        }
        else if (_confused.Any() && actor.Role == Role.Healer)
        {
            hints.Add("Heal confused players to full!", false);
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
        => _confused[playerSlot] ? PlayerPriority.Interesting : PlayerPriority.Irrelevant;
}

sealed class T16GilgameshStates : StateMachineBuilder
{
    public T16GilgameshStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<WhirlwindSlash>()
            .ActivateOnEnter<BitterEnd>()
            .ActivateOnEnter<BitterEndCleave>()
            .ActivateOnEnter<Pradamante>()
            .ActivateOnEnter<Grovel>()
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<Whirlwinds>()
            .ActivateOnEnter<Toad>()
            .ActivateOnEnter<Minimum>()
            .ActivateOnEnter<RocketPunch>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 76u, NameID = 2665u)]
public sealed class T16Gilgamesh(WorldState ws, Actor primary) : BossModule(ws, primary, InFirstRoom(primary) ? FirstRoomCenter : SecondRoomCenter, InFirstRoom(primary) ? FirstRoom : SecondRoom)
{
    private static readonly WPos FirstRoomCenter = new(-50f, default);
    private static readonly WPos SecondRoomCenter = new(126f, default);
    private static readonly ArenaBoundsCircle FirstRoom = new(18.5f);
    private static readonly ArenaBoundsCircle SecondRoom = new(20f);

    private static bool InFirstRoom(Actor actor) => actor.PosRot.X < 0f;

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Enkidu), Colors.Object, true);
        Arena.Actors(Enemies((uint)OID.Bomb), Colors.Object, true);
    }
}
