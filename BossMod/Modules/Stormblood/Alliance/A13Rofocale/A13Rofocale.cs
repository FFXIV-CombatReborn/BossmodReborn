namespace BossMod.Stormblood.Alliance.A13Rofocale;

class CrushHelm(BossModule module) : Components.SingleTargetCast(module, (uint)AID.CrushHelm1);
class Chariot(BossModule module) : Components.BaitAwayChargeCast(module, (uint)AID.Chariot, 5f);
class CryOfVictory(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.CryOfVictory1, (uint)AID.CryOfVictory2], new AOEShapeCone(60f, 90f.Degrees()));
class HeavenlySubjugation(BossModule module) : Components.RaidwideCast(module, (uint)AID.HeavenlySubjugation1);
class HeavenlySubjugationAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeavenlySubjugation1, new AOEShapeRect(100f, 15f));
class PompAndCircumstance(BossModule module) : Components.RaidwideCast(module, (uint)AID.PompAndCircumstance);
class PompAndCircumstanceAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.PompAndCircumstance, 20f);
class CrushWeapon2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrushWeapon2, 6f);
class Maverick(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Maverick1, (uint)AID.Maverick2], new AOEShapeRect(60f, 8f));
class Karma(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Karma, new AOEShapeCone(30f, 45f.Degrees()));
class UnholyDarkness(BossModule module) : Components.SimpleAOEs(module, (uint)AID.UnholyDarkness, 8f);
class Embrace2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Embrace2, 3f);

class ChariotBait(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeRect(60f, 5f), (uint)IconID.Icon23, (uint)AID.Chariot, 8.3d)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Chariot)
        {
            CurrentBaits.Clear();
        }
    }
}

class TrampleHint(BossModule module) : BossComponent(module)
{
    private bool _active;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_active)
        {
            hints.Add("Figure-8 trample - stand in inner loops or outside!");
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Trample1)
        {
            _active = true;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Trample10)
        {
            _active = false;
        }
    }
}

class ChariotRush(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly Angle a25 = 25f.Degrees();
    private static readonly Angle a45 = 45f.Degrees();
    private static readonly Angle a70 = 70f.Degrees();
    private readonly AOEShapeArcCapsule _arcCW = new(5f, a45, module.Arena.Center);
    private readonly AOEShapeArcCapsule _arcCCW = new(5f, -a45, module.Arena.Center);
    private readonly AOEInstance[] _aoe = new AOEInstance[1];

    private bool IsActive(Actor boss) => !boss.IsTargetable && boss.InCombat && !boss.IsDeadOrDestroyed && boss.FindStatus((uint)SID.Sprint) != null;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var boss = Module.PrimaryActor;
        if (!IsActive(boss))
        {
            return [];
        }

        var pos = boss.Position;
        var ccw = boss.Rotation.ToDirection().OrthoR().Dot(pos - Arena.Center) < 0f;
        _aoe[0] = new(ccw ? _arcCCW : _arcCW, pos, default, WorldState.FutureTime(0.6d));
        return _aoe;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var boss = Module.PrimaryActor;
        if (!IsActive(boss))
        {
            return;
        }

        var pos = boss.Position;
        var center = Arena.Center;
        var mult = boss.Rotation.ToDirection().OrthoR().Dot(pos - center) < 0f ? -1f : 1f;
        hints.AddForbiddenZone(new SDArcCapsule(pos, center, mult * a25, 5f), WorldState.FutureTime(0.6d));
        hints.AddForbiddenZone(new SDArcCapsule(pos, center, mult * a45, 5f), WorldState.FutureTime(1.2d));
        hints.AddForbiddenZone(new SDArcCapsule(pos, center, mult * a70, 5f), WorldState.FutureTime(2d));
        hints.TemporaryObstacles.Add(new SDCircle(pos, 6f));
    }
}

class DarkGeas(BossModule module) : Components.GenericTowers(module)
{
    private static bool IsDarkCircle(uint oid) => oid is (uint)OID.DarkCircle1 or (uint)OID.DarkCircle2 or (uint)OID.DarkCircle3 or (uint)OID.DarkCircle4
        or (uint)OID.DarkCircle5 or (uint)OID.DarkCircle6 or (uint)OID.DarkCircle7 or (uint)OID.DarkCircle8
        or (uint)OID.DarkCircle9 or (uint)OID.DarkCircle10 or (uint)OID.DarkCircle11 or (uint)OID.DarkCircle12;

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (!IsDarkCircle(actor.OID))
        {
            return;
        }

        if (state == 0x00040004u)
        {
            var pos = actor.Position.Quantized();
            var count = Towers.Count;
            for (var i = 0; i < count; ++i)
            {
                if (Towers[i].Position.AlmostEqual(pos, 1f))
                {
                    return;
                }
            }
            Towers.Add(new(pos, 2f, 1, 1, default, WorldState.FutureTime(20d)));
        }
        else if (state == 0x00010002u)
        {
            for (var i = Towers.Count - 1; i >= 0; --i)
            {
                if (Towers[i].Position.AlmostEqual(actor.Position, 1f))
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = Towers.Count - 1; i >= 0; --i)
        {
            if (now > Towers[i].Activation.AddSeconds(5d))
            {
                Towers.RemoveAt(i);
            }
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (!IsDarkCircle(actor.OID))
        {
            return;
        }

        for (var i = Towers.Count - 1; i >= 0; --i)
        {
            if (Towers[i].Position.AlmostEqual(actor.Position, 1f))
            {
                Towers.RemoveAt(i);
            }
        }
    }
}

class EmbraceTraps(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _shape = new(7f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (now > _aoes[i].Activation)
            {
                _aoes.RemoveAt(i);
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Embrace2)
        {
            _aoes.Add(new(_shape, spell.LocXZ, default, WorldState.FutureTime(18d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Embrace3)
        {
            var pos = caster.Position;
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (_aoes[i].Origin.AlmostEqual(pos, 2f))
                {
                    _aoes.RemoveAt(i);
                    break;
                }
            }
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.Embrace)
        {
            var pos = actor.Position;
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (_aoes[i].Origin.AlmostEqual(pos, 2f))
                {
                    _aoes.RemoveAt(i);
                    break;
                }
            }
        }
    }
}

class Adds(BossModule module) : Components.Adds(module, (uint)OID.Archaeodemon);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 281, NameID = 6941, SortOrder = 3)]
public class A13Rofocale(WorldState ws, Actor primary) : BossModule(ws, primary, new(106f, -191f), new ArenaBoundsCircle(29.5f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        if (!PrimaryActor.IsDeadOrDestroyed)
        {
            Arena.Actor(PrimaryActor);
        }

        Arena.Actors(Enemies((uint)OID.Archaeodemon));
    }
}
