namespace BossMod.Heavensward.Savage.A8SBurdenOfTheSon;

sealed class PerpetualRay(BossModule module) : Components.SingleTargetCast(module, (uint)AID.PerpetualRay);
sealed class SeedOfTheSky(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SeedOfTheSky, 5f);
sealed class MegaBeamOnslaughter(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MegaBeamOnslaughter, new AOEShapeRect(76.4f, 3f));
sealed class MegaBeam(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MegaBeam, new AOEShapeRect(75.4f, 3f));

sealed class HundredMegatonzeShock(BossModule module) : Components.GenericAOEs(module, (uint)AID.HundredMegatonzeShock)
{
    private static readonly AOEShapeCircle _circle = new(15f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.HundredMegatonzeShockTelegraph)
        {
            _aoes.Add(new(_circle, spell.LocXZ, default, Module.CastFinishAt(spell, 1.1d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.HundredMegatonzeShock)
        {
            _aoes.Clear();
            ++NumCasts;
        }
    }
}

sealed class MindBlast(BossModule module) : Components.CastInterruptHint(module, (uint)AID.MindBlast);
sealed class MindBlastRaidwide(BossModule module) : Components.RaidwideCast(module, (uint)AID.MindBlast);
sealed class BioArithmeticks(BossModule module) : Components.RaidwideCast(module, (uint)AID.BioArithmeticks);
sealed class ElementalJammer(BossModule module) : Components.RaidwideCast(module, (uint)AID.ElementalJammer);
sealed class SuperCyclone(BossModule module) : Components.RaidwideCast(module, (uint)AID.SuperCyclone);
sealed class SuperCycloneKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.SuperCyclone, 20f, stopAtWall: true);
sealed class UltraFlash(BossModule module) : Components.CastHint(module, (uint)AID.UltraFlash, "Line of sight: hide behind one of Onslaughter's legs!", true);
sealed class SelfDetonateVortexer(BossModule module) : Components.CastHint(module, (uint)AID.SelfDetonateVortexer, "Enrage!", true);
sealed class SelfDetonateBrawler(BossModule module) : Components.CastHint(module, (uint)AID.SelfDetonateBrawler, "Enrage!", true);

sealed class EarthMissile(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EarthMissile, 5f);
sealed class IceMissile(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.IceMissile, (uint)AID.IceMissile, 6f, 5.1d);
sealed class Supercharge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Supercharge, new AOEShapeRect(72.25f, 2.5f));
sealed class EyeOfTheChakram(BossModule module) : Components.SimpleAOEs(module, (uint)AID.EyeOfTheChakram, new AOEShapeRect(73f, 3f));
sealed class Minefield(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.Minefield, (uint)AID.HiddenMinefield], 5f);

sealed class Enumeration(BossModule module) : Components.UniformStackSpread(module, 5f, default)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID is (uint)IconID.Enumeration2 or (uint)IconID.Enumeration3 or (uint)IconID.Enumeration4)
        {
            AddStack(actor, WorldState.FutureTime(5.1d));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Enumeration)
        {
            var count = Stacks.Count;
            var pos = caster.Position;
            var closest = -1;
            var minDistSq = float.MaxValue;
            for (var i = 0; i < count; ++i)
            {
                var distSq = (Stacks[i].Target.Position - pos).LengthSq();
                if (distSq < minDistSq)
                {
                    minDistSq = distSq;
                    closest = i;
                }
            }
            if (closest >= 0)
            {
                Stacks.RemoveAt(closest);
            }
        }
    }
}

sealed class Mirage(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Mirage, (uint)AID.Mirage, 5f, 5.1d)
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Mirage)
        {
            Spreads.Clear();
        }
    }
}

sealed class MirageGaze(BossModule module) : Components.GenericGaze(module)
{
    private readonly List<(Eye eye, ulong target)> _eyes = [];
    private readonly List<Eye> _buffer = [];

