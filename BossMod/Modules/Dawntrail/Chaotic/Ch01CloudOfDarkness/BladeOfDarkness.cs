namespace BossMod.Dawntrail.Chaotic.Ch01CloudOfDarkness;

sealed class BladeOfDarkness(BossModule module) : Components.GenericAOEs(module)
{
    private AOEInstance[] _aoe = [];
    private readonly AOEShapeDonutSector _shapeIn = new(12f, 60f, 75f.Degrees());
    private readonly AOEShapeCone _shapeOut = new(30f, 90f.Degrees());

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_aoe.Length != 0)
        {
            _aoe[0].Risky = Module.FindComponent<UnholyDarkness>() is not { Stacks.Count: > 0 };
        }
        return _aoe;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        AOEShape? shape = spell.Action.ID switch
        {
            (uint)AID.BladeOfDarknessLAOE or (uint)AID.BladeOfDarknessRAOE => _shapeIn,
            (uint)AID.BladeOfDarknessCAOE => _shapeOut,
            _ => null
        };
        if (shape != null)
        {
            _aoe = [new(shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.BladeOfDarknessLAOE or (uint)AID.BladeOfDarknessRAOE or (uint)AID.BladeOfDarknessCAOE)
        {
            _aoe = [];
            ++NumCasts;
        }
    }
}
