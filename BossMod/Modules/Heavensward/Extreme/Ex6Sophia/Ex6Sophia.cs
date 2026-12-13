namespace BossMod.Heavensward.Extreme.Ex6Sophia;

sealed class ThunderDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderDonut, new AOEShapeDonut(5f, 20f));
sealed class ExecuteDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ExecuteDonut, new AOEShapeDonut(5f, 20f));
sealed class Aero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Aero, 10f);
sealed class ExecuteAero(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ExecuteAero, 10f);
sealed class ThunderCone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ThunderCone, new AOEShapeCone(20f, 45f.Degrees()));
sealed class ExecuteCone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ExecuteCone, new AOEShapeCone(20f, 45f.Degrees()));
sealed class LightDewShort(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightDewShort, new AOEShapeRect(55f, 9f));
sealed class LightDewLong(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LightDewLong, new AOEShapeRect(55f, 9f));
sealed class Onrush(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Onrush, new AOEShapeRect(55f, 8f));
sealed class Cintamani(BossModule module) : Components.CastCounter(module, (uint)AID.Cintamani);
sealed class QuasarProximity(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.QuasarProximity1, (uint)AID.QuasarProximity2], 15f);

sealed class Gnosis(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Gnosis, 25f)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Casters.Count != 0)
        {
            var kb = Casters[0];
            hints.AddForbiddenZone(new SDKnockbackInAABBRectAwayFromOrigin(Arena.Center, kb.Origin, kb.Distance, Ex6Sophia.SafeHalfWidth, Ex6Sophia.SafeHalfHeight), kb.Activation);
        }
    }
}

sealed class OnrushPrediction(BossModule module) : Components.GenericAOEs(module, (uint)AID.Onrush)
{
    private static readonly AOEShapeRect _shape = new(55f, 8f);
    private AOEInstance[] _aoe = [];
    private bool _armed = true;

    public override bool KeepOnPhaseChange => true;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void Update()
    {
        var boss = Module.PrimaryActor;
        if (boss.IsTargetable)
        {
            _armed = true;
            _aoe = [];
            return;
        }
        if (_armed && _aoe.Length == 0 && Math.Abs(boss.Position.X - Arena.Center.X) > 18f)
        {
            _aoe = [new(_shape, (boss.Position - 3f * boss.Rotation.ToDirection()).Quantized(), boss.Rotation, WorldState.FutureTime(5.1d))];
            _armed = false;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            _aoe = [];
        }
    }
}

sealed class LightDewPrediction(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _shape = new(55f, 9f);
    private AOEInstance[] _aoe = [];
    private DateTime _pending;

    public override bool KeepOnPhaseChange => true;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _aoe;

    public override void Update()
    {
        if (_pending == default)
        {
            return;
        }

        if (WorldState.CurrentTime > _pending.AddSeconds(1d))
        {
            _pending = default;
            _aoe = [];
            return;
        }
        if (_aoe.Length == 0 && Module.Enemies((uint)OID.Barbelo) is var barbelo && barbelo.Count != 0)
        {
            var b = barbelo[0];
            if (Math.Abs(b.Position.Z - Arena.Center.Z) > 13f)
            {
                _aoe = [new(_shape, (b.Position - 3.1f * b.Rotation.ToDirection()).Quantized(), b.Rotation, _pending)];
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.RemoveLowerHead:
                _pending = WorldState.FutureTime(6.2d);
                break;
            case (uint)AID.Quasar2:
                _pending = WorldState.FutureTime(11.3d);
                break;
            case (uint)AID.RestoreLowerHead:
                _pending = default;
                _aoe = [];
                break;
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.LightDewShort or (uint)AID.LightDewLong or (uint)AID.Gnosis)
        {
            _pending = default;
            _aoe = [];
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 184u, NameID = 5199u)]
public sealed class Ex6Sophia(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsRect(20f, 15f))
{
    public const float SafeHalfWidth = 19.5f;
    public const float SafeHalfHeight = 14.5f;
}
