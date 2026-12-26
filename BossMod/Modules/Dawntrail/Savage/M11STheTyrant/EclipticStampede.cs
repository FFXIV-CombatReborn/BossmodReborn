namespace BossMod.Dawntrail.Savage.M11STheTyrant;

sealed class MammothMeteor(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MammothMeteor, 20f);
sealed class MajesticMeteorStorm(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MajesticMeteorStorm, 6f)
{
    public int NumSets;
    private DateTime _lastSet;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID == WatchedAction && _lastSet.AddSeconds(1d) < WorldState.CurrentTime)
        {
            ++NumSets;
            _lastSet = WorldState.CurrentTime;
        }
    }
}

sealed class AtomicImpact(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.AtomicImpactIcon, (uint)AID.AtomicImpact, 5f, 6d)
{
    public BitMask Prey;
    public readonly int[] NumHits = new int[PartyState.MaxPartySize];
    private int _numCasts;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        base.OnEventIcon(actor, iconID, targetID);
        if (iconID == SpreadIcon)
        {
            Prey.Set(Raid.FindSlot(actor.InstanceID));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != SpreadAction)
        {
            return;
        }

        if (Raid.FindSlot(spell.MainTargetID) is >= 0 and < PartyState.MaxPartySize and var slot)
        {
            ++NumHits[slot];
        }
        if (++_numCasts >= 12)
        {
            Spreads.Clear();
            return;
        }
        var spreads = CollectionsMarshal.AsSpan(Spreads);
        var len = spreads.Length;
        for (var i = 0; i < len; ++i)
        {
            if (spreads[i].Target.InstanceID == spell.MainTargetID)
            {
                spreads[i].Activation = WorldState.FutureTime(2d);
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (IsSpreadTarget(actor))
        {
            hints.AddForbiddenZone(new SDCircle(Arena.Center, 10f), Spreads.Ref(0).Activation);
        }
    }
}

sealed class AtomicImpactVoidZones(BossModule module) : Components.Voidzone(module, 5f, GetVoidzones)
{
    private static Actor[] GetVoidzones(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.AtomicImpactVoidZones);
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

abstract class StampedeTowers(BossModule module, uint aid, int soakers, bool tank, AIHints.PredictedDamageType damageType) : Components.CastTowers(module, aid, 4f, soakers, soakers, damageType)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        base.OnCastStarted(caster, spell);
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }

        var forbidden = Module.FindComponent<AtomicImpact>()?.Prey ?? default;
        var party = Raid.WithSlot(true);
        var len = party.Length;
        for (var i = 0; i < len; ++i)
        {
            if (party[i].Item2.Role == Role.Tank != tank)
            {
                forbidden.Set(party[i].Item1);
            }
        }
        Towers.Ref(Towers.Count - 1).ForbiddenSoakers = forbidden;
    }
}
sealed class CosmicKissTowers(BossModule module) : StampedeTowers(module, (uint)AID.CosmicKissTower, 1, true, AIHints.PredictedDamageType.Tankbuster);
sealed class WeightyImpactTowers(BossModule module) : StampedeTowers(module, (uint)AID.WeightyImpactTower, 2, false, AIHints.PredictedDamageType.Shared);

sealed class MajesticMeteowrath(BossModule module) : Components.GenericBaitAway(module, (uint)AID.MajesticMeteowrathSecond, damageType: AIHints.PredictedDamageType.Raidwide)
{
    private static readonly AOEShapeRect _rect = new(60f, 5f);
    public BitMask Tethered;
    private BitMask _short;

    public override void OnTethered(Actor source, in ActorTetherInfo tether)
    {
        if (tether.ID is not ((uint)TetherID.ShortTether or (uint)TetherID.LongTether) || Raid.FindSlot(tether.Target) is not (>= 0 and < PartyState.MaxPartySize and var slot))
        {
            return;
        }
        if (!Tethered[slot] && Raid[slot] is { } target)
        {
            CurrentBaits.Add(new(source, target, _rect, WorldState.FutureTime(7.1d)));
        }
        Tethered.Set(slot);
        _short[slot] = tether.ID == (uint)TetherID.ShortTether;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            CurrentBaits.Clear();
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        base.AddHints(slot, actor, hints);
        if (CurrentBaits.Count != 0 && Tethered[slot])
        {
            hints.Add("Stretch tether!", _short[slot]);
        }
    }
}

sealed class NWayFireball(BossModule module) : Components.GenericBaitProximity(module)
{
    private static readonly AOEShapeRect _rect = new(60f, 3f);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var targets = spell.Action.ID switch
        {
            (uint)AID.TwoWayFireballStart => 2,
            (uint)AID.FourWayFireballStart => 4,
            _ => 0
        };
        if (targets != 0)
        {
            CurrentBaits.Add(new(caster, _rect, Module.CastFinishAt(spell, 1d), targets, true, true, 8 / targets, 8 / targets, damageType: AIHints.PredictedDamageType.Shared));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.TwoWayFireballEnd or (uint)AID.FourWayFireballEnd)
        {
            ++NumCasts;
            CurrentBaits.Clear();
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (EnableHints)
        {
            base.AddHints(slot, actor, hints);
        }
    }
}

sealed class HeartbreakKick(BossModule module) : Components.GenericTowers(module, (uint)AID.HeartbreakKickDamage, damageType: AIHints.PredictedDamageType.Shared)
{
    public int ExpectedHits = 5;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.HeartbreakKickTower)
        {
            Towers.Add(new(Arena.Center, 4f, 8, 8, activation: Module.CastFinishAt(spell, 1.2d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != WatchedAction)
        {
            return;
        }
        if (++NumCasts >= ExpectedHits)
        {
            Towers.Clear();
        }
        else if (Towers.Count != 0)
        {
            Towers.Ref(0).Activation = WorldState.FutureTime(2d);
        }
    }
}
