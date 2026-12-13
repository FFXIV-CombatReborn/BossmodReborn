namespace BossMod.Heavensward.Dungeon.D01DuskVigil.D013Opinicus;

public enum OID : uint
{
    Boss = 0xE8D, // R=4.600
    Rubble1 = 0xE8E, // R=2.500
    Rubble2 = 0x12EE, // R=2.500
    Rubble3 = 0x13A7, // R=2.500
    Rubble4 = 0x13A8, // R=2.500
    Rubble5 = 0x13A9, // R=2.500
    Rubble6 = 0x12EF, // R=2.500
    WhirlingGaol = 0x10A3 // R=1.000
}

public enum AID : uint
{
    AutoAttack = 871, // Boss->player, no cast, single-target
    GoldenTalons = 3692, // Boss->player, 5.0s cast, single-target
    Freefall = 3693, // Boss->players, 5.0s cast, range 8 circle
    AlpineDraft = 3694, // Boss->self, 2.5s cast, range 60+R width 5 rect
    WhirlingGaolVisual = 3695, // Boss->self, 6.0s cast, single-target
    WindsOfWinter = 3696, // Winds of Winter, 6.0s base cast
    WhirlingGaol = 3697, // Whirling Gaol, 6.0s base cast, 8y circle
    Imprison = 3698,
    Whirligig = 3699,
    FallingRubble = 3700 // 4.5y circle
}

public enum IconID : uint
{
    GoldenTalons = 218, // player->self
    Freefall = 499 // player->self
}

sealed class GoldenTalons(BossModule module) : Components.SingleTargetCast(module, (uint)AID.GoldenTalons);

sealed class Freefall(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.Freefall, 8f)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (IsSpreadTarget(actor))
        {
            var rubble = Module.Enemies(D013Opinicus.RubbleOIDs);
            var count = rubble.Count;
            for (var i = 0; i < count; ++i)
            {
                var r = rubble[i];
                if (!r.IsDeadOrDestroyed && actor.Position.InCircle(r.Position, SpreadRadius + r.HitboxRadius))
                {
                    hints.Add("Move away from rubble!");
                    return;
                }
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var spreads = CollectionsMarshal.AsSpan(Spreads);
        var spreadLen = spreads.Length;
        DateTime activation = default;
        var found = false;
        for (var i = 0; i < spreadLen; ++i)
        {
            if (spreads[i].Target == actor)
            {
                activation = spreads[i].Activation;
                found = true;
                break;
            }
        }
        if (!found)
        {
            return;
        }

        var rubble = Module.Enemies(D013Opinicus.RubbleOIDs);
        var count = rubble.Count;
        for (var i = 0; i < count; ++i)
        {
            var r = rubble[i];
            if (!r.IsDeadOrDestroyed)
            {
                hints.AddForbiddenZone(new SDCircle(r.Position, SpreadRadius + r.HitboxRadius), activation);
            }
        }
    }
}

sealed class AlpineDraft(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AlpineDraft, new AOEShapeRect(64.6f, 2.5f));
sealed class FallingRubble(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FallingRubble, 4.5f);

sealed class WhirlingGaol(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(8f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.WhirlingGaol)
        {
            _aoes.Add(new(_shape, actor.Position, default, WorldState.FutureTime(6d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.WhirlingGaol:
                if (_aoes.Count != 0)
                {
                    var aoe = _aoes[0];
                    aoe.Activation = WorldState.FutureTime(13.7d);
                    _aoes[0] = aoe;
                }
                break;
            case (uint)AID.Whirligig:
                _aoes.Clear();
                break;
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.WhirlingGaol)
        {
            _aoes.Clear();
        }
    }
}

sealed class WindsOfWinter(BossModule module) : Components.CastLineOfSightAOE(module, (uint)AID.WindsOfWinter, 60f)
{
    public override ReadOnlySpan<Actor> BlockerActors()
    {
        var rubble = Module.Enemies(D013Opinicus.RubbleOIDs);
        for (var i = rubble.Count - 1; i >= 0; --i)
        {
            if (rubble[i].IsDeadOrDestroyed)
            {
                rubble.RemoveAt(i);
            }
        }

        return CollectionsMarshal.AsSpan(rubble);
    }
}

sealed class Imprison(BossModule module) : Components.GenericLineOfSightAOE(module, (uint)AID.Imprison, 60f)
{
    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.WhirlingGaol)
        {
            var rubble = Module.Enemies(D013Opinicus.RubbleOIDs);
            var count = rubble.Count;
            var blockers = new List<(WPos, float)>(count);
            for (var i = 0; i < count; ++i)
            {
                var r = rubble[i];
                if (!r.IsDeadOrDestroyed)
                {
                    blockers.Add((r.Position, r.HitboxRadius));
                }
            }
            var activation = WorldState.FutureTime(8.9d);
            Modify(actor.Position, blockers, activation);
            Safezones.Clear();
            AddSafezone(activation);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Imprison:
                ++NumCasts;
                if (Safezones.Count != 0)
                {
                    var sz = Safezones[0];
                    sz.Activation = WorldState.FutureTime(2.1d);
                    Safezones[0] = sz;
                }
                break;
            case (uint)AID.Whirligig:
                Safezones.Clear();
                Modify(null, []);
                break;
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.WhirlingGaol)
        {
            Safezones.Clear();
            Modify(null, []);
        }
    }
}

sealed class D013OpinicusStates : StateMachineBuilder
{
    public D013OpinicusStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<GoldenTalons>()
            .ActivateOnEnter<Freefall>()
            .ActivateOnEnter<AlpineDraft>()
            .ActivateOnEnter<FallingRubble>()
            .ActivateOnEnter<WhirlingGaol>()
            .ActivateOnEnter<WindsOfWinter>()
            .ActivateOnEnter<Imprison>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 36, NameID = 3409)]
public sealed class D013Opinicus(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaBounds.Center, ArenaBounds)
{
    public static readonly ArenaBoundsCustom ArenaBounds = new([new Polygon(new(-69.55f, -388f), 19.5f, 64)], [new Rectangle(new(-69.55f, -368.54f), 10f, 1f)]);
    public static readonly uint[] RubbleOIDs = [(uint)OID.Rubble1, (uint)OID.Rubble2, (uint)OID.Rubble3, (uint)OID.Rubble4, (uint)OID.Rubble5, (uint)OID.Rubble6];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies(RubbleOIDs), Colors.Object, true);
    }
}
