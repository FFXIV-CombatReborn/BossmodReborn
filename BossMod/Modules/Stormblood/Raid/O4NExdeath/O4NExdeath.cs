namespace BossMod.Stormblood.Raid.O4NExdeath;

public enum OID : uint
{
    Boss = 0x1E77, // R3.800
    Head = 0x1E78, // R4.550
    DeathlyVine = 0x1E79, // R4.200
    Helper = 0x18D6, // R0.500
    BlackHole = 0x1E7A, // R1.000
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    Doom = 9399, // Boss->self, 3.0s cast, range 80
    BlizzardIII = 9403, // Boss->self, 3.5s cast, single-target
    BlizzardIIIPuddle = 9404, // Helper->location, 3.5s cast, range 6 circle
    ThunderIII = 9405, // Boss->self, 5.0s cast, single-target, tankbuster
    ThunderIIISplash = 9406, // Helper->player, no cast, range 5 circle
    FireIII = 9401, // Boss->self, 3.5s cast, single-target
    FireIIISpread = 9402, // Helper->player, 4.0s cast, range 4 circle
    VoidFire = 9407, // Boss->self, 4.0s cast, range 80+R circle
    VoidThunder = 9409, // Boss->self, 5.0s cast, range 11+R circle
    VoidBlizzard = 9408, // Boss->self, 4.0s cast, range 80+R circle
    VacuumWave = 9400, // Boss->self, 4.0s cast, knockback 11
    TheDecisiveBattle = 9224, // Boss->self, 4.0s cast, single-target
    DecisiveMeteor = 9226, // Helper->self, 4.0s cast, range 40+R circle
    Collision = 9418, // Head->self, no cast, range 80+R circle
    ZombieBreath = 9419, // Head->self, 3.0s cast, range 20+R cone
    Clearout = 9420, // DeathlyVine->self, 7.5s cast, outward cone
    Holy = 9412, // Boss->self, 5.0s cast, single-target
    HolyStack = 9413, // Helper->player, 5.0s cast, range 6 circle
    Flare = 9410, // Boss->self, 5.0s cast, single-target
    FlareAOE = 9411, // Helper->player, 5.0s cast, range 80 circle, proximity
    Meteor = 9414, // Boss->self, 7.0s cast, raidwide
    MeteorEnrage = 9415, // Boss->self, 5.0s cast
    BlackHole = 9416, // Boss->self, 4.0s cast, range 80+R circle
    BlackSpark = 9417, // BlackHole->player, no cast, single-target
}

public enum SID : uint
{
    Doom = 910, // Boss->player, extra=0x0
    Pyretic = 960, // Boss->player, extra=0x0
    DeepFreeze = 3480, // Boss->player, extra=0x0
    VulnerabilityUp = 202, // ->player, extra=0x1/0x2
    LightningResistanceDown = 898, // Helper->player, extra=0x1/0x2
}

public enum IconID : uint
{
    Holy = 62, // player
    Flare = 87, // player
}

sealed class Doom(BossModule module) : BossComponent(module)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!actor.Class.CanEsuna())
        {
            return;
        }

        foreach (var member in Raid.WithoutSlot())
        {
            if (!member.IsDead && member.FindStatus((uint)SID.Doom) != null && member.PendingDispels.Count == 0)
            {
                hints.Add($"Cleanse {member.Name}!");
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        foreach (var (partySlot, member) in Raid.WithSlot())
        {
            if (!member.IsDead && member.FindStatus((uint)SID.Doom) != null)
            {
                hints.ShouldCleanse.Set(partySlot);
            }
        }
    }
}

sealed class BlizzardIII(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BlizzardIIIPuddle, 6);
sealed class FireIII(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.FireIIISpread, 4);
sealed class ThunderIII(BossModule module) : Components.SingleTargetCast(module, (uint)AID.ThunderIII);

sealed class ThunderIIISplash(BossModule module) : Components.GenericAOEs(module)
{
    private readonly AOEInstance[] _oneAOEInstance = new AOEInstance[1];
    private static readonly AOEShapeCircle Shape = new(5);
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (Module.PrimaryActor.CastInfo is not ActorCastInfo cast || cast.Action.ID != (uint)AID.ThunderIII)
        {
            return [];
        }

        var target = WorldState.Actors.Find(Module.PrimaryActor.TargetID);
        return target != null && target != actor ? _oneAOEInstance.Single(new(Shape, target.Position, activation: Module.CastFinishAt(cast))) : [];
    }
}

sealed class VoidThunder(BossModule module) : Components.SimpleAOEs(module, (uint)AID.VoidThunder, 14.8f); // 11 + boss radius

