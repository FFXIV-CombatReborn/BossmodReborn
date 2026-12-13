namespace BossMod.RealmReborn.Alliance.A20Trash3;

public enum OID : uint
{
    Azer = 0xBD3, // R1.560, x3
    FlyingRedDragon = 0xBD1, // R7.000, x1, untargetable, flies over the north edge until it leaves
    RedDragon = 0xBD2, // R7.000, x1, lands once the flying one leaves
    Haokah = 0xBD5 // R1.000, x2, spawn as the dragon lands
}

public enum AID : uint
{
    AutoAttack = 872, // Azer/Haokah->player, no cast, single-target
    AutoAttackDragon = 870, // RedDragon->player, no cast, single-target
    DoubleSmash = 618, // Azer->self, 2.5s cast, range 6+R 120-degree cone
    Fireball = 2343, // FlyingRedDragon->player, no cast, range 4 circle
    Cauterize = 2342, // FlyingRedDragon->self, no cast, range 48+R width 20 rect, aimed at the icon target
    Touchdown = 564, // RedDragon->self, no cast, range 10 circle, as it lands
    Roast = 2341, // RedDragon->self, no cast, range 30+R width 8 rect
    LowPeal = 2448 // Haokah->self, 3.0s cast, range 3+R circle
}

public enum IconID : uint
{
    Cauterize = 18 // player, ~5.2s before the flying dragon's cauterize is aimed at them
}

sealed class DoubleSmash(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DoubleSmash, new AOEShapeCone(7.56f, 60f.Degrees()));
sealed class LowPeal(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LowPeal, 4f);

// the landed dragon starts using roast ~13s after touchdown; only show the cleave from then on
sealed class Roast(BossModule module) : Components.Cleave(module, (uint)AID.Roast, new AOEShapeRect(37f, 4f), [(uint)OID.RedDragon])
{
    private DateTime _start;

    private bool Due => _start != default && WorldState.CurrentTime >= _start;

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == (uint)AID.Touchdown)
        {
            _start = WorldState.FutureTime(13d);
            NextExpected = WorldState.FutureTime(15.7d);
        }
        else if (NumCasts >= 2)
        {
            _start = default;
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (Due)
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Due)
        {
            base.AddAIHints(slot, actor, assignment, hints);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Due)
        {
            base.DrawArenaForeground(pcSlot, pc);
        }
    }
}

sealed class Cauterize(BossModule module) : Components.BaitAwayIcon(module, new AOEShapeRect(55f, 10f), (uint)IconID.Cauterize, (uint)AID.Cauterize, 5.2d)
{
    public override Actor? BaitSource(Actor target)
    {
        var dragons = Module.Enemies((uint)OID.FlyingRedDragon);
        return dragons.Count != 0 ? dragons[0] : null;
    }
}

sealed class Touchdown(BossModule module) : Components.GenericAOEs(module, (uint)AID.Touchdown)
{
    private static readonly AOEShapeCircle _shape = new(10f);
    private readonly AOEInstance[] _aoe = new AOEInstance[1];
    private DateTime _activation;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (_activation == default)
        {
            return [];
        }

        var dragons = Module.Enemies((uint)OID.RedDragon);
        if (dragons.Count == 0)
        {
            return [];
        }

        _aoe[0] = new(_shape, dragons[0].Position, default, _activation);
        return _aoe;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Cauterize:
                _activation = WorldState.FutureTime(3.1d);
                break;
            case (uint)AID.Touchdown:
                _activation = default;
                break;
        }
    }
}

sealed class A20Trash3States : StateMachineBuilder
{
    public A20Trash3States(A20Trash3 module) : base(module)
    {
        var haokahSeen = false;
        TrivialPhase()
            .ActivateOnEnter<DoubleSmash>()
            .ActivateOnEnter<LowPeal>()
            .ActivateOnEnter<Roast>()
            .ActivateOnEnter<Cauterize>()
            .ActivateOnEnter<Touchdown>()
            .Raw.Update = () =>
            {
                haokahSeen |= module.Enemies((uint)OID.Haokah).Count != 0;
                if (!haokahSeen)
                {
                    return false;
                }

                for (var i = 0; i < A20Trash3.Pack.Length; ++i)
                {
                    foreach (var e in module.Enemies(A20Trash3.Pack[i]))
                    {
                        if (!e.IsDead)
                        {
                            return false;
                        }
                    }
                }
                return true;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "Nonu (ported from upstream)", PrimaryActorOID = (uint)OID.Azer, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 102, NameID = 2792, SortOrder = 6)]
public sealed class A20Trash3(WorldState ws, Actor primary) : BossModule(ws, primary, new(default, -200f), new ArenaBoundsCircle(29f))
{
    public static readonly uint[] Pack = [(uint)OID.Azer, (uint)OID.RedDragon, (uint)OID.Haokah];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actors(this, Pack);
        Arena.Actors(Enemies((uint)OID.FlyingRedDragon), Colors.Object, true);
    }
}
