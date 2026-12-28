namespace BossMod.Dawntrail.Raid.M11NTheTyrant;

sealed class ArenaChanges(BossModule module) : Components.GenericAOEs(module)
{
    public static readonly WPos ArenaCenter = new(100f, 100f);
    public static readonly WPos WestCenter = new(84f, 100f);
    public static readonly WPos EastCenter = new(116f, 100f);
    public static readonly ArenaBoundsSquare InitialBounds = new(20f);
    public static readonly ArenaBoundsRect PlatformBounds = new(10f, 20f);
    public static readonly ArenaBoundsCustom SplitBounds = new([new Rectangle(WestCenter, 10f, 20f), new Rectangle(EastCenter, 10f, 20f)]);

    private static readonly AOEShapeRect _middle = new(20f, 6f, 20f);
    private static readonly AOEShapeRect _platform = new(20f, 10f, 20f);
    private static readonly AOEShapeRect _side = new(20f, 3f, 20f);
    private AOEInstance[] _aoes = [];

    public float SafeSide { get; private set; }
    public bool IsSplit => Arena.Bounds != InitialBounds;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoes;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (SafeSide != 0f)
        {
            hints.Add(SafeSide > 0f ? "Safe platform: East" : "Safe platform: West");
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID._Weaponskill_FlatlinerKnockup:
                _aoes = [new(_middle, ArenaCenter, default, Module.CastFinishAt(spell), risky: false)];
                break;
            case (uint)AID.ArcadionAvalanchePick1:
            case (uint)AID.ArcadionAvalanchePick2:
                SafeSide = 1f;
                _aoes = [new(_platform, WestCenter, default, Module.CastFinishAt(spell), Colors.Danger, false)];
                break;
            case (uint)AID.ArcadionAvalanchePick3:
            case (uint)AID.ArcadionAvalanchePick4:
                SafeSide = -1f;
                _aoes = [new(_platform, EastCenter, default, Module.CastFinishAt(spell), Colors.Danger, false)];
                break;
            case (uint)AID._Weaponskill_CrownOfArcadia when IsSplit:
                var activation = Module.CastFinishAt(spell);
                _aoes = [new(_side, new(77f, 100f), default, activation), new(_side, new(123f, 100f), default, activation)];
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID._Weaponskill_FlatlinerKnockup:
                SetArena(SplitBounds, ArenaCenter);
                break;
            case (uint)AID._Weaponskill_CrownOfArcadia:
                SetArena(InitialBounds, ArenaCenter);
                break;
            case (uint)AID.ArcadionAvalanchePick1:
            case (uint)AID.ArcadionAvalanchePick2:
                SetArena(PlatformBounds, EastCenter);
                break;
            case (uint)AID.ArcadionAvalanchePick3:
            case (uint)AID.ArcadionAvalanchePick4:
                SetArena(PlatformBounds, WestCenter);
                break;
        }
    }

    private void SetArena(ArenaBounds bounds, WPos center)
    {
        SafeSide = 0f;
        _aoes = [];
        Arena.Bounds = bounds;
        Arena.Center = center;
    }
}

sealed class ArcadionAvalancheToss(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.ArcadionAvalancheToss1, (uint)AID.ArcadionAvalancheToss2,
    (uint)AID.ArcadionAvalancheToss3, (uint)AID.ArcadionAvalancheToss4], new AOEShapeRect(40f, 20f))
{
    private readonly ExplosionTowers _towers = module.FindComponent<ExplosionTowers>()!;

    public override void Update() => Risky = _towers.Towers.Count == 0;
}
