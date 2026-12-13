using RPID = BossMod.Roleplay.AID;

namespace BossMod.Stormblood.Quest.MSQ.TheWillOfTheMoon;

public enum OID : uint
{
    Boss = 0x24A0,
    Magnai = 0x24A1,
    KhunShavar = 0x252F, // R1.82
    Hien = 0x24A3,
    Daidukul = 0x24A2, // R0.5
    TheScaleOfTheFather = 0x2532, // R1.0
    SafeSpot = 0x1EA1A1,
    InvincibleScale = 0x249F, // R1.000, x0 (spawn during fight)
    Helper = 0x233C
}

public enum AID : uint
{
    DispellingWind = 13223, // Boss->self, 3.0s cast, range 40+R width 8 rect
    Epigraph = 13225, // 252D->self, 3.0s cast, range 45+R width 8 rect
    WhisperOfLivesPast = 13226, // 252E->self, 3.5s cast, range -12 donut
    AncientBlizzard = 13227, // 252F->self, 3.0s cast, range 40+R 45-degree cone
    Tornado = 13228, // 252F->location, 5.0s cast, range 6 circle
    Epigraph2 = 13222, // 2530->self, 3.0s cast, range 45+R width 8 rect
    FlatlandFury = 13244, // 2532->self, 17.0s cast, range 10 circle
    FlatlandFuryEnrage = 13329, // 249F->self, 25.0s cast, range 10 circle
    ViolentEarth = 13236, // 233C->location, 3.0s cast, range 6 circle
    WindChisel = 13518, // 233C->self, 2.0s cast, range 34+R 20-degree cone
    TranquilAnnihilation = 13233, // _Gen_DaidukulTheMirthful->24A3, 15.0s cast, single-target
}

public enum SID : uint
{
    Invincibility = 775 // none->Boss, extra=0x0
}

class DispellingWind(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DispellingWind, new AOEShapeRect(40f, 4f));
class Epigraph(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Epigraph, new AOEShapeRect(45f, 4f));
class Whisper(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WhisperOfLivesPast, new AOEShapeDonut(6f, 12f));
class Blizzard(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AncientBlizzard, new AOEShapeCone(40f, 22.5f.Degrees()));
class Tornado(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Tornado, 6f);
class Epigraph1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Epigraph2, new AOEShapeRect(45f, 4f));

public class FlatlandFury(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FlatlandFury, 10f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // if all 9 adds are alive, instead of drawing forbidden zones (which would fill the whole arena), force AI to target nearest one to kill it
        if (ActiveCasters.Length == 9)
        {
            Actor? closest = null;
            var nearest = float.MaxValue;
            foreach (var aoe in ActiveCasters)
            {
                if (WorldState.Actors.Find(aoe.ActorID) is not { IsTargetable: true, IsDead: false } scale)
                {
                    continue;
                }

                var distance = actor.DistanceToHitbox(scale);
                if (distance < nearest)
                {
                    nearest = distance;
                    closest = scale;
                }
            }
            hints.SetPriority(closest, 2);
        }
        else
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }
}

class FollowHien(BossModule module) : BossComponent(module)
{
    private WPos? _destination;

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.SafeSpot && state == 0x00010002)
        {
            _destination = actor.Position;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.FlatlandFuryEnrage)
        {
            _destination = null;
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_destination is { } safe)
        {
            Arena.ZoneCircle(safe, 2f, Colors.SafeFromAOE);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_destination is { } safe)
        {
            hints.Add("Stand with Hien!", !actor.Position.InCircle(safe, 2f));
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_destination is { } safe)
        {
            var scale = Module.Enemies((uint)OID.InvincibleScale).Find(s => s.CastInfo?.Action.ID == (uint)AID.FlatlandFuryEnrage);
            hints.AddForbiddenZone(new SDInvertedCircle(safe, 2f), Module.CastFinishAt(scale?.CastInfo));
        }
    }
}

