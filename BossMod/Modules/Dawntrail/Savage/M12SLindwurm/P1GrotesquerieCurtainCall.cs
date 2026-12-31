namespace BossMod.Dawntrail.Savage.M12SLindwurm;

sealed class CurtainCallSpread(BossModule module) : Components.UniformStackSpread(module, default, 6f)
{
    public BitMask Safe;
    public BitMask Soak;
    public int NumFinished;
    public bool Draw;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Safe[slot])
        {
            hints.Add("Spread and avoid the cone!", false);
        }
        else if (Soak[slot])
        {
            hints.Add("Spread and get hit by the cone!", false);
        }
        if (Draw)
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Draw)
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Draw)
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.BurstingGrotesquerie or (uint)SID.RottingFlesh)
        {
            (status.ID == (uint)SID.RottingFlesh ? ref Soak : ref Safe).Set(Raid.FindSlot(actor.InstanceID));
            AddSpread(actor, status.ExpireAt);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID is not (uint)SID.BurstingGrotesquerie and not (uint)SID.RottingFlesh)
        {
            return;
        }
        NumFinished += status.ID == (uint)SID.BurstingGrotesquerie ? 1 : 0;
        for (var i = Spreads.Count - 1; i >= 0; --i)
        {
            if (Spreads[i].Target == actor)
            {
                Spreads.RemoveAt(i);
            }
        }
    }
}

sealed class CurtainCallChains(BossModule module) : Components.Chains(module, (uint)TetherID.CellChain, default, 20f)
{
    private readonly M12SLindwurmConfig _config = Service.Config.Get<M12SLindwurmConfig>();
    private readonly Actor?[] _partners = new Actor?[PartyState.MaxPartySize];
    private DateTime _chainsAt;

    public bool Gathering => !TethersAssigned && _chainsAt != default && WorldState.FutureTime(4d) > _chainsAt;
    public bool Chained(int slot) => _partners[slot] != null;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (Gathering)
        {
            hints.Add("Stack middle for chains!", !actor.Position.InCircle(Arena.Center, 3f));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Gathering)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(Arena.Center, 3f), _chainsAt);
        }
        else if (slot is >= 0 and < PartyState.MaxPartySize && _partners[slot] is { } partner)
        {
            hints.AddForbiddenZone(new SDCircle(partner.Position, 21f), WorldState.FutureTime(3d));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (_config.UseWTFDIG)
        {
            return;
        }
        if (Gathering)
        {
            Arena.ZoneCircleOutline(Arena.Center, 2f, Colors.Safe);
        }
        else if (pcSlot is >= 0 and < PartyState.MaxPartySize && _partners[pcSlot] is { } partner)
        {
            var offset = pc.Position - partner.Position;
            var direction = offset.LengthSq() > 1f ? offset.Normalized() : new(pc.Class.IsSupport() ? -1f : 1f, 0f);
            Arena.ZoneCircleOutline(Arena.ClampToBounds(partner.Position + 20f * direction), 1f, Colors.Safe);
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID is (uint)SID.BondsOfFleshAlpha or (uint)SID.BondsOfFleshBeta)
        {
            _chainsAt = status.ExpireAt;
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        base.OnTethered(source, tether);
        if (tether.ID == TID && WorldState.Actors.Find(tether.Target) is { } target)
        {
            SetPartner(source, target);
            SetPartner(target, source);
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        base.OnUntethered(source, tether);
        if (tether.ID == TID)
        {
            SetPartner(source, null);
            if (WorldState.Actors.Find(tether.Target) is { } target)
            {
                SetPartner(target, null);
            }
        }
    }

    private void SetPartner(Actor actor, Actor? partner)
    {
        if (Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            _partners[slot] = partner;
        }
    }
}
