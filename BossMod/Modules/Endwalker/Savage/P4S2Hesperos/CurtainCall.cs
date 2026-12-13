namespace BossMod.Endwalker.Savage.P4S2Hesperos;

// state related to curtain call mechanic
sealed class CurtainCall(BossModule module) : BossComponent(module)
{
    private readonly int[] _playerOrder = new int[8];
    private List<Actor>? _playersInBreakOrder;
    private int _numCasts;

    public override void Update()
    {
        if (_playersInBreakOrder == null)
        {
            List<(int order, Actor actor)> ordered = [];
            var party = Raid.WithSlot(true, true, true);
            for (var i = 0; i < party.Length; ++i)
            {
                var (slot, player) = party[i];
                var order = _playerOrder[slot];
                if (order == 0)
                {
                    continue;
                }

                var j = ordered.Count;
                ordered.Add((order, player));
                while (j > 0 && ordered[j - 1].order > order)
                {
                    ordered[j] = ordered[j - 1];
                    --j;
                }
                ordered[j] = (order, player);
            }
            _playersInBreakOrder = new(ordered.Count);
            for (var i = 0; i < ordered.Count; ++i)
            {
                _playersInBreakOrder.Add(ordered[i].actor);
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_playerOrder[slot] > _numCasts)
        {
            var relOrder = _playerOrder[slot] - _numCasts;
            hints.Add($"Tether break order: {relOrder}", relOrder == 1);
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_playersInBreakOrder != null)
        {
            var sb = new StringBuilder();
            for (var i = _numCasts; i < _playersInBreakOrder.Count; ++i)
            {
                if (i > _numCasts)
                {
                    sb.Append(" -> ");
                }

                sb.Append(OrderTextForPlayer(_playersInBreakOrder[i]));
            }
            hints.Add($"Order: {sb}");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        // draw other players
        foreach ((var slot, var player) in Raid.WithSlot(false, true, true))
        {
            if (player == pc)
            {
                continue;
            }
            var isRelevant = _playerOrder[slot] == _numCasts + 1;
            Arena.Actor(player, isRelevant ? Colors.Danger : Colors.PlayerGeneric, drawWorld: isRelevant ? true : null);
        }

        // tether
        var tetherTarget = WorldState.Actors.Find(pc.Tether.Target);
        if (tetherTarget != null)
        {
            Arena.AddLine(pc.Position, tetherTarget.Position, pc.Tether.ID == (uint)TetherID.WreathOfThorns ? Colors.Danger : Colors.Safe);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Thornpricked)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                _playerOrder[slot] = 2 * (int)((status.ExpireAt - WorldState.CurrentTime).TotalSeconds / 10); // 2/4/6/8
                var ddFirst = Service.Config.Get<P4S2Config>().CurtainCallDDFirst;
                if (ddFirst != actor.Role is Role.Tank or Role.Healer)
                {
                    --_playerOrder[slot];
                }

                _playersInBreakOrder = null;
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if ((SID)status.ID == SID.Thornpricked)
        {
            ++_numCasts;
        }
    }

    private string OrderTextForPlayer(Actor player)
    {
        //return player.Name;
        var status = player.FindStatus((uint)SID.Thornpricked);
        var remaining = status != null ? (status.Value.ExpireAt - WorldState.CurrentTime).TotalSeconds : 0;
        return $"{player.Name} ({remaining:f1}s)";
    }
}
