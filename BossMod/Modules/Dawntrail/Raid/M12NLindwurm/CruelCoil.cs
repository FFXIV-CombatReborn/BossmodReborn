
namespace BossMod.Dawntrail.Raid.M12NLindwurm;

sealed class CruelCoil(BossModule module) : Components.GenericAOEs(module, warningText: "Run out of snek!")
{
    private bool _active;
    private readonly AOEShapeCircle circle = new(13f);
    private readonly AOEShapeDonut donut = new(9f, 13.5f);
    private readonly List<AOEInstance> _aoes = new(2);
    private int _numSkinsplitterHits;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        if (aoes.Length != 0)
        {
            aoes[0].Risky = _active;
        }
        return aoes;
    }

    public override void Update()
    {
        if (_aoes.Count > 1 && _aoes[1].Activation.AddSeconds(0.7d) < WorldState.CurrentTime)
        {
            _aoes.RemoveAt(1);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ConstrictorVisual3 && _aoes.Count == 0)
        {
            _aoes.Add(new(circle, Arena.Center.Quantized(), activation: Module.CastFinishAt(spell), risky: false));
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Bind)
        {
            UpdateArena(default, false);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.SkinsplitterVisual:
                _active = true;
                _numSkinsplitterHits = 0;
                var center = Arena.Center.Quantized();
                var gapClose = WorldState.FutureTime(5d);
                if (_aoes.Count == 0)
                {
                    _aoes.Add(new(circle, center, activation: gapClose));
                }
                else
                {
                    _aoes.Ref(0).Activation = gapClose;
                }
                if (_aoes.Count == 1)
                {
                    _aoes.Add(new(donut, center, activation: WorldState.FutureTime(0.5d)));
                }
                UpdateArena(caster.Rotation + 90f.Degrees(), true);
                break;
            case (uint)AID.Skinsplitter:
                if (_aoes.Count > 1)
                {
                    if (++_numSkinsplitterHits >= 2)
                    {
                        _aoes.RemoveAt(1);
                    }
                    else
                    {
                        _aoes.Ref(1).Activation = WorldState.FutureTime(0.6d);
                    }
                }
                break;
            case (uint)AID.Constrictor:
                _active = false;
                _aoes.Clear();
                Arena.Bounds = new ArenaBoundsRect(20f, 15f);
                break;
        }
    }

    private void UpdateArena(Angle gapDir, bool open)
    {
        Arena.Bounds = new ArenaBoundsCustom([new Rectangle(Arena.Center, 20f, 15f)], [new DonutSegmentV(Arena.Center, 9.5f, 13.5f, gapDir + 180f.Degrees(), (open ? 160f : 180f).Degrees(), 128)]);
    }
}
