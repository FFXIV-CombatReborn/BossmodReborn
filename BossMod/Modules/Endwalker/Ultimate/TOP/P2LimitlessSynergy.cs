namespace BossMod.Endwalker.Ultimate.TOP;

sealed class P2OptimizedSagittariusArrow(BossModule module) : Components.SimpleAOEs(module, (uint)AID.OptimizedSagittariusArrow, new AOEShapeRect(100f, 5f));

sealed class P2OptimizedBladedance : Components.BaitAwayTethers
{
    public P2OptimizedBladedance(BossModule module) : base(module, new AOEShapeCone(100f, 45f.Degrees()), (uint)TetherID.OptimizedBladedance, (uint)AID.OptimizedBladedanceAOE, activationDelay: 8.2d)
    {
        ForbiddenPlayers = Raid.WithSlot(true, true, true).WhereActor(p => p.Role != Role.Tank).Mask();
    }
}

sealed class P2NaurBladedanceTanks(BossModule module) : BossComponent(module)
{
    private readonly TOPConfig _config = Service.Config.Get<TOPConfig>();
    private readonly List<WPos> _sources = [];

    private (WPos source, WPos spot)? Assigned(int slot)
    {
        if (!_config.UseNAUR || _sources.Count != 2 || (uint)slot >= PartyState.MaxPartySize)
        {
            return null;
        }

        var assignment = Service.Config.Get<PartyRolesConfig>()[Raid.Members[slot].ContentId];
        if (assignment is not (PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.OT))
        {
            return null;
        }

        var center = Arena.Center;
        var first = ((_sources[0] - center).ToAngle().Deg + 180f) % 360f;
        var second = ((_sources[1] - center).ToAngle().Deg + 180f) % 360f;
        var mtIndex = first <= second ? 0 : 1;
        var source = _sources[assignment == PartyRolesConfig.Assignment.MT ? mtIndex : 1 - mtIndex];

        var dir = ((source - center).ToAngle() - 25f.Degrees()).ToDirection();
        return (source, center + 19f * dir);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Assigned(slot) is { } a)
        {
            var mt = Service.Config.Get<PartyRolesConfig>()[Raid.Members[slot].ContentId] == PartyRolesConfig.Assignment.MT;
            hints.Add($"NAUR: take the tether from the add first {(mt ? "CCW" : "CW")} from north, drag it clockwise along the wall", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Assigned(slot) is { } a)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(a.spot, 1.5f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Assigned(pcSlot) is { } a)
        {
            Arena.AddLine(a.source, a.spot, Colors.Safe);
            Arena.ZoneCircleOutline(a.spot, 1.5f, Colors.Safe);
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.OptimizedBladedance && _sources.Count < 2 && !_sources.Exists(p => p.AlmostEqual(source.Position, 1f)))
        {
            _sources.Add(source.Position);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.OptimizedBladedanceAOE)
        {
            _sources.Clear();
        }
    }
}

sealed class P2BeyondDefense(BossModule module) : Components.UniformStackSpread(module, 6f, 5f, 3)
{
    public enum Mechanic { None, Spread, Stack }

    public Mechanic CurMechanic;
    private Actor? _source;
    private DateTime _activation;
    private BitMask _forbiddenStack;

    public override void Update()
    {
        Stacks.Clear();
        Spreads.Clear();
        if (_source != null)
        {
            switch (CurMechanic)
            {
                case Mechanic.Spread:
                    List<Actor> sorted = [];
                    Raid.WithoutSlot(false, true, true).SortedByRange(_source.Position, sorted);
                    if (sorted.Count > 2)
                    {
                        sorted.RemoveRange(2, sorted.Count - 2);
                    }

                    AddSpreads(sorted, _activation);
                    break;
                case Mechanic.Stack:
                    if (Raid.WithoutSlot(false, true, true).ClosestTo(_source.Position) is var target && target != null)
                    {
                        AddStack(target, _activation, _forbiddenStack);
                    }

                    break;
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        Arena.Actor(_source, Colors.Object, true);
        base.DrawArenaForeground(pcSlot, pc);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SyntheticShield:
                _source = caster;
                break;
            case (uint)AID.BeyondDefense:
                _source = caster;
                CurMechanic = Mechanic.Spread;
                _activation = Module.CastFinishAt(spell, 0.2d);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.BeyondDefenseAOE:
                foreach (var t in spell.Targets)
                {
                    _forbiddenStack[Raid.FindSlot(t.ID)] = true;
                }

                CurMechanic = Mechanic.Stack;
                _activation = WorldState.FutureTime(Module.StateMachine.ActivePhaseIndex == 1 ? 3.1d : 5.4d);
                break;
            case (uint)AID.PilePitch:
                CurMechanic = Mechanic.None;
                break;
        }
    }
}

sealed class P2CosmoMemory(BossModule module) : Components.RaidwideTimed(module, (uint)AID.CosmoMemoryAOE, 10.2d);

sealed class P2OptimizedPassageOfArms(BossModule module) : BossComponent(module)
{
    public Actor? _invincible;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var e = hints.FindEnemy(_invincible);
        e?.Priority = AIHints.Enemy.PriorityInvincible;
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Invincibility && actor.OID == (uint)OID.OmegaM)
        {
            _invincible = actor;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Invincibility && _invincible == actor)
        {
            _invincible = null;
        }
    }
}
