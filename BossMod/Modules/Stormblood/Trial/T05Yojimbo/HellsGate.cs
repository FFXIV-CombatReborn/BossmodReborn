namespace BossMod.Stormblood.Trial.T05Yojimbo;

class HellsGate(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _targets = [];
    private readonly List<Actor> _ironChains = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == 81 && source.Type == ActorType.Player)
        {
            _targets.Add(source);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == 81 && source.Type == ActorType.Player)
        {
            _targets.Remove(source);
            RemoveDeadChains();
        }
    }

    private void RemoveDeadChains()
    {
        for (var i = _ironChains.Count - 1; i >= 0; --i)
        {
            if (_ironChains[i].IsDeadOrDestroyed)
            {
                _ironChains.RemoveAt(i);
            }
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.IronChain)
        {
            _ironChains.Add(actor);
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (_targets.Count > 0)
        {
            _targets.Remove(actor);
            RemoveDeadChains();
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_targets.Count > 0 && !_targets.Contains(actor))
        {
            hints.Add("Kill the Iron Chain on bound players!");
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        foreach (var chain in _ironChains)
        {
            Arena.ZoneCircleOutline(chain.Position, 1.5f, Colors.Danger, 1.5f);
            Arena.Actor(chain, Colors.Enemy);
        }
    }
}
