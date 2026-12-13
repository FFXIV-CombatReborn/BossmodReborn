namespace BossMod.Shadowbringers.Extreme.Ex6WarriorOfLight;

sealed class TerrorUnleashed(BossModule module) : Components.RaidwideCast(module, (uint)AID.TerrorUnleashed, "HP set to 1, heal everyone to full!");
sealed class ElddragonDive(BossModule module) : Components.RaidwideCast(module, (uint)AID.ElddragonDive);
sealed class UltimateCrossover(BossModule module) : Components.RaidwideCast(module, (uint)AID.UltimateCrossover, "Tank LB3 required!");
sealed class TheBitterEnd(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TheBitterEnd);
sealed class SolemnConfiteor(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SolemnConfiteor, 6f);
sealed class Cauterize(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Cauterize, new AOEShapeRect(40f, 10f));
sealed class CoruscantSaberCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CoruscantSaberCircle, 10f);
sealed class CoruscantSaberDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CoruscantSaberDonut, new AOEShapeDonut(5f, 60f));
sealed class ImbuedCoruscanceCircle(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ImbuedCoruscanceCircle, 10f);
sealed class ImbuedCoruscanceDonut(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ImbuedCoruscanceDonut, new AOEShapeDonut(5f, 60f));
sealed class AbsoluteHoly(BossModule module) : Components.StackWithIcon(module, (uint)IconID.AbsoluteHoly, (uint)AID.AbsoluteHoly, 6f, 5.1d, 4, 8);
sealed class KatonSan(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.KatonSan, 6f, 2, 4);
sealed class DelugeOfDeath(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.DelugeOfDeath, 20f);
sealed class SuitonSan(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.SuitonSan, 30f, kind: Kind.DirForward);
sealed class BrimstoneEarth(BossModule module) : Components.SimpleAOEs(module, (uint)AID.BrimstoneEarth, 6f);
sealed class FlareBreath(BossModule module) : Components.BaitAwayTethers(module, new AOEShapeCone(60f, 45f.Degrees()), (uint)TetherID.FlareBreath, (uint)AID.FlareBreath);
sealed class Twincast(BossModule module) : Components.CastHint(module, (uint)AID.TwincastWhite, "Meteor towers: soak with two players each!");

sealed class ArenaChange(BossModule module) : BossComponent(module)
{
    private bool _shrunk;

    private void Shrink()
    {
        if (_shrunk)
        {
            return;
        }

        _shrunk = true;
        Arena.Bounds = Ex6WarriorOfLight.SmallBounds;
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.SolemnConfiteorVisual)
        {
            Shrink();
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Bleeding && actor.Type == ActorType.Player)
        {
            Shrink();
        }
    }
}

sealed class AbsoluteStone(BossModule module) : Components.GenericBaitAway(module, (uint)AID.AbsoluteStoneIII, damageType: AIHints.PredictedDamageType.Raidwide)
{
    private static readonly AOEShapeCone _shape = new(60f, 15f.Degrees());
    private bool _imbued;

    private void AddBaits(DateTime activation)
    {
        CurrentBaits.Clear();
        var party = Raid.WithoutSlot();
        for (var i = 0; i < party.Length; ++i)
        {
            CurrentBaits.Add(new(Module.PrimaryActor, party[i], _shape, activation));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.AbsoluteStoneIIIVisual:
                AddBaits(Module.CastFinishAt(spell, 0.35d));
                break;
            case (uint)AID.ImbuedSaberStone:
                _imbued = true;
                break;
            case (uint)AID.ImbuedCoruscanceCircle:
            case (uint)AID.ImbuedCoruscanceDonut:
                if (_imbued)
                {
                    AddBaits(Module.CastFinishAt(spell, 0.35d));
                    _imbued = false;
                }
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            CurrentBaits.Clear();
        }
    }
}

sealed class AbsoluteFireBlizzard(BossModule module) : Components.StayMove(module, 3d)
{
    private Requirement _imbued;

