namespace BossMod.Heavensward.Extreme.Ex2Bismarck;

sealed class BaleenBomb(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BaleenBomb, 5f);
sealed class LightningBolt(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightningBolt, 4f);
sealed class Thunderhead(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Thunderhead, 5f);
sealed class HowlingWing(BossModule module) : Components.SimpleAOEs(module, (uint)AID.HowlingWing, new AOEShapeRect(30f, 3f));
sealed class ExtremeWind(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ExtremeWind, 5f);
sealed class FallingSky(BossModule module) : Components.SimpleAOEs(module, (uint)AID.FallingSky, 5f);
sealed class DeathBlossom(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DeathBlossom, 5f);
sealed class RainStorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RainStorm, new AOEShapeDonut(6f, 50f));
sealed class CetaceanRage(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.CetaceanRageFirst, (uint)AID.CetaceanRage]);
sealed class PowerfulGust(BossModule module) : Components.SingleTargetCast(module, (uint)AID.PowerfulGust);
sealed class DryFin(BossModule module) : Components.Cleave(module, (uint)AID.DryFin, new AOEShapeCone(12.5f, 45f.Degrees()), [(uint)OID.Sosanuwa]);
sealed class WetFin(BossModule module) : Components.Cleave(module, (uint)AID.WetFin, new AOEShapeCone(12.5f, 45f.Degrees()), [(uint)OID.Ulsanuwa]);
sealed class FunnelCloud(BossModule module) : Components.Voidzone(module, 4.5f, static m => Components.Voidzone.AliveActors(m, (uint)OID.FunnelCloud));

sealed class PrimalTears(BossModule module) : Components.GenericAOEs(module, (uint)AID.PrimalTears)
{
    private static readonly AOEShapeCircle _shape = new(8f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [new(_shape, Ex2Bismarck.IslandCenter, default, Module.CastFinishAt(spell, 0.3d))];
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [];
        }
    }
}

sealed class SharpGust(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.SharpGust, 12f, kind: Kind.DirForward)
{
    private RelSimplifiedComplexPolygon _poly;
    private bool _polyInit;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count == 0)
        {
            return;
        }

        ref readonly var c = ref Casters.Ref(0);
        if (IsImmune(slot, c.Activation))
        {
            return;
        }

        if (!_polyInit)
        {
            _poly = Ex2Bismarck.DeckBounds.Shape.Offset(-1f);
            _polyInit = true;
        }
        hints.AddForbiddenZone(new SDKnockbackInComplexPolygonFixedDirection(Ex2Bismarck.DeckBounds.Center, 12f * c.Direction.ToDirection(), _poly), c.Activation);
    }
}

sealed class DeadWindWater(BossModule module) : BossComponent(module)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.WillOfTheWind) != null)
        {
            hints.Add("Will of the Wind: attack Ul'sanuwa (water), not So'sanuwa!", false);
        }
        else if (actor.FindStatus((uint)SID.WillOfTheWater) != null)
        {
            hints.Add("Will of the Water: attack So'sanuwa (wind), not Ul'sanuwa!", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var forbidden = actor.FindStatus((uint)SID.WillOfTheWind) != null ? (uint)OID.Sosanuwa : actor.FindStatus((uint)SID.WillOfTheWater) != null ? (uint)OID.Ulsanuwa : 0u;
        if (forbidden == 0u)
        {
            return;
        }

        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID == forbidden)
            {
                e.Priority = AIHints.Enemy.PriorityForbidden;
            }
        }
    }
}

sealed class SanuwaSeparation(BossModule module) : BossComponent(module)
{
    private const float MinDistance = 15f;

    private Actor? Dry => Ex2Bismarck.FirstAlive(Module, (uint)OID.Sosanuwa);
    private Actor? Wet => Ex2Bismarck.FirstAlive(Module, (uint)OID.Ulsanuwa);

