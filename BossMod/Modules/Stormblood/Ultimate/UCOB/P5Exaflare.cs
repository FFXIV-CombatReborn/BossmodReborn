namespace BossMod.Stormblood.Ultimate.UCOB;

sealed class P5Exaflare(BossModule module) : Components.Exaflare(module, 6f)
{
    public void Reset() => NumCasts = 0;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.ExaflareFirst)
        {
            Lines.Add(new(caster.Position, 8f * spell.Rotation.ToDirection(), Module.CastFinishAt(spell), 1.5d, 6, 4));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.ExaflareFirst or (uint)AID.ExaflareRest)
        {
            ++NumCasts;
            var count = Lines.Count;
            var pos = caster.Position;
            for (var i = 0; i < count; ++i)
            {
                var line = Lines[i];
                if (line.Next.AlmostEqual(pos, 1f))
                {
                    AdvanceLine(line, pos);
                    if (line.ExplosionsLeft == 0)
                    {
                        Lines.RemoveAt(i);
                    }
                    return;
                }
            }
        }
    }
}

// make ranged stay close to bahamut during exaflares, and go to the center while he is untargetable
sealed class P5Preposition(UCOB module) : BossComponent(module)
{
    private readonly UCOB _module = module;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_module.BahamutPrime() is { } p)
        {
            hints.GoalZones.Add(p.IsTargetable ? AIHints.GoalSingleTarget(p.Position, p.HitboxRadius + 5f, 0.1f) : AIHints.GoalSingleTarget(Arena.Center, 5f));
        }
    }
}
