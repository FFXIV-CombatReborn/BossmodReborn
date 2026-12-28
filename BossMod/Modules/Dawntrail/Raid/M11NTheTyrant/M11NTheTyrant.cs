namespace BossMod.Dawntrail.Raid.M11NTheTyrant;

sealed class CrownOfArcadia(BossModule module) : Components.RaidwideCast(module, (uint)AID._Weaponskill_CrownOfArcadia);

sealed class VoidStardust(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.VoidStardustSpread, (uint)AID._Spell_Comet, 4f, 5d)
{
    private readonly int[] _hits = new int[PartyState.MaxPartySize];

    public override void Update()
    {
        base.Update();
        var expired = WorldState.CurrentTime.AddSeconds(-3d);
        for (var i = Spreads.Count - 1; i >= 0; --i)
        {
            if (Spreads.Ref(i).Activation < expired)
            {
                Spreads.RemoveAt(i);
            }
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        base.OnEventIcon(actor, iconID, targetID);
        if (iconID == SpreadIcon && Raid.FindSlot(actor.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            _hits[slot] = 0;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is not ((uint)AID._Spell_Comet or (uint)AID._Spell_Comet1) || Raid.FindSlot(spell.MainTargetID) is not (>= 0 and < PartyState.MaxPartySize and var slot))
        {
            return;
        }

        var hits = ++_hits[slot];
        var id = spell.MainTargetID;
        for (var i = Spreads.Count - 1; i >= 0; --i)
        {
            ref var spread = ref Spreads.Ref(i);
            if (spread.Target.InstanceID != id)
            {
                continue;
            }
            if (hits >= 3)
            {
                Spreads.RemoveAt(i);
                ++NumFinishedSpreads;
            }
            else
            {
                spread.Activation = WorldState.FutureTime(2.1d);
            }
            return;
        }
    }
}
sealed class Cometite(BossModule module) : Components.SimpleAOEs(module, (uint)AID._Spell_Cometite, 4f);

sealed class DanceOfDomination(BossModule module) : Components.RaidwideCast(module, (uint)AID._Weaponskill_DanceOfDomination1, "Multi-hit raidwide");
sealed class DanceOfDominationLast(BossModule module) : Components.RaidwideInstant(module, (uint)AID._Weaponskill_DanceOfDomination3, 4.2d, "Multi-hit raidwide")
{
    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID._Weaponskill_DanceOfDomination1)
        {
            Activation = WorldState.FutureTime(Delay);
        }
        base.OnEventCast(caster, spell);
    }
}
sealed class Explosion1(BossModule module) : Components.SimpleAOEs(module, (uint)AID._Weaponskill_Explosion, new AOEShapeRect(60f, 5f));
sealed class Explosion2(BossModule module) : Components.SimpleAOEs(module, (uint)AID._Weaponskill_Explosion1, new AOEShapeRect(60f, 5f));
sealed class Explosion3(BossModule module) : Components.SimpleAOEs(module, (uint)AID._Weaponskill_Explosion2, new AOEShapeRect(60f, 3f));

sealed class RawSteelTankBuster(BossModule module) : Components.IconSharedTankbuster(module, (uint)IconID.RawSteelSharedTankbuster, (uint)AID._Weaponskill_RawSteel1, 6f, 5.4d);
sealed class RawSteelSpreads(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.RawSteelSpread, (uint)AID._Weaponskill_Impact, 6f, 6.5d);
sealed class Charybdistopia(BossModule module) : Components.CastHint(module, (uint)AID._Spell_Charybdistopia, "Sets HP to 1");

//TODO : There is a fast cast of powerful gust that happens when boss teleports back to center that covers all radar and makes ai have a seizure.
// would be great to get rid of that.
sealed class PowerfulGust(BossModule module) : Components.GenericAOEs(module)
{
    private readonly List<AOEInstance> _aoes = [];
    private static readonly AOEShapeCone cone = new(60f, 22.5f.Degrees());

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }
        return CollectionsMarshal.AsSpan(_aoes)[..(count > 8 ? 8 : count)];
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID._Spell_PowerfulGust)
        {
            _aoes.Add(new(cone, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID._Spell_PowerfulGust)
        {
            Remove(caster.InstanceID);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID._Spell_PowerfulGust)
        {
            Remove(caster.InstanceID);
        }
    }

    private void Remove(ulong id)
    {
        for (var i = _aoes.Count - 1; i >= 0; --i)
        {
            if (_aoes[i].ActorID == id)
            {
                _aoes.RemoveAt(i);
            }
        }
    }
}

