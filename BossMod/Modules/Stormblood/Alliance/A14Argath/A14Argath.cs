namespace BossMod.Stormblood.Alliance.A14Argath;

class CripplingBlow(BossModule module) : Components.SingleTargetCast(module, (uint)AID.CripplingBlow);
class Raidwides(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.DarkUltima, (uint)AID.FireIV, (uint)AID.UnholySacrifice, (uint)AID.Coldblood2]);
class ColdbloodDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Coldblood, new AOEShapeDonut(6f, 66f));
class ColdbloodProximity(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Coldblood2, 30f);
class GnawingDread(BossModule module) : Components.TemporaryMisdirection(module, (uint)AID.GnawingDread);
class CrushWeapon2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CrushWeapon2, 6f);
class Soulfix(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Soulfix, 12f);
class Heartless(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Heartless, new AOEShapeRect(61f, 5.5f));
class Unrelenting2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Unrelenting2, new AOEShapeCone(60.5f, 7.5f.Degrees()));
class SelfDetonate(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SelfDetonate, 7.6f);

class JudgmentBlade(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect _shape = new(5.5f, 5.5f, 5.5f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID != (uint)OID.JudgmentBladeTile)
        {
            return;
        }

        if (state == 0x00040008u)
        {
            var pos = actor.Position.Quantized();
            var count = _aoes.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].Origin.AlmostEqual(pos, 1f))
                {
                    return;
                }
            }
            _aoes.Add(new(_shape, pos, default, WorldState.CurrentTime));
        }
        else if (state == 0x00010040u)
        {
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (_aoes[i].Origin.AlmostEqual(actor.Position, 1f))
                {
                    _aoes.RemoveAt(i);
                }
            }
        }
    }
}

class Trepidation(BossModule module) : Components.GenericTowers(module)
{
    public override void OnActorEState(Actor actor, ushort state)
    {
        if (actor.OID != (uint)OID.TrepidationTower || state is not (0x000C or 0x0014))
        {
            return;
        }

        var pos = actor.Position.Quantized();
        var count = Towers.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Towers[i].Position.AlmostEqual(pos, 1f))
            {
                return;
            }
        }
        Towers.Add(new(pos, 5f, 1, 1, default, WorldState.FutureTime(9.7d)));
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.RailOfTheRat or (uint)AID.RailOfTheRooster)
        {
            ++NumCasts;
            for (var i = Towers.Count - 1; i >= 0; --i)
            {
                if (Towers[i].Position.AlmostEqual(caster.Position, 2f))
                {
                    Towers.RemoveAt(i);
                    break;
                }
            }
        }
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = Towers.Count - 1; i >= 0; --i)
        {
            if (now > Towers[i].Activation.AddSeconds(2d))
            {
                Towers.RemoveAt(i);
            }
        }
    }
}

class ShadeTether(BossModule module) : BossComponent(module)
{
    private readonly List<(Actor source, Actor target, bool enemyPair)> _tethers = [];

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (source.OID != (uint)OID.Shade || tether.ID is not ((uint)TetherID.Tether1 or (uint)TetherID.Tether17))
        {
            return;
        }

        if (WorldState.Actors.Find(tether.Target) is not { } target)
        {
            return;
        }

        var enemyPair = tether.ID == (uint)TetherID.Tether1;
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (s, t, ep) = _tethers[i];
            if (ep == enemyPair && (s == source && t == target || enemyPair && s == target && t == source))
            {
                return;
            }
        }
        _tethers.Add((source, target, enemyPair));
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID is not ((uint)TetherID.Tether1 or (uint)TetherID.Tether17))
        {
            return;
        }

        var enemyPair = tether.ID == (uint)TetherID.Tether1;
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (s, t, ep) = _tethers[i];
            if (ep == enemyPair && (s == source || enemyPair && t == source))
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        for (var i = _tethers.Count - 1; i >= 0; --i)
        {
            var (source, target, _) = _tethers[i];
            if (source.IsDeadOrDestroyed || target.IsDeadOrDestroyed)
            {
                _tethers.RemoveAt(i);
            }
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (source, target, _) = _tethers[i];
            Arena.AddLine(source.Position, target.Position, Colors.Danger);
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var separateWarn = false;
        var playerWarn = false;
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var (source, target, enemyPair) = _tethers[i];
            if (enemyPair)
            {
                if (source.TargetID == actor.InstanceID || target.TargetID == actor.InstanceID)
                {
                    separateWarn = true;
                }
            }
            else if (target == actor)
            {
                playerWarn = true;
            }
        }
        if (separateWarn)
        {
            hints.Add("Separate tethered Shades!");
        }

        if (playerWarn)
        {
            hints.Add("Shade tethered to you!", false);
        }
    }
}

class DivineCommandmentFlee(BossModule module) : Components.StayMove(module)
{
    private bool _truth;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MaskOfTruth)
        {
            _truth = true;
        }
        else if (spell.Action.ID == (uint)AID.MaskOfLies)
        {
            _truth = false;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.DivineCommandmentFlee && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < PlayerStates.Length)
        {
            PlayerStates[slot] = new(_truth ? Requirement.Move : Requirement.Stay, status.ExpireAt);
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.DivineCommandmentFlee && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < PlayerStates.Length)
        {
            PlayerStates[slot] = default;
        }
    }
}

class DivineCommandmentTurn(BossModule module) : Components.GenericGaze(module)
{
    private bool _truth;
    private readonly DateTime[] _activations = new DateTime[PartyState.MaxAllies];
    private readonly Eye[] _eyes = new Eye[1];

    public override ReadOnlySpan<Eye> ActiveEyes(int slot, Actor actor)
    {
        if (slot < 0 || slot >= _activations.Length || _activations[slot] == default)
        {
            return [];
        }

        _eyes[0] = new(Module.PrimaryActor.Position, _activations[slot], inverted: !_truth);
        return _eyes;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MaskOfTruth)
        {
            _truth = true;
        }
        else if (spell.Action.ID == (uint)AID.MaskOfLies)
        {
            _truth = false;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.DivineCommandmentTurn && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < _activations.Length)
        {
            _activations[slot] = status.ExpireAt;
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.DivineCommandmentTurn && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0 && slot < _activations.Length)
        {
            _activations[slot] = default;
        }
    }
}

class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Shade, (uint)OID.ShardOfEmptiness]);

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 281, NameID = 6925, SortOrder = 4)]
public class A14Argath(WorldState ws, Actor primary) : BossModule(ws, primary, new(106f, -386f), new ArenaBoundsSquare(25.5f))
{
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.Shade));
        Arena.Actors(Enemies((uint)OID.ShardOfEmptiness));
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            e.Priority = e.Actor.OID switch
            {
                (uint)OID.Boss => 0,
                _ => 1
            };
        }
    }
}
