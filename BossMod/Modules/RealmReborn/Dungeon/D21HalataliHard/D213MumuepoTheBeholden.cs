namespace BossMod.RealmReborn.Dungeon.D21HalataliHard.D213MumuepoTheBeholden;

public enum OID : uint
{
    Boss = 0xAA4, // R=0.500
    Narasimha = 0xACC, // R=3.000
    Helper = 0x1B2 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Narasimha->player, no cast, single-target
    Fire = 966, // Boss->player, 1.0s cast, single-target
    Standstill = 2127, // MumuepoTheBeholden->self, 4.0s cast, gaze: binds whoever looks (Absolute Bind 434, tethered) before Thal's Fury
    ThalsFury = 2128, // Boss->location, 12.0s cast, range 18 circle
    Fireball = 2130, // Narasimha->location, 2.5s cast, range 6 circle
    HeatBreath = 2131, // Narasimha->self, 2.0s cast, range 60+R 90.000-degree cone
    TailSmash = 2132, // Narasimha->self, 2.0s cast, range 12+R 90.000-degree cone
    DeadlyHold = 2133, // Narasimha->player, no cast, single-target
    WildCharge = 2134, // Narasimha->player, no cast, single-target
    FireII = 2175 // Boss->location, 2.5s cast, range 5 circle
}

public enum SID : uint
{
    AbsoluteBind = 434 // Boss->player, extra=0x0
}

sealed class Standstill(BossModule module) : Components.CastHint(module, (uint)AID.Standstill, "Prepare to free bound allies via cursed tools")
{
    private BitMask _bound;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.AbsoluteBind && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _bound[slot] = true;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.AbsoluteBind && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _bound[slot] = false;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (_bound.Any() && !_bound[slot])
        {
            hints.Add("Interact with cursed tool to free bound allies!");
        }
    }
}

sealed class ThalsFury(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThalsFury, 18f);
sealed class Fireball(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Fireball, 6f);
sealed class HeatBreath(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HeatBreath, new AOEShapeCone(63f, 60f.Degrees()));
sealed class TailSmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailSmash, new AOEShapeCone(15f, 60f.Degrees()));
sealed class FireII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FireII, 5f);
sealed class DeadlyHold(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DeadlyHold);

sealed class D213MumuepoTheBeholdenStates : StateMachineBuilder
{
    public D213MumuepoTheBeholdenStates(BossModule module) : base(module)
    {
        SimplePhase(0, id => SimpleState(id, 10000f, "Enrage")
            .ActivateOnEnter<Standstill>()
            .ActivateOnEnter<ThalsFury>()
            .ActivateOnEnter<Fireball>()
            .ActivateOnEnter<HeatBreath>()
            .ActivateOnEnter<TailSmash>()
            .ActivateOnEnter<FireII>()
            .ActivateOnEnter<DeadlyHold>(), "Mumuepo & Narasimha")
            .Raw.Update = () =>
            {
                if (!Module.PrimaryActor.IsDeadOrDestroyed)
                {
                    return false;
                }

                var enemies = Module.Enemies((uint)OID.Narasimha);
                for (var i = 0; i < enemies.Count; ++i)
                {
                    if (!enemies[i].IsDeadOrDestroyed)
                    {
                        return false;
                    }
                }

                return true;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 21, NameID = 2602)]
public sealed class D213MumuepoTheBeholden(WorldState ws, Actor primary) : BossModule(ws, primary, new(-257f, 15f), new ArenaBoundsCircle(25f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Narasimha));
    }
}