    private void SetAll(Requirement req, DateTime activation)
    {
        var finish = activation.AddSeconds(req == Requirement.Stay ? 2.5d : 1d);
        Array.Fill(PlayerStates, new(req, activation.AddSeconds(-1d), 0, finish));
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = 0; i < PlayerStates.Length; ++i)
        {
            if (PlayerStates[i].Finish != default && PlayerStates[i].Finish < now)
            {
                PlayerStates[i] = default;
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ImbuedSaberFire:
                _imbued = Requirement.Stay;
                break;
            case (uint)AID.ImbuedSaberBlizzard:
                _imbued = Requirement.Move;
                break;
            case (uint)AID.AbsoluteFireIIIVisual:
                SetAll(Requirement.Stay, Module.CastFinishAt(spell, 0.1d));
                break;
            case (uint)AID.AbsoluteBlizzardIIIVisual:
                SetAll(Requirement.Move, Module.CastFinishAt(spell, 0.1d));
                break;
            case (uint)AID.ImbuedCoruscanceCircle:
            case (uint)AID.ImbuedCoruscanceDonut:
                if (_imbued != Requirement.None)
                {
                    SetAll(_imbued, Module.CastFinishAt(spell, 0.1d));
                    _imbued = Requirement.None;
                }
                break;
        }
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Pyretic)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                PlayerStates[slot] = new(Requirement.Stay, WorldState.CurrentTime, 0, status.ExpireAt);
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.Pyretic)
        {
            var slot = Raid.FindSlot(actor.InstanceID);
            if (slot >= 0)
            {
                PlayerStates[slot] = default;
            }
        }
    }
}

sealed class ImbuedSaber(BossModule module) : BossComponent(module)
{
    private readonly List<string> _elements = [];

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (_elements.Count != 0)
        {
            hints.Add($"Imbued: {string.Join(" + ", _elements)}");
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var element = spell.Action.ID switch
        {
            (uint)AID.ImbuedSaberFire => "Fire (stop)",
            (uint)AID.ImbuedSaberBlizzard => "Blizzard (move)",
            (uint)AID.ImbuedSaberHoly => "Holy (stack)",
            (uint)AID.ImbuedSaberStone => "Stone (spread)",
            _ => null
        };
        if (element != null)
        {
            _elements.Add(element);
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.ImbuedCoruscanceCircle or (uint)AID.ImbuedCoruscanceDonut)
        {
            _elements.Clear();
        }
    }
}

sealed class SwordOfLight(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _shape = new(50f, 26.5f.Degrees());
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnMapEffect(byte index, uint state)
    {
        if (state is not (0x00020001u or 0x00200010u or 0x00800040u))
        {
            return;
        }

        (var pos, var rot) = index switch
        {
            0x14 => (new WPos(100f, 80f), default),
            0x15 => (new WPos(120f, 100f), -90f.Degrees()),
            0x16 => (new WPos(100f, 120f), 180f.Degrees()),
            0x17 => (new WPos(80f, 100f), 90f.Degrees()),
            _ => (default, default)
        };
        if (pos != default)
        {
            _aoes.Add(new(_shape, pos, rot, WorldState.FutureTime(15.1d)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.ShiningWave)
        {
            ++NumCasts;
            _aoes.Clear();
        }
    }
}

sealed class RadiantDesperado(BossModule module) : Components.GenericBaitStack(module)
{
    private static readonly AOEShapeRect _shape = new(60f, 4f);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID != (uint)AID.LimitBreak2)
        {
            return;
        }

        var activation = Module.CastFinishAt(spell, 0.55d);
        var party = Raid.WithoutSlot();
        List<Actor> healers = [];
        for (var i = 0; i < party.Length; ++i)
        {
            if (party[i].Role == Role.Healer)
            {
                healers.Add(party[i]);
            }
        }
        if (healers.Count == 0)
        {
            return;
        }

        for (var i = 0; i < 2; ++i)
        {
            CurrentBaits.Add(new(caster, healers[i % healers.Count], _shape, activation.AddSeconds(4d * i)));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.RadiantDesperado1 or (uint)AID.RadiantDesperado2)
        {
            ++NumCasts;
            if (CurrentBaits.Count != 0)
            {
                CurrentBaits.RemoveAt(0);
            }
        }
    }
}

