namespace BossMod.RealmReborn.Extreme.Ex7Leviathan;

sealed class GrandFall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.GrandFall, 8f);
sealed class Bilgestorm(BossModule module) : Components.Cleave(module, (uint)AID.Bilgestorm, new AOEShapeCone(9.5f, 60f.Degrees()), [(uint)OID.WavespineSahagin]);
sealed class Dreadwash(BossModule module) : Components.CastInterruptHint(module, (uint)AID.Dreadwash, false, true);

sealed class HydroShot(BossModule module) : Components.VoidzoneAtCastTarget(module, 5f, (uint)AID.HydroShot, static m => Ex7Leviathan.GetVoidzones(m, (uint)OID.HydroShotZone), 1d);
sealed class Dreadstorm(BossModule module) : Components.VoidzoneAtCastTarget(module, 6f, (uint)AID.Dreadstorm, static m => Ex7Leviathan.GetVoidzones(m, (uint)OID.DreadstormZone), 1d);

sealed class DreadTide(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [with(2)];
    private readonly AOEShapeCircle circle2 = new(3f), circle3 = new(4f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var count = aoes.Length;
        var time = WorldState.CurrentTime;
        var index = 0;
        while (index < count && aoes[index].Activation.AddSeconds(0.5d) < time)
        {
            ++index;
        }
        return aoes[index..];
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.DreadTide1:
                _aoes.Clear();
                var origin = spell.TargetXZ;
                var dir = (origin - Module.PrimaryActor.Position).Normalized();
                _aoes.Add(new(circle2, (origin + 5f * dir).Quantized(), default, WorldState.FutureTime(0.5d)));
                _aoes.Add(new(circle3, (origin + 12f * dir).Quantized(), default, WorldState.FutureTime(1d)));
                break;
            case (uint)AID.DreadTide2:
                if (_aoes.Count > 1)
                {
                    _aoes.RemoveAt(0);
                }
                break;
            case (uint)AID.DreadTide3:
                _aoes.Clear();
                break;
        }
    }
}

sealed class TidalWave(BossModule module) : Components.RaidwideInstant(module, (uint)AID.TidalWave)
{
    private WPos _prevPosition = module.PrimaryActor.Position;

    public override void Update()
    {
        var pos = Module.PrimaryActor.Position;
        if (pos == _prevPosition)
        {
            return;
        }
        _prevPosition = pos;
        Activation = Math.Abs(pos.X) > 13f && Math.Abs(pos.Z) < 5f ? WorldState.FutureTime(2.6d) : default;
    }
}

sealed class TidalRoar(BossModule module) : Components.RaidwideInstant(module, (uint)AID.TidalRoar)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.TidalRoarVisual)
        {
            Activation = WorldState.FutureTime(2d);
        }
    }

    public override void Update()
    {
        if (Activation != default && Activation.AddSeconds(2d) < WorldState.CurrentTime)
        {
            Activation = default;
        }
    }
}

sealed class AquaBurst(BossModule module) : Components.GenericAOEs(module, (uint)AID.AquaBurst)
{
    private readonly List<(Actor actor, DateTime activation)> _spumes = [with(4)];
    private readonly List<AOEInstance> _aoes = [with(4)];
    private readonly AOEShapeCircle circle = new(15f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var count = _spumes.Count;
        var deadline = WorldState.FutureTime(8d);
        for (var i = 0; i < count; ++i)
        {
            var (spume, activation) = _spumes[i];
            if (activation < deadline && spume.Tether.Target != actor.InstanceID)
            {
                _aoes.Add(new(circle, spume.Position.Quantized(), default, activation, actorID: spume.InstanceID));
            }
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.WaveSpume)
        {
            _spumes.Add((actor, WorldState.FutureTime(34.7d)));
        }
    }

    public override void OnActorDestroyed(Actor actor) => Remove(actor);
    public override void OnActorDeath(Actor actor) => Remove(actor);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.AquaBurst)
        {
            ++NumCasts;
            Remove(caster);
        }
    }

    private void Remove(Actor actor)
    {
        var count = _spumes.Count;
        for (var i = 0; i < count; ++i)
        {
            if (_spumes[i].actor == actor)
            {
                _spumes.RemoveAt(i);
                return;
            }
        }
    }
}