    private static Actor? OtherSanuwa(Actor tank, Actor? dry, Actor? wet)
    {
        if (dry == null || wet == null)
        {
            return null;
        }

        return dry.TargetID == tank.InstanceID ? wet : wet.TargetID == tank.InstanceID ? dry : null;
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var dry = Dry;
        var wet = Wet;
        if (OtherSanuwa(actor, dry, wet) != null && (dry!.Tether.ID == (uint)TetherID.SanuwaLink || dry.Position.InCircle(wet!.Position, MinDistance)))
        {
            hints.Add("Pull the sanuwas apart!");
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        var dry = Dry;
        if (dry != null && Wet != null)
        {
            hints.Add(dry.Tether.ID == (uint)TetherID.SanuwaLink ? "Sanuwas linked: they take less damage!" : "Keep the sanuwas apart");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (OtherSanuwa(actor, Dry, Wet) is not Actor other)
        {
            return;
        }

        hints.AddForbiddenZone(new SDCircle(other.Position, MinDistance));
        if (hints.FindEnemy(other) is AIHints.Enemy e)
        {
            e.Priority = AIHints.Enemy.PriorityUndesirable;
            e.ShouldBeTanked = false;
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (OtherSanuwa(pc, Dry, Wet) is Actor other)
        {
            Arena.ZoneCircleOutline(other.Position, MinDistance, Colors.Danger);
        }
    }
}

sealed class Weather(BossModule module) : BossComponent(module)
{
    public enum Kind { None, Wind, Water, Thunder }
    public Kind Current;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Windcaller:
                Current = Kind.None;
                break;
            case (uint)AID.SharpGustVisual:
                Current = Kind.Wind;
                break;
            case (uint)AID.PrimalTears:
                Current = Kind.Water;
                break;
            case (uint)AID.LightningBoltVisual:
                Current = Kind.Thunder;
                break;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (Module.Enemies((uint)OID.VaporBubble).Exists(static b => !b.IsDead))
        {
            if (Current == Kind.Thunder)
            {
                hints.Add("Thunder: keep the Vapor Bubbles alive!");
            }
            else if (Current == Kind.Water)
            {
                hints.Add("Water: kill the Vapor Bubbles!");
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var priority = Current switch
        {
            Kind.Water => 3,
            Kind.Thunder => AIHints.Enemy.PriorityForbidden,
            _ => AIHints.Enemy.PriorityUndesirable
        };
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID == (uint)OID.VaporBubble)
            {
                e.Priority = priority;
            }
        }
    }
}

sealed class Writhe(BossModule module) : BossComponent(module)
{
    public bool Active;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Writhe:
                Active = true;
                break;
            case (uint)AID.Shrug:
                Active = false;
                break;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Active && actor.FindStatus((uint)SID.Whaleback) != null)
        {
            hints.Add("Bismarck is shaking: get off its back now!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Active)
        {
            hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.Sprint), actor, ActionQueue.Priority.High);
        }
    }
}

sealed class Whaleback(BossModule module) : BossComponent(module)
{
    private static readonly WPos _backCenter = new(6f, -6f);

    private bool ShellUp => (Ex2Bismarck.AnyTargetable(Module, (uint)OID.ChitinCarapace) || Ex2Bismarck.AnyTargetable(Module, (uint)OID.Corona)) && !(Module.FindComponent<Writhe>()?.Active ?? false);

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Whaleback) == null && ShellUp)
        {
            hints.Add("Get on Bismarck's back!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor.FindStatus((uint)SID.Whaleback) == null && ShellUp)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(_backCenter, 5f));
        }
    }
}

sealed class DeckArena(BossModule module) : BossComponent(module)
{
    public override void Update()
    {
        var shellUp = false;
        var chains = Module.Enemies((uint)OID.Dragonkiller);
        for (var i = 0; i < chains.Count; ++i)
        {
            if (chains[i].Tether.ID != 0)
            {
                shellUp = true;
                break;
            }
        }
        if (Module.FindComponent<Writhe>()?.Active ?? false)
        {
            shellUp = false;
        }

        var bounds = shellUp ? Ex2Bismarck.ShellBounds : Ex2Bismarck.DeckBounds;
        if (!ReferenceEquals(Arena.Bounds, bounds))
        {
            Arena.Bounds = bounds;
            Arena.Center = bounds.Center;
        }
    }
}

