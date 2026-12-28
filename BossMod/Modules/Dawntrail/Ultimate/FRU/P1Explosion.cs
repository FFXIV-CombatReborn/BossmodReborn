namespace BossMod.Dawntrail.Ultimate.FRU;

sealed class P1ExplosionBurntStrikeFire(BossModule module) : BurntStrike(module, (uint)AID.ExplosionBurntStrikeFire);
sealed class P1ExplosionBurntStrikeLightning(BossModule module) : BurntStrike(module, (uint)AID.ExplosionBurntStrikeLightning);
sealed class P1ExplosionBurnout(BossModule module) : BurntOut(module, (uint)AID.ExplosionBurnout);

// TODO: non-fixed conga?
sealed class P1Explosion(BossModule module) : Components.GenericTowers(module)
{
    public WDir TowerDir;
    public DateTime Activation;
    private readonly FRUConfig _config = Service.Config.Get<FRUConfig>();
    private bool _isWideLine;
    private bool _lineDone;
    private bool _isKnockback;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        FRUPredictedDamage.AddTowers(hints, Module, this);
        var role = _config.ExplosionsAssignment[assignment];
        if (role < 0 || TowerDir == default)
        {
            return;
        }

        if (role < 2)
        {
            // tanks: stay opposite towers on N/S side (unless cheesing tankbusters)
            // tweak for WAR: if PR is up, assume player will want to maintain full uptime on wide line by using it right before resolve - we want to stay far to increase travel time
            // if doing tankbuster cheese, after line resolves, stay on maxmelee far from towers to give more space for melees
            var horizOffset = !_lineDone
                ? (_isWideLine && actor.Class == Class.WAR && actor.FindStatus((uint)WAR.SID.PrimalRend) != null ? 17 : default)
                : (_config.P1ExplosionsTankbusterCheese ? 7 : default);
            hints.AddForbiddenZone(new SDHalfPlane(Arena.Center - horizOffset * TowerDir, -TowerDir), Activation);

            if (!_config.P1ExplosionsTankbusterCheese)
            {
                var vertDir = new WDir(default, role == default ? -1 : +1);
                hints.AddForbiddenZone(new SDHalfPlane(Arena.Center + 5f * vertDir, vertDir), Activation);
            }
        }
        else
        {
            // others: soak assigned tower, or at least stay in lane with it (if knockback is imminent, or always for ranged)
            var index = Towers.FindIndex(t => !t.ForbiddenSoakers[slot]);
            if (index >= 0)
            {
                var needSoak = _lineDone || _isWideLine && actor.Role is Role.Healer or Role.Ranged;
                ref var t = ref Towers.Ref(index);
                if (needSoak)
                {
                    hints.AddForbiddenZone(t.Shape.InvertedDistance(t.Position, default), t.Activation);
                }
                else
                {
                    hints.AddForbiddenZone(new SDInvertedRect(new WPos(Arena.Center.X, t.Position.Z), TowerDir, 20f, default, 4f), t.Activation);
                }
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (!_config.UseNAUR || TowerDir == default)
        {
            return;
        }

        var role = _config.ExplosionsAssignment[FRUNaur.Assignment(Module, pcSlot)];
        if (role is 0 or 1)
        {
            FRUNaur.DrawSpot(Arena, _config.P1ExplosionsTankbusterCheese ? Arena.Center - 7f * TowerDir : Arena.Center - 8f * TowerDir + new WDir(default, role == 0 ? -8f : 8f));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_isKnockback && !_lineDone)
        {
            AddKnockbackLaneHint(slot, actor, hints);
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }

        if (!_config.UseNAUR || TowerDir == default || Towers.Count != 3)
        {
            return;
        }

        var role = _config.ExplosionsAssignment[FRUNaur.Assignment(Module, slot)];
        if (role is 0 or 1)
        {
            hints.Add($"NAUR: tank {(role == 0 ? "N" : "S")}, away from towers", false);
            return;
        }
        var index = Towers.FindIndex(t => !t.ForbiddenSoakers[slot]);
        if (index >= 0)
        {
            hints.Add($"NAUR: {(role is >= 2 and <= 4 ? "fixed" : "fill")} {(index == 0 ? "N" : index == 1 ? "middle" : "S")} tower{(_isWideLine ? "" : ", get knocked into it")}", false);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Explosion11:
            case (uint)AID.Explosion12:
                AddTower(caster, 1, spell);
                break;
            case (uint)AID.Explosion21:
            case (uint)AID.Explosion22:
                AddTower(caster, 2, spell);
                break;
            case (uint)AID.Explosion31:
            case (uint)AID.Explosion32:
                AddTower(caster, 3, spell);
                break;
            case (uint)AID.Explosion41:
            case (uint)AID.Explosion42:
                AddTower(caster, 4, spell);
                break;
            case (uint)AID.ExplosionBurnout:
                _isWideLine = true;
                break;
            case (uint)AID.ExplosionBlastburn:
                _isKnockback = true;
                break;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Explosion11:
            case (uint)AID.Explosion12:
            case (uint)AID.Explosion21:
            case (uint)AID.Explosion22:
            case (uint)AID.Explosion31:
            case (uint)AID.Explosion32:
            case (uint)AID.Explosion41:
            case (uint)AID.Explosion42:
                ++NumCasts;
                var id = caster.InstanceID;
                var count = Towers.Count;
                var towers = CollectionsMarshal.AsSpan(Towers);
                for (var i = 0; i < count; ++i)
                {
                    if (towers[i].ActorID == id)
                    {
                        Towers.RemoveAt(i);
                        return;
                    }
                }
                break;
            case (uint)AID.ExplosionBurnout:
            case (uint)AID.ExplosionBlastburn:
                _lineDone = true;
                break;
        }
    }

    private void AddKnockbackLaneHint(int slot, Actor actor, TextHints hints)
    {
        var hasTower = false;
        var count = Towers.Count;
        for (var i = 0; i < count; ++i)
        {
            ref var t = ref Towers.Ref(i);
            if (t.ForbiddenSoakers[slot])
            {
                continue;
            }

            if (Math.Abs(actor.PosRot.Z - t.Position.Z) <= 4f)
            {
                hints.Add("Get knocked into your tower", false);
                return;
            }
            hasTower = true;
        }

        if (hasTower)
        {
            hints.Add("Line up with your tower!");
        }
    }

    private void AddTower(Actor caster, int numSoakers, ActorCastInfo spell)
    {
        Activation = Module.CastFinishAt(spell);
        Towers.Add(new(spell.LocXZ, 4f, numSoakers, numSoakers, default, Activation, caster.InstanceID));
        if (Towers.Count != 3)
        {
            return;
        }

        // init assignments
        var totalSoakers = 0;
        var towerOffsetX = 0f;
        var countT = Towers.Count;
        for (var i = 0; i < countT; ++i)
        {
            var t = Towers[i];
            totalSoakers += t.MinSoakers;
            towerOffsetX += t.Position.X - Arena.Center.X;
        }
        if (totalSoakers != 6)
        {
            ReportError($"Unexpected tower state");
            return;
        }
        Towers.Sort(static (a, b) => a.Position.Z.CompareTo(b.Position.Z));
        var towerDirX = towerOffsetX > 0 ? 1 : -1;
        TowerDir = new(towerDirX, TowerDir.Z);

        Span<int> slotByGroup = [-1, -1, -1, -1, -1, -1, -1, -1];
        foreach (var (slot, group) in _config.ExplosionsAssignment.Resolve(Raid))
        {
            slotByGroup[group] = slot;
        }

        if (slotByGroup.Contains(-1))
        {
            return;
        }

        var nextFlex = 5;
        for (var i = 0; i < 3; ++i)
        {
            ref var tower = ref Towers.Ref(i);
            tower.ForbiddenSoakers.Raw = 0xFF;
            tower.ForbiddenSoakers.Clear(slotByGroup[i + 2]); // fixed assignment
            if (tower.MinSoakers == 1)
            {
                continue; // this tower doesn't need anyone else
            }

            if (_config.ExplosionsPriorityFill)
            {
                // priority fill strategy - grab assigned flex soaker
                tower.ForbiddenSoakers.Clear(slotByGroup[i + 5]);
                // if the tower requires >2 soakers, also assign each flex soaker that has natural 1-man tower (this works, because only patterns are 2-2-2, 1-2-3 and 1-1-4)
                if (tower.MinSoakers > 2)
                {
                    for (var j = 0; j < 3; ++j)
                    {
                        if (Towers[j].MinSoakers == 1)
                        {
                            tower.ForbiddenSoakers.Clear(slotByGroup[j + 5]);
                        }
                    }
                }
            }
            else
            {
                // conga fill strategy - grab next N flex soakers in priority order
                for (var j = 1; j < tower.MinSoakers; ++j)
                {
                    tower.ForbiddenSoakers.Clear(slotByGroup[nextFlex++]);
                }
            }
        }
    }
}
