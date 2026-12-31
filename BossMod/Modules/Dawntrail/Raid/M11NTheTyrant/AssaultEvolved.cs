namespace BossMod.Dawntrail.Raid.M11NTheTyrant;

static class WeaponShapes
{
    public static readonly AOEShapeCross Sword = new(40f, 5f);
    public static readonly AOEShapeCircle Axe = new(8f);
    public static readonly AOEShapeDonut Scythe = new(5f, 60f);
}

sealed class Smashdown(BossModule module) : Components.GenericAOEs(module)
{
    private readonly AOEInstance[] _aoe = new AOEInstance[1];
    private AOEShape? _shape;
    private DateTime _activation;
    private WPos _origin;
    private Angle _rotation;
    private bool _casting;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_shape == null)
        {
            return [];
        }
        var boss = Module.PrimaryActor;
        _aoe[0] = new(_shape, _casting ? _origin : boss.Position, _casting ? _rotation : boss.Rotation, _activation, risky: _activation < WorldState.FutureTime(5d));
        return _aoe;
    }

    public override void Update()
    {
        if (_shape != null && _activation.AddSeconds(2d) < WorldState.CurrentTime)
        {
            _shape = null;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_shape != null)
        {
            hints.Add(_shape == WeaponShapes.Sword ? "Next: Cross" : _shape == WeaponShapes.Axe ? "Next: Out" : "Next: In");
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID._Weaponskill_DrawSteel:
                Predict(WeaponShapes.Axe, spell);
                break;
            case (uint)AID._Weaponskill_DrawSteel1:
                Predict(WeaponShapes.Scythe, spell);
                break;
            case (uint)AID._Weaponskill_DrawSteel2:
                Predict(WeaponShapes.Sword, spell);
                break;
            case (uint)AID._Weaponskill_SmashdownAxeAOE:
                Confirm(WeaponShapes.Axe, spell);
                break;
            case (uint)AID._Weaponskill_SmashdownScytheAOE:
                Confirm(WeaponShapes.Scythe, spell);
                break;
            case (uint)AID._Weaponskill_SmashdownSwordAOE:
                Confirm(WeaponShapes.Sword, spell);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID._Weaponskill_SmashdownAxeAOE or (uint)AID._Weaponskill_SmashdownScytheAOE or (uint)AID._Weaponskill_SmashdownSwordAOE)
        {
            ++NumCasts;
            _shape = null;
        }
    }

    private void Predict(AOEShape shape, ActorCastInfo spell)
    {
        _shape = shape;
        _activation = Module.CastFinishAt(spell, 9.1d);
        _casting = false;
    }

    private void Confirm(AOEShape shape, ActorCastInfo spell)
    {
        _shape = shape;
        _activation = Module.CastFinishAt(spell);
        _origin = spell.LocXZ;
        _rotation = spell.Rotation;
        _casting = true;
    }
}

