namespace BossMod.Heavensward.Dungeon.D12LostCityOfAmdaporHard.D123Kuribu;

public enum OID : uint
{
    Boss = 0x14D3, // R=2.700
    Helper = 0xD25, // R=0.500
    HighPutto = 0x14D4, // R=1.200
    LowPutto = 0x14D5, // R=1.200
    RegenHeal = 0x1E9F53, // R=0.500
    RegenBleed = 0x1E9F54 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target

    Glory = 5604, // Boss->self, 3.0s cast, range 40+R 90.000-degree cone
    RegenNormal = 5596, // Boss->location, 3.0s cast, range 8 circle
    RegenReverse = 5597, // Boss->location, 3.0s cast, range 8 circle
    Transference = 5598, // Boss->location, no cast, single-target
    CureIVLight = 5599, // Boss->self, 8.0s cast, range 40 circle
    CureIVDark = 5600, // Boss->self, 6.0s cast, range 40 circle
    CureIIISelf = 5593, // Boss->self, 4.0s cast, range 10 circle
    CureIIIVisual = 5594, // Boss->self, 3.0s cast, single-target
    CureIII = 5595, // Helper->player, no cast, range 10 circle
    Reverse = 5592, // Boss->self, no cast, single-target
    DecoyHigh = 5601, // Boss->self, 2.0s cast, single-target
    DecoyLow = 5602 // Boss->self, 2.0s cast, single-target
}

public enum SID : uint
{
    SeedOfLife = 1015, // none->Boss, extra=0x1
    Reverse = 1013, // The effects of white magicks have been reversed from beneficial to corrupting.
    Rehabilitation = 279, // none->Boss/Helper, extra=0x0
    Bleeding = 320, // none->player/LowPutto, extra=0x0
    Prey = 904, // none->player, extra=0x0
    BleedingLowPutto = 940, // Sustaining damage over time.
    HealingPotencyDown = 1063 // none->player, extra=0x0
}

public enum IconID : uint
{
    CureIII = 74 // player->self
}

sealed class Glory(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Glory, new AOEShapeCone(42.7f, 45f.Degrees()));
sealed class CureIII(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.CureIII, (uint)AID.CureIII, 10f, 3.5d)
{
    public override void Update()
    {
        base.Update();
        if (Spreads.Count != 0 && (Module.PrimaryActor.IsDead || WorldState.CurrentTime > Spreads[0].Activation.AddSeconds(2d)))
        {
            Spreads.Clear();
        }
    }
}
sealed class CureIVDark(BossModule module) : Components.ProximityAOEs(module, (uint)AID.CureIVDark, 15f);

sealed class Puttos(BossModule module) : Components.AddsMulti(module, [(uint)OID.HighPutto, (uint)OID.LowPutto], 2)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill the Putto!");
        }
    }
}

sealed class RegenBleed(BossModule module) : Components.VoidzoneAtCastTarget(module, 8f, (uint)AID.RegenReverse, GetVoidzones, 0.2d)
{
    public static Actor[] GetVoidzones(BossModule module) => Active(module, (uint)OID.RegenBleed);

    public static Actor[] Active(BossModule module, uint oid)
    {
        var enemies = module.Enemies(oid);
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

sealed class RegenHeal(BossModule module) : BossComponent(module)
{
    private CureIVLight? _cureIV;

    private bool IsTank(Actor actor) => actor.InstanceID == Module.PrimaryActor.TargetID;

    private bool Relevant(Actor actor)
    {
        _cureIV ??= Module.FindComponent<CureIVLight>();
        return IsTank(actor) && _cureIV is not { Active: true };
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!Relevant(actor))
        {
            return;
        }
        var zones = RegenBleed.Active(Module, (uint)OID.RegenHeal);
        for (var i = 0; i < zones.Length; ++i)
        {
            if (Module.PrimaryActor.Position.InCircle(zones[i].Position, 8f))
            {
                hints.Add("Pull Kuribu out of the Regen circle!");
                return;
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!Relevant(actor))
        {
            return;
        }
        var zones = RegenBleed.Active(Module, (uint)OID.RegenHeal);
        for (var i = 0; i < zones.Length; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(zones[i].Position, 12f));
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var zones = RegenBleed.Active(Module, (uint)OID.RegenHeal);
        for (var i = 0; i < zones.Length; ++i)
        {
            Arena.ZoneCircle(zones[i].Position, 8f, Colors.FutureVulnerable);
        }
    }
}

sealed class CureIVLight(BossModule module) : Components.CastCounter(module, (uint)AID.CureIVLight)
{
    private Actor? _caster;

    public bool Active => _caster != null;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _caster = caster;
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _caster = null;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_caster != null)
        {
            hints.Add("Stand next to Kuribu to block Cure IV!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_caster != null)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(_caster.Position, 4f, 5f));
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_caster != null)
        {
            Arena.ZoneCircle(_caster.Position, 6f, Colors.SafeFromAOE);
        }
    }
}

sealed class D123KuribuStates : StateMachineBuilder
{
    public D123KuribuStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Glory>()
            .ActivateOnEnter<CureIII>()
            .ActivateOnEnter<CureIVDark>()
            .ActivateOnEnter<CureIVLight>()
            .ActivateOnEnter<Puttos>()
            .ActivateOnEnter<RegenBleed>()
            .ActivateOnEnter<RegenHeal>()
            .Raw.Update = () =>
            {
                var boss = module.PrimaryActor;
                return boss.IsDestroyed || boss.HPMP.CurHP <= 1u && !boss.IsTargetable && boss.FindStatus((uint)SID.SeedOfLife) == null;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 140, NameID = 4747)]
public sealed class D123Kuribu(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(232f, 428.8f), new(236.9f, 428.3f), new(240f, 427.3f), new(243f, 425.7f), new(247f, 422.6f), new(250.9f, 416.9f), new(252.1f, 413.5f),
        new(252.8f, 408.2f), new(252.5f, 404.5f), new(251.5f, 400.9f), new(249.8f, 397.5f), new(246.2f, 393.1f), new(243f, 390.9f), new(232f, 387.8f), new(228.1f, 388f), new(224.4f, 389.1f),
        new(219.4f, 392f), new(216.7f, 394.7f), new(214.5f, 397.7f), new(212.9f, 401.1f), new(211.9f, 404.6f), new(211.6f, 408.2f), new(211.9f, 411.8f), new(213.5f, 416.7f), new(216.1f, 421.1f),
        new(218.4f, 423.6f), new(224f, 427.1f), new(228.7f, 428.5f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);

    protected override void DrawEnemies(int pcSlot, Actor pc) => Arena.Actor(PrimaryActor, allowDeadAndUntargetable: true);
}
