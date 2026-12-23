namespace BossMod.Endwalker.Ultimate.DSW2;

sealed class P4IntermissionBrightwing(BossModule module) : Components.GenericBaitAway(module, damageType: AIHints.PredictedDamageType.Raidwide)
{
    private static readonly AOEShapeCone _shape = new(18f, 15f.Degrees()); // TODO: verify angle
    private readonly DSW2 bossmod = (DSW2)module;
    private DateTime _activation = module.WorldState.FutureTime(15.4d);

    public override void Update()
    {
        CurrentBaits.Clear();
        if (NumCasts < 8)
        {
            var charibert = bossmod.SerCharibert();
            if (charibert != null)
            {
                List<Actor> sorted = [];
                Raid.WithoutSlot(false, true, true).SortedByRange(charibert.Position, sorted);
                for (var i = 0; i < sorted.Count && i < 2; ++i)
                {
                    CurrentBaits.Add(new(charibert, sorted[i], _shape, _activation));
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Brightwing)
        {
            if ((++NumCasts & 1) == 0)
            {
                _activation = WorldState.FutureTime(5d);
            }
            foreach (var t in spell.Targets)
            {
                ForbiddenPlayers.Set(Raid.FindSlot(t.ID));
            }
        }
    }
}

sealed class P4IntermissionSkyblindBait(BossModule module) : BossComponent(module)
{
    private BitMask _baiters;

    private const float _radius = 3f;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_baiters[slot])
        {
            foreach (var (s, p) in Raid.WithSlot(false, true, true))
            {
                if (!_baiters[s] && p.Position.InCircle(actor.Position, _radius))
                {
                    hints.Add("GTFO from raid!");
                    break;
                }
            }
        }
    }

    public override PlayerPriority CalcPriority(int pcSlot, Actor pc, int playerSlot, Actor player, ref uint customColor)
    {
        return _baiters[playerSlot] ? PlayerPriority.Danger : PlayerPriority.Normal;
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var (s_, player) in Raid.WithSlot(false, true, true))
        {
            if (_baiters[s_])
            {
                Arena.ZoneCircleOutline(player.Position, _radius, Colors.Danger);
            }
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Skyblind)
        {
            _baiters.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Skyblind)
        {
            _baiters.Clear(Raid.FindSlot(actor.InstanceID));
        }
    }
}

sealed class P4IntermissionSkyblind(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Skyblind, 3f);

sealed class P4Haurchefant(BossModule module) : BossComponent(module)
{
    public bool Appear;

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (id == 0x11D3 && actor.OID == (uint)OID.Haurchefant)
        {
            Appear = true;
        }
    }
}
