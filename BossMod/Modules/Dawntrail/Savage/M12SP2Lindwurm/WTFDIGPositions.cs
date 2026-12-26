namespace BossMod.Dawntrail.Savage.M12S2Lindwurm;

using static PartyRolesConfig;

sealed partial class WTFDIGPositions(BossModule module) : WTFDIGSpots(module)
{
    private readonly M12S2LindwurmConfig _config = Service.Config.Get<M12S2LindwurmConfig>();
    private ManaSphere.Sphere? _northOrb;
    private ManaSphere.Sphere? _southOrb;

    private static readonly string[] _clockNames = ["north", "northeast", "east", "southeast", "south", "southwest", "west", "northwest"];
    private static readonly string[] _roleNames = ["boss tether", "no tether", "cleave tether", "cleave tether", "stack tether", "stack tether", "defamation tether", "defamation tether"];

    private static readonly WDir[] _cloneZoneStart = [new(0f, -10.8f), new(0f, 19f), new(2.8f, -19f), new(-2.8f, -19f), new(7.5f, -17.9f), new(-7.5f, -17.9f), new(18.6f, 5.4f), new(-18.6f, 5.4f)];
    private static readonly WDir[] _wallStart = [new(0f, -10.9f), new(0f, 18.8f), new(6.4f, -17.9f), new(-6.4f, -17.9f), new(2.3f, -18.8f), new(-2.3f, -18.8f), new(19f, 0f), new(-19f, 0f)];
    private static readonly WDir[] _cloneZoneFar = [new(10.9f, -10.8f), new(-10.9f, -10.8f), default, default, default, default, new(13.7f, -10.8f), new(-13.7f, -10.8f)];
    private static readonly WDir[] _cloneZoneNear = [new(7.2f, -9.4f), new(-7.2f, -9.4f), default, default, default, default, new(4.3f, -9.4f), new(-4.3f, -9.4f)];
    private static readonly WDir[] _dnFar = [new(-8.6f, -7.5f), new(8.6f, -7.5f), default, default, default, default, new(10.5f, -5.5f), new(-10.5f, -5.5f)];
    private static readonly WDir[] _dnNear = [new(-7.2f, -7.4f), new(7.2f, -7.4f), default, default, default, default, new(4.8f, -8.8f), new(-4.8f, -8.8f)];

    protected override bool Enabled => _config.UseWTFDIG;

    private bool Banana => _config.Rep2Strategy == Replication2Strategy.BananaCodex;

    private WDir Relative(WDir offset) => Banana ? new(offset.Z, -offset.X) : offset;

    private static bool IsProtean(Replication2Role role) => role.IsCone || role.IsStack;

    private static bool IsEast(Replication2Role role) => role is Replication2Role.Boss or Replication2Role.Cone1 or Replication2Role.Stack1 or Replication2Role.Defam1;

    private static bool IsClose(Assignment assignment) => IsTank(assignment) || IsMelee(assignment);

    public override void Update()
    {
        UpdateIdyllic();

        if (Module.FindComponent<ManaSphere>() is not { } mana)
        {
            _northOrb = _southOrb = null;
            return;
        }
        if (_northOrb != null || mana.Spheres.Count != 8)
        {
            return;
        }
        for (var i = 0; i < 8; ++i)
        {
            var sphere = mana.Spheres[i];
            if (!mana.ShouldDelay(sphere))
            {
                continue;
            }
            if (_northOrb == null || sphere.Origin.Z < _northOrb.Origin.Z)
            {
                _northOrb = sphere;
            }
            if (_southOrb == null || sphere.Origin.Z > _southOrb.Origin.Z)
            {
                _southOrb = sphere;
            }
        }
    }

    protected override string Resolve(int slot, Actor actor, Assignment assignment)
    {
        if (Module.FindComponent<Replication1Guidance>() is { } replication1)
        {
            return ResolveReplication1(slot, actor, assignment, replication1);
        }
        if (Module.FindComponent<IdyllicDreamArena>() is { } arena)
        {
            return ResolveIdyllic(slot, actor, assignment, arena);
        }
        if (Module.FindComponent<ManaSphere>() is { } mana)
        {
            return ResolveSuperchain(slot, assignment, mana);
        }
        if (Module.FindComponent<Replication2Staging>() is { } staging)
        {
            return ResolveReplication2(slot, actor, assignment, staging);
        }
        return "";
    }