sealed class Interactables(BossModule module) : BossComponent(module)
{
    private readonly Dictionary<ulong, ulong> _gunners = [];
    private readonly List<Actor> _cannons = [];
    private readonly List<Actor> _party = [];
    private readonly List<ulong> _stale = [];

    private List<Actor> Cannons()
    {
        _cannons.Clear();
        AddTargetable(_cannons, (uint)OID.DragonkillerNorth);
        AddTargetable(_cannons, (uint)OID.DragonkillerSouth);
        _cannons.Sort(static (a, b) => a.InstanceID.CompareTo(b.InstanceID));
        return _cannons;
    }

    private void AddTargetable(List<Actor> list, uint oid)
    {
        var actors = Module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (actors[i].IsTargetable)
            {
                list.Add(actors[i]);
            }
        }
    }

    private Actor? FirstTargetable(uint oid)
    {
        var actors = Module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (actors[i].IsTargetable)
            {
                return actors[i];
            }
        }
        return null;
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (FirstTargetable((uint)OID.FieldGeneratorSwitch) != null)
        {
            hints.Add("Use the field generator!");
        }

        if (FirstTargetable((uint)OID.DragonkillerNorth) != null || FirstTargetable((uint)OID.DragonkillerSouth) != null)
        {
            hints.Add("Fire the Dragonkiller cannons within 10s!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        _party.Clear();
        var raid = Raid.WithoutSlot();
        for (var i = 0; i < raid.Length; ++i)
        {
            if (!raid[i].IsDead)
            {
                _party.Add(raid[i]);
            }
        }
        var cannons = Cannons();

        _stale.Clear();
        foreach (var k in _gunners.Keys)
        {
            var found = false;
            for (var i = 0; i < cannons.Count; ++i)
            {
                if (cannons[i].InstanceID == k)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                _stale.Add(k);
            }
        }
        for (var i = 0; i < _stale.Count; ++i)
        {
            _gunners.Remove(_stale[i]);
        }

        if (cannons.Count != 0)
        {
            if (_party.Count <= 1)
            {
                Actor? nearest = null;
                var best = float.MaxValue;
                for (var i = 0; i < cannons.Count; ++i)
                {
                    var d = actor.DistanceToHitbox(cannons[i]);
                    if (d < best)
                    {
                        best = d;
                        nearest = cannons[i];
                    }
                }
                hints.InteractWithTarget = nearest;
                if (cannons.Count == 1)
                {
                    hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.Sprint), actor, ActionQueue.Priority.High);
                }

                return;
            }

            for (var c = 0; c < cannons.Count; ++c)
            {
                var cannon = cannons[c];
                if (_gunners.TryGetValue(cannon.InstanceID, out var id) && PartyContains(id))
                {
                    continue;
                }

                Actor? gunner = null;
                var best = float.MaxValue;
                for (var i = 0; i < _party.Count; ++i)
                {
                    var p = _party[i];
                    if (_gunners.ContainsValue(p.InstanceID))
                    {
                        continue;
                    }

                    var d = cannon.DistanceToHitbox(p);
                    if (d < best)
                    {
                        best = d;
                        gunner = p;
                    }
                }
                if (gunner != null)
                {
                    _gunners[cannon.InstanceID] = gunner.InstanceID;
                }
            }
            for (var c = 0; c < cannons.Count; ++c)
            {
                var cannon = cannons[c];
                if (_gunners.TryGetValue(cannon.InstanceID, out var id) && id == actor.InstanceID)
                {
                    hints.InteractWithTarget = cannon;
                    hints.ActionsToExecute.Push(ActionID.MakeSpell(ClassShared.AID.Sprint), actor, ActionQueue.Priority.High);
                    break;
                }
            }
        }
        else if (_party.Count <= 1 && FirstTargetable((uint)OID.FieldGeneratorSwitch) is Actor generator)
        {
            hints.InteractWithTarget = generator;
        }
    }

    private bool PartyContains(ulong id)
    {
        for (var i = 0; i < _party.Count; ++i)
        {
            if (_party[i].InstanceID == id)
            {
                return true;
            }
        }
        return false;
    }
}

