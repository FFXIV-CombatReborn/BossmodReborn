namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class GrandEntrance(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.GrandEntranceAppear1, (uint)AID.GrandEntranceAppear2, (uint)AID.GrandEntranceAppear3, (uint)AID.GrandEntranceDisappear], 2f);
sealed class BringDownTheHouseSmall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BringDownTheHouseSmall, new AOEShapeRect(10f, 5f));
sealed class BringDownTheHouseMedium(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BringDownTheHouseMedium, new AOEShapeRect(10f, 7.5f));
sealed class BringDownTheHouseLarge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BringDownTheHouseLarge, new AOEShapeRect(10f, 10f));

sealed class BringDownTheHouse(BossModule module) : Components.GenericAOEs(module)
{
    public enum Pattern { None, Cardinals, Intercardinals }

    private static readonly AOEShapeRect _half = new(10f, 10f);
    private static readonly AOEShapeRect _corner = new(10f, 7.5f);
    private static readonly WPos _center = new(100f, 100f);
    private static readonly Rectangle[] _arena = [new(_center, 20f, 15f)];
    private static readonly Rectangle[] _cardinals = [new(new(100f, 90f), 5f, 5f), new(new(100f, 110f), 5f, 5f), new(new(85f, 100f), 5f, 5f), new(new(115f, 100f), 5f, 5f)];
    private static readonly Rectangle[] _intercardinals = [new(new(85f, 90f), 5f, 5f), new(new(115f, 90f), 5f, 5f), new(new(85f, 110f), 5f, 5f), new(new(115f, 110f), 5f, 5f)];
    private static readonly ArenaBoundsCustom _cardinalPlatforms = new([.. _cardinals]);
    private static readonly ArenaBoundsCustom _intercardinalPlatforms = new([.. _intercardinals]);
    private static readonly ArenaBoundsCustom _cross = new([.. _arena], [.. _intercardinals]);
    private static readonly ArenaBoundsCustom _hourglass = new([.. _arena], [.. _cardinals]);

    private AOEInstance[] _aoes = [];
    public Pattern Safe;
    public bool Platforms;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoes;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_aoes.Length != 0 || Platforms)
        {
            hints.Add(Safe == Pattern.Cardinals ? "Cardinals safe" : "Intercardinals safe");
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.GrandEntranceAppear1 or (uint)AID.GrandEntranceAppear2 or (uint)AID.GrandEntranceAppear3 when Safe == Pattern.None:
                var offset = caster.Position - _center;
                Safe = Math.Abs(offset.X) > 10f && Math.Abs(offset.Z) > 5f ? Pattern.Cardinals : Pattern.Intercardinals;
                var act = Module.CastFinishAt(spell, 4.3d);
                _aoes = Safe == Pattern.Cardinals
                    ? [new(_corner, new(87.5f, 85f), default, act), new(_corner, new(112.5f, 85f), default, act), new(_corner, new(87.5f, 105f), default, act), new(_corner, new(112.5f, 105f), default, act),
                        new(_half, new(100f, 95f), default, act)]
                    : [new(_half, new(100f, 85f), default, act), new(_half, new(90f, 95f), default, act), new(_half, new(110f, 95f), default, act), new(_half, new(100f, 105f), default, act)];
                break;
            case (uint)AID.BringDownTheHouseSmall or (uint)AID.BringDownTheHouseMedium or (uint)AID.BringDownTheHouseLarge:
                _aoes = [];
                break;
        }
    }

    public override void OnMapEffect(byte index, uint state)
    {
        if (index != 0x00)
        {
            return;
        }
        switch (state)
        {
            case 0x00020001u:
                SetPlatforms(Pattern.Cardinals, _cardinalPlatforms);
                break;
            case 0x02000100u:
                SetPlatforms(Pattern.Intercardinals, _intercardinalPlatforms);
                break;
            case 0x00200010u:
                Platforms = false;
                Arena.Bounds = _cross;
                break;
            case 0x08000400u:
                Platforms = false;
                Arena.Bounds = _hourglass;
                break;
            case 0x00080004u or 0x10000004u:
                Platforms = false;
                Arena.Bounds = M12SLindwurm.DefaultBounds;
                break;
        }
    }

    private void SetPlatforms(Pattern safe, ArenaBoundsCustom bounds)
    {
        _aoes = [];
        Safe = safe;
        Platforms = true;
        Arena.Bounds = bounds;
    }
}

sealed class MetamitosisPreview(BossModule module) : BossComponent(module)
{
    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly BringDownTheHouse _house = module.FindComponent<BringDownTheHouse>()!;
    public readonly WDir[] Directions = new WDir[PartyState.MaxPartySize];

    public static WPos PlatformSpot(BringDownTheHouse.Pattern safe, WDir direction, bool support)
    {
        var cardinals = safe == BringDownTheHouse.Pattern.Cardinals;
        var platform = cardinals ? new WDir(-15f * direction.X, -10f * direction.Z) : new WDir(15f * (direction.Z - direction.X), -10f * (direction.X + direction.Z));
        var corner = cardinals && direction.X == 0f ? new WDir(-4.3f, -4.2f) : new WDir(-4.3f, 4.2f);
        return new WPos(100f, 100f) + platform + (support ? corner : -corner);
    }

