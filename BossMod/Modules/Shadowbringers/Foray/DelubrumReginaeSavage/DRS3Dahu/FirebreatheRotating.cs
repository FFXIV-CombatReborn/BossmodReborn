namespace BossMod.Shadowbringers.Foray.DelubrumReginae.DRS3Dahu;

sealed class FirebreatheRotating(BossModule module) : Components.GenericRotatingAOE(module)
{
    private Angle _increment;
    private Angle _rotation;
    private DateTime _activation;

    private readonly AOEShapeCone cone = new(60f, 45f.Degrees());

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FirebreatheRotating)
        {
            _rotation = spell.Rotation;
            _activation = Module.CastFinishAt(spell, 0.7d);
            InitIfReady(caster);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.FirebreatheRotatingAOE)
        {
            AdvanceSequence(0, WorldState.CurrentTime);
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        _increment = iconID switch
        {
            (uint)IconID.FirebreatheCW => -90f.Degrees(),
            (uint)IconID.FirebreatheCCW => 90f.Degrees(),
            _ => default
        };
        InitIfReady(actor);
    }

    private void InitIfReady(Actor source)
    {
        if (_rotation != default && _increment != default)
        {
            Sequences.Add(new(cone, source.Position.Quantized(), _rotation, _increment, _activation, 2d, 5));
            _rotation = default;
            _increment = default;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        // stay close to the middle
        if (Sequences.Count != 0)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(Module.PrimaryActor.Position, 5f));
        }
    }
}