sealed class BismarckAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.LanmaiiVundu, (uint)OID.VukmaiiVundu, (uint)OID.Sosanuwa, (uint)OID.Ulsanuwa,
(uint)OID.ChitinCarapace, (uint)OID.Corona], 1)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        hints.PrioritizeTargetsByOID((uint)OID.NatmaiiVundu, 2);
    }
}

sealed class Ex2BismarckStates : StateMachineBuilder
{
    public Ex2BismarckStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Writhe>()
            .ActivateOnEnter<DeckArena>()
            .ActivateOnEnter<BaleenBomb>()
            .ActivateOnEnter<LightningBolt>()
            .ActivateOnEnter<Thunderhead>()
            .ActivateOnEnter<HowlingWing>()
            .ActivateOnEnter<ExtremeWind>()
            .ActivateOnEnter<FallingSky>()
            .ActivateOnEnter<DeathBlossom>()
            .ActivateOnEnter<RainStorm>()
            .ActivateOnEnter<PrimalTears>()
            .ActivateOnEnter<SharpGust>()
            .ActivateOnEnter<CetaceanRage>()
            .ActivateOnEnter<PowerfulGust>()
            .ActivateOnEnter<DryFin>()
            .ActivateOnEnter<WetFin>()
            .ActivateOnEnter<DeadWindWater>()
            .ActivateOnEnter<SanuwaSeparation>()
            .ActivateOnEnter<FunnelCloud>()
            .ActivateOnEnter<Weather>()
            .ActivateOnEnter<Interactables>()
            .ActivateOnEnter<Whaleback>()
            .ActivateOnEnter<BismarckAdds>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 89u, NameID = 3649u)]
public sealed class Ex2Bismarck(WorldState ws, Actor primary) : BossModule(ws, primary, DeckBounds.Center, DeckBounds)
{
    public static readonly WPos IslandCenter = new(-15f, default);

    private static readonly WPos[] _deck = [
        new(-15f, 19.1f), new(-11.7f, 18.5f), new(-9.9f, 13.9f), new(-5.7f, 16.2f), new(-3.1f, 14.2f), new(-1.7f, 11.2f), new(-1f, 8.1f), new(-0.7f, 5.2f),
        new(-3f, 2.1f), new(-2.6f, default), new(-0.5f, -2.6f), new(-1.5f, -4.9f), new(-1.1f, -8f), new(-2.1f, -10.8f), new(-3.9f, -13.3f), new(-6.4f, -14.8f),
        new(-9.1f, -16.3f), new(-12f, -17.1f), new(-15f, -17.9f), new(-18f, -17f), new(-21.3f, -17.3f), new(-24.2f, -16f), new(-26.7f, -14f), new(-27.7f, -10.6f),
        new(-28.3f, -7.7f), new(-29.3f, -5.2f), new(-29.7f, -2.6f), new(-30.1f, default), new(-30.7f, 2.8f), new(-30f, 5.4f), new(-28.5f, 7.8f), new(-26.7f, 9.8f),
        new(-25.2f, 12.2f), new(-23.3f, 14.3f), new(-21f, 16.5f), new(-18.3f, 18.5f)];
    private static readonly WPos[] _back = [new(-3f, -24f), new(10f, -24f), new(14f, -20f), new(15f, -10f), new(16f, -2f), new(14f, 6f), new(10f, 10f),
        new(4f, 10f), new(1f, 4f), new(-1f, -4f), new(-5f, -6f), new(-5f, -16f)];

    public static readonly ArenaBoundsCustom DeckBounds = new([new PolygonCustom(_deck)]);
    public static readonly ArenaBoundsCustom ShellBounds = new([new PolygonCustom(_deck), new PolygonCustom(_back)]);

    public static Actor? FirstAlive(BossModule module, uint oid)
    {
        var actors = module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (!actors[i].IsDead)
            {
                return actors[i];
            }
        }
        return null;
    }

    public static bool AnyTargetable(BossModule module, uint oid)
    {
        var actors = module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            if (actors[i].IsTargetable)
            {
                return true;
            }
        }
        return false;
    }

    protected override bool CheckPull()
    {
        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            if (party[i].InCombat)
            {
                return true;
            }
        }
        return false;
    }
}
