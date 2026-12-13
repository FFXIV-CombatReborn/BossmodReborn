namespace BossMod.Heavensward.Dungeon.D14HullbreakerIsleHard.D142Ymir;

public enum OID : uint
{
    Boss = 0x1643, // R=3.000
    YmirIce = 0x1644, // R=3.000
    Icicle = 0x1645, // R=1.800
    Helper = 0x1679, // R=0.500
    Slime = 0x1EA0D7 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/YmirIce->player, no cast, single-target

    Submerge = 6113, // Boss/YmirIce->location, no cast, range 0 circle
    Emerge = 6114, // YmirIce/Boss->self, no cast, single-target
    HeadSnatch = 6123, // Boss->self, no cast, range 6+R ?-degree cone
    BlanketThunder = 6124, // Boss->self, 3.0s cast, range 40 circle
    LightningChain = 6125,
    ExcretionVisual = 6115, // Boss->self, no cast, single-target
    Excretion = 6116, // Helper->location, 3.0s cast, range 3 circle
    MegavoltVisual = 6118, // Boss->self, 7.0s cast, single-target
    Megavolt = 6117, // Helper->player, no cast, range 3 circle
    FlashFreeze = 6119, // YmirIce->self, 4.0s cast, range 40 circle
    IcebergVisual = 6120, // YmirIce->self, 5.0s cast, single-target
    Iceberg = 6121, // spread marker
    Shardstorm = 6122 // Icicle->self, 3.0s cast, range 15 circle
}

public enum SID : uint
{
    Fetters = 901, // none->player, extra=0x0
    ThinIce = 911, // none->player, extra=0x64
    LightningChain = 1077, // none->player, extra=0x0
    VulnerabilityUp = 64 // Icicle->player, extra=0x0
}

public enum IconID : uint
{
    Megavolt = 23, // player->self
    Iceberg = 67 // player->self
}

public enum TetherID : uint
{
    LightningChain = 50 // player->player
}

sealed class HeadSnatch(BossModule module) : Components.Cleave(module, (uint)AID.HeadSnatch, new AOEShapeCone(9f, 45f.Degrees()), [(uint)OID.Boss, (uint)OID.YmirIce]);
sealed class BlanketThunder(BossModule module) : Components.RaidwideCast(module, (uint)AID.BlanketThunder);
sealed class FlashFreeze(BossModule module) : Components.RaidwideCast(module, (uint)AID.FlashFreeze);
sealed class LightningChain(BossModule module) : Components.Chains(module, (uint)TetherID.LightningChain, (uint)AID.LightningChain);
sealed class Excretion(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Excretion, 3f);
sealed class Iceberg(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Iceberg, (uint)AID.Iceberg, 6f, 5.4d);
sealed class ThinIce(BossModule module) : Components.ThinIce(module, 10f, true, stopAtWall: true);

sealed class Megavolt(BossModule module) : BossComponent(module)
{
    private readonly List<Actor> _slimes = module.Enemies((uint)OID.Slime);
    private BitMask _targets;
    private DateTime _activation;
    private const float SlimeRadius = 2.5f;

    private List<Actor> ActiveSlimes()
    {
        var count = _slimes.Count;
        var result = new List<Actor>(count);
        for (var i = 0; i < count; ++i)
        {
            var s = _slimes[i];
            if (s.EventState != 7)
            {
                result.Add(s);
            }
        }
        return result;
    }

    private Actor? AssignedSlime(int slot)
    {
        var slimes = ActiveSlimes();
        foreach (var (s, p) in Raid.WithSlot())
        {
            if (!_targets[s] || p.FindStatus((uint)SID.Fetters) != null)
            {
                continue;
            }
            Actor? best = null;
            var bestDist = float.MaxValue;
            var count = slimes.Count;
            for (var i = 0; i < count; ++i)
            {
                var d = (slimes[i].Position - p.Position).LengthSq();
                if (d < bestDist)
                {
                    bestDist = d;
                    best = slimes[i];
                }
            }
            if (s == slot)
            {
                return best;
            }
            if (best != null)
            {
                slimes.Remove(best);
            }
        }
        return null;
    }

