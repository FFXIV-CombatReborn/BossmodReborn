namespace BossMod.Stormblood.Ultimate.UCOB;

sealed class P1Plummet(BossModule module) : Components.Cleave(module, (uint)AID.Plummet, new AOEShapeCone(12f, 60f.Degrees()), [(uint)OID.Twintania])
{
    public bool Soak;
    private readonly UCOBConfig _config = Service.Config.Get<UCOBConfig>();

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var originsandtargets = CollectionsMarshal.AsSpan(OriginsAndTargets());
        var len = originsandtargets.Length;
        for (var i = 0; i < len; ++i)
        {
            ref var ot = ref originsandtargets[i];
            hints.AddPredictedDamage(BitMask.Build(Raid.FindSlot(ot.target.InstanceID)), NextExpected, AIHints.PredictedDamageType.Tankbuster);
            var origin = ot.origin;
            var originE = hints.FindEnemy(origin);
            originE?.CanMove = false;

            if (actor != ot.target)
            {
                var pos = origin.Position.Quantized();
                var shape = Soak && IsSoaker(assignment) ? Shape.InvertedDistance(pos, ot.angle) : Shape.Distance(pos, ot.angle);
                hints.AddForbiddenZone(shape, NextExpected);

                // non-tanks preposition away from where tank might face boss
                if (originE?.DesiredRotation is Angle rot)
                {
                    var predicted = Soak && IsSoaker(assignment) ? Shape.InvertedDistance(pos, rot) : Shape.Distance(pos, rot);
                    hints.AddForbiddenZone(predicted, DateTime.MaxValue);
                }
            }
        }
    }

    private bool IsSoaker(PartyRolesConfig.Assignment ass) => _config.P1PlummetTargets[(int)ass];
}

sealed class P2BahamutsClaw(UCOB module) : Components.CastCounter(module, (uint)AID.BahamutsClaw)
{
    private readonly UCOB _module = module;
    private DateTime _activation;

    public void Start(double delay)
    {
        if (NumCasts == 0)
        {
            _activation = WorldState.FutureTime(delay);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_activation != default && _module.Nael() is { } nael && Raid.FindSlot(nael.TargetID) is var target && target >= 0)
        {
            hints.AddPredictedDamage(BitMask.Build(target), _activation, AIHints.PredictedDamageType.Tankbuster);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        base.OnEventCast(caster, spell);
        if (spell.Action.ID == WatchedAction)
        {
            _activation = NumCasts < 5 ? WorldState.FutureTime(0.8d) : default;
        }
    }
}

sealed class P3Raidwides(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.Gigaflare, (uint)AID.MegaflareRaidwide]);
sealed class P3Flatten(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Flatten);
sealed class P3FlareBreath(BossModule module) : Components.Cleave(module, (uint)AID.FlareBreath, new AOEShapeCone(29.2f, 45f.Degrees()), [(uint)OID.BahamutPrime]); // TODO: verify angle
sealed class P5MornAfah(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.MornAfah, 4f, 8, 8); // TODO: verify radius

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "veyn (ported from upstream and modified by The Combat Reborn Team - LTS)", PrimaryActorOID = (uint)OID.Twintania, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 280u, NameID = 3210u, PlanLevel = 70)]
public sealed class UCOB(WorldState ws, Actor primary) : BossModule(ws, primary, default, new ArenaBoundsCircle(21f))
{
    public static readonly ArenaBoundsSquare PathfindHugBorderBounds = new(22f); // used by AI when it needs to bait right next to the arena edge

    private Actor? _nael;
    private Actor? _bahamutPrime;

    public Actor? Twintania() => PrimaryActor.IsDestroyed ? null : PrimaryActor;
    public Actor? Nael() => _nael;
    public Actor? BahamutPrime() => _bahamutPrime;

    public override bool ShouldPrioritizeAllEnemies => true;

    protected override void UpdateModule()
    {
        _nael ??= GetActor((uint)OID.NaelDeusDarnus);
        _bahamutPrime ??= GetActor((uint)OID.BahamutPrime);
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(Twintania());
        Arena.Actor(Nael());
        Arena.Actor(BahamutPrime());
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // pathfinder doesn't try to move out of blocked pixels unless the destination has a goal value > 0
        // we can run into blocked pixels e.g. when baiting p2 divebombs since they have to be close to the edge
        hints.GoalZones.Add(static _ => 0.1f);
    }
}
