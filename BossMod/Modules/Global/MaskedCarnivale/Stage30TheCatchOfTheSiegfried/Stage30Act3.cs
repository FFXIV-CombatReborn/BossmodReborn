namespace BossMod.Global.MaskedCarnivale.Stage30.Act3;

public enum OID : uint
{
    Boss = 0x2C6C, //R=2.0
    SiegfriedCloneIce = 0x2C6E, //R=2.0
    SiegfriedCloneWind = 0x2C6D, //R=2.0
    SiegfriedCloneFire = 0x2C6F, //R=2.0
    IceBoulder = 0x2CC6, // R=2.0
    FireVoidzone = 0x1E8D9B,
    Bomb = 0x2C68, // R=0.4
    Helper = 0x233C
}

public enum AID : uint
{
    MagicDrain = 18890, // Boss->self, 3.0s cast, single-target
    Teleport = 18848, // Boss/SiegfriedCloneIce/SiegfriedCloneWind/SiegfriedCloneFire->location, no cast, ???
    MagitekDecoy = 18850, // Boss->self, no cast, single-target, calls clone (Ice->Wind->Fire weakness)
    HyperdriveFirst = 18836, // Boss->location, 5.0s cast, range 5 circle
    SwiftsteelKB = 18842, // SiegfriedCloneIce/Boss->self, 5.0s cast, range 100 circle
    Swiftsteel1 = 18843, // Helper->location, 8.8s cast, range 4 circle
    Swiftsteel2 = 18844, // Helper->self, 8.8s cast, range 8-20 donut
    LawOfTheTorch1 = 18838, // Boss/SiegfriedCloneIce/SiegfriedCloneWind/SiegfriedCloneFire->self, 3.0s cast, range 34 20-degree cone
    LawOfTheTorch2 = 18839, // Helper->self, 3.0s cast, range 34 20-degree cone
    AnkleGraze = 18846, // Boss->player, 3.0s cast, single-target
    Hyperdrive = 18893, // Boss/SiegfriedCloneWind/SiegfriedCloneFire->self, no cast, single-target
    HyperdriveRest = 18837, // Helper->location, 2.5s cast, range 5 circle
    Sparksteel1 = 18840, // SiegfriedCloneWind/Boss->location, 3.0s cast, range 6 circle, spawns voidzone
    Sparksteel2 = 18841, // Helper->location, 4.0s cast, range 8 circle
    Sparksteel3 = 18897, // Helper->location, 6.0s cast, range 8 circle
    Shattersteel = 19027, // SiegfriedCloneFire/Boss->self, 5.0s cast, range 8 circle
    SphereShatter = 18986, // IceBoulder->self, no cast, range 10 circle
    MagitekExplosive = 18849, // Boss->self, 3.0s cast, single-target
    RubberBullet = 18847, // Boss->player, 4.0s cast, single-target
    Explosion = 18888 // Bomb->self, 3.5s cast, range 8 circle
}

public enum SID : uint
{
    MagitekField = 2166, // Boss->Boss, extra=0x64, reflects magic damage
    MagicVulnerabilityDown = 812, // Boss->Boss, extra=0x0, invulnerable to magic
    Bind = 564 // Boss->player, extra=0x0, dispellable
}

sealed class MagicDrain(BossModule module) : Components.CastHint(module, (uint)AID.MagicDrain, "Reflect magic damage for 30s");
sealed class Hyperdrive(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.HyperdriveFirst, (uint)AID.HyperdriveRest], 5f);
sealed class AnkleGraze(BossModule module) : Components.CastHint(module, (uint)AID.AnkleGraze, "Applies bind, prepare to use Excuviation!");

sealed class LawOfTheTorch(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.LawOfTheTorch1, (uint)AID.LawOfTheTorch2], new AOEShapeCone(34f, 10f.Degrees()));

sealed class SwiftsteelKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.SwiftsteelKB, 10f)
{
    private readonly Swiftsteel1 _aoe1 = module.FindComponent<Swiftsteel1>()!;
    private readonly Swiftsteel2 _aoe2 = module.FindComponent<Swiftsteel2>()!;

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        var aoes1 = CollectionsMarshal.AsSpan(_aoe1.Casters);
        var len1 = aoes1.Length;
        for (var i = 0; i < len1; ++i)
        {
            if (aoes1[i].Check(pos))
            {
                return true;
            }
        }
        var aoes2 = CollectionsMarshal.AsSpan(_aoe2.Casters);
        var len2 = aoes2.Length;
        for (var i = 0; i < len2; ++i)
        {
            if (aoes2[i].Check(pos))
            {
                return true;
            }
        }
        return !Arena.InBounds(pos);
    }
}