sealed class OneAndOnly(BossModule module) : Components.RaidwideCast(module, (uint)AID._Weaponskill_OneAndOnly1);
sealed class CosmicKiss(BossModule module) : Components.CastTowers(module, (uint)AID._Ability_CosmicKiss, 4f);
sealed class MassiveMeteor(BossModule module) : Components.StackWithIcon(module, (uint)IconID.MassiveMeteorStack, (uint)AID._Ability_MassiveMeteor, 6f, 6d);
sealed class ForegoneFatality(BossModule module) : Components.TankbusterTether(module, (uint)AID._Spell_ForegoneFatality, (uint)TetherID._Gen_TankInterceptTether, 6f)
{
    private readonly List<(Actor Source, Actor Target)> _cometTethers = [];
    private DateTime _resolve;

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (!Active && _cometTethers.Count != 0 && actor.Role == Role.Tank)
        {
            hints.Add("Grab the tether!");
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        var count = _cometTethers.Count;
        for (var i = 0; i < count; ++i)
        {
            var t = _cometTethers[i];
            Arena.AddLine(t.Source.Position, t.Target.Position, Colors.Danger);
        }
    }

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == TID && _resolve < WorldState.CurrentTime)
        {
            _resolve = WorldState.FutureTime(8.1d);
        }
        if (tether.ID == TID && source.OID == (uint)OID.TheTyrant && WorldState.Actors.Find(tether.Target) is Actor target && target.OID == (uint)OID.Comet)
        {
            _cometTethers.Add((source, target));
        }
        else
        {
            base.OnTethered(source, tether);
            activation = _resolve;
        }
    }

    public override void OnUntethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID == TID && RemoveCometTethers(source, tether.Target) != 0)
        {
            return;
        }
        base.OnUntethered(source, tether);
    }

    public override void OnActorDestroyed(Actor actor)
    {
        for (var i = _cometTethers.Count - 1; i >= 0; --i)
        {
            var t = _cometTethers[i];
            if (t.Source == actor || t.Target == actor)
            {
                _cometTethers.RemoveAt(i);
            }
        }
    }

    private int RemoveCometTethers(Actor source, ulong targetID)
    {
        var removed = 0;
        for (var i = _cometTethers.Count - 1; i >= 0; --i)
        {
            var t = _cometTethers[i];
            if (t.Source == source && t.Target.InstanceID == targetID)
            {
                _cometTethers.RemoveAt(i);
                ++removed;
            }
        }
        return removed;
    }
}

abstract class Tyrannhilation(BossModule module, uint aid, bool blockersImpassable) : Components.CastLineOfSightAOE(module, aid, 60f, blockersImpassable)
{
    private readonly List<Actor> _blockers = [];

    public override ReadOnlySpan<Actor> BlockerActors()
    {
        _blockers.Clear();
        var comets = Module.Enemies((uint)OID.Comet);
        var count = comets.Count;
        var boss = Module.PrimaryActor;
        var bossPos = boss.Position;
        for (var i = 0; i < count; ++i)
        {
            var c = comets[i];
            if (!c.IsDead && !c.Position.InCircle(bossPos, boss.HitboxRadius + c.HitboxRadius + 9f))
            {
                _blockers.Add(c);
            }
        }
        return CollectionsMarshal.AsSpan(_blockers);
    }

    public override void OnActorCreated(Actor actor)
    {
        if (actor.OID == (uint)OID.Comet)
        {
            Refresh();
        }
    }
}

sealed class DoubleTyrannhilation(BossModule module) : Tyrannhilation(module, (uint)AID._Weaponskill_DoubleTyrannhilation1, false);
sealed class HiddenTyrannhilation(BossModule module) : Tyrannhilation(module, (uint)AID._Weaponskill_HiddenTyrannhilation, false);

sealed class HeartbreakKick(BossModule module) : Components.GenericTowers(module, (uint)AID._Weaponskill_HeartbreakKick1, damageType: AIHints.PredictedDamageType.Shared)
{
    public override void Update()
    {
        if (Towers.Count != 0 && Towers.Ref(0).Activation.AddSeconds(2d) < WorldState.CurrentTime)
        {
            Towers.Clear();
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID._Weaponskill_HeartbreakKick)
        {
            Towers.Clear();
            Towers.Add(new(spell.LocXZ, 4f, 1, 8, activation: Module.CastFinishAt(spell, 1.2d)));
            NumCasts = 0;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }
        if (++NumCasts >= 5)
        {
            Towers.Clear();
        }
        else if (Towers.Count != 0)
        {
            Towers.Ref(0).Activation = WorldState.FutureTime(2d);
        }
    }
}

sealed class GreatWallOfFire(BossModule module) : Components.IconSharedTankbuster(module, (uint)IconID.WallOfFireTankbuster, (uint)AID._Weaponskill_GreatWallOfFire, new AOEShapeRect(60, 3f));

// =========================
// Module
// =========================

[ModuleInfo(BossModuleInfo.Maturity.Contributed, PrimaryActorOID = (uint)OID.Boss, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC,
    GroupID = 1072u, NameID = 14305u)]
public sealed class M11NTheTyrant(WorldState ws, Actor primary) : BossModule(ws, primary, ArenaChanges.ArenaCenter, ArenaChanges.InitialBounds);
