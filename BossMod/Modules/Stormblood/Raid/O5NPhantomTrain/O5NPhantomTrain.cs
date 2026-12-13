namespace BossMod.Stormblood.Raid.O5NPhantomTrain;

public enum OID : uint
{
    Boss = 0x213E, // R15.750, the train south of the cart
    Helper = 0x18D6, // R0.500
    WrothGhost = 0x21AB, // R1.800, the squares
    Ghost = 0x213F, // R1.800, chasers
    PassengerGhost = 0x2148, // R1.000, the ghost inside a passenger car
    PassengerGhost2 = 0x21E8, // R1.000
    Siegfried = 0x214D, // R0.500, x0 (spawn during fight), special ghost inside a passenger car
    PutridPassenger = 0x2140, // R0.500
    DoomChimney = 0x2174, // R3.850, on the train roof
    Phantom = 0x214F, // R1.000
    CartJump = 0x1EA940, // R2.000
    RoofJump = 0x1EA941, // R2.000
}

public enum AID : uint
{
    AutoAttack = 10402, // Boss->player, no cast, single-target
    Encumber = 10414, // WrothGhost->self, 4.0s cast, 8x10 rect
    HeadOn = 10404, // Boss->self, 7.0s cast, single-target
    HeadOnAOE = 10415, // Helper->location, 7.8s cast, range 50 circle
    SaintlyBeam = 10410, // Helper->self, no cast, range 6 circle
    SaintlyBeamVisual = 10431, // Boss->self, no cast, single-target
    DiabolicHeadlamp = 10406, // Boss->self, 5.0s cast, single-target
    DiabolicHeadlampAOE = 10416, // Helper->self, no cast, range 50 width 6 rect
    DiabolicWhistle = 10405, // Boss->self, 1.5s cast, single-target
    Possess = 10412, // Ghost->self, no cast, range 3 circle
    DiabolicWind = 10425, // Helper->location, no cast, range 5 circle
    DiabolicLight = 10426, // Helper->location, 5.0s cast, range 50 circle, proximity
    AcidRain = 10427, // Boss->self, 3.0s cast, single-target
    AcidRainAOE = 10411, // Helper->location, no cast, range 50 circle
    DoomStrike = 10403, // Boss->player, 3.5s cast, single-target, tankbuster
    DiabolicChimney = 10409, // Boss->self, no cast, single-target
}

public enum SID : uint
{
    Prey = 1253, // drops Diabolic Light where you are standing
    Throttle = 938, // get caught by a ghost on purpose
}

public enum IconID : uint
{
    SaintlyBeam = 1, // player or wroth ghost, spotlight resolves 11.1s later
    DiabolicWind = 70, // player
}

sealed class Encumber(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeRect Shape = new(4, 5, 4);
    private readonly Dictionary<ulong, DateTime> _telegraph = [];
    private readonly HashSet<ulong> _solid = [];
    private readonly List<AOEInstance> _aoes = [];
    private readonly List<Actor> _blocks = [];
    private SaintlyBeam? _beams;

    public List<Actor> ActiveBlocks
    {
        get
        {
            _blocks.Clear();
            var ghosts = Module.Enemies((uint)OID.WrothGhost);
            for (var i = 0; i < ghosts.Count; ++i)
            {
                if (Visible(ghosts[i]))
                {
                    _blocks.Add(ghosts[i]);
                }
            }
            return _blocks;
        }
    }

    private bool Visible(Actor ghost) => !ghost.IsDead && (_telegraph.ContainsKey(ghost.InstanceID) || _solid.Contains(ghost.InstanceID)) && (_beams ??= Module.FindComponent<SaintlyBeam>())?.Cleared(ghost) != true;

    private bool Solid(Actor ghost) => _solid.Contains(ghost.InstanceID) || _telegraph.TryGetValue(ghost.InstanceID, out var at) && WorldState.CurrentTime >= at;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        var ghosts = Module.Enemies((uint)OID.WrothGhost);
        for (var i = 0; i < ghosts.Count; ++i)
        {
            var ghost = ghosts[i];
            if (!Visible(ghost))
            {
                continue;
            }

            var solid = Solid(ghost);
            var activation = _telegraph.GetValueOrDefault(ghost.InstanceID);
            _aoes.Add(new(Shape, ghost.Position, activation: solid ? default : activation, risky: !solid));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        var ghosts = Module.Enemies((uint)OID.WrothGhost);
        for (var i = 0; i < ghosts.Count; ++i)
        {
            var ghost = ghosts[i];
            if (Visible(ghost) && Solid(ghost))
            {
                hints.TemporaryObstacles.Add(new SDRect(ghost.Position, new Angle(), 4f, 4f, 5f));
            }
        }
    }

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor.OID == (uint)OID.WrothGhost && modelState == 4)
        {
            _telegraph.TryAdd(actor.InstanceID, WorldState.FutureTime(4.2f));
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.Encumber)
        {
            _telegraph[caster.InstanceID] = Module.CastFinishAt(spell);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.Encumber)
        {
            return;
        }

        _telegraph.Remove(caster.InstanceID);
        _solid.Add(caster.InstanceID);
    }

    public override void OnActorDestroyed(Actor actor)
    {
        _telegraph.Remove(actor.InstanceID);
        _solid.Remove(actor.InstanceID);
    }

    public override void Update()
    {
        _beams ??= Module.FindComponent<SaintlyBeam>();
        var ghosts = Module.Enemies((uint)OID.WrothGhost);
        for (var i = 0; i < ghosts.Count; ++i)
        {
            var ghost = ghosts[i];
            if (ghost.IsDead || _beams?.Cleared(ghost) == true)
            {
                _telegraph.Remove(ghost.InstanceID);
                _solid.Remove(ghost.InstanceID);
                continue;
            }
            if (ghost.ModelState.ModelState == 4 && !_solid.Contains(ghost.InstanceID))
            {
                _telegraph.TryAdd(ghost.InstanceID, WorldState.FutureTime(4.2f));
            }
        }
    }
}

sealed class HeadOn(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle Shape = new(30f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.HeadOnAOE)
        {
            _aoes.Add(new(Shape, spell.LocXZ, activation: Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.HeadOnAOE)
        {
            O5NPhantomTrain.RemoveByActor(_aoes, caster.InstanceID);
        }
    }
}

sealed class SaintlyBeam(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle Shape = new(6);
    private readonly List<Beam> _beams = [];
    private readonly HashSet<ulong> _cleared = [];
    private readonly List<AOEInstance> _aoes = [];
    private readonly List<Actor> _candidates = [];
    private Encumber? _encumber;

    public bool Cleared(Actor ghost) => _cleared.Contains(ghost.InstanceID);

    private Actor? TetheredGhost(Actor player)
    {
        var ghosts = Module.Enemies((uint)OID.Ghost);
        for (var i = 0; i < ghosts.Count; ++i)
        {
            var g = ghosts[i];
            if (!g.IsDead && g.Tether.ID != 0 && g.Tether.Target == player.InstanceID)
            {
                return g;
            }
        }
        return null;
    }

    private bool HasUnlockedBeam(ulong targetID)
    {
        for (var i = 0; i < _beams.Count; ++i)
        {
            var b = _beams[i];
            if (b.Target.InstanceID == targetID && b.Locked == null)
            {
                return true;
            }
        }
        return false;
    }

    private bool IsBeamTarget(ulong id)
    {
        for (var i = 0; i < _beams.Count; ++i)
        {
            if (_beams[i].Target.InstanceID == id)
            {
                return true;
            }
        }
        return false;
    }

    public WPos? BaitSpot(Actor player)
    {
        if (TetheredGhost(player) != null)
        {
            return null;
        }

        if (!HasUnlockedBeam(player.InstanceID))
        {
            return null;
        }

        _encumber ??= Module.FindComponent<Encumber>();
        var source = _encumber?.ActiveBlocks ?? Module.Enemies((uint)OID.WrothGhost);
        var ghosts = _candidates;
        ghosts.Clear();
        for (var i = 0; i < source.Count; ++i)
        {
            var g = source[i];
            if (!g.IsDead && !_cleared.Contains(g.InstanceID) && !IsBeamTarget(g.InstanceID))
            {
                ghosts.Add(g);
            }
        }
        ghosts.Sort(static (a, b) => a.Position.Z.CompareTo(b.Position.Z));

        WPos? best = null;
        var bestDist = float.MaxValue;
        for (var i = 0; i + 1 < ghosts.Count; ++i)
        {
            var delta = ghosts[i + 1].Position - ghosts[i].Position;
            if (delta.LengthSq() is < 36 or > 144)
            {
                continue;
            }

            var mid = ghosts[i].Position + delta * 0.5f;
            var dist = (mid - player.Position).LengthSq();
            if (dist < bestDist)
            {
                bestDist = dist;
                best = mid;
            }
        }
        if (best != null)
        {
            return best;
        }

        for (var g = 0; g < ghosts.Count; ++g)
        {
            var ghost = ghosts[g];
            ReadOnlySpan<WPos> spots = [ghost.Position + new WDir(5.3f, 0f), ghost.Position + new WDir(-5.3f, 0f), ghost.Position + new WDir(0f, 4.3f), ghost.Position + new WDir(0f, -4.3f)];
            for (var s = 0; s < spots.Length; ++s)
            {
                var spot = spots[s];
                var dist = (spot - player.Position).LengthSq();
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = spot;
                }
            }
        }
        return best;
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        _aoes.Clear();
        for (var i = 0; i < _beams.Count; ++i)
        {
            var beam = _beams[i];
            if (beam.Target.IsDead && beam.Locked == null)
            {
                continue;
            }

            var chasing = beam.Locked == null && beam.Target.InstanceID == actor.InstanceID;
            _aoes.Add(new(Shape, beam.Locked ?? beam.Target.Position, activation: beam.Activation, risky: !chasing));
        }
        return CollectionsMarshal.AsSpan(_aoes);
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (TetheredGhost(actor) is Actor ghost && HasUnlockedBeam(actor.InstanceID))
        {
            var ghostPos = ghost.Position;
            hints.GoalZones.Add(p =>
            {
                var distance = (p - ghostPos).Length();
                return distance is >= 4.5f and <= 5.5f ? 10f : 0f;
            });
            return;
        }
        if (BaitSpot(actor) is WPos spot)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(spot, 0.4f, 10f));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (TetheredGhost(actor) != null && HasUnlockedBeam(actor.InstanceID))
        {
            hints.Add("Bait the ghost into the beam!");
        }
        else if (BaitSpot(actor) != null)
        {
            hints.Add("Bait the beam onto a ghost!");
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.SaintlyBeam)
        {
            _beams.Add(new(actor, WorldState.FutureTime(11.1f), WorldState.FutureTime(8.5f)));
        }
    }

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor.OID != (uint)OID.Phantom || animState1 != 1)
        {
            return;
        }

        Beam? best = null;
        var bestDist = 16f;
        foreach (var beam in _beams)
        {
            if (beam.Locked != null)
            {
                continue;
            }

            var dist = (beam.Target.Position - actor.Position).LengthSq();
            if (dist < bestDist)
            {
                bestDist = dist;
                best = beam;
            }
        }
        best?.Locked = actor.Position;
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.SaintlyBeam)
        {
            return;
        }

        foreach (var t in spell.Targets)
        {
            _cleared.Add(t.ID);
        }
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = _beams.Count - 1; i >= 0; --i)
        {
            var beam = _beams[i];
            if (now > beam.Activation)
            {
                _beams.RemoveAt(i);
                continue;
            }
            if (beam.Locked == null && now >= beam.LockAt)
            {
                beam.Locked = beam.Target.Position;
            }
        }
    }

    private sealed class Beam(Actor target, DateTime activation, DateTime lockAt)
    {
        public Actor Target = target;
        public DateTime Activation = activation;
        public DateTime LockAt = lockAt;
        public WPos? Locked;
    }
}

sealed class DiabolicHeadlamp(BossModule module) : Components.GenericAOEs(module)
{
    private readonly AOEInstance[] _oneAOEInstance = new AOEInstance[1];
    private static readonly AOEShapeRect Shape = new(60f, 3f, invertForbiddenZone: true);
    private static readonly WPos Origin = new(0f, -22f);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        if (Module.PrimaryActor.CastInfo is not ActorCastInfo cast || cast.Action.ID != (uint)AID.DiabolicHeadlamp)
        {
            return [];
        }

        var target = WorldState.Actors.Find(Module.PrimaryActor.TargetID);
        return target != null ? _oneAOEInstance.Single(new(Shape, Origin, Angle.FromDirection(target.Position - Origin), Module.CastFinishAt(cast), Colors.SafeFromAOE)) : [];
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        var aoes = ActiveAOEs(slot, actor);
        if (aoes.Length != 0)
        {
            hints.Add("Stack in the line", !aoes[0].Check(actor.Position));
        }
    }
}

sealed class DiabolicWind(BossModule module) : Components.UniformStackSpread(module, default, 5f)
{
    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.DiabolicWind)
        {
            AddSpread(actor, WorldState.FutureTime(5.5f));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID != (uint)AID.DiabolicWind)
        {
            return;
        }

        var pos = spell.TargetXZ;
        var now = WorldState.CurrentTime;
        for (var i = Spreads.Count - 1; i >= 0; --i)
        {
            var s = Spreads[i];
            if (s.Target.Position.AlmostEqual(pos, 10f) || now >= s.Activation)
            {
                Spreads.RemoveAt(i);
            }
        }
    }

    public override void Update()
    {
        var now = WorldState.CurrentTime;
        for (var i = Spreads.Count - 1; i >= 0; --i)
        {
            if (now > Spreads[i].Activation)
            {
                Spreads.RemoveAt(i);
            }
        }
    }
}
sealed class DiabolicLight(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCircle Shape = new(15f);
    private static readonly WPos Bait = new(0f, 22f);
    private readonly List<AOEInstance> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DiabolicLight)
        {
            _aoes.Add(new(Shape, spell.LocXZ, activation: Module.CastFinishAt(spell), actorID: caster.InstanceID));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.DiabolicLight)
        {
            O5NPhantomTrain.RemoveByActor(_aoes, caster.InstanceID);
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (actor.FindStatus((uint)SID.Prey) != null)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(Bait, 3f, 5f));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Prey) != null)
        {
            hints.Add("Bait to the back of the train!");
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }
}

sealed class AcidRain(BossModule module) : Components.RaidwideCast(module, (uint)AID.AcidRain);
sealed class DoomStrike(BossModule module) : Components.SingleTargetCast(module, (uint)AID.DoomStrike);
sealed class ChasingGhost(BossModule module) : Components.Voidzone(module, 4f, GetGhosts)
{
    private static Actor[] GetGhosts(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.Ghost);
        var count = enemies.Count;
        if (count == 0)
        {
            return [];
        }

        var ghosts = new Actor[count];
        var index = 0;
        for (var i = 0; i < count; ++i)
        {
            if (!enemies[i].IsDead)
            {
                ghosts[index++] = enemies[i];
            }
        }
        return ghosts[..index];
    }

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
        => actor.FindStatus((uint)SID.Throttle) != null ? [] : base.ActiveAOEs(slot, actor);

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (actor.FindStatus((uint)SID.Throttle) != null)
        {
            Actor? ghost = null;
            var best = float.MaxValue;
            var ghosts = GetGhosts(Module);
            for (var i = 0; i < ghosts.Length; ++i)
            {
                var d = (ghosts[i].Position - actor.Position).LengthSq();
                if (d < best)
                {
                    best = d;
                    ghost = ghosts[i];
                }
            }
            if (ghost != null)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(ghost.Position, 1f, 5f));
            }

            return;
        }
        base.AddAIHints(slot, actor, assignment, hints);
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (actor.FindStatus((uint)SID.Throttle) != null)
        {
            hints.Add("Get caught by a ghost");
        }
        else
        {
            base.AddHints(slot, actor, hints);
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (pc.FindStatus((uint)SID.Throttle) == null)
        {
            base.DrawArenaBackground(pcSlot, pc);
            return;
        }
        var ghosts = GetGhosts(Module);
        for (var i = 0; i < ghosts.Length; ++i)
        {
            Arena.ZoneCircle(ghosts[i].Position, 4f, Colors.SafeFromAOE);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (pc.FindStatus((uint)SID.Throttle) == null)
        {
            return;
        }

        var ghosts = GetGhosts(Module);
        for (var i = 0; i < ghosts.Length; ++i)
        {
            Arena.ZoneCircleOutline(ghosts[i].Position, 4f, Colors.Safe);
        }
    }
}

sealed class Passengers(BossModule module) : Components.Adds(module, (uint)OID.PutridPassenger);
sealed class CarGhost(BossModule module) : Components.AddsMulti(module, [(uint)OID.PassengerGhost, (uint)OID.PassengerGhost2, (uint)OID.Siegfried]);
sealed class Chimney(BossModule module) : Components.Adds(module, (uint)OID.DoomChimney);

sealed class JumpPads(BossModule module) : BossComponent(module)
{
    private bool _up;

    public override void OnActorEAnim(Actor actor, uint state)
    {
        if (actor.OID is not (uint)OID.CartJump and not (uint)OID.RoofJump)
        {
            return;
        }

        if (state == 0x00010002)
        {
            _up = true;
        }
        else if (state is 0x00040008 or 0x00040004)
        {
            _up = false;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (!_up || actor.Position.X > 100)
        {
            return;
        }

        var chimney = FirstAlive((uint)OID.DoomChimney, false);
        if (chimney == null)
        {
            return;
        }

        if (actor.Position.X < -20f)
        {
            var pad = Pad((uint)OID.RoofJump);
            if (pad != null && actor.Position.Z < pad.Position.Z + 8f)
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(pad.Position, 1.5f, 10f));
            }
            else
            {
                hints.GoalZones.Add(AIHints.GoalSingleTarget(chimney.Position, 15f, 5f));
            }

            return;
        }

        if (FirstAlive((uint)OID.PutridPassenger, true) == null && Pad((uint)OID.CartJump) is Actor cart)
        {
            hints.GoalZones.Add(AIHints.GoalSingleTarget(cart.Position, 1.5f, 10f));
        }
    }

    public override void AddHints(int slot, Actor actor, TextHints hints)
    {
        if (!_up || actor.Position.X > 100f || FirstAlive((uint)OID.DoomChimney, false) == null)
        {
            return;
        }

        if (actor.Position.X < -20)
        {
            var pad = Pad((uint)OID.RoofJump);
            hints.Add(pad != null && actor.Position.Z < pad.Position.Z + 8 ? "Go to the jump pad!" : "Chase the chimney!");
            return;
        }
        if (FirstAlive((uint)OID.PutridPassenger, true) == null)
        {
            hints.Add("Go to the jump pad!");
        }
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (!_up)
        {
            return;
        }

        if (Pad((uint)OID.CartJump) is { } cart)
        {
            Arena.ZoneCircle(cart.Position, 2, Colors.SafeFromAOE);
        }

        if (Pad((uint)OID.RoofJump) is { } roof)
        {
            Arena.ZoneCircle(roof.Position, 2, Colors.SafeFromAOE);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (!_up)
        {
            return;
        }

        if (Pad((uint)OID.CartJump) is { } cart)
        {
            Arena.ZoneCircleOutline(cart.Position, 2, Colors.Safe);
        }

        if (Pad((uint)OID.RoofJump) is { } roof)
        {
            Arena.ZoneCircleOutline(roof.Position, 2, Colors.Safe);
        }
    }

    private Actor? Pad(uint oid)
    {
        var pads = Module.Enemies(oid);
        return pads.Count != 0 ? pads[0] : null;
    }

    private Actor? FirstAlive(uint oid, bool targetable)
    {
        var actors = Module.Enemies(oid);
        for (var i = 0; i < actors.Count; ++i)
        {
            var a = actors[i];
            if (!a.IsDead && (!targetable || a.IsTargetable))
            {
                return a;
            }
        }
        return null;
    }
}

sealed class O5NPhantomTrainStates : StateMachineBuilder
{
    public O5NPhantomTrainStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Encumber>()
            .ActivateOnEnter<HeadOn>()
            .ActivateOnEnter<SaintlyBeam>()
            .ActivateOnEnter<DiabolicHeadlamp>()
            .ActivateOnEnter<DiabolicWind>()
            .ActivateOnEnter<DiabolicLight>()
            .ActivateOnEnter<AcidRain>()
            .ActivateOnEnter<DoomStrike>()
            .ActivateOnEnter<ChasingGhost>()
            .ActivateOnEnter<Passengers>()
            .ActivateOnEnter<CarGhost>()
            .ActivateOnEnter<Chimney>()
            .ActivateOnEnter<JumpPads>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "croizat (ported from upstream and modified by The Combat Reborn Team - LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 286, NameID = 7127)]
public sealed class O5NPhantomTrain(WorldState ws, Actor primary) : BossModule(ws, primary, MainCenter, MainBounds)
{
    public static readonly WPos MainCenter = new(0, 4);
    public static readonly ArenaBoundsRect MainBounds = new(10f, 20f, mapResolution: 0.1f); // this is needed because the space between the wroths in miniscule
    public static readonly ArenaBoundsRect CarBounds = new(7f, 7f);
    // two car roofs at (-30.6, 1) and (-30.6, 90), connected via jump pad
    private static readonly ArenaBoundsCustom RoofBounds = new([new Rectangle(new(-30.6f, 1f), 7f, 24f), new Rectangle(new(-30.6f, 90f), 7f, 35f)]);

    // remove an AOE added for a specific caster
    public static void RemoveByActor(List<Components.GenericAOEs.AOEInstance> aoes, ulong id)
    {
        for (var i = aoes.Count - 1; i >= 0; --i)
        {
            if (aoes[i].ActorID == id)
            {
                aoes.RemoveAt(i);
            }
        }
    }

    private bool _occupied;

    private static bool Near(WPos a, WPos b, float radius) => (a - b).LengthSq() <= radius * radius;

    private static bool OnRoof(WPos pos) => pos.X < -20;

    // car interior "streams" are eventobjs 0x1EA938-0x1EA93F
    private Actor? CarStream(Actor player)
    {
        for (var oid = 0x1EA938u; oid <= 0x1EA93Fu; ++oid)
        {
            var streams = Enemies(oid);
            for (var i = 0; i < streams.Count; ++i)
            {
                if (Near(player.Position, streams[i].Position, 12f))
                {
                    return streams[i];
                }
            }
        }
        return null;
    }

    protected override void UpdateModule()
    {
        var player = Raid.Player();
        if (player == null)
        {
            return;
        }

        if (CarStream(player) is Actor stream)
        {
            Arena.Center = stream.Position;
            Arena.Bounds = CarBounds;
        }
        else if (OnRoof(player.Position))
        {
            Arena.Center = RoofBounds.Center;
            Arena.Bounds = RoofBounds;
        }
        else
        {
            Arena.Center = MainCenter;
            Arena.Bounds = MainBounds;
        }
    }

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (slot == PartyState.PlayerSlot && Service.Condition?[Dalamud.Game.ClientState.Conditions.ConditionFlag.OccupiedInQuestEvent] == true)
        {
            _occupied = true;
        }

        var stream = CarStream(actor);
        var backOnCart = stream == null && !OnRoof(actor.Position) && MainBounds.Contains(actor.Position - MainCenter);
        if (slot == PartyState.PlayerSlot && _occupied && backOnCart)
        {
            _occupied = false;
        }

        if (stream != null)
        {
            var targets = hints.PotentialTargets;
            for (var i = 0; i < targets.Count; ++i)
            {
                var enemy = targets[i];
                if (!Near(enemy.Actor.Position, stream.Position, 7f))
                {
                    enemy.Priority = AIHints.Enemy.PriorityUndesirable;
                }
            }

            if (stream.IsTargetable && !_occupied)
            {
                hints.InteractWithTarget = stream;
            }
        }
    }

    public override Actor? GetDefaultTarget(int slot)
    {
        var player = Raid.Player();
        if (player == null)
        {
            return base.GetDefaultTarget(slot);
        }

        if (CarStream(player) is Actor stream)
        {
            foreach (var a in WorldState.Actors)
            {
                if (a.Type == ActorType.Enemy && a.IsTargetable && !a.IsDead && Near(a.Position, stream.Position, 7f))
                {
                    return a;
                }
            }
            return null;
        }
        if (_occupied)
        {
            return null;
        }

        if (OnRoof(player.Position))
        {
            var chimneys = Enemies((uint)OID.DoomChimney);
            for (var i = 0; i < chimneys.Count; ++i)
            {
                if (chimneys[i].IsTargetable && !chimneys[i].IsDead)
                {
                    return chimneys[i];
                }
            }
        }
        return base.GetDefaultTarget(slot);
    }
}
