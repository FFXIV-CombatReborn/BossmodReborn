namespace BossMod.Dawntrail.Savage.M11STheTyrant;

sealed class AssaultWeapons(BossModule module) : BossComponent(module)
{
    public enum WeaponType { Sword, Axe, Scythe }

    public struct Weapon(Actor actor, WeaponType type)
    {
        public readonly Actor Actor = actor;
        public readonly WeaponType Type = type;
        public Angle Rotation;
        public DateTime Activation;
    }

    public readonly List<Weapon> Weapons = [with(6)];
    public bool EnableHints = true;
    public int NumCasts;
    private bool _ordered;
    private bool _ultimate;
    private WPos _previous;
    private DateTime _next;

    public bool Active => _ordered && Weapons.Count != 0;

    public bool IsCurrent(WeaponType type) => Active && EnableHints && Weapons.Ref(0).Type == type;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.TrophyWeapons:
                Weapons.Clear();
                _ordered = _ultimate = false;
                break;
            case (uint)AID.UltimateTrophyWeapons:
                Weapons.Clear();
                _ordered = _ultimate = true;
                _previous = caster.Position;
                break;
            case (uint)AID.AssaultEvolved:
                _previous = caster.Position;
                _next = Module.CastFinishAt(spell, 2.2d);
                _ordered = true;
                SortClockwise(spell.Rotation);
                Refresh();
                break;
        }
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        WeaponType? type = id switch
        {
            0x11D1 => WeaponType.Sword,
            0x11D2 => WeaponType.Axe,
            0x11D3 => WeaponType.Scythe,
            _ => null
        };
        if (type == null)
        {
            return;
        }
        Weapons.Add(new(actor, type.Value));
        if (_ultimate)
        {
            if (NumCasts == 0 && Weapons.Count == 1)
            {
                _next = WorldState.FutureTime(8.6d);
            }
            Refresh();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.AssaultEvolved_SwordCross or (uint)AID.AssaultEvolved_AxeAOE or (uint)AID.AssaultEvolved_ScytheDonut)
        {
            ++NumCasts;
            _previous = caster.Position;
            _next = WorldState.FutureTime(5.2d);
            if (Active)
            {
                Weapons.RemoveAt(0);
            }
            Refresh();
        }
    }

    public WPos Spot(PartyRolesConfig.Assignment assignment)
    {
        ref var weapon = ref Weapons.Ref(0);
        var position = weapon.Actor.Position;
        switch (weapon.Type)
        {
            case WeaponType.Sword:
                return position + 8.5f * (weapon.Rotation + (((int)assignment & 1) == 0 ? 135f : -135f).Degrees()).ToDirection();
            case WeaponType.Axe:
                return position + 10f * (Arena.Center - position).Normalized();
            default:
                var clock = assignment switch
                {
                    PartyRolesConfig.Assignment.MT => 0f,
                    PartyRolesConfig.Assignment.OT => 180f,
                    PartyRolesConfig.Assignment.H1 => 90f,
                    PartyRolesConfig.Assignment.H2 => -90f,
                    PartyRolesConfig.Assignment.M1 => 135f,
                    PartyRolesConfig.Assignment.M2 => -135f,
                    PartyRolesConfig.Assignment.R1 => 45f,
                    _ => -45f
                };
                return position + 3.5f * (weapon.Rotation + clock.Degrees()).ToDirection();
        }
    }

    private void SortClockwise(Angle facing)
    {
        var center = Arena.Center;
        Weapons.Sort((a, b) => Order(a).CompareTo(Order(b)));

        float Order(Weapon weapon)
        {
            var offset = (facing - Angle.FromDirection(weapon.Actor.Position - center)).Normalized().Deg;
            return offset < -20f ? offset + 360f : offset;
        }
    }

    private void Refresh()
    {
        var weapons = CollectionsMarshal.AsSpan(Weapons);
        var len = weapons.Length;
        var previous = _previous;
        for (var i = 0; i < len; ++i)
        {
            ref var weapon = ref weapons[i];
            var position = weapon.Actor.Position;
            weapon.Rotation = Angle.FromDirection(position - previous);
            weapon.Activation = _next.AddSeconds(5.2d * i);
            previous = position;
        }
    }
}

