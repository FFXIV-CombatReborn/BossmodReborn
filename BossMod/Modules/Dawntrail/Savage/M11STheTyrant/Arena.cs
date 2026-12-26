namespace BossMod.Dawntrail.Savage.M11STheTyrant;

sealed class ArenaChanges(BossModule module) : Components.GenericAOEs(module)
{
    public static readonly WPos ArenaCenter = new(100f, 100f);
    public static readonly WPos WestCenter = new(84f, 100f);
    public static readonly WPos EastCenter = new(116f, 100f);
    public static readonly ArenaBoundsSquare InitialBounds = new(20f);
    public static readonly ArenaBoundsRect PlatformBounds = new(10f, 20f);
    public static readonly ArenaBoundsCustom SplitBounds = new([new Rectangle(WestCenter, 10f, 20f), new Rectangle(EastCenter, 10f, 20f)]);

    private static readonly AOEShapeRect _middle = new(20f, 6f, 20f);
    private static readonly AOEShapeRect _side = new(20f, 3f, 20f);
    private AOEInstance[] _aoes = [];

    public bool IsSplit => Arena.Bounds != InitialBounds;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoes;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Flatliner1:
                _aoes = [new(_middle, ArenaCenter, default, Module.CastFinishAt(spell), risky: false)];
                break;
            case (uint)AID.CrownOfArcadia when IsSplit:
                var activation = Module.CastFinishAt(spell);
                _aoes = [new(_side, new(77f, 100f), default, activation), new(_side, new(123f, 100f), default, activation)];
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Flatliner1:
                SetArena(SplitBounds, ArenaCenter);
                break;
            case (uint)AID.CrownOfArcadia:
                SetArena(InitialBounds, ArenaCenter);
                break;
            case (uint)AID.ArcadionAvalanche_Pick1:
            case (uint)AID.ArcadionAvalanche_Pick2:
                SetArena(PlatformBounds, EastCenter);
                break;
            case (uint)AID.ArcadionAvalanche_Pick3:
            case (uint)AID.ArcadionAvalanche_Pick4:
                SetArena(PlatformBounds, WestCenter);
                break;
        }
    }

    public override void OnEventDirectorUpdate(uint updateID, uint param1, uint param2, uint param3, uint param4)
    {
        if (updateID != 0x8000000D)
        {
            return;
        }
        switch (param1)
        {
            case 0x01u:
                SetArena(InitialBounds, ArenaCenter);
                break;
            case 0x02u:
                SetArena(SplitBounds, ArenaCenter);
                break;
            case 0x08u:
                SetArena(PlatformBounds, EastCenter);
                break;
            case 0x10u:
                SetArena(PlatformBounds, WestCenter);
                break;
        }
    }

    private void SetArena(ArenaBounds bounds, WPos center)
    {
        _aoes = [];
        Arena.Bounds = bounds;
        Arena.Center = center;
    }
}
