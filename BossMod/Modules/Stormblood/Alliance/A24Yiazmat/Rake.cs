namespace BossMod.Stormblood.Alliance.A24Yiazmat;

sealed class RakeLine(BossModule module) : Components.Exaflare(module, new AOEShapeCircle(10f))
{
    private int _totalCastsLeft;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.RakeAOE)
        {
            _totalCastsLeft = 10;
            AddLineFrom(spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (Lines.Count == 0)
        {
            return;
        }

        switch (spell.Action.ID)
        {
            case (uint)AID.RakeAOE:
                AdvanceLine(Lines[0], Lines[0].Next);
                CleanupLines();
                break;
            case (uint)AID.RakeLoc2:
                var line = Lines[0];
                AdvanceLine(line, spell.TargetXZ);
                line.Rotation = Module.PrimaryActor.Rotation;
                line.Advance = Module.PrimaryActor.Rotation.ToDirection() * 7.5f;
                line.Next = spell.TargetXZ + line.Advance;
                CleanupLines();
                break;
        }
    }

    private void CleanupLines()
    {
        for (var i = Lines.Count - 1; i >= 0; --i)
        {
            var l = Lines[i];
            if (l.ExplosionsLeft == 0 || !l.Next.InCircle(Arena.Center, Arena.Bounds.Radius))
            {
                Lines.RemoveAt(i);
            }
        }
    }

    private void AddLineFrom(WPos start, Angle rotation, DateTime nextCast)
    {
        var dir = rotation.ToDirection();
        var maxCastsInBounds = (int)MathF.Floor(Intersect.RayCircle(start - Arena.Center, dir, Arena.Bounds.Radius) / 7.5f) + 1;
        var numExpected = Math.Min(Math.Min(maxCastsInBounds, 4), _totalCastsLeft);
        _totalCastsLeft -= numExpected;
        Lines.Add(new(start, dir * 7.5f, nextCast, 1.1d, numExpected, 3, rotation));
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        var diff = iconID switch
        {
            (uint)IconID.TurnLeft => 120f.Degrees(),
            (uint)IconID.TurnRight => -120f.Degrees(),
            _ => default
        };
        if (diff == default || Lines.Count == 0)
        {
            return;
        }

        var last = Lines[^1];
        var steps = Math.Max(0, last.ExplosionsLeft - 1);
        var pos = last.Next + last.Advance * steps;
        var deadline = last.NextExplosion.AddSeconds(last.TimeToMove * steps);
        var bossDestination = pos - last.Rotation.ToDirection() * 10f;
        var nextTurn = last.Rotation + diff;
        AddLineFrom(bossDestination + nextTurn.ToDirection() * 17.5f, nextTurn, deadline.AddSeconds(2.2d));
    }
}