    public override void Update()
    {
        if (_targets != default && WorldState.CurrentTime > _activation.AddSeconds(3d))
        {
            _targets = default;
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.Megavolt)
        {
            _targets.Set(Raid.FindSlot(actor.InstanceID));
            _activation = WorldState.FutureTime(9.2d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Megavolt)
        {
            _targets.Clear(Raid.FindSlot(spell.MainTargetID));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_targets[slot] && actor.FindStatus((uint)SID.Fetters) == null)
        {
            hints.Add("Stand in a slime puddle!");
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor.FindStatus((uint)SID.Fetters) != null)
        {
            return;
        }
        if (_targets[slot])
        {
            if (AssignedSlime(slot) is Actor slime)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(slime.Position, 1.5f, 10f));
            }
            return;
        }
        var slimes = ActiveSlimes();
        var count = slimes.Count;
        for (var i = 0; i < count; ++i)
        {
            hints.AddForbiddenZone(new SDCircle(slimes[i].Position, SlimeRadius + 0.5f));
        }
        foreach (var (s, p) in Raid.WithSlot())
        {
            if (_targets[s] && s != slot)
            {
                hints.AddForbiddenZone(new SDCircle(p.Position, 3.5f), _activation);
            }
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        var slimes = ActiveSlimes();
        var count = slimes.Count;
        var color = _targets[pcSlot] ? Colors.SafeFromAOE : Colors.AOE;
        for (var i = 0; i < count; ++i)
        {
            Arena.ZoneCircle(slimes[i].Position, SlimeRadius, color);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        foreach (var (s, p) in Raid.WithSlot())
        {
            if (_targets[s])
            {
                Arena.AddCircleUnfilled(p.Position, 3f, Colors.Danger);
            }
        }
    }
}

sealed class Shardstorm(BossModule module) : Components.GenericAOEs(module, (uint)AID.Shardstorm)
{
    private readonly List<AOEInstance> _aoes = [];
    private static readonly AOEShapeCircle circle = new(15f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Icicle)
        {
            _aoes.Add(new(circle, actor.Position.Quantized(), default, WorldState.FutureTime(9.8d), actorID: actor.InstanceID));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            var count = _aoes.Count;
            var aoes = CollectionsMarshal.AsSpan(_aoes);
            for (var i = 0; i < count; ++i)
            {
                ref var aoe = ref aoes[i];
                if (aoe.ActorID == caster.InstanceID)
                {
                    aoe.Activation = Module.CastFinishAt(spell);
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Remove(caster);
        }
    }

    public override void OnActorDestroyed(Actor actor)
    {
        if (actor.OID == (uint)OID.Icicle)
        {
            Remove(actor);
        }
    }

    private void Remove(Actor actor)
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID == actor.InstanceID)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class D142YmirStates : StateMachineBuilder
{
    public D142YmirStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<HeadSnatch>()
            .ActivateOnEnter<BlanketThunder>()
            .ActivateOnEnter<FlashFreeze>()
            .ActivateOnEnter<LightningChain>()
            .ActivateOnEnter<Excretion>()
            .ActivateOnEnter<Iceberg>()
            .ActivateOnEnter<ThinIce>()
            .ActivateOnEnter<Megavolt>()
            .ActivateOnEnter<Shardstorm>()
            .Raw.Update = () => AnyDead(module, (uint)OID.Boss) || AnyDead(module, (uint)OID.YmirIce);
    }

    private static bool AnyDead(BossModule module, uint oid)
    {
        var enemies = module.Enemies(oid);
        var count = enemies.Count;
        for (var i = 0; i < count; ++i)
        {
            if (enemies[i].IsDead)
            {
                return true;
            }
        }
        return false;
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 172, NameID = 4911)]
public sealed class D142Ymir(WorldState ws, Actor primary) : BossModule(ws, primary, arena.Center, arena)
{
    private static readonly WPos[] vertices = [new(-80f, -104.1f), new(-76.4f, -103.7f), new(-72.8f, -104.3f), new(-71.2f, -105.1f), new(-67.2f, -108.7f), new(-66.2f, -110.2f),
        new(-65.8f, -112.1f), new(-63.4f, -114.4f), new(-61.6f, -117.3f), new(-62.1f, -119.2f), new(-61.4f, -120.7f), new(-61.4f, -129f), new(-61.6f, -130.7f), new(-64f, -133.2f),
        new(-66f, -138f), new(-69.9f, -141.5f), new(-76.5f, -143.6f), new(-80f, -143.3f), new(-83.2f, -142.3f), new(-90f, -141.3f), new(-93f, -139.5f), new(-94.1f, -138.1f),
        new(-97.1f, -135.9f), new(-99.7f, -133.2f), new(-98.8f, -130.8f), new(-99.5f, -114.9f), new(-98.2f, -113.5f), new(-96.1f, -112.7f), new(-94.2f, -109.8f), new(-88.7f, -105.3f),
        new(-87f, -104.8f), new(-85.1f, -104.9f), new(-81.8f, -103.9f)];
    private static readonly ArenaBoundsCustom arena = new([new PolygonCustom(vertices)]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(Enemies((uint)OID.Boss));
        Arena.Actors(Enemies((uint)OID.YmirIce));
    }
}
