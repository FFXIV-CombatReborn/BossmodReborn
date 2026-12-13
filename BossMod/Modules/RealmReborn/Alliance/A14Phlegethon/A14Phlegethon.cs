namespace BossMod.RealmReborn.Alliance.A14Phlegethon;

class MegiddoFlame2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MegiddoFlame2, 3);
class MegiddoFlame3(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MegiddoFlame3, 4);
class MegiddoFlame4(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MegiddoFlame4, 5);
class MegiddoFlame5(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MegiddoFlame5, 6);
class MoonfallSlash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MoonfallSlash, new AOEShapeCone(15, 60.Degrees()));
class VacuumSlash2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VacuumSlash2, new AOEShapeCone(80f, 26f.Degrees()));
sealed class AbyssalSlash2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AbyssalSlash2, new AOEShapeDonutSector(2.2f, 7.5f, 90f.Degrees()));
sealed class AbyssalSlash4(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AbyssalSlash4, new AOEShapeDonutSector(7.5f, 12.5f, 90f.Degrees()));
sealed class AbyssalSlash3(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AbyssalSlash3, new AOEShapeDonutSector(12.5f, 17.5f, 90f.Degrees()));
sealed class GrandSword(BossModule module) : Components.Cleave(module, (uint)AID.GrandSword, new AOEShapeCone(15f, 60f.Degrees()), [(uint)OID.IronGiant]);
sealed class GreatDivide(BossModule module) : Components.Cleave(module, (uint)AID.GreatDivide, new AOEShapeRect(15f, 4f), activeWhileCasting: false);
sealed class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.IronGiant, (uint)OID.IronClaws]);

sealed class Pads(BossModule module) : Components.GenericTowers(module)
{
    private static readonly WPos[] _pads = [new(-148.65f, 191.975f), new(-110f, 221.59f), new(-71.35f, 191.975f)];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AncientFlare1)
        {
            var activation = Module.CastFinishAt(spell);
            for (var i = 0; i < _pads.Length; ++i)
            {
                Towers.Add(new(_pads[i], 4.2f, 6, 8, activation: activation));
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.AncientFlare2)
        {
            Towers.Clear();
        }
    }
}

sealed class AncientFlareVoidzone(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _circle = new(32.45f);
    private readonly AOEInstance[] _aoe = new AOEInstance[1];
    private DateTime _activation;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_activation == default)
        {
            return [];
        }

        _aoe[0] = new(_circle, A14Phlegethon.ArenaCenter, default, _activation);
        return _aoe;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.AncientFlare1)
        {
            _activation = Module.CastFinishAt(spell);
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == 0x1E8885u && state == 0x00110022u)
        {
            _activation = default;
        }
    }
}

sealed class DynamicArenaBorder(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeDonut _donut = new(32.45f, 100f);
    private readonly AOEInstance[] _aoe = new AOEInstance[1];
    private bool _active;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (!_active)
        {
            return [];
        }

        _aoe[0] = new(_donut, A14Phlegethon.ArenaCenter);
        return _aoe;
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != 0x1E8894u)
        {
            return;
        }

        if (state == 0x00040008u)
        {
            _active = true;
        }
        else if (state == 0x00010002u)
        {
            _active = false;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 92, NameID = 732)]
public class A14Phlegethon(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    public static readonly WPos ArenaCenter = new(-110f, 181.6f);
    private static readonly ArenaBoundsCustom arena = new([new Circle(ArenaCenter, 32.45f), new ConeV(ArenaCenter, 44.5f, default, 97.5f.Degrees(), 64)]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.IronClaws));
        Arena.Actors(Enemies((uint)OID.IronGiant));
    }
}