public class ViolentEarth(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ViolentEarth, 6f);
public class WindChisel(BossModule module) : Components.SimpleAOEs(module, (uint)AID.WindChisel, new AOEShapeCone(34f, 10f.Degrees()));

public class Scales(BossModule module) : Components.AddsMulti(module, [(uint)OID.TheScaleOfTheFather, (uint)OID.InvincibleScale]);

class AutoYshtola(WorldState ws) : QuestBattle.UnmanagedRotation(ws, 25f)
{
    protected override void Exec(Actor? primaryTarget)
    {
        var hien = World.Actors.FindByOID((uint)OID.Hien);
        var magnai = World.Actors.FindByOID((uint)OID.Magnai);
        var hienMinHP = World.Actors.FindByOID((uint)OID.Daidukul)?.CastInfo?.Action.ID == (uint)AID.TranquilAnnihilation
            ? 28000
            : 10000;

        if (hien is { IsDead: false } && hien.PendingHPRaw < hienMinHP)
        {
            Hints.GoalZones.Add(AIHints.GoalSingleTarget(hien, 25f, 0.5f));
            UseAction(RPID.CureIISeventhDawn, hien, 2);
        }

        if (magnai is { IsTargetable: true } && primaryTarget == magnai && StatusDetails(magnai, (uint)WHM.SID.AeroII, Player.InstanceID).Left < 4.6f)
        {
            UseAction(RPID.AeroIISeventhDawn, magnai, 1);
        }

        UseAction(RPID.StoneIVSeventhDawn, primaryTarget);

        if (Player.HPMP.CurMP < 5000)
        {
            UseAction(RPID.Aetherwell, Player);
        }
    }
}

class YshtolaAI(BossModule module) : QuestBattle.UnmanagedRotationComponent<AutoYshtola>(module);

class P1Hints(BossModule module) : BossComponent(module)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.FindStatus((uint)SID.Invincibility) != null)
            {
                e.Priority = AIHints.Enemy.PriorityInvincible;
            }

            // they do very little damage and sadu will raise them after a short delay, no point in attacking
            if (e.Actor.OID == (uint)OID.KhunShavar)
            {
                e.Priority = AIHints.Enemy.PriorityPointless;
            }
        }
    }
}

class P2Hints(BossModule module) : BossComponent(module)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        hints.PrioritizeTargetsByOID((uint)OID.Magnai, 1);
        hints.PrioritizeTargetsByOID((uint)OID.Daidukul, AIHints.Enemy.PriorityPointless);
    }
}

class SaduHeavensflameStates : StateMachineBuilder
{
    public SaduHeavensflameStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<P1Hints>()
            .ActivateOnEnter<DispellingWind>()
            .ActivateOnEnter<Epigraph>()
            .ActivateOnEnter<Whisper>()
            .ActivateOnEnter<Blizzard>()
            .ActivateOnEnter<Tornado>()
            .ActivateOnEnter<Epigraph1>()
            .Raw.Update = () => module.Enemies((uint)OID.Magnai).Count != 0;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 68683u, NameID = 6152u)]
public class SaduHeavensflame(WorldState ws, Actor primary) : BossModule(ws, primary, new(-223f, 519f), new ArenaBoundsCircle(20u))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var a in WorldState.Actors)
        {
            if (!a.IsAlly)
            {
                Arena.Actor(a);
            }
        }
    }
}

class MagnaiTheOlderStates : StateMachineBuilder
{
    public MagnaiTheOlderStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<P2Hints>()
            .ActivateOnEnter<Scales>()
            .ActivateOnEnter<FlatlandFury>()
            .ActivateOnEnter<FollowHien>()
            .ActivateOnEnter<ViolentEarth>()
            .ActivateOnEnter<WindChisel>()
            .ActivateOnEnter<YshtolaAI>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "xan (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.Quest, GroupID = 68683, NameID = 6153, PrimaryActorOID = (uint)OID.Magnai)]
public sealed class MagnaiTheOlder(WorldState ws, Actor primary) : BossModule(ws, primary, new(-186.572f, 550.737f), new ArenaBoundsCircle(19.5f));
