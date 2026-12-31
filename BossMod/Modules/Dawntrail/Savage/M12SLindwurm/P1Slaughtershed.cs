namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class SlaughtershedStackSpread(BossModule module) : Components.IconStackSpread(module, (uint)IconID.SlaughtershedStack, (uint)IconID.SlaughtershedSpread, (uint)AID.SlaughtershedStack, (uint)AID.SlaughtershedSpread, 6f, 6f, 5.1d, 4, 4)
{
    public BitMask SpreadTargets;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        base.OnEventIcon(actor, iconID, targetID);
        if (iconID == SpreadIcon)
        {
            SpreadTargets.Set(Raid.FindSlot(actor.InstanceID));
        }
        var stacks = CollectionsMarshal.AsSpan(Stacks);
        var len = stacks.Length;
        for (var i = 0; i < len; ++i)
        {
            stacks[i].ForbiddenPlayers = SpreadTargets;
        }
    }
}

sealed class SerpentineScourge(BossModule module) : Components.GenericAOEs(module, (uint)AID.SerpentineScourge)
{
    private static readonly AOEShapeRect _rect = new(30f, 10f);
    private readonly List<AOEInstance> _aoes = [with(2)];
    private string _order = "";
    public bool Draw;

    public WPos? NextOrigin => _aoes.Count != 0 ? _aoes[0].Origin : null;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => Draw && _aoes.Count != 0 ? CollectionsMarshal.AsSpan(_aoes)[..1] : [];

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_aoes.Count != 0)
        {
            hints.Add(_order);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SerpentineScourgeWestEast:
                AddCleaves(90f, 110f, "Cleaves: west -> east");
                break;
            case (uint)AID.SerpentineScourgeEastWest:
                AddCleaves(110f, 90f, "Cleaves: east -> west");
                break;
            case (uint)AID.SerpentineScourge:
                ++NumCasts;
                if (_aoes.Count != 0)
                {
                    _aoes.RemoveAt(0);
                }
                break;
        }
    }

    private void AddCleaves(float first, float second, string order)
    {
        _order = order;
        _aoes.Clear();
        _aoes.Add(new(_rect, new(first, 85f), default, WorldState.FutureTime(13.6d)));
        _aoes.Add(new(_rect, new(second, 85f), default, WorldState.FutureTime(18.2d)));
    }
}

sealed class RaptorKnuckles(BossModule module) : Components.GenericKnockback(module, (uint)AID.RaptorKnuckles)
{
    private const float Distance = 30f;
    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly List<Knockback> _knockbacks = [with(2)];
    private string _order = "";
    public bool Draw;

    public WPos? NextOrigin => _knockbacks.Count != 0 ? _knockbacks[0].Origin : null;

    public static WPos StandSpot(WPos origin) => origin + (origin.X < 100f ? new WDir(3.1f, 1.1f) : new WDir(-3.1f, 1.1f));

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => Draw && _knockbacks.Count != 0 ? CollectionsMarshal.AsSpan(_knockbacks)[..1] : [];

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_knockbacks.Count != 0)
        {
            hints.Add(_order);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Draw || _knockbacks.Count == 0)
        {
            return;
        }
        ref var kb = ref _knockbacks.Ref(0);
        if (!IsImmune(slot, kb.Activation))
        {
            hints.AddForbiddenZone(new SDKnockbackInAABBRectAwayFromOrigin(Arena.Center, kb.Origin, Distance, 19f, 14f), kb.Activation);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (Draw && !_config.UseWTFDIG && NextOrigin is { } origin)
        {
            Arena.ZoneCircleOutline(StandSpot(origin), 1f, Colors.Safe);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.RaptorKnucklesWestEast:
                AddKnockbacks(82f, 118f, "Knockbacks: west -> east");
                break;
            case (uint)AID.RaptorKnucklesEastWest:
                AddKnockbacks(118f, 82f, "Knockbacks: east -> west");
                break;
            case (uint)AID.RaptorKnuckles:
                ++NumCasts;
                if (_knockbacks.Count != 0)
                {
                    _knockbacks.RemoveAt(0);
                }
                break;
        }
    }

    private void AddKnockbacks(float first, float second, string order)
    {
        _order = order;
        _knockbacks.Clear();
        _knockbacks.Add(new(new(first, 89f), Distance, WorldState.FutureTime(13.4d)));
        _knockbacks.Add(new(new(second, 89f), Distance, WorldState.FutureTime(18d)));
    }
}

sealed class ArmCounter(BossModule module) : Components.CastCounterMulti(module, [(uint)AID.SerpentineScourge, (uint)AID.RaptorKnuckles]);
