namespace BossMod.Heavensward.Extreme.Ex3Thordan;

sealed class SwordShieldOfTheHeavens(BossModule module) : BossComponent(module)
{
    public enum Buff { None, Shield, Sword }

    private readonly List<(Actor actor, Buff buff)> _adds = [];

    public bool Active
    {
        get
        {
            for (var i = 0; i < _adds.Count; ++i)
            {
                if (AddActive(_adds[i].actor))
                {
                    return true;
                }
            }
            return false;
        }
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID is (uint)OID.SerAdelphel or (uint)OID.SerJanlenoux)
        {
            _adds.Add((actor, Buff.None));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var mitigate = false;
        var swap = false;
        for (var i = 0; i < _adds.Count; ++i)
        {
            var (add, buff) = _adds[i];
            if (buff == Buff.Sword && add.CastInfo is ActorCastInfo cast && cast.TargetID == actor.InstanceID && cast.Action.ID == (uint)AID.HolyBladedance)
            {
                mitigate = true;
            }
            else if (buff == Buff.Shield && add.TargetID != actor.InstanceID && add.InstanceID == actor.TargetID)
            {
                swap = true;
            }
        }
        if (mitigate)
        {
            hints.Add("Mitigate NOW!");
        }
        if (swap)
        {
            hints.Add("Swap target!");
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        // was counting *inactive* adds, so the hint only appeared once both were gone; it should show while both are up and close together
        Actor? first = null, second = null;
        Actor? focus = null;
        for (var i = 0; i < _adds.Count; ++i)
        {
            var (add, buff) = _adds[i];
            if (buff == Buff.Sword && focus == null)
            {
                focus = add;
            }

            if (!AddActive(add))
            {
                continue;
            }

            if (first == null)
            {
                first = add;
            }
            else
            {
                second ??= add;
            }
        }
        if (first != null && second != null && first.Position.InCircle(second.Position, 10f)) // TODO: verify range
        {
            hints.Add("Separate adds!");
        }
        if (focus != null)
        {
            hints.Add($"Focus on {focus.Name}!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        for (var i = 0; i < _adds.Count; ++i)
        {
            Arena.Actor(_adds[i].actor);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var buff = ClassifyStatus(status.ID);
        if (buff != Buff.None)
        {
            var index = _adds.FindIndex(a => a.actor == actor);
            if (index >= 0)
            {
                _adds[index] = (actor, buff);
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        var buff = ClassifyStatus(status.ID);
        if (buff != Buff.None)
        {
            var index = _adds.FindIndex(a => a.actor == actor);
            if (index >= 0 && _adds[index].buff == buff)
            {
                _adds[index] = (actor, Buff.None);
            }
        }
    }

    private static Buff ClassifyStatus(uint sid) => sid switch
    {
        (uint)SID.ShieldOfTheHeavens => Buff.Shield,
        (uint)SID.SwordOfTheHeavens => Buff.Sword,
        _ => Buff.None
    };

    private bool AddActive(Actor add) => !add.IsDestroyed && add.IsTargetable;
}

sealed class HoliestOfHoly(BossModule module) : Components.RaidwideCast(module, (uint)AID.HoliestOfHoly);

sealed class SkywardLeap(BossModule module) : Components.GenericBaitAway(module, (uint)AID.SkywardLeap, centerAtTarget: true)
{
    private static readonly AOEShapeCircle _shape = new(20f); // not sure about the spread radius, 15 seems to be enough but damage goes up to 20

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.SkywardLeap)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, actor, _shape));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            if (CurrentBaits.Count > 0)
            {
                CurrentBaits.RemoveAt(0);
            }
        }
    }
}