sealed class VoidElements(BossModule module) : Components.StayMove(module)
{
    private DateTime _moveUntil;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.VoidBlizzard)
        {
            Array.Fill(PlayerStates, new(Requirement.Move, Module.CastFinishAt(spell)));
            _moveUntil = Module.CastFinishAt(spell, 2);
        }
        else if (spell.Action.ID == (uint)AID.VoidFire)
        {
            Array.Fill(PlayerStates, new(Requirement.Stay, Module.CastFinishAt(spell, 3)));
        }
    }

    public override void Update()
    {
        if (_moveUntil == default || WorldState.CurrentTime < _moveUntil)
        {
            return;
        }

        _moveUntil = default;
        for (var i = 0; i < PlayerStates.Length; ++i)
        {
            if (PlayerStates[i].Requirement == Requirement.Move)
            {
                PlayerStates[i] = default;
            }
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Pyretic)
        {
            var state = new PlayerState(Requirement.Stay, status.ExpireAt, 1);
            SetState(Raid.FindSlot(actor.InstanceID), ref state);
        }
        else if (status.ID == (uint)SID.DeepFreeze)
        {
            ClearState(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Pyretic)
        {
            ClearState(Raid.FindSlot(actor.InstanceID), 1);
        }
    }
}

sealed class VacuumWave(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.VacuumWave, 11);
sealed class Holy(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Holy, (uint)AID.HolyStack, 6, 5.1f);

sealed class Flare(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeCircle(12), (uint)IconID.Flare, (uint)AID.FlareAOE, 5.1f, true)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (ActiveBaitsOn(actor).Count != 0 && (actor.Position - Arena.Center).LengthSq() < 17.5f * 17.5f)
        {
            hints.Add("Bait to the edge!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var baits = ActiveBaitsOn(actor);
        for (var i = 0; i < baits.Count; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(Arena.Center, 17.5f), baits[i].Activation);
        }
    }
}

sealed class Meteor(BossModule module) : Components.RaidwideCast(module, (uint)AID.Meteor);

sealed class Clearout(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Clearout, new AOEShapeCone(24.2f, 60.Degrees()));
sealed class MeteorEnrage(BossModule module) : Components.RaidwideCast(module, (uint)AID.MeteorEnrage, "Enrage");
sealed class BlackHoles(BossModule module) : Components.Voidzone(module, 4, GetVoidzones)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.BlackHole);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }

        var voidzones = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            var z = enemies[i];
            if (z.EventState != 7)
            {
                voidzones[index++] = z;
            }
        }
        return voidzones[..index];
    }
}

sealed class DecisiveBattle(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle Meteor = new(16);
    private static readonly AOEShapeCircle HeadHazard = new(6);
    private static readonly AOEShapeCone Breath = new(24.5f, 60.Degrees());
    private AOEInstance? _meteor;
    private AOEInstance? _head;
    private AOEInstance? _breath;
    private int _count;
    private readonly List<AOEInstance> _aoes = [with(3)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        if (_meteor is AOEInstance meteor)
        {
            _aoes.Add(meteor);
        }

        if (_head is AOEInstance head)
        {
            _aoes.Add(head);
        }

        if (_breath is AOEInstance breath)
        {
            _aoes.Add(breath);
        }

        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_count >= 2 && (_meteor != null || Module.PrimaryActor.CastInfo?.Action.ID == (uint)AID.TheDecisiveBattle))
        {
            hints.Add("Stand in the vine gap");
        }
        else if (_meteor != null)
        {
            hints.Add("Go to the edge");
        }
        else if (_breath != null)
        {
            hints.Add("Behind the head");
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.TheDecisiveBattle)
        {
            ++_count;
        }
        else if (spell.Action.ID == (uint)AID.DecisiveMeteor)
        {
            _meteor = new(Meteor, Arena.Center, activation: Module.CastFinishAt(spell));
        }
        else if (spell.Action.ID == (uint)AID.ZombieBreath)
        {
            _breath = new(Breath, caster.Position, spell.Rotation, Module.CastFinishAt(spell));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.DecisiveMeteor)
        {
            _meteor = null;
        }
        else if (spell.Action.ID == (uint)AID.Collision)
        {
            _head = new(HeadHazard, Arena.Center, activation: WorldState.FutureTime(5));
        }
        else if (spell.Action.ID == (uint)AID.ZombieBreath)
        {
            _breath = null;
            _head = null;
            ++NumCasts;
        }
    }
}

sealed class O4NExdeathStates : StateMachineBuilder
{
    public O4NExdeathStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Doom>()
            .ActivateOnEnter<BlizzardIII>()
            .ActivateOnEnter<FireIII>()
            .ActivateOnEnter<ThunderIII>()
            .ActivateOnEnter<ThunderIIISplash>()
            .ActivateOnEnter<VoidThunder>()
            .ActivateOnEnter<VoidElements>()
            .ActivateOnEnter<VacuumWave>()
            .ActivateOnEnter<Holy>()
            .ActivateOnEnter<Flare>()
            .ActivateOnEnter<Meteor>()
            .ActivateOnEnter<MeteorEnrage>()
            .ActivateOnEnter<Clearout>()
            .ActivateOnEnter<BlackHoles>()
            .ActivateOnEnter<DecisiveBattle>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 255, NameID = 6052)]
public sealed class O4NExdeath(WorldState ws, Actor primary) : BossModule(ws, primary, new(0, 0), new ArenaBoundsCircle(20));
