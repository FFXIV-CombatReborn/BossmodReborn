namespace BossMod.Dawntrail.Savage.M10STheXtremes;

// test bait proximity component
sealed class InsaneAirTest(BossModule module) : Components.GenericBaitProximity(module)
{
    private readonly DebuffTracker _debuffs = module.FindComponent<DebuffTracker>()!;
    public readonly List<Ability> Abilities = [];
    private int _order = 0;

    public override void OnMapEffect(byte index, uint state)
    {
        if (index is < 0x0E or > 0x16)
        {
            return;
        }

        var ability = GetAbility(index, state);
        if (ability == null)
        {
            return;
        }

        var first = Abilities.Count < 2;
        ability.Activation = WorldState.FutureTime(_debuffs.FirePlayers.Any() || _debuffs.WaterPlayers.Any() ? first ? 9.9d : 11.6d : first ? 8.9d : 8.7d);
        Abilities.Add(ability);
        // only show 1st 2, add others later
        //if (Abilities.Count <= 2)
        if (CurrentBaits.Count < 2)
        {
            CurrentBaits.Add(CreateBait(Abilities[_order++]));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        // roughly 8.6 - 9s between casts
        if (spell.Action.ID is (uint)AID.BlastingSnap or (uint)AID.ReEntryBlast or (uint)AID.VerticalBlast or (uint)AID.PlungingSnap or (uint)AID.ReEntryPlunge or (uint)AID.VerticalPlunge)
        {
            var abilities = CollectionsMarshal.AsSpan(Abilities);
            var len = abilities.Length;
            for (var i = 0; i < len; ++i)
            {
                ref var ability = ref abilities[i];
                if (caster.Position.AlmostEqual(ability.Position, 1f))
                {
                    ability.Resolved = true;
                    RemoveBaitNear(caster.Position, 1f);
                    if (_order < Abilities.Count && CurrentBaits.Count < 2)
                    {
                        CurrentBaits.Add(CreateBait(Abilities[_order++]));
                    }
                    return;
                }
            }
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var baits = CollectionsMarshal.AsSpan(ActiveBaits);
        var len = baits.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var bait = ref baits[i];
            if (!bait.IsStack || GetTargets(bait) is not [var target, ..])
            {
                continue;
            }
            BitMask stacked = default;
            var clipped = PlayersClippedBy(ref bait, target);
            var count = clipped.Count;
            for (var j = 0; j < count; ++j)
            {
                stacked.Set(Raid.FindSlot(clipped[j].InstanceID));
            }
            if (stacked != default)
            {
                hints.AddPredictedDamage(stacked, bait.Activation, AIHints.PredictedDamageType.Shared);
            }
        }
    }

    public Ability? Current(bool blue)
    {
        var abilities = CollectionsMarshal.AsSpan(Abilities);
        var len = abilities.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var ability = ref abilities[i];
            if (!ability.Resolved && ability.IsBlue == blue)
            {
                return ability;
            }
        }
        return null;
    }

    public Bait CreateBait(Ability ability)
    {
        var mechanic = ability.Mechanic;
        AOEShape shape = mechanic == Mechanic.Tankbuster ? new AOEShapeCircle(6f) : new AOEShapeCone(60f, 22.5f.Degrees());
        var targetNum = mechanic == Mechanic.Spread ? 4 : 1;
        var isStack = mechanic == Mechanic.Stack;
        var stackNum = mechanic == Mechanic.Stack ? 4 : 1;
        var centered = mechanic == Mechanic.Tankbuster;
        var damage = mechanic switch
        {
            Mechanic.Stack => AIHints.PredictedDamageType.Shared,
            Mechanic.Tankbuster => AIHints.PredictedDamageType.Tankbuster,
            _ => AIHints.PredictedDamageType.Raidwide
        };
        Bait bait = new(ability.Position, shape, ability.Activation, targetNum, true, isStack, stackNum, stackNum, centered, centered, damageType: damage);
        return bait;
    }

    public void RemoveBaitNear(WPos position, float eps)
    {
        var baits = CollectionsMarshal.AsSpan(CurrentBaits);
        var len = baits.Length;

        for (var i = 0; i < len; ++i)
        {
            if (baits[i].Position.AlmostEqual(position, eps))
            {
                CurrentBaits.RemoveAt(i);
                return;
            }
        }
    }

    public Ability? GetAbility(byte index, uint state)
    {
        // 0x0E -> 0x16 surfboard markers, 0x0E is NW, moves right then down, 13f apart
        // 0E 0F 10
        // 11 12 13
        // 14 15 16
        // 0x00080004 -> marker removed
        // 0x00020001 -> blue down (spread)
        // 0x00200010 -> blue middle (stack)
        // 0x00800040 -> blue up (tb)
        // 0x02000100 -> red down (spread)
        // 0x08000400 -> red middle (stack)
        // 0x20001000 -> red up (tb)

        var num = index - 0x0E;
        var row = num / 3;
        var col = num % 3;
        var NW = new WPos(87f, 87f);
        var position = NW + new WDir(col * 13f, row * 13f);

        var mech = state switch
        {
            0x00020001 => new Ability() { IsBlue = true, Mechanic = Mechanic.Spread, Position = position },
            0x00200010 => new Ability() { IsBlue = true, Mechanic = Mechanic.Stack, Position = position },
            0x00800040 => new Ability() { IsBlue = true, Mechanic = Mechanic.Tankbuster, Position = position },
            0x02000100 => new Ability() { IsBlue = false, Mechanic = Mechanic.Spread, Position = position },
            0x08000400 => new Ability() { IsBlue = false, Mechanic = Mechanic.Stack, Position = position },
            0x20001000 => new Ability() { IsBlue = false, Mechanic = Mechanic.Tankbuster, Position = position },
            //0x00080004 => new Ability() { IsBlue = true, Mechanic = Mechanic.Remove, Position = position },
            _ => null
        };

        return mech;
    }

    public class Ability
    {
        public bool IsBlue;
        public Mechanic Mechanic;
        public WPos Position;
        public DateTime Activation;
        public bool Resolved;
    }

    public enum Mechanic
    {
        Spread,
        Stack,
        Tankbuster,
        Remove
    }

    public static WPos GetPosition(byte index, uint state)
    {
        var num = index - 0x0E;
        var row = num / 3;
        var col = num % 3;
        var NW = new WPos(87f, 87f);
        return NW + new WDir(col * 13f, row * 13f);
    }
}