sealed class LimitBreak(BossModule module) : BossComponent(module)
{
    private int _level;
    private DateTime _meteor;

    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        switch (_level)
        {
            case 1:
                hints.Add("LB1 Braver: cone stacks on a tank, a healer and a DPS");
                break;
            case 2:
                hints.Add("LB2 Desperado: line stacks on each healer in turn");
                break;
            case 3:
                hints.Add("LB3 Meteor: pair support + DPS in the corners");
                break;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (_meteor == default)
        {
            return;
        }

        var corner = assignment switch
        {
            PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M1 => new WPos(83f, 83f),
            PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => new WPos(117f, 83f),
            PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 => new WPos(83f, 117f),
            PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R2 => new WPos(117f, 117f),
            _ => default
        };
        if (corner != default)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(corner, 3f), _meteor);
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.ToTheLimit1:
                _level = 1;
                break;
            case (uint)AID.ToTheLimit2:
                _level = 2;
                break;
            case (uint)AID.ToTheLimit3:
                _level = 3;
                break;
            case (uint)AID.LimitBreak3:
                _meteor = Module.CastFinishAt(spell, 0.1d);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.RadiantMeteor:
                _meteor = default;
                _level = 0;
                break;
            case (uint)AID.RadiantDesperado2:
            case (uint)AID.RadiantBraver1:
            case (uint)AID.RadiantBraver2:
                _level = 0;
                break;
        }
    }
}

sealed class Ex6WarriorOfLightStates : StateMachineBuilder
{
    public Ex6WarriorOfLightStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<TerrorUnleashed>()
            .ActivateOnEnter<ElddragonDive>()
            .ActivateOnEnter<UltimateCrossover>()
            .ActivateOnEnter<TheBitterEnd>()
            .ActivateOnEnter<SolemnConfiteor>()
            .ActivateOnEnter<Cauterize>()
            .ActivateOnEnter<CoruscantSaberCircle>()
            .ActivateOnEnter<CoruscantSaberDonut>()
            .ActivateOnEnter<ImbuedCoruscanceCircle>()
            .ActivateOnEnter<ImbuedCoruscanceDonut>()
            .ActivateOnEnter<AbsoluteHoly>()
            .ActivateOnEnter<KatonSan>()
            .ActivateOnEnter<DelugeOfDeath>()
            .ActivateOnEnter<SuitonSan>()
            .ActivateOnEnter<BrimstoneEarth>()
            .ActivateOnEnter<FlareBreath>()
            .ActivateOnEnter<Twincast>()
            .ActivateOnEnter<AbsoluteStone>()
            .ActivateOnEnter<AbsoluteFireBlizzard>()
            .ActivateOnEnter<ImbuedSaber>()
            .ActivateOnEnter<SwordOfLight>()
            .ActivateOnEnter<RadiantDesperado>()
            .ActivateOnEnter<LimitBreak>()
            .ActivateOnEnter<ArenaChange>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.WIP, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 739u, NameID = 9462u)]
public sealed class Ex6WarriorOfLight(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsSquare(25f))
{
    public static readonly ArenaBoundsSquare SmallBounds = new(20f);

    private static readonly uint[] _adds = [(uint)OID.SpectralNinja, (uint)OID.SpectralWhiteMage, (uint)OID.SpectralBlackMage, (uint)OID.SpectralDarkKnight,
        (uint)OID.SpectralBard, (uint)OID.SpectralWarrior, (uint)OID.SpectralSummoner, (uint)OID.SpectralEgi, (uint)OID.WyrmOfLight];

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(Enemies(_adds));
    }
}