    public override ReadOnlySpan<Eye> ActiveEyes(int slot, Actor actor)
    {
        _buffer.Clear();
        var count = _eyes.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = _eyes[i];
            if (e.target == actor.InstanceID)
            {
                _buffer.Add(e.eye);
            }
        }
        return CollectionsMarshal.AsSpan(_buffer);
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        if (id is (uint)AID.Blinder or (uint)AID.PowerTackle)
        {
            _eyes.Add((new(caster.Position, Module.CastFinishAt(spell), inverted: id == (uint)AID.PowerTackle, actorID: caster.InstanceID), spell.TargetID));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.Blinder or (uint)AID.PowerTackle)
        {
            var count = _eyes.Count;
            var id = caster.InstanceID;
            for (var i = 0; i < count; ++i)
            {
                if (_eyes[i].eye.ActorID == id)
                {
                    _eyes.RemoveAt(i);
                    return;
                }
            }
        }
    }
}

sealed class BrawlerAttachment(BossModule module) : Components.GenericBaitAway(module, damageType: AIHints.PredictedDamageType.Tankbuster)
{
    private static readonly AOEShapeRect _shape = new(72.25f, 8f);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Attachment:
                if (WorldState.Actors.Find(caster.TargetID) is Actor target)
                {
                    CurrentBaits.Add(new(caster, target, _shape, WorldState.FutureTime(6.1d)));
                }
                break;
            case (uint)AID.SingleBuster:
            case (uint)AID.DoubleBuster:
            case (uint)AID.RocketDrill:
            case (uint)AID.DoubleDrillCrush:
                var count = CurrentBaits.Count;
                for (var i = 0; i < count; ++i)
                {
                    if (CurrentBaits[i].Source == caster)
                    {
                        CurrentBaits.RemoveAt(i);
                        ++NumCasts;
                        break;
                    }
                }
                break;
        }
    }
}

sealed class SteamGasket(BossModule module) : Components.GenericAOEs(module, (uint)AID.Explosion)
{
    private static readonly AOEShapeCircle _circle = new(4f);
    private readonly List<(Actor gasket, Actor target)> _tethers = [];
    private readonly List<Actor> _exploding = [];
    private readonly List<AOEInstance> _buffer = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _buffer.Clear();
        var countT = _tethers.Count;
        for (var i = 0; i < countT; ++i)
        {
            var t = _tethers[i];
            if (t.target == actor && !_exploding.Contains(t.gasket) && !t.gasket.IsDeadOrDestroyed)
            {
                _buffer.Add(new(_circle, t.gasket.Position));
            }
        }
        var countE = _exploding.Count;
        for (var i = 0; i < countE; ++i)
        {
            var g = _exploding[i];
            var own = IsTetheredTo(g, actor);
            _buffer.Add(new(_circle, g.Position, default, Module.CastFinishAt(g.CastInfo), own ? default : Colors.SafeFromAOE, own));
        }
        return CollectionsMarshal.AsSpan(_buffer);
    }

    private bool IsTetheredTo(Actor gasket, Actor actor)
    {
        var count = _tethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var t = _tethers[i];
            if (t.gasket == gasket && t.target == actor)
            {
                return true;
            }
        }
        return false;
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Mirage && source.OID == (uint)OID.SteamGasket && WorldState.Actors.Find(tether.Target) is Actor target)
        {
            _tethers.Add((source, target));
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == (uint)TetherID.Mirage && source.OID == (uint)OID.SteamGasket)
        {
            var count = _tethers.Count;
            for (var i = 0; i < count; ++i)
            {
                if (_tethers[i].gasket == source)
                {
                    _tethers.RemoveAt(i);
                    return;
                }
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Explosion)
        {
            _exploding.Add(caster);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.Explosion)
        {
            _exploding.Remove(caster);
            ++NumCasts;
        }
    }
}

sealed class HiddenMines(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle _circle = new(3f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => actor.Role == Role.Tank ? [] : CollectionsMarshal.AsSpan(_aoes);

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.HiddenMinefield:
                _aoes.Add(new(_circle, spell.TargetXZ));
                break;
            case (uint)AID.HiddenMine:
            case (uint)AID.HiddenMineShrapnel:
                var count = _aoes.Count;
                var pos = caster.Position;
                for (var i = 0; i < count; ++i)
                {
                    if (_aoes[i].Origin.AlmostEqual(pos, 2f))
                    {
                        _aoes.RemoveAt(i);
                        break;
                    }
                }
                break;
        }
    }
}

