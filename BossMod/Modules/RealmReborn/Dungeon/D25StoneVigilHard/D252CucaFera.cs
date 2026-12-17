namespace BossMod.RealmReborn.Dungeon.D25StoneVigilHard.D252CucaFera;

public enum OID : uint
{
    Boss = 0xBB8, // R=6.250
    Add1 = 0xBB9, // R=1.760
    Add2 = 0xBBA, // R=1.000
    Bertha = 0xC1B, // R=0.500, cannon
    Helper = 0xD25 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 872, // Boss/Sordes->HouseDurendaireKnight/HouseDurendaireKnight1/HouseDurendaireKnight2/HouseDurendaireKnight3, no cast, single-target
    AutoAttackAdd = 870, // Paleoaevis/HouseDurendaireKnight/HouseDurendaireKnight1->player/Boss, no cast, single-target
    HardStomp = 2299, // Boss->self, 5.0s cast, range 40+R circle
    Diamondback = 2300, // Boss->self, 2.5s cast, single-target
    Whipstream = 2302, // Helper->location, no cast, range 8 circle
    WhipstreamEnd = 2303, // Boss->self, no cast, single-target
    CannonballRicochet = 2304, // Helper->location, no cast, range 5 circle, cannon shot reflected back onto the cannon while the boss is invulnerable
    IronKiss = 2307, // Bertha->location, no cast, range 5 circle
    SpindlyFinger = 2308, // Bertha->location, no cast, range 5 circle, stun
    CannonballRicochetShot = 2309, // Bertha->Boss, no cast, single-target
    ElectricVelitation = 2305, // Add1->location, 3.0s cast, range 5 circle
    TailChase = 2306, // Add2->self, 2.5s cast, range 3+R circle
    FallingSky = 2336 // Boss->self, no cast, range 50+R circle
}

public enum SID : uint
{
    Diamondback = 529, // Boss->Boss, extra=0x0
    Invincibility = 325 // none->Boss, extra=0x0, during Whipstream spin
}

sealed class HardStomp(BossModule module) : Components.RaidwideCast(module, (uint)AID.HardStomp);
sealed class ElectricVelitation(BossModule module) : Components.SimpleAOEs(module, (uint)AID.ElectricVelitation, 5f);
sealed class TailChase(BossModule module) : Components.SimpleAOEs(module, (uint)AID.TailChase, 4f);
sealed class CucaFeraAdds(BossModule module) : Components.AddsMulti(module, [(uint)OID.Add1, (uint)OID.Add2], 1);
sealed class Diamondback(BossModule module) : Components.CastHint(module, (uint)AID.Diamondback, "Stop cannon fire, boss reflects cannonballs!", true);

sealed class Whipstream(BossModule module) : Components.GenericAOEs(module, (uint)AID.Whipstream)
{
    private static readonly AOEShapeCircle _shape = new(8f);
    private readonly AOEInstance[] _aoe = new AOEInstance[1];
    private bool _active;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => _active ? _aoe : [];

    public override void OnActorModelStateChange(Actor actor, byte modelState, byte animState1, byte animState2)
    {
        if (actor != Module.PrimaryActor)
        {
            return;
        }
        if (modelState is 4 or 8)
        {
            if (!_active)
            {
                _aoe[0] = new(_shape, actor.Position.Quantized(), default, WorldState.FutureTime(modelState == 4 ? 3d : 0.1d));
                _active = true;
            }
        }
        else
        {
            _active = false;
        }
    }

    public override void Update()
    {
        if (_active)
        {
            _aoe[0].Origin = Module.PrimaryActor.Position.Quantized();
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.WhipstreamEnd)
        {
            _active = false;
        }
    }
}

sealed class CannonballRicochet(BossModule module) : Components.GenericAOEs(module, (uint)AID.CannonballRicochet)
{
    private static readonly AOEShapeCircle _shape = new(5f);
    private readonly List<AOEInstance> _aoes = new(4);

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    public override void Update()
    {
        var boss = Module.PrimaryActor;
        var reflecting = boss.FindStatus((uint)SID.Diamondback) != null || boss.FindStatus((uint)SID.Invincibility) != null;
        if (!reflecting)
        {
            _aoes.Clear();
            return;
        }
        if (_aoes.Count != 0)
        {
            return;
        }
        var cannons = Module.Enemies((uint)OID.Bertha);
        var count = cannons.Count;
        var activation = WorldState.FutureTime(1d);
        for (var i = 0; i < count; ++i)
        {
            var pos = cannons[i].Position.Quantized();
            var duplicate = false;
            var countA = _aoes.Count;
            for (var j = 0; j < countA; ++j)
            {
                if (_aoes[j].Origin.InCircle(pos, 1f))
                {
                    duplicate = true;
                    break;
                }
            }
            if (!duplicate)
            {
                _aoes.Add(new(_shape, pos, default, activation));
            }
        }
    }
}

sealed class D252CucaFeraStates : StateMachineBuilder
{
    public D252CucaFeraStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<HardStomp>()
            .ActivateOnEnter<ElectricVelitation>()
            .ActivateOnEnter<TailChase>()
            .ActivateOnEnter<CucaFeraAdds>()
            .ActivateOnEnter<Diamondback>()
            .ActivateOnEnter<Whipstream>()
            .ActivateOnEnter<CannonballRicochet>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 25, NameID = 2775)]
public sealed class D252CucaFera(WorldState ws, Actor primary) : BossModule(ws, primary, new(0.15f, -248.25f), new ArenaBoundsSquare(22.5f));