sealed class AssaultEvolved(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly string[] _numbers = ["1", "2", "3", "4", "5", "6"];
    private readonly List<(Actor Actor, AOEShape Shape)> _weapons = [with(6)];
    private readonly List<(Actor Source, Actor Target)> _links = [with(3)];
    private readonly List<AOEInstance> _aoes = [with(6)];
    private DateTime _next;
    private string _order = "";
    private bool _ordered;
    private bool _ultimate;

    private double Interval => _ultimate ? 3.7d : 4.2d;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes)[..Math.Min(_aoes.Count, 2)];

    public override void Update()
    {
        _aoes.Clear();
        if (!_ordered || _weapons.Count == 0)
        {
            return;
        }
        if (_next.AddSeconds(3d) < WorldState.CurrentTime)
        {
            Reset(false);
            return;
        }

        var weapons = CollectionsMarshal.AsSpan(_weapons);
        var len = weapons.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var weapon = ref weapons[i];
            _aoes.Add(new(weapon.Shape, weapon.Actor.Position, weapon.Actor.Rotation, _next.AddSeconds(i * Interval), i == 0 ? Colors.Danger : default, i == 0));
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_aoes.Count != 0)
        {
            hints.Add(_order);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoes);
        var len = Math.Min(aoes.Length, 3);
        for (var i = 0; i < len; ++i)
        {
            ref var aoe = ref aoes[i];
            hints.AddForbiddenZone(aoe.Shape.Distance(aoe.Origin, aoe.Rotation), aoe.Activation);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var len = Math.Min(_aoes.Count, _numbers.Length);
        for (var i = 0; i < len; ++i)
        {
            Arena.TextWorld(_aoes[i].Origin, _numbers[i], i == 0 ? Colors.Danger : Colors.TextColor1);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID._Weaponskill_TrophyWeapons:
                Reset(false);
                break;
            case (uint)AID._Weaponskill_UltimateTrophyWeapons:
                Reset(true);
                break;
            default:
                if (ShapeForAction(spell.Action.ID) is { } shape)
                {
                    var origin = spell.LocXZ;
                    var index = _weapons.FindIndex(w => w.Shape == shape && w.Actor.Position.AlmostEqual(origin, 1f));
                    if (index < 0)
                    {
                        _weapons.Insert(0, (caster, shape));
                    }
                    else
                    {
                        _weapons.RemoveRange(0, index);
                    }
                    _ordered = true;
                    _next = Module.CastFinishAt(spell);
                    RefreshOrder();
                }
                break;
        }
    }

    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        AOEShape? shape = id switch
        {
            0x11D1 => WeaponShapes.Sword,
            0x11D2 => WeaponShapes.Axe,
            0x11D3 => WeaponShapes.Scythe,
            _ => null
        };
        if (shape == null)
        {
            return;
        }
        _weapons.Add((actor, shape));
        if (_ultimate && _next < WorldState.CurrentTime)
        {
            _next = WorldState.FutureTime(8.8d);
        }
        RefreshOrder();
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID != (uint)TetherID._Gen_Tether_chn_tergetfix2k1 || _ordered || WorldState.Actors.Find(tether.Target) is not { } target)
        {
            return;
        }
        _links.Add((source, target));

        var count = _weapons.Count;
        if (count == 0 || _links.Count < count)
        {
            return;
        }

        List<(Actor Actor, AOEShape Shape)> sorted = [with(count)];
        var current = Module.PrimaryActor;
        for (var i = 0; i < count; ++i)
        {
            var link = _links.FindIndex(l => l.Source == current);
            if (link < 0)
            {
                return;
            }
            current = _links[link].Target;
            var weapon = _weapons.FindIndex(w => w.Actor == current);
            if (weapon < 0)
            {
                return;
            }
            sorted.Add(_weapons[weapon]);
        }
        _weapons.Clear();
        _weapons.AddRange(sorted);
        _ordered = true;
        _next = WorldState.FutureTime(7.2d);
        RefreshOrder();
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (ShapeForAction(spell.Action.ID) is { } shape)
        {
            ++NumCasts;
            if (_weapons.Count != 0 && _weapons[0].Shape == shape)
            {
                _weapons.RemoveAt(0);
            }
            _next = WorldState.FutureTime(Interval);
            RefreshOrder();
        }
    }

    private static AOEShape? ShapeForAction(uint aid) => aid switch
    {
        (uint)AID._Weaponskill_AssaultEvolvedSword => WeaponShapes.Sword,
        (uint)AID._Weaponskill_AssaultEvolvedAxe => WeaponShapes.Axe,
        (uint)AID._Weaponskill_AssaultEvolvedScythe => WeaponShapes.Scythe,
        _ => null
    };

    private void Reset(bool ultimate)
    {
        _weapons.Clear();
        _links.Clear();
        _next = default;
        _ordered = _ultimate = ultimate;
    }

    private void RefreshOrder()
    {
        var count = _weapons.Count;
        if (!_ordered || count == 0)
        {
            return;
        }
        var order = "Weapons: ";
        for (var i = 0; i < count; ++i)
        {
            var shape = _weapons[i].Shape;
            order += (i == 0 ? "" : " > ") + (shape == WeaponShapes.Sword ? "Cross" : shape == WeaponShapes.Axe ? "Out" : "In");
        }
        _order = order;
    }
}

sealed class Maelstrom(BossModule module) : Components.GenericAOEs(module, default, "GTFO from tornado!")
{
    private static readonly AOEShapeCircle _circle = new(4f);
    private readonly List<AOEInstance> _aoes = [with(2)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Maelstrom)
        {
            _aoes.Add(new(_circle, actor.Position, default, WorldState.FutureTime(2.5d), actorID: actor.InstanceID));
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.Maelstrom)
        {
            var id = actor.InstanceID;
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (_aoes[i].ActorID == id)
                {
                    _aoes.RemoveAt(i);
                }
            }
        }
    }
}
