namespace BossMod.Stormblood.Ultimate.UWU;

// tells tank AI where to park the current boss; also stops everyone from killing a primal while it is still on its 'woken' 1hp break (beyond limits puddle)
sealed class BossPositioning : BossComponent
{
    public Actor? Boss;
    public WPos? DesiredPosition;
    public Angle? DesiredRotation = 180f.Degrees();

    public BossPositioning(BossModule module) : base(module)
    {
        Boss = module.PrimaryActor;
        DesiredPosition = module.Arena.Center;
        KeepOnPhaseChange = true;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (hints.FindEnemy(Boss) is { } target)
        {
            target.DesiredPosition = DesiredPosition;
            target.DesiredRotation = DesiredRotation;

            if (target.Actor.PendingHPRatio < 0.02f && target.Actor.FindStatus((uint)SID.Woken) == null)
            {
                target.Priority = AIHints.Enemy.PriorityForbidden;
            }
        }
    }

    public void Clear()
    {
        DesiredPosition = null;
        DesiredRotation = null;
    }

    // after the first searing wind set, ifrit is dragged to the closest intercardinal
    public void P2MoveToIntercard()
    {
        if (DesiredPosition is not { } pos || Boss == null)
        {
            ReportError("Trying to set new Ifrit goal position, but component state is wrong, doing nothing");
            return;
        }

        Angle destAngle;
        if (Module.FindComponent<P2Nails>()?.LastNailPosition is { } nail)
        {
            var snapped = MathF.Round((nail - Arena.Center).ToAngle().Deg / 45f) * 45f;
            destAngle = (Math.Abs(snapped % 90f) < 1f ? snapped - 45f : snapped).Degrees();
        }
        else
        {
            destAngle = (MathF.Ceiling((pos - Arena.Center).ToAngle().Deg / 90f) * 90f - 45f).Degrees();
        }
        DesiredPosition = Arena.Center + destAngle.ToDirection() * 11f;
        DesiredRotation = destAngle;
    }
}

// default party positioning: hang around the current boss, or move to an explicit spot set by the state machine
sealed class PartyPositioning : BossComponent
{
    public Actor? Boss;
    public float Priority = 0.1f;

    public PartyPositioning(BossModule module) : base(module)
    {
        Boss = module.PrimaryActor;
        KeepOnPhaseChange = true;
    }

    public (WPos, float)? DesiredPosition
    {
        get;
        set
        {
            field = value;
            Priority = 0.1f;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (DesiredPosition is var (pos, radius))
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(pos, radius, Priority));
            return;
        }

        if (Boss is { } boss)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(boss.Position, boss.HitboxRadius + actor.HitboxRadius + 3f, 0.1f));
        }
    }
}