sealed class PowerPlasmaGamma(BossModule module) : Components.GenericAOEs(module, (uint)AID.PowerPlasma)
{
    private static readonly AOEShapeCircle _circle = new(6f);
    private readonly List<Actor> _orbs = module.Enemies((uint)OID.PowerPlasmaGamma);
    private readonly List<AOEInstance> _buffer = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (actor.Role == Role.Tank)
        {
            return [];
        }
        _buffer.Clear();
        var count = _orbs.Count;
        for (var i = 0; i < count; ++i)
        {
            var o = _orbs[i];
            if (!o.IsDeadOrDestroyed)
            {
                _buffer.Add(new(_circle, o.Position));
            }
        }
        return CollectionsMarshal.AsSpan(_buffer);
    }
}

sealed class SteamBomb(BossModule module) : Components.Voidzone(module, 4f, GetBombs)
{
    private static List<Actor> GetBombs(BossModule module)
    {
        var bombs = module.Enemies((uint)OID.SteamBomb);
        var count = bombs.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (!bombs[i].IsDeadOrDestroyed)
            {
                res.Add(bombs[i]);
            }
        }
        return res;
    }
}

abstract class Puddles(BossModule module, float radius, uint oid) : Components.Voidzone(module, radius, m => GetVoidzones(m, oid))
{
    private static List<Actor> GetVoidzones(BossModule module, uint oid)
    {
        var zones = module.Enemies(oid);
        var count = zones.Count;
        List<Actor> res = [];
        for (var i = 0; i < count; ++i)
        {
            if (zones[i].EventState != 7)
            {
                res.Add(zones[i]);
            }
        }
        return res;
    }
}

sealed class SludgePuddle(BossModule module) : Puddles(module, 6f, (uint)OID.SludgeVoidzone);
sealed class IcePuddle(BossModule module) : Puddles(module, 6f, (uint)OID.IceVoidzone);
sealed class IcePuddleGrown(BossModule module) : Puddles(module, 10f, (uint)OID.IceVoidzoneGrown);

sealed class Height(BossModule module) : Components.CastCounter(module, (uint)AID.Height)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.HighArithmeticks) != null)
        {
            hints.Add("Go to low ground!", false);
        }
        else if (actor.FindStatus((uint)SID.LowArithmeticks) != null)
        {
            hints.Add("Go to high ground!", false);
        }
    }
}

sealed class CompressedLightning(BossModule module) : Components.GenericStackSpread(module, false)
{
    private BitMask Ineligible()
    {
        BitMask mask = default;
        var party = Raid.WithSlot(true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var p = ref party[i];
            if (p.Item2.Role != Role.Healer || p.Item2.FindStatus((uint)SID.LightningResistanceDownII) != null)
            {
                mask.Set(p.Item1);
            }
        }
        return mask;
    }

    public override void Update()
    {
        var count = Stacks.Count;
        if (count == 0)
        {
            return;
        }
        var mask = Ineligible();
        var stacks = CollectionsMarshal.AsSpan(Stacks);
        for (var i = 0; i < count; ++i)
        {
            stacks[i].ForbiddenPlayers = mask;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.CompressedLightning)
        {
            var count = Stacks.Count;
            var stacks = CollectionsMarshal.AsSpan(Stacks);
            for (var i = 0; i < count; ++i)
            {
                if (stacks[i].Target == actor)
                {
                    stacks[i].Activation = status.ExpireAt;
                    return;
                }
            }
            Stacks.Add(new(actor, 8f, 2, 2, status.ExpireAt, Ineligible()));
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.CompressedLightning)
        {
            var count = Stacks.Count;
            for (var i = 0; i < count; ++i)
            {
                if (Stacks[i].Target == actor)
                {
                    Stacks.RemoveAt(i);
                    return;
                }
            }
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (IsStackTarget(actor))
        {
            hints.Add("Share the lightning with one healer, away from everyone else!", false);
        }
    }
}

sealed class ExecutionTethers(BossModule module) : BossComponent(module)
{
    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.DirectAttack) != null)
        {
            hints.Add("Stay in your square and destroy your regulator!", false);
        }
    }
}