    private string ResolveReplication1(int slot, Actor actor, Assignment assignment, Replication1Guidance guidance)
    {
        if (guidance.Position(slot, actor, assignment) is { } position)
        {
            AddSpot(NearestSafe(position, slot, actor, 0.5f, Module.FindComponent<WingedScourge>(), Module.FindComponent<WingedScourgeSecond>()));
        }
        if (!guidance.BaitsAssigned)
        {
            return "stand with your partner, bait the closest clone";
        }
        var clone = IsClose(assignment) ? "inner" : "outer";
        return guidance.TakesFire(actor) ? $"share the {clone} fire clone" : $"take a solo hit from the {clone} dark clone";
    }

    private string ResolveReplication2(int slot, Actor actor, Assignment assignment, Replication2Staging staging)
    {
        if (staging.PlayersBySlot[slot] is not { } clone)
        {
            return "";
        }
        if (!staging.WurmsAssigned)
        {
            return ResolveTether(staging, clone.WantedRole ?? Replication2Role.None, clone.Clock);
        }

        var role = staging.WurmsBySlot[slot]?.AssignedRole ?? Replication2Role.None;
        var start = Relative((_config.Rep2Strategy == Replication2Strategy.CloneZone ? _cloneZoneStart : _wallStart)[(int)role]);
        if (Module.FindComponent<Replication2ManaBurst>() != null)
        {
            AddSpot(start);
            return role switch
            {
                Replication2Role.Boss => "bait the boss jump",
                Replication2Role.None or Replication2Role.Defam1 or Replication2Role.Defam2 => "defamation, go out",
                _ => "bait a protean"
            };
        }
        if (Module.FindComponent<Replication2HeavySlam>() != null || Module.FindComponent<Replication2HemorrhagicProjection>() != null)
        {
            var side = IsEast(role) ? 1f : -1f;
            var cone = role.IsCone;
            AddSpot(Relative(_config.Rep2Strategy switch
            {
                Replication2Strategy.CloneZone => cone ? new(4.6f * side, -8.4f) : new(6.1f * side, -7f),
                Replication2Strategy.BananaCodex => cone ? new(3f * side, -7.7f) : new(5f * side, -5f),
                _ => cone ? new(5.9f * side, -16.4f) : new(6.3f * side, -13.6f)
            }));
            var group = $"light party stack {Direction(Relative(new(side, 0f)))}";
            return !cone ? group : Banana ? $"{group}, inside the boss ring, look at the boss" : $"{group}, stay north, look out of the arena";
        }
        if (Module.FindComponent<Replication2ReenactmentAOEs>() is not { } replay)
        {
            AddSpot(NearestSafe(Arena.Center + Relative(new(0f, -15f)), slot, actor, 1f, Module.FindComponent<SnakingKick>()));
            return "dodge behind the boss";
        }
        return ResolveReenactment(slot, actor, assignment, role, start, replay);
    }

    private string ResolveTether(Replication2Staging staging, Replication2Role wanted, Clockspot clock)
    {
        if (staging.WurmsOrganized && wanted != Replication2Role.None)
        {
            var count = staging.WurmClones.Count;
            for (var i = 0; i < count; ++i)
            {
                var wurm = staging.WurmClones[i];
                if (wurm.AssignedRole == wanted)
                {
                    var offset = wurm.Actor.Position - Arena.Center;
                    AddSpot(offset.LengthSq() > 4f ? wurm.Actor.Position - 1.5f * offset.Normalized() : wurm.Actor.Position);
                }
            }
        }
        return $"{_clockNames[(int)clock]} clone: {_roleNames[(int)wanted]}";
    }

