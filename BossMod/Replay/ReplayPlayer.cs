namespace BossMod;

// utility for applying replay operations to world state, accurate scrolling, etc.
public sealed class ReplayPlayer(Replay r)
{
    public Replay Replay = r;
    public WorldState WorldState = new(r.QPF, r.GameVersion) { UpdateGlobalRSV = false };
    private int _nextOp; // first unexecuted operation; note that it corresponds to first operation with timestamp > that worldstate's current

    // reset to empty state; note that world state is recreated
    public void Reset()
    {
        WorldState = new(Replay.QPF, Replay.GameVersion) { UpdateGlobalRSV = false };
        _nextOp = 0;
    }

    // execute next group of operations that share timestamp; returns false if we've reached the end
    public bool TickForward()
    {
        if (_nextOp == Replay.Ops.Count)
        {
            return false;
        }

        var ts = Replay.Ops[_nextOp].Timestamp;
        while (_nextOp < Replay.Ops.Count && Replay.Ops[_nextOp].Timestamp == ts)
        {
            WorldState.Execute(Replay.Ops[_nextOp++]);
        }

        return true;
    }

    // execute actions to advance current time to specific timestamp
    // after this call, next-op points to first operation with timestamp *greater* than what was passed, and world's current time is *less than or equal* to what was passed
    public void AdvanceTo(DateTime timestamp, Action update)
    {
        while (_nextOp < Replay.Ops.Count && Replay.Ops[_nextOp].Timestamp <= timestamp)
        {
            TickForward();
            update();
        }
    }

    public sealed record class Checkpoint(int NextOp, DateTime Timestamp, List<WorldState.Operation> Ops);

    public Checkpoint CreateCheckpoint()
    {
        var ops = WorldState.CompareToInitial();
        for (var i = 0; i < ops.Count; ++i)
        {
            if (ops[i] is ActorState.OpCastInfo { Value: not null } cast)
            {
                ops[i] = new ActorState.OpCastInfo(cast.InstanceID, cast.Value.Clone());
            }
        }
        foreach (var actor in WorldState.Actors)
        {
            if (actor.AggroPlayer)
            {
                ops.Add(new ActorState.OpAggroPlayer(actor.InstanceID, true));
            }
        }
        return new(_nextOp, WorldState.CurrentTime, ops);
    }

    public void ApplyCheckpoint(Checkpoint checkpoint)
    {
        var ops = checkpoint.Ops;
        for (var i = 0; i < ops.Count; ++i)
        {
            WorldState.Execute(ops[i]);
        }
        _nextOp = checkpoint.NextOp;
    }

    public DateTime NextTimestamp() => _nextOp < Replay.Ops.Count ? Replay.Ops[_nextOp].Timestamp : default;
    public DateTime CurrTimestamp() => _nextOp > 0 ? Replay.Ops[_nextOp - 1].Timestamp : default;
    public DateTime PrevTimestamp()
    {
        var curr = CurrTimestamp();
        for (var i = _nextOp - 1; i >= 0; --i)
        {
            if (Replay.Ops[i].Timestamp < curr)
            {
                return Replay.Ops[i].Timestamp;
            }
        }

        return default;
    }
}