    public static WPos TowerSpot(WPos position, WDir direction) => position + (direction.X != 0f ? 30f : 20f) * direction;

    private static string Name(WDir direction) => direction.X != 0f ? direction.X > 0f ? "east" : "west" : direction.Z > 0f ? "south" : "north";

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var direction = Directions[slot];
        if (direction == default)
        {
            return;
        }
        hints.Add($"Your tower flies {Name(direction)}", false);
        if (_house.Platforms && !Arena.InBounds(TowerSpot(actor.Position, direction)))
        {
            hints.Add("Your tower misses the platforms!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var party = Raid.WithSlot(false, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, player) = party[i];
            var direction = Directions[slot];
            if (direction == default)
            {
                continue;
            }
            var tower = TowerSpot(player.Position, direction);
            if (slot == pcSlot)
            {
                Arena.AddLine(player.Position, tower, Colors.Danger);
            }
            Arena.ZoneCircleOutline(tower, 3f, slot == pcSlot ? Colors.Danger : Colors.Object);
        }

        if (!_config.UseWTFDIG && _house.Safe != BringDownTheHouse.Pattern.None && Directions[pcSlot] is var own && own != default)
        {
            Arena.ZoneCircleOutline(PlatformSpot(_house.Safe, own, pc.Class.IsSupport()), 1f, Colors.Safe);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Direction && status.Extra is >= 0x436 and <= 0x439 && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            Directions[slot] = status.Extra switch
            {
                0x436 => new(0f, -1f),
                0x437 => new(1f, 0f),
                0x438 => new(0f, 1f),
                _ => new(-1f, 0f)
            };
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.MitoticPhase && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            Directions[slot] = default;
        }
    }
}

sealed class MitoticPhase(BossModule module) : Components.GenericStackSpread(module)
{
    public int NumCasts;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.MitoticPhase)
        {
            Spreads.Add(new(actor, 9f, status.ExpireAt.AddSeconds(1.7d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MitoticPhase)
        {
            ++NumCasts;
            Spreads.Clear();
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (EnableHints)
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }
}

sealed class Metamitosis(BossModule module) : Components.CastTowers(module, (uint)AID.Metamitosis, 3f);

sealed class SplitScourge(BossModule module) : Components.GenericBaitAway(module, (uint)AID.SplitScourge, tankbuster: true, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeRect _rect = new(60f, 5f);
    private readonly List<(Actor Head, DateTime Activation)> _heads = [with(2)];

    public WPos? HeadPosition(bool west)
    {
        var count = _heads.Count;
        for (var i = 0; i < count; ++i)
        {
            var position = _heads[i].Head.Position;
            if (position.X < Arena.Center.X == west)
            {
                return position;
            }
        }
        return null;
    }

    public override void Update()
    {
        CurrentBaits.Clear();
        ForbiddenPlayers = default;
        var party = Raid.WithSlot(false, true, true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, player) = party[i];
            ForbiddenPlayers[slot] = player.Role != Role.Tank;
        }
        var count = _heads.Count;
        for (var i = 0; i < count; ++i)
        {
            var (head, activation) = _heads[i];
            Actor? closest = null;
            var closestDist = float.MaxValue;
            for (var j = 0; j < len; ++j)
            {
                var player = party[j].Item2;
                var dist = (player.Position - head.Position).LengthSq();
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = player;
                }
            }
            if (closest != null)
            {
                CurrentBaits.Add(new(head, closest, _rect, activation));
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var count = _heads.Count;
        for (var i = 0; i < count; ++i)
        {
            var head = _heads[i].Head;
            Arena.ActorInsideBounds(Arena.ClampToBounds(head.Position), head.Rotation, Colors.Object);
        }
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (id == 0x11D3 && actor.OID == (uint)OID.SnakeHead)
        {
            _heads.Add((actor, WorldState.FutureTime(7.4d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            _heads.Clear();
        }
    }
}

sealed class VenomousScourge : Components.GenericStackSpread
{
    private readonly DateTime _activation;
    private readonly List<Actor> _party = [with(PartyState.MaxPartySize)];
    public int NumCasts;

    public VenomousScourge(BossModule module) : base(module)
    {
        _activation = WorldState.FutureTime(2.4d);
    }

    public override void Update()
    {
        Spreads.Clear();
        _party.Clear();
        _party.AddRange(Raid.WithoutSlot(false, true, true));
        _party.Sort(static (a, b) => a.Position.X.CompareTo(b.Position.X));
        var count = _party.Count;
        for (var i = 0; i < count; ++i)
        {
            var player = _party[i];
            var x = player.Position.X - Arena.Center.X;
            if (i < 3 && x < 0f || i >= count - 3 && x > 0f)
            {
                Spreads.Add(new(player, 5f, _activation));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.VenomousScourge)
        {
            ++NumCasts;
        }
    }
}
