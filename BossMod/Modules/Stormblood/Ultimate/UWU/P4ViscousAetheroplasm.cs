namespace BossMod.Stormblood.Ultimate.UWU;

// aetheroplasm is applied to ultima's current target (2y cleave); MT should take it at a known spot
sealed class P4ViscousAetheroplasmApply(BossModule module) : Components.StrictUniformStackSpread(module, default, 2f)
{
    private bool _applied;
    public DateTime NextExpected;
    public int NumCasts;
    public int Iteration;

    public override (WPos, float)? GetSpreadDestination(int order, Actor target) => Iteration switch
    {
        1 => (new(100f, 93.3f), 0f), // on ultima spawn, take it on A marker
        2 => (new(104f, 88f), 0f), // post-predation, assume we're using PF convention to dodge landslides north near 2 marker
        _ => default
    };

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ViscousAetheroplasmApply)
        {
            ++NumCasts;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ViscousAetheroplasm)
        {
            _applied = true;
            Spreads.Clear();
        }
    }

    public override void Update()
    {
        if (_applied)
        {
            return;
        }

        Spreads.Clear();
        if (((UWU)Module).Ultima() is { } ultima && WorldState.Actors.Find(ultima.TargetID) is { } target)
        {
            AddSpread(target, NextExpected);
        }
    }
}

// aetheroplasm resolves as a stack; if the homing laser target has it, they invuln and take it solo, otherwise everyone except the laser target stacks
sealed class P4ViscousAetheroplasmResolve(BossModule module) : Components.StrictUniformStackSpread(module, 4f, 4f, 7)
{
    private bool _laserSelected;
    private BitMask _aetheroplasms;

    // aetheroplasm 1: stack on south edge of ultima, why not
    public override (WPos, float)? GetStackDestination(int order, Actor target) => (new(100f, 98f), 1f);

    // aetheroplasm 2: invulning tank parks east
    public override (WPos, float)? GetSpreadDestination(int order, Actor target) => (new(105f, 95f), 0f);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.HomingLasers)
        {
            _laserSelected = true;
            if (WorldState.Actors.Find(spell.TargetID) is { } player)
            {
                SetLaserTarget(Raid.FindSlot(player.InstanceID), player);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ViscousAetheroplasmResolve:
                _aetheroplasms.Reset();
                Stacks.Clear();
                Spreads.Clear();
                break;
            case (uint)AID.HomingLasers:
                var slot = Raid.FindSlot(spell.MainTargetID);
                if (slot >= 0)
                {
                    var stacks = CollectionsMarshal.AsSpan(Stacks);
                    for (var i = 0; i < stacks.Length; ++i)
                    {
                        stacks[i].ForbiddenPlayers.Clear(slot);
                    }
                }
                break;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ViscousAetheroplasm)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                _aetheroplasms.Set(slot);
            }
        }
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        // second aetheroplasm: only start hinting once feathers are baited
        if (actor.OID is (uint)OID.Garuda or (uint)OID.GarudaSister && id == 0x1E3A)
        {
            EnableHints = true;
        }
    }

    public override void Update()
    {
        if (_laserSelected || ((UWU)Module).Ultima() is not { } boss)
        {
            return;
        }

        // homing laser goes to the tank not currently targeted by ultima
        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (slot, p) = party[i];
            if (p.Role == Role.Tank && boss.TargetID != p.InstanceID)
            {
                SetLaserTarget(slot, p);
                return;
            }
        }
    }

    private void SetLaserTarget(int slot, Actor player)
    {
        Stacks.Clear();
        Spreads.Clear();
        if (slot < 0)
        {
            return;
        }

        var party = Raid.WithSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            var (s, target) = party[i];
            if (!_aetheroplasms[s])
            {
                continue;
            }
            var expire = target.FindStatus((uint)SID.ViscousAetheroplasm)?.ExpireAt ?? default;
            if (s == slot)
            {
                AddSpread(player, expire);
            }
            else
            {
                AddStack(target, expire, BitMask.Build(slot));
            }
        }
    }
}

sealed class P5ViscousAetheroplasmTriple(BossModule module) : Components.UniformStackSpread(module, 4f, default, 8, 8)
{
    public int NumCasts;
    private readonly List<(Actor target, DateTime resolve)> _aetheroplasms = [];

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.ViscousAetheroplasm)
        {
            _aetheroplasms.Add((actor, status.ExpireAt));
            _aetheroplasms.Sort(static (a, b) => a.resolve.CompareTo(b.resolve));
            UpdateStackTargets();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ViscousAetheroplasmResolve)
        {
            ++NumCasts;
            var count = _aetheroplasms.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_aetheroplasms[i].target.InstanceID == spell.MainTargetID)
                {
                    _aetheroplasms.RemoveAt(i);
                    break;
                }
            }
            UpdateStackTargets();
        }
    }

    private void UpdateStackTargets()
    {
        Stacks.Clear();
        if (_aetheroplasms.Count != 0)
        {
            AddStack(_aetheroplasms[0].target, _aetheroplasms[0].resolve);
        }
    }
}