sealed class AssaultWeaponAOE(BossModule module) : Components.GenericAOEs(module)
{
    private readonly AssaultWeapons _weapons = module.FindComponent<AssaultWeapons>()!;
    private readonly List<AOEInstance> _aoes = [with(2)];
    private static readonly AOEShapeCross _sword = new(40f, 5f);
    private static readonly AOEShapeCircle _axe = new(8f);
    private static readonly AOEShapeDonut _scythe = new(5f, 60f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        _aoes.Clear();
        if (!_weapons.Active)
        {
            return;
        }

        var weapons = CollectionsMarshal.AsSpan(_weapons.Weapons);
        var len = Math.Min(weapons.Length, 2);
        for (var i = 0; i < len; ++i)
        {
            ref var weapon = ref weapons[i];
            AOEShape shape = weapon.Type switch
            {
                AssaultWeapons.WeaponType.Sword => _sword,
                AssaultWeapons.WeaponType.Axe => _axe,
                _ => _scythe
            };
            _aoes.Add(new(shape, weapon.Actor.Position, weapon.Rotation, weapon.Activation, i == 0 ? Colors.Danger : default, i == 0 && _weapons.EnableHints));
        }
    }
}

sealed class AssaultAxeStack(BossModule module) : Components.GenericStackSpread(module)
{
    private readonly AssaultWeapons _weapons = module.FindComponent<AssaultWeapons>()!;

    public override void Update()
    {
        if (!_weapons.IsCurrent(AssaultWeapons.WeaponType.Axe))
        {
            Stacks.Clear();
            return;
        }
        if (Stacks.Count != 0 && !Stacks.Ref(0).Target.IsDead)
        {
            return;
        }

        Stacks.Clear();
        var party = Raid.WithoutSlot();
        var len = party.Length;
        Actor? target = null;
        for (var i = 0; i < len; ++i)
        {
            if (target == null || party[i].Role == Role.Healer && target.Role != Role.Healer)
            {
                target = party[i];
            }
        }
        if (target != null)
        {
            Stacks.Add(new(target, 6f, 6, 8, _weapons.Weapons.Ref(0).Activation));
        }
    }
}

sealed class AssaultSwordStacks(BossModule module) : Components.GenericBaitStack(module)
{
    private readonly AssaultWeapons _weapons = module.FindComponent<AssaultWeapons>()!;
    private static readonly AOEShapeRect _rect = new(60f, 3f);

    public override void Update()
    {
        CurrentBaits.Clear();
        if (!_weapons.IsCurrent(AssaultWeapons.WeaponType.Sword))
        {
            return;
        }

        ref var weapon = ref _weapons.Weapons.Ref(0);
        var party = Raid.WithoutSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            if (party[i].Role == Role.Healer)
            {
                CurrentBaits.Add(new(weapon.Actor, party[i], _rect, weapon.Activation));
            }
        }
    }
}

sealed class AssaultScytheCones(BossModule module) : Components.GenericBaitAway(module, damageType: AIHints.PredictedDamageType.Raidwide)
{
    private readonly AssaultWeapons _weapons = module.FindComponent<AssaultWeapons>()!;
    private static readonly AOEShapeCone _cone = new(60f, 15f.Degrees());

    public override void Update()
    {
        CurrentBaits.Clear();
        if (!_weapons.IsCurrent(AssaultWeapons.WeaponType.Scythe))
        {
            return;
        }

        ref var weapon = ref _weapons.Weapons.Ref(0);
        var party = Raid.WithoutSlot();
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            CurrentBaits.Add(new(weapon.Actor, party[i], _cone, weapon.Activation));
        }
    }
}

sealed class AssaultWeaponSafeSpots(BossModule module) : BossComponent(module)
{
    private readonly AssaultWeapons _weapons = module.FindComponent<AssaultWeapons>()!;
    private readonly M11STheTyrantConfig _config = Service.Config.Get<M11STheTyrantConfig>();
    private readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (_config.UseWTFDIG || !_weapons.Active || !_weapons.EnableHints)
        {
            return;
        }

        var assignment = _roles[Raid.Members[pcSlot].ContentId];
        if (assignment == PartyRolesConfig.Assignment.Unassigned)
        {
            return;
        }

        var spot = _weapons.Spot(assignment);
        Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        Arena.AddLine(pc.Position, spot, Colors.Safe);
    }
}
