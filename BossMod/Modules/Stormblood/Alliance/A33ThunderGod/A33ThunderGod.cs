namespace BossMod.Stormblood.Alliance.A33ThunderGod;

class HallowedBolt(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _circle = new(15f);
    private static readonly AOEShapeDonut _donut = new(15f, 30f);
    private readonly List<(ulong ActorID, AOEShape Shape, WPos Origin, DateTime Activation)> _casts = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var count = _casts.Count;
        for (var i = 0; i < count; ++i)
        {
            var c = _casts[i];
            var hasEarlier = false;
            for (var j = 0; j < count; ++j)
            {
                if (i != j && c.Origin.InCircle(_casts[j].Origin, 2f) && _casts[j].Activation < c.Activation.AddSeconds(-0.5d))
                {
                    hasEarlier = true;
                    break;
                }
            }
            _aoes.Add(new(c.Shape, c.Origin, default, c.Activation, hasEarlier ? default : Colors.Danger, !hasEarlier));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        AOEShape? shape = spell.Action.ID switch
        {
            (uint)AID.HallowedBolt1 => _circle,
            (uint)AID.HallowedBolt2 => _donut,
            _ => null
        };
        if (shape != null)
        {
            _casts.Add((caster.InstanceID, shape, spell.LocXZ, Module.CastFinishAt(spell)));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.HallowedBolt1 or (uint)AID.HallowedBolt2)
        {
            RemoveCast(caster.InstanceID);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.HallowedBolt1 or (uint)AID.HallowedBolt2)
        {
            RemoveCast(caster.InstanceID);
        }
    }

    private void RemoveCast(ulong actorID)
    {
        for (var i = _casts.Count - 1; i >= 0; --i)
        {
            if (_casts[i].ActorID == actorID)
            {
                _casts.RemoveAt(i);
                break;
            }
        }
    }
}

class HallowedBoltStack(BossModule module) : Components.StackWithIcon(module, (uint)IconID.Icon62, (uint)AID.HallowedBolt5, 6f, 5.1d, 4);
class EphemeralDivineRuination(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeRect(70f, 3f), (uint)TetherID.Tether50, (uint)AID.DivineRuination3, (uint)OID.EphemeralKnight, 5.1d);
class CleansingStrike(BossModule module) : Components.RaidwideCast(module, (uint)AID.CleansingStrike, "Raidwide (1 HP + Doom - heal to full!)");
class Shadowblade(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Icon170, (uint)AID.Shadowblade2, 5f, 8.0d);

class ShadowbladePuddles(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<(WPos Origin, float Radius, int Ticks, DateTime Expire)> _puddles = [];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var count = _puddles.Count;
        for (var i = 0; i < count; ++i)
        {
            var p = _puddles[i];
            _aoes.Add(new(new AOEShapeCircle(p.Radius), p.Origin.Quantized(), default, p.Expire));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = _puddles.Count - 1; i >= 0; --i)
        {
            if (now >= _puddles[i].Expire)
            {
                _puddles.RemoveAt(i);
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Shadowblade2:
                _puddles.Add((caster.Position, 1f, 0, WorldState.FutureTime(21d)));
                break;
            case (uint)AID.Shadowblade3:
                var pos = caster.Position;
                for (var i = 0; i < _puddles.Count; ++i)
                {
                    var p = _puddles[i];
                    if (pos.InCircle(p.Origin, 2f))
                    {
                        var ticks = p.Ticks + 1;
                        var radius = MathF.Min(12f, 1f + ticks * 0.733f);
                        _puddles[i] = (p.Origin, radius, ticks, p.Expire);
                        break;
                    }
                }
                break;
            case (uint)AID.Shadowblade4:
                _puddles.Clear();
                break;
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID == (uint)OID.Actor1eaa54 && state == 0x00040008u)
        {
            var pos = actor.Position;
            for (var i = _puddles.Count - 1; i >= 0; --i)
            {
                if (pos.InCircle(_puddles[i].Origin, 2f))
                {
                    _puddles.RemoveAt(i);
                    break;
                }
            }
        }
    }
}