    private string ResolveReenactment(int slot, Actor actor, Assignment assignment, Replication2Role role, WDir start, Replication2ReenactmentAOEs replay)
    {
        var resolved = replay.NumCasts + (Module.FindComponent<Replication2ReenactmentTowers>()?.NumCasts ?? 0);
        if (resolved < 2)
        {
            var far = Module.FindComponent<Replication2TimelessSpite>()?.Far;
            if (Banana)
            {
                var boss = Module.PrimaryActor.Position;
                AddSpot(boss + Relative(role switch
                {
                    Replication2Role.Cone1 => new(7.3f, 0f),
                    Replication2Role.Cone2 => new(-7.3f, 0f),
                    Replication2Role.Stack1 => new(3.3f, 1.8f),
                    Replication2Role.Stack2 => new(-3.3f, 1.8f),
                    _ => new WDir(0f, -5.2f)
                }));
                return role.IsCone ? "bait far, max melee" : role.IsStack ? "bait near, inner boss ring" : "stand exactly on the boss ring";
            }
            if (IsProtean(role))
            {
                AddSpot(start);
                return "bait a protean";
            }
            var cloneZone = _config.Rep2Strategy == Replication2Strategy.CloneZone;
            var partner = role is Replication2Role.Boss or Replication2Role.None;
            if (far == null)
            {
                var east = cloneZone ? IsEast(role) : role is Replication2Role.None or Replication2Role.Defam1;
                AddSpot(new WDir(east ? 8f : -8f, cloneZone ? -9.8f : -8f));
                return "pair up for netherwrath";
            }
            AddSpot((far.Value ? cloneZone ? _cloneZoneFar : _dnFar : cloneZone ? _cloneZoneNear : _dnNear)[(int)role]);
            return partner ? "share the pair stack" : $"bait the pair stack, {(far.Value ? "far" : "near")}";
        }
        if (resolved >= 8)
        {
            return "";
        }

        if (Banana)
        {
            if (IsProtean(role))
            {
                AddSpot(Relative(role switch
                {
                    Replication2Role.Cone1 => new(6.8f, -17.4f),
                    Replication2Role.Stack1 => new(3.3f, -18.5f),
                    Replication2Role.Stack2 => new(-3.3f, -18.5f),
                    _ => new(-6.8f, -17.4f)
                }));
                return "bait proteans along the wall";
            }
            var second = resolved >= 4;
            AddSpot(Relative(new(second ? 10f : -10f, -9.6f)));
            return second ? "soak the northwest clone stack" : "soak the southwest clone stack";
        }

        var close = IsClose(assignment);
        if (resolved is 4 or 5)
        {
            AddSpot(new WDir(close ? 13.6f : -13.6f, 0f));
            return $"clone stack {(close ? "east" : "west")}";
        }
        var dodge = _config.Rep2Strategy != Replication2Strategy.CloneZone ? new WDir(close ? 3f : -3f, -15f)
            : resolved < 4 ? close ? new(12.6f, -9.1f) : new(-13.5f, -12f) : close ? new(10.4f, -11.8f) : new WDir(-13.8f, 0f);
        AddSpot(NearestSafe(Arena.Center + dodge, slot, actor, 0.7f, replay));
        return resolved < 4 ? "dodge the first defamation and cleave" : "dodge the second defamation and cleave";
    }

    private string ResolveSuperchain(int slot, Assignment assignment, ManaSphere mana)
    {
        var beta = mana.IsBeta(slot);
        if (Module.FindComponent<Netherworld>()?.Far is { } far)
        {
            var boss = Module.PrimaryActor.Position;
            var offset = boss - Arena.Center;
            var direction = offset.LengthSq() > 1f ? offset.Normalized() : new(1f, 0f);
            var outer = boss + (offset.Length() < 9.5f ? 8.7f : -8.7f) * direction;
            AddSpot(beta == far ? outer : boss + 1.5f * direction.OrthoL());
            return beta ? $"beta: take the {(far ? "far" : "near")} stack" : "alpha: stay out of the stack";
        }

        if (!mana.HaveDebuff || mana.Spheres.Count == 0 && mana.BlackHoles[0].WaveCounts[0] == 0 && mana.BlackHoles[1].WaveCounts[0] == 0)
        {
            return "";
        }
        if (beta && !mana.SwapDone && (IsTank(assignment) ? _northOrb : _southOrb) is { Order: 0 } orb && mana.Spheres.Contains(orb))
        {
            AddSpot(orb.Actor.Position);
            return IsTank(assignment) ? "beta: pop the north orb alone" : "beta: pop the south orb together";
        }
        if (!beta && !mana.SwapDone)
        {
            AddSpot(default(WDir));
            return "alpha: stay middle";
        }

        var wave = Module.FindComponent<BloodWakeningReplay>()?.ActiveWave == 1 ? 1 : 0;
        for (var side = 0; side < 2; ++side)
        {
            if (mana.WaveHas(side, wave, ManaSphere.Shape.GreenDonut) && mana.WaveHas(side, wave, ManaSphere.Shape.OrangeBowtie))
            {
                AddSpot(mana.BlackHoles[side].Position + new WDir(0f, -3.2f));
                return $"{(side == 0 ? "west" : "east")} black hole, stand north of it";
            }
        }
        return "";
    }
}