sealed class Swiftsteel1(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Swiftsteel1, 4f);
sealed class Swiftsteel2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Swiftsteel2, new AOEShapeDonut(8f, 20f));

sealed class SparksteelVoidzone(BossModule module) : Components.VoidzoneAtCastTarget(module, 6f, (uint)AID.Sparksteel1, GetVoidzones, 0.8d)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.FireVoidzone);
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

sealed class SparksteelAOE : Components.SimpleAOEGroupsByTimewindow
{
    public SparksteelAOE(BossModule module) : base(module, [(uint)AID.Sparksteel2, (uint)AID.Sparksteel3], 8f, expectedNumCasters: 8)
    {
        MaxDangerColor = 4;
    }
}

sealed class Shattersteel(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Shattersteel, 5f);
sealed class SphereShatter(BossModule module) : Components.GenericAOEs(module)
{
    private readonly AOEShapeCircle circle = new(10);
    private readonly List<AOEInstance> _aoes = [with(7)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.IceBoulder)
        {
            var pos = actor.Position.Quantized();
            _aoes.Add(new(circle, pos, default, WorldState.FutureTime(8.4d), shapeDistance: circle.Distance(pos, default)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.SphereShatter)
        {
            _aoes.Clear();
        }
    }
}

sealed class RubberBullet(BossModule module) : Components.GenericKnockback(module)
{
    private Knockback[] _kb = [];
    private readonly Explosion _aoe = module.FindComponent<Explosion>()!;

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        var aoes = CollectionsMarshal.AsSpan(_aoe.AOEs);
        var len = aoes.Length;
        for (var i = 0; i < len; ++i)
        {
            if (aoes[i].Check(pos))
            {
                return true;
            }
        }
        return !Arena.InBounds(pos);
    }

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => _kb;

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Bomb)
        {
            _kb = [new(Module.PrimaryActor.Position, 20f, WorldState.FutureTime(6.3d))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.RubberBullet)
        {
            _kb = [];
        }
    }
}

sealed class Explosion(BossModule module) : Components.GenericAOEs(module)
{
    private readonly AOEShapeCircle circle = new(8);
    public readonly List<AOEInstance> AOEs = [with(8)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(AOEs);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Bomb)
        {
            var pos = actor.Position.Quantized();
            AOEs.Add(new(circle, pos, default, WorldState.FutureTime(8.4d), shapeDistance: circle.Distance(pos, default)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Explosion)
        {
            AOEs.Clear();
        }
    }
}

sealed class Hints(BossModule module) : BossComponent(module)
{
    private bool shieldActive;
    private bool isBound;

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.MagitekField:
                shieldActive = true;
                break;
            case (uint)SID.Bind:
                isBound = true;
                break;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.MagitekField:
                shieldActive = false;
                break;
            case (uint)SID.Bind:
                isBound = false;
                break;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (shieldActive)
        {
            hints.Add($"{Module.PrimaryActor.Name} will reflect all magic damage!");
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (isBound)
        {
            hints.Add("You were bound! Cleanse it with Exuviation.");
        }
    }
}

sealed class Stage30Act3States : StateMachineBuilder
{
    public Stage30Act3States(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Hyperdrive>()
            .ActivateOnEnter<AnkleGraze>()
            .ActivateOnEnter<LawOfTheTorch>()
            .ActivateOnEnter<Swiftsteel1>()
            .ActivateOnEnter<Swiftsteel2>()
            .ActivateOnEnter<SwiftsteelKB>()
            .ActivateOnEnter<MagicDrain>()
            .ActivateOnEnter<SparksteelVoidzone>()
            .ActivateOnEnter<SparksteelAOE>()
            .ActivateOnEnter<SphereShatter>()
            .ActivateOnEnter<Shattersteel>()
            .ActivateOnEnter<Explosion>()
            .ActivateOnEnter<RubberBullet>()
            .ActivateOnEnter<Hints>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "Malediktus", GroupType = BossModuleInfo.GroupType.MaskedCarnivale, GroupID = 699u, NameID = 9245u, SortOrder = 3)]
public sealed class Stage30Act3(WorldState ws, Actor primary) : BossModule(ws, primary, Layouts.ArenaCenter, Layouts.CircleSmall)
{
    private readonly uint[] clones = [(uint)OID.SiegfriedCloneIce, (uint)OID.SiegfriedCloneWind, (uint)OID.SiegfriedCloneFire];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, clones, Colors.Object);
    }
}