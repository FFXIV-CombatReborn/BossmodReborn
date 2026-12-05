namespace BossMod.Stormblood.Raid.O1NAlteRoite;

sealed class Roar(BossModule module) : Components.RaidwideCast(module, (uint)AID.Roar);
sealed class ThinIce(BossModule module) : Components.ThinIce(module, 15f, true, (uint)SID.ThinIce, true);
sealed class Charybdis(BossModule module) : Components.RaidwideCast(module, (uint)AID.Charybdis);

sealed class ClampAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Clamp, new AOEShapeRect(9f + module.PrimaryActor.HitboxRadius, 5f));

sealed class TwinBoltTetheredBuster(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TwinBolt, hint: "Tankbuster! - Watch for Tethered Player!", AIHints.PredictedDamageType.Tankbuster);
sealed class TwinBoltAOE(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TwinBolt1, 5f);

sealed class ClampKB(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Clamp, 20f, kind: Kind.DirForward, shape: new AOEShapeRect(9f + module.PrimaryActor.HitboxRadius, 5f), stopAtWall: true);

abstract class OrbAwareKnockback(BossModule module, uint aid) : Components.GenericKnockback(module, aid, stopAtWall: true)
{
    protected const double OrbDangerWindow = 3.5d;
    protected readonly FireOrbs? Orbs = module.FindComponent<FireOrbs>();
    public Knockback? Source;
    private readonly Knockback[] _source = new Knockback[1];

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor) => Source is Knockback kb ? _source.Single(kb) : [];

    public override bool DestinationUnsafe(int slot, Actor actor, WPos pos)
    {
        if (Source is not Knockback kb)
        {
            return false;
        }
        return Orbs != null && Orbs.DangerousAt(pos, kb.Activation.AddSeconds(OrbDangerWindow));
    }
}

sealed class BreathWingKB(BossModule module) : OrbAwareKnockback(module, (uint)AID.BreathWing)
{
    private const float Distance = 8f;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Source = new(caster.Position, Distance, Module.CastFinishAt(spell, 1.1d), null, spell.Rotation, Kind.DirForward);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
        }
    }

    public override void Update()
    {
        if (Source is Knockback kb && WorldState.CurrentTime > kb.Activation.AddSeconds(0.5d))
        {
            Source = null;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Source is not Knockback kb || Orbs == null || IsImmune(slot, kb.Activation))
        {
            return;
        }
        var offset = Distance * kb.Direction.ToDirection();
        var before = kb.Activation.AddSeconds(OrbDangerWindow);
        var orbs = CollectionsMarshal.AsSpan(Orbs.Orbs);
        for (var i = 0; i < orbs.Length; ++i)
        {
            ref readonly var orb = ref orbs[i];
            if (orb.Explosion <= before)
            {
                hints.AddForbiddenZone(new SDCircle(orb.Position - offset, 8f), kb.Activation);
            }
        }
    }
}

sealed class DownburstKB(BossModule module) : OrbAwareKnockback(module, (uint)AID.Downburst)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Source = new(Arena.Center, 15f, Module.CastFinishAt(spell, 1.1d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Downburst2)
        {
            ++NumCasts;
            Source = null;
        }
    }
}

sealed class DownburstTornado(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle circle = new(5f);
    private AOEInstance[] _aoe = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Downburst)
        {
            _aoe = [new(circle, Arena.Center, default, Module.CastFinishAt(spell, 1.1d))];
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Downburst1)
        {
            ++NumCasts;
            _aoe = [];
        }
    }
}

sealed class BlazeLevinStackSpread(BossModule module) : Components.IconStackSpread(module, (uint)IconID.StackBlaze, (uint)IconID.LevinSpread, (uint)AID.Blaze, (uint)AID.Levinbolt1, 6f, 6f, 5d)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == SpreadIcon)
        {
            AddSpread(actor, WorldState.FutureTime(6.2d));
        }
        else
        {
            base.OnEventIcon(actor, iconID, targetID);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == SpreadAction)
        {
            if (Spreads.Count != 0)
            {
                NumFinishedSpreads += Spreads.Count;
                Spreads.Clear();
            }
        }
        else
        {
            base.OnEventCast(caster, spell);
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 252u, NameID = 5629u)]
public sealed class O1NAlteRoite(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(20f));
