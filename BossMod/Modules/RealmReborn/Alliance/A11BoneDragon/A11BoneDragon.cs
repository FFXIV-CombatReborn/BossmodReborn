namespace BossMod.RealmReborn.Alliance.A11BoneDragon;

class Apocalypse(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Apocalypse, 6);
class EvilEye(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EvilEye, new AOEShapeCone(105, 60.Degrees()));
class Stone(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Stone);
class Level5Petrify(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Level5Petrify, new AOEShapeCone(7.8f, 45.Degrees()));
sealed class MiasmaBreath(BossModule module) : Components.Cleave(module, (uint)AID.MiasmaBreath, new AOEShapeCone(13f, 60f.Degrees()), activeWhileCasting: false);
sealed class Platinal(BossModule module) : Components.Adds(module, (uint)OID.Platinal, 1);

sealed class Poison(BossModule module) : BossComponent(module)
{
    private int _poisonStage;

    private static bool Safe(WPos center, int poisonStage, WPos p)
    {
        if (poisonStage == 0 || p.InCircle(center, 8f))
        {
            return true;
        }

        for (var i = 0; i < 8; ++i)
        {
            var deg = (45f * i).Degrees();
            if (poisonStage == 1)
            {
                if (p.InRect(center + new WDir(default, 31.87f).Rotate(deg), deg, 17.675f, 17.675f, 3.9f))
                {
                    return true;
                }
            }
            else if (poisonStage == 2)
            {
                if (p.InRect(center + new WDir(default, 18.02f).Rotate(deg), deg, 2.95f, 2.95f, 2.95f)
                    || p.InRect(center + new WDir(default, 32.13f).Rotate(deg), deg, 2.95f, 2.95f, 2.95f)
                    || p.InRect(center + new WDir(default, 45.745f).Rotate(deg), deg, 2.95f, 2.95f, 2.95f))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private bool Safe(WPos p) => Safe(Arena.Center, _poisonStage, p);

    private ShapeDistance[] SafeZones()
    {
        var center = Arena.Center;
        var zones = new List<ShapeDistance>(25) { new SDCircle(center, 8f) };
        for (var i = 0; i < 8; ++i)
        {
            var deg = (45f * i).Degrees();
            if (_poisonStage == 1)
            {
                zones.Add(new SDRect(center + new WDir(default, 31.87f).Rotate(deg), deg, 17.675f, 17.675f, 3.9f));
            }
            else
            {
                zones.Add(new SDRect(center + new WDir(default, 18.02f).Rotate(deg), deg, 2.95f, 2.95f, 2.95f));
                zones.Add(new SDRect(center + new WDir(default, 32.13f).Rotate(deg), deg, 2.95f, 2.95f, 2.95f));
                zones.Add(new SDRect(center + new WDir(default, 45.745f).Rotate(deg), deg, 2.95f, 2.95f, 2.95f));
            }
        }
        return [.. zones];
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_poisonStage == 0)
        {
            return;
        }

        var center = Arena.Center;
        Arena.ZoneCircle(center, 8f, Colors.SafeFromAOE);
        for (var i = 0; i < 8; ++i)
        {
            var deg = (45f * i).Degrees();
            if (_poisonStage == 1)
            {
                Arena.ZoneRect(center + new WDir(default, 31.87f).Rotate(deg), deg, 17.675f, 17.675f, 3.9f, Colors.SafeFromAOE);
            }
            else
            {
                Arena.ZoneRect(center + new WDir(default, 18.02f).Rotate(deg), deg, 2.95f, 2.95f, 2.95f, Colors.SafeFromAOE);
                Arena.ZoneRect(center + new WDir(default, 32.13f).Rotate(deg), deg, 2.95f, 2.95f, 2.95f, Colors.SafeFromAOE);
                Arena.ZoneRect(center + new WDir(default, 45.745f).Rotate(deg), deg, 2.95f, 2.95f, 2.95f, Colors.SafeFromAOE);
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_poisonStage != 0)
        {
            hints.AddForbiddenZone(new SDInvertedUnion(SafeZones()), DateTime.MaxValue);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!Safe(actor.Position))
        {
            hints.Add("GTFO from poison!");
        }
    }

    public override void OnLegacyMapEffect(byte seq, byte param, byte[] data)
    {
        if (data.Length < 3 || data[0] != 3)
        {
            return;
        }

        switch (data[2])
        {
            case 0x10:
                _poisonStage = 1;
                break;
            case 0x20:
                _poisonStage = 2;
                break;
            case 0x80:
                _poisonStage = 0;
                break;
        }
    }
}

sealed class BossDeathTracker(BossModule module) : BossComponent(module)
{
    public bool Dead;

    public override void OnEventDirectorUpdate(uint updateID, uint param1, uint param2, uint param3, uint param4)
    {
        if (updateID == 0x80000001u && param1 == 0xB4u)
        {
            Dead = true;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - Malediktus)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 92, NameID = 706)]
public class A11BoneDragon(WorldState ws, Actor primary) : BossModule(ws, primary, new(-451.2f, 23.93f), new ArenaBoundsCircle(49.4f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Platinal));
        Arena.Actors(Enemies((uint)OID.RottingEye));
    }
}