class CrushHelm(BossModule module) : BossComponent(module)
{
    private BitMask _targets;
    private DateTime _activation;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.CrushHelm1)
        {
            _activation = Module.CastFinishAt(spell, 1.1d);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.CrushHelm2)
        {
            var slot = Raid.FindSlot(spell.MainTargetID);
            if (slot >= 0)
            {
                _targets.Set(slot);
            }
        }
        else if (spell.Action.ID == (uint)AID.CrushHelm3)
        {
            _targets = default;
            _activation = default;
        }
    }

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_activation != default)
        {
            hints.Add("Tankbusters");
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_activation != default && _targets[slot])
        {
            hints.Add("Tankbuster on you!", false);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation != default && _targets != default)
        {
            hints.AddPredictedDamage(_targets, _activation, AIHints.PredictedDamageType.Tankbuster);
        }
    }
}
class CrushWeapon(BossModule module) : Components.StandardChasingAOEs(module, 6f, (uint)AID.CrushWeapon2, (uint)AID.CrushWeapon3, 5f, 0.75d, 4, true, (uint)IconID.Nox);
sealed class CrushAccessory(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeDonut donut = new(5f, 20f);
    private readonly List<AOEInstance> _aoes = [with(6)];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.CrushAccessory2)
        {
            _aoes.Add(new(donut, spell.LocXZ, default, Module.CastFinishAt(spell)));
        }
    }

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (state == 0x00040008u && actor.OID == (uint)OID.ArenaCollision && actor.Position.AlmostEqual(Arena.Center, 1f))
        {
            _aoes.Clear();
        }
    }

    public override void OnActorDeath(Actor actor)
    {
        if (_aoes.Count == 0 || actor.OID != (uint)OID.Icewolf)
        {
            return;
        }

        var wolves = Module.Enemies((uint)OID.Icewolf);
        var count = wolves.Count;
        for (var i = 0; i < count; ++i)
        {
            if (!wolves[i].IsDead)
            {
                return;
            }
        }
        _aoes.Clear();
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (_aoes.Count != 0 && _aoes[0].Activation <= WorldState.CurrentTime)
        {
            var count = _aoes.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_aoes[i].Check(actor.Position))
                {
                    hints.Add("Get off the ice!");
                    return;
                }
            }
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }
}
class CrushArmor(BossModule module) : Components.InterceptTetherStatus(module, (uint)AID.CrushArmor2, (uint)TetherID.Tether84, (uint)SID.PhysicalVulnerabilityUp2);
class Burst(BossModule module) : Components.RaidwideCast(module, (uint)AID.Burst);
class Adds(BossModule module) : Components.AddsMulti(module, [(uint)OID.EphemeralKnight, (uint)OID.Icewolf]);

class Duskblade(BossModule module) : Components.GenericTowers(module, (uint)AID.Duskblade)
{
    private static readonly WPos[] _towerPositions = [new(-609f, -584.4f), new(-591f, -584.4f), new(-582f, -600f), new(-618f, -600f), new(-591f, -615.6f), new(-609f, -615.6f)];

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Towers.Clear();
            var activation = Module.CastFinishAt(spell);
            for (var i = 0; i < _towerPositions.Length; ++i)
            {
                Towers.Add(new(_towerPositions[i], 3f, 3, 8, activation: activation));
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            Towers.Clear();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            Towers.Clear();
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Towers.Count > 0)
        {
            BitMask affected = default;
            var raid = Raid.WithSlot();
            for (var i = 0; i < raid.Length; ++i)
            {
                affected.Set(raid[i].Item1);
            }

            if (affected != default)
            {
                hints.AddPredictedDamage(affected, Towers[0].Activation, DamageType);
            }
        }
    }
}

class ColosseumArena(BossModule module) : BossComponent(module)
{
    private static readonly ArenaBoundsCircle _colosseumArena = new(35f);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Colosseum)
        {
            Arena.Bounds = _colosseumArena;
        }
        else if (spell.Action.ID == (uint)AID.BalanceAsunder2)
        {
            Arena.Bounds = A33ThunderGod.DefaultArena;
        }
    }
}