sealed class Hints(BossModule module) : BossComponent(module)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Converter() is Actor converter)
        {
            hints.Add($"Activate the {converter.Name} or wipe!");
        }
        if (AnyAlive((uint)OID.WavetoothSahagin))
        {
            hints.Add("Kill the Wavetooth Sahagin!");
        }
        if (AnyAlive((uint)OID.GyreSpume))
        {
            hints.Add("Destroy the Gyre Spumes!");
        }
        if (AnyAlive((uint)OID.WaveSpume))
        {
            hints.Add("Tanks: take the Wave Spumes away from the party!");
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.Role == Role.Healer && actor.FindStatus((uint)SID.BrinyVeil) is ActorStatus veil && (veil.Extra & 0xFF) >= 10)
        {
            hints.Add("Stop healing the tail tank! (healing is disabled at 16 stacks)");
        }

        var isMagic = Ex7Leviathan.IsMagicUser(actor);
        if (isMagic && Tail() is Actor tail && actor.TargetID == tail.InstanceID && tail.FindStatus((uint)SID.MantleOfTheWhorl) != null)
        {
            hints.Add("Attack the head! (Attacking the tail will reflect damage onto you)");
        }
        else if (actor.Class.GetClassCategory() == ClassCategory.PhysRanged && actor.TargetID == Module.PrimaryActor.InstanceID && Module.PrimaryActor.FindStatus((uint)SID.VeilOfTheWhorl) != null)
        {
            hints.Add("Attack the tail! (Attacking the head will reflect damage onto you)");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Converter() is Actor converter)
        {
            Arena.ZoneCircleOutline(converter.Position, 1.4f, Colors.Safe);
        }
    }

    private Actor? Tail() => Module.Enemies((uint)OID.Tail) is [var tail, ..] ? tail : null;
    private Actor? Converter() => Module.Enemies((uint)OID.Converter) is [var converter, ..] && converter.IsTargetable ? converter : null;

    private bool AnyAlive(uint oid)
    {
        var enemies = Module.Enemies(oid);
        var count = enemies.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (e.IsTargetable && !e.IsDead)
            {
                return true;
            }
        }
        return false;
    }
}

sealed class Ex7LeviathanStates : StateMachineBuilder
{
    public Ex7LeviathanStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<GrandFall>()
            .ActivateOnEnter<Bilgestorm>()
            .ActivateOnEnter<Dreadwash>()
            .ActivateOnEnter<HydroShot>()
            .ActivateOnEnter<Dreadstorm>()
            .ActivateOnEnter<DreadTide>()
            .ActivateOnEnter<BodySlamAOE>()
            .ActivateOnEnter<BodySlamKB>()
            .ActivateOnEnter<SpinningDive>()
            .ActivateOnEnter<SpinningDiveKB>()
            .ActivateOnEnter<TidalWave>()
            .ActivateOnEnter<TidalRoar>()
            .ActivateOnEnter<AquaBurst>()
            .ActivateOnEnter<Hints>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 73, NameID = 2550)]
public sealed class Ex7Leviathan(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsRect(14.5f, 19.5f))
{
    private static readonly uint[] _adds = [(uint)OID.Tail, (uint)OID.WavespineSahagin, (uint)OID.WavetoothSahagin, (uint)OID.WaveSpume];

    public static bool IsBodySlamPosition(WPos pos) => Math.Abs(pos.X) > 13f && Math.Abs(pos.Z) is > 10f and < 16f;
    public static bool IsMagicUser(Actor actor) => actor.Class == Class.BLU ? actor.FindStatus(2124u) == null : actor.Class.GetClassCategory() is ClassCategory.Caster or ClassCategory.Healer;

    public static List<Actor> GetVoidzones(BossModule module, uint oid)
    {
        var enemies = module.Enemies(oid);
        var count = enemies.Count;
        List<Actor> voidzones = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7u)
            {
                voidzones.Add(z);
            }
        }
        return voidzones;
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, _adds);
        Arena.Actors(Enemies((uint)OID.GyreSpume), Colors.Vulnerable);
        Arena.Actors(Enemies((uint)OID.Converter), Colors.Object);
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var isMagic = IsMagicUser(actor);
        var isPhysRanged = actor.Class.GetClassCategory() == ClassCategory.PhysRanged;
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.WavetoothSahagin => 4,
                (uint)OID.GyreSpume => 3,
                (uint)OID.WavespineSahagin => 2,
                (uint)OID.WaveSpume => actor.Role == Role.Tank ? 2 : AIHints.Enemy.PriorityUndesirable,
                (uint)OID.Boss => isPhysRanged ? AIHints.Enemy.PriorityUndesirable : 1,
                (uint)OID.Tail => isMagic ? AIHints.Enemy.PriorityUndesirable : 1,
                _ => 0
            };
        }
    }
}
