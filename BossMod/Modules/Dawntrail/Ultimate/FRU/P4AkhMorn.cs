namespace BossMod.Dawntrail.Ultimate.FRU;

// TODO: can target change if boss is provoked mid cast?
sealed class P4AkhMorn(BossModule module) : Components.UniformStackSpread(module, 4f, default, 4)
{
    public int NumCasts;
    private readonly FRUConfig _config = Service.Config.Get<FRUConfig>();

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (!_config.UseNAUR || Stacks.Count == 0)
        {
            return;
        }

        var assignment = FRUNaur.Assignment(Module, slot);
        if (assignment == PartyRolesConfig.Assignment.Unassigned)
        {
            return;
        }

        var tank = actor.Role == Role.Tank;
        hints.Add(_config.NAURAkhMornStrategy switch
        {
            FRUConfig.NAURAkhMorn.LightParties => $"NAUR: light party stack {(FRUNaur.IsGroup1(assignment) ? "north" : "south")}",
            FRUConfig.NAURAkhMorn.TanksTogether => tank ? "NAUR: 6-2, stack with the other tank away from the party" : "NAUR: 6-2, party stack center",
            FRUConfig.NAURAkhMorn.TanksSolo => tank ? "NAUR: take your Akh Morn alone, away from the party and the other tank" : "NAUR: party stack center, stay away from both tanks",
            _ => tank ? "NAUR: 7-1, the agreed tank takes Akh Morn alone, the other stacks center with the party (swap after CT)" : "NAUR: 7-1, party stack center"
        }, false);
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var assignment = FRUNaur.Assignment(Module, pcSlot);
        if (!_config.UseNAUR || Stacks.Count == 0 || assignment == PartyRolesConfig.Assignment.Unassigned)
        {
            return;
        }

        if (_config.NAURAkhMornStrategy == FRUConfig.NAURAkhMorn.LightParties)
        {
            FRUNaur.DrawSpot(Arena, Arena.Center + new WDir(default, FRUNaur.IsGroup1(assignment) ? -6f : 6f));
        }
        else if (pc.Role != Role.Tank)
        {
            FRUNaur.DrawSpot(Arena, Arena.Center);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.AkhMornOracle or (uint)AID.AkhMornUsurper && WorldState.Actors.Find(caster.TargetID) is var target && target != null)
        {
            AddStack(target, Module.CastFinishAt(spell, 0.9d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.AkhMornAOEOracle)
        {
            ++NumCasts;
        }
    }
}