class BalanceAsunder(BossModule module) : Components.RaidwideInstant(module, (uint)AID.BalanceAsunder2, 10d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.BalanceAsunder1)
        {
            Activation = WorldState.FutureTime(Delay);
        }
    }
}

class TGHolySword(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _bolt = new(15f);
    private static readonly AOEShapeCircle _ruination = new(16f);
    private static readonly AOEShapeCircle _northswains = new(26f);
    private static readonly AOEShapeDonut _judgment = new(20f, 35f);
    private static readonly Angle[] _sword1Offsets = [30f.Degrees(), -90f.Degrees(), 150f.Degrees()];
    private static readonly Angle[] _sword2Offsets = [-30f.Degrees(), 90f.Degrees(), -150f.Degrees()];
    private static readonly Angle[] _sword3Offsets = [-30f.Degrees(), 30f.Degrees(), 90f.Degrees()];
    private static readonly Angle[] _sword4Offsets = [30f.Degrees(), -30f.Degrees(), -90f.Degrees()];
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        AddSwordAOEs(spell.Action.ID, spell.Rotation, Module.CastFinishAt(spell, 1d));
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.TGHolySword1 or (uint)AID.TGHolySword2 or (uint)AID.TGHolySword3 or (uint)AID.TGHolySword4)
        {
            _aoes.Clear();
            AddSwordAOEs(spell.Action.ID, spell.Rotation, WorldState.FutureTime(1d));
        }
    }

    private void AddSwordAOEs(uint aid, Angle rotation, DateTime activation)
    {
        switch (aid)
        {
            case (uint)AID.TGHolySword1:
                AddCircles(_bolt, _sword1Offsets, rotation, activation);
                break;
            case (uint)AID.TGHolySword2:
                AddCircles(_bolt, _sword2Offsets, rotation, activation);
                break;
            case (uint)AID.TGHolySword3:
                AddCircles(_ruination, _sword3Offsets, rotation, activation, 3.1d);
                break;
            case (uint)AID.TGHolySword4:
                AddCircles(_ruination, _sword4Offsets, rotation, activation, 3.1d);
                break;
            case (uint)AID.TGHolySword5:
                _aoes.Add(new(_northswains, Module.Center, default, activation.AddSeconds(-0.8d)));
                break;
            case (uint)AID.TGHolySword6:
                _aoes.Add(new(_judgment, Module.Center, default, activation.AddSeconds(-0.7d)));
                break;
        }
    }

    private void AddCircles(AOEShapeCircle shape, Angle[] offsets, Angle baseRot, DateTime activation, double delay = default)
    {
        for (var i = 0; i < offsets.Length; ++i)
        {
            _aoes.Add(new(shape, Module.Center + 25f * (baseRot + offsets[i]).ToDirection(), default, activation.AddSeconds(i * delay)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.HallowedBoltAOE2:
            case (uint)AID.DivineRuination1:
                var pos = caster.Position;
                for (var i = _aoes.Count - 1; i >= 0; --i)
                {
                    if (pos.InCircle(_aoes[i].Origin, 1f))
                    {
                        _aoes.RemoveAt(i);
                        break;
                    }
                }
                break;
            case (uint)AID.NorthswainsStrike:
            case (uint)AID.JudgmentBlade:
                _aoes.Clear();
                break;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 636, NameID = 7899, SortOrder = 3)]
public class A33ThunderGod(WorldState ws, Actor primary) : BossModule(ws, primary, new(-600f, -600f), DefaultArena)
{
    public static readonly ArenaBoundsCustom DefaultArena = new([new Circle(new(-612.5f, -578.349f), 10f), new Circle(new(-587.5f, -578.349f), 10f), new Circle(new(-575f, -600f), 10f), new Circle(new(-587.5f, -621.651f), 10f), new Circle(new(-612.5f, -621.651f), 10f), new Circle(new(-625f, -600f), 10f), new Donut(new(-600f, -600f), 20f, 26.5f)]);

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies((uint)OID.EphemeralKnight));
    }
}
