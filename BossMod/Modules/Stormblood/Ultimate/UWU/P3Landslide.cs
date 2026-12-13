namespace BossMod.Stormblood.Ultimate.UWU;

// in p3, landslide is baited on a random (?) target (rotation phi for main cast); helpers cast their casts at phi +- 45 and phi +- 135
// if boss is awakened, these 5 landslides are followed by another 5 landslides at phi +- 22.5, phi +- 90 and phi + 180; there is no point predicting them, since corresponding casts start almost immediately (<0.1s)
// in p4, landslides are cast at predetermined angles (ultimate predation, ???)
abstract class LandslideBase(BossModule module) : Components.GenericAOEs(module)
{
    public bool Awakened;
    public DateTime PredictedActivation;
    protected Actor? PredictedSource;
    private readonly List<AOEInstance> _aoes = [with(5)];

    public static readonly AOEShapeRect ShapeBoss = new(44.55f, 3f, 4.55f);
    public static readonly AOEShapeRect ShapeHelper = new(40.5f, 3f, 0.5f); // difference is only in hitbox radius

    public bool CastsActive => _aoes.Count > 0;

    private AOEInstance[] _aoesBuffer = [];
    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (PredictedSource != null)
        {
            var aoesLen = 5;
            if (_aoesBuffer.Length < aoesLen)
            {
                _aoesBuffer = new AOEInstance[aoesLen];
            }

            var aoes = _aoesBuffer;
            var predPos = PredictedSource.Position;
            var predRot = PredictedSource.Rotation;
            aoes[0] = new(ShapeBoss, predPos, predRot, PredictedActivation);
            aoes[1] = new(ShapeHelper, predPos, predRot + 45f.Degrees(), PredictedActivation);
            aoes[2] = new(ShapeHelper, predPos, predRot - 45f.Degrees(), PredictedActivation);
            aoes[3] = new(ShapeHelper, predPos, predRot + 135f.Degrees(), PredictedActivation);
            aoes[4] = new(ShapeHelper, predPos, predRot - 135f.Degrees(), PredictedActivation);
            return aoes.AsSpan(0, aoesLen);
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.LandslideBoss or (uint)AID.LandslideBossAwakened or (uint)AID.LandslideHelper or (uint)AID.LandslideHelperAwakened or (uint)AID.LandslideUltima or (uint)AID.LandslideUltimaHelper)
        {
            _aoes.Add(new(new AOEShapeRect(40f + caster.HitboxRadius, 3f), spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
            PredictedSource = null;
            if (spell.Action.ID == (uint)AID.LandslideBossAwakened)
            {
                Awakened = true;
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.LandslideBoss or (uint)AID.LandslideBossAwakened or (uint)AID.LandslideHelper or (uint)AID.LandslideHelperAwakened or (uint)AID.LandslideUltima or (uint)AID.LandslideUltimaHelper)
        {
            var count = _aoes.Count;
            var id = caster.InstanceID;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].ActorID == id)
                {
                    _aoes.RemoveAt(i);
                    break;
                }
            }
            ++NumCasts;
            if (spell.Action.ID == (uint)AID.LandslideBoss)
            {
                PredictedActivation = WorldState.FutureTime(2d); // used if boss wasn't awakened when it should've been
            }
        }
    }
}

sealed class Landslide(BossModule module) : LandslideBase(module);
sealed class P3Landslide(BossModule module) : LandslideBase(module)
{
    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);

        // before the bait: stay on titan's hitbox edge, going into the boss gives us unfavorable odds
        if (NumCasts == 0 && PredictedSource == null && !CastsActive && ((UWU)Module).Titan() is { } titan && titan.TargetID != actor.InstanceID)
        {
            var src = titan.Position;
            var r = titan.HitboxRadius + 3f + actor.HitboxRadius;
            var inner = r - 1f;
            hints.GoalZones.Add(p => p.InDonut(src, inner, r) ? 0.1f : 0f);
        }
    }
}

sealed class P4Landslide(BossModule module) : LandslideBase(module)
{
    public override void OnActorPlayActionTimelineEvent(Actor actor, ushort id)
    {
        if (actor.OID == (uint)OID.Titan && id == 0x1E43)
        {
            PredictedSource = actor;
            PredictedActivation = WorldState.FutureTime(8.1d);
        }
    }
}
