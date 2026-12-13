namespace BossMod.Shadowbringers.Extreme.Ex4RubyWeapon;

public enum OID : uint
{
    Boss = 0x2CE2, // R=8.500
    RubyBit = 0x2CE3, // R=0.660
    NaelForm = 0x2CE6, // R=8.500
    RavensImageRage = 0x2CE7, // R=2.550
    RavensImageGrief = 0x2CE8, // R=2.550
    RavensImageHelper = 0x2DAE, // R=2.550
    Helper = 0x233C, // R=0.500
    RubySphere = 0x2D4F, // R=1.000
    RavensflightArrow = 0x1EAF52, // R=0.500
    RavensflightClaw = 0x1EAF53, // R=0.500
    RavensflightQuicksand = 0x1EAF54 // R=0.500
}

public enum AID : uint
{
    Flexiclaw = 19090, // Boss->self, 3.0s cast, single-target
    Retract = 19096, // Boss->self, 0.9s cast, single-target
    Helicoclaw = 19097, // Boss->self, 6.0s cast, single-target
    Ravensflight = 19105, // Boss->self, 8.0s cast, single-target
    MagitekMeteor = 19121, // Magitek Meteor, 3.0s base cast, single-target
    MarkIIMagitekComet = 19126, // Mark II Magitek Comet, 3.0s base cast, single-target
    NegativePersonae = 19133, // Negative Personae, 3.0s base cast, single-target
    OptimizedUltima = 19134, // Boss->self, 4.0s cast, range 40 circle
    RubySphere = 19146, // Helper->location, no cast, range 4 circle
    RubySphereBurst = 19147, // RubySphere->self, no cast, range 6 circle
    Ravensclaw = 19148, // Boss->self, 7.0s cast, range 8 circle
    SpikeOfFlameLarge = 19149, // Helper->self, 0.5s cast, range 8 circle
    SpikeOfFlameSmall = 19150, // Helper->self, 0.5s cast, range 6 circle
    Liquefaction = 19151, // Boss->self, 4.0s cast, single-target
    Undermine = 19152, // Undermine, 4.0s base cast
    MagitekBit = 19153, // Boss->self, 3.0s cast, single-target
    MagitekRay = 19154, // RubyBit->self, 3.0s cast, range 45 width 2 rect
    HelicoclawFirst1 = 19155, // Helper->self, 6.7s cast, range 6 circle
    MagitekCharge = 19156, // Helper->location, 6.0s cast, range 60 circle
    HomingLasers = 19158, // Helper->player, 5.0s cast, range 6 circle
    HighPoweredHomingLasers = 19160, // Helper->players, 5.0s cast, range 6 circle
    Screech = 19182, // Screech, 4.5s base cast, 40y circle
    Landing = 19185, // Landing, 5.0s base cast, 40y circle
    Burst = 19186, // 6y circle
    NegativeAffect = 19192, // Negative Affect, 4.0s base cast, single-target
    ChangeOfHeart = 19196, // Change of Heart, 5.0s base cast, 40y circle
    GreaterMemory = 19197, // Greater Memory, 3.0s base cast, single-target
    NegativeAura = 19198, // Negative Aura, 4.0s base cast, 40y circle
    RubyClaw = 19199, // single-target cast
    RubyClawRepeat = 19200, // Ruby Claw, single-target
    RubyFlare = 19201, // Ruby Flare, 4.0s base cast, 40y circle
    RubyRay = 19202, // Boss->self, 5.0s cast, range 40 width 17 rect
    Stamp = 19203, // Boss->player, 5.0s cast, single-target
    Outrage = 19204, // Outrage, 7.0s base cast, 40y circle
    CutAndRun = 19205, // Boss->location, 5.0s cast, single-target
    RubyDynamics = 19209, // Boss->self, 5.0s cast, range ?-40 donut
    OptimizedUltimaEnrage = 19245, // Boss->self, 15.0s cast, range 40 circle
    HelicoclawRest1 = 19247, // Helper->self, no cast, range 6 circle
    HelicoclawFirst2 = 19716, // Helper->self, 6.7s cast, range 6 circle
    HelicoclawRest2 = 19717, // Helper->self, no cast, range 6 circle
    MeteorStream = 20072, // spread marker
    RavensflightLong = 20075, // Helper->location, 0.5s cast, range 40 width 20 rect
    RavensflightShort = 20076, // Helper->location, 0.5s cast, range 20 width 20 rect
    RavensflightLongClawLeft = 20077, // Helper->location, 0.5s cast, range 40 width 30 rect
    RavensflightLongClawRight = 20078, // Helper->location, 0.5s cast, range 40 width 30 rect
    RavensflightShortClawLeft = 20079, // Helper->location, 0.5s cast, range 20 width 30 rect
    RavensflightShortClawRight = 20080, // Helper->location, 0.5s cast, range 20 width 30 rect
    MeteorStreamVisual = 20082, // Meteor Stream, 4.0s base cast, single-target
    MeteorMine = 20105, // Meteor Mine, 3.0s base cast, single-target
    LunarDynamo = 20144, // 5–22y donut
    IronChariot = 20145 // 9y circle
}

public enum SID : uint
{
    UnwaveringWill = 2207, // Protected by an unseen aegis, rendering all attacks ineffective.
    BlindToRage = 2208, // So consumed by inner rage that the feelings of others pale by comparison. Attacks of players under a Pall of Rage are ineffective.
    BlindToGrief = 2209, // So consumed by inner grief that the feelings of others pale by comparison. Attacks of players under a Pall of Grief are ineffective.
    PallOfRage = 2210, // Afflicted with an unaccountable feeling of anger. Attacks are ineffective against targets Blind to Rage.
    PallOfGrief = 2211 // Afflicted with an unaccountable feeling of loss. Attacks are ineffective against targets Blind to Grief.
}

public enum IconID : uint
{
    RubySphere = 201, // player->self
    MeteorStream = 224 // spread marker
}

sealed class Raidwides(BossModule module) : Components.RaidwideCasts(module, [(uint)AID.OptimizedUltima, (uint)AID.RubyFlare, (uint)AID.Outrage, (uint)AID.ChangeOfHeart]);
sealed class OptimizedUltimaEnrage(BossModule module) : Components.CastHint(module, (uint)AID.OptimizedUltimaEnrage, "Enrage!", true);
sealed class Stamp(BossModule module) : Components.SingleTargetCast(module, (uint)AID.Stamp);
sealed class RubyClaw(BossModule module) : Components.SingleTargetCast(module, (uint)AID.RubyClaw, "Tankbuster x5");
sealed class RubyRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RubyRay, new AOEShapeRect(40f, 8.5f));
sealed class Ravensclaw(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Ravensclaw, 8f);
sealed class SpikeOfFlameLarge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpikeOfFlameLarge, 8f);
sealed class SpikeOfFlameSmall(BossModule module) : Components.SimpleAOEs(module, (uint)AID.SpikeOfFlameSmall, 6f);
sealed class Helicoclaw(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.HelicoclawFirst1, (uint)AID.HelicoclawFirst2], 6f);
sealed class MagitekRay(BossModule module) : Components.SimpleAOEs(module, (uint)AID.MagitekRay, new AOEShapeRect(45f, 1f));
sealed class HomingLasers(BossModule module) : Components.SpreadFromCastTargets(module, (uint)AID.HomingLasers, 6f);
sealed class HighPoweredHomingLasers(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.HighPoweredHomingLasers, 6f, 4);
sealed class RubyDynamics(BossModule module) : Components.SimpleAOEs(module, (uint)AID.RubyDynamics, new AOEShapeDonut(8.5f, 40f));
sealed class Liquefaction(BossModule module) : Components.CastHint(module, (uint)AID.Liquefaction, "Quicksand: get to stable ground!");
sealed class Undermine(BossModule module) : Components.CastHint(module, (uint)AID.Undermine, "Cracks become deadly: stay out of them!");
sealed class CutAndRun(BossModule module) : Components.CastHint(module, (uint)AID.CutAndRun, "Spread to the side edges!");
sealed class MeteorStream(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.MeteorStream, (uint)AID.MeteorStream, 4f, 4.1d);
sealed class NegativeAura(BossModule module) : Components.CastGaze(module, (uint)AID.NegativeAura);
sealed class IronChariot(BossModule module) : Components.SimpleAOEs(module, (uint)AID.IronChariot, 9f);
sealed class LunarDynamo(BossModule module) : Components.SimpleAOEs(module, (uint)AID.LunarDynamo, new AOEShapeDonut(5f, 22f));
sealed class Screech(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Screech, 10f);
sealed class Burst(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Burst, 6f);
sealed class Landing(BossModule module) : Components.CastHints(module, [(uint)AID.Landing, (uint)AID.MagitekCharge], "Proximity damage: move away from the impact!");
sealed class MagitekMeteor(BossModule module) : Components.CastHint(module, (uint)AID.MagitekMeteor, "Hide behind a comet!");
sealed class NegativeAffect(BossModule module) : Components.CastHint(module, (uint)AID.NegativeAffect, "Lead the heads into the opposite colored image!");

sealed class Personae(BossModule module) : Components.GenericInvincible(module)
{
    private readonly List<Actor> _forbidden = [];

    protected override ReadOnlySpan<Actor> ForbiddenTargets(int slot, Actor actor)
    {
        _forbidden.Clear();
        var rage = actor.FindStatus((uint)SID.PallOfRage) != null;
        var grief = actor.FindStatus((uint)SID.PallOfGrief) != null;
        if (!rage && !grief)
        {
            return [];
        }

        AddImages(Module.Enemies((uint)OID.RavensImageRage), rage, grief);
        AddImages(Module.Enemies((uint)OID.RavensImageGrief), rage, grief);
        return CollectionsMarshal.AsSpan(_forbidden);
    }

    private void AddImages(List<Actor> images, bool rage, bool grief)
    {
        for (var i = 0; i < images.Count; ++i)
        {
            var a = images[i];
            if (rage && a.FindStatus((uint)SID.BlindToRage) != null || grief && a.FindStatus((uint)SID.BlindToGrief) != null)
            {
                _forbidden.Add(a);
            }
        }
    }
}

sealed class Ex4RubyWeaponStates : StateMachineBuilder
{
    public Ex4RubyWeaponStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<Raidwides>()
            .ActivateOnEnter<OptimizedUltimaEnrage>()
            .ActivateOnEnter<Stamp>()
            .ActivateOnEnter<RubyClaw>()
            .ActivateOnEnter<RubyRay>()
            .ActivateOnEnter<Ravensclaw>()
            .ActivateOnEnter<SpikeOfFlameLarge>()
            .ActivateOnEnter<SpikeOfFlameSmall>()
            .ActivateOnEnter<Helicoclaw>()
            .ActivateOnEnter<MagitekRay>()
            .ActivateOnEnter<HomingLasers>()
            .ActivateOnEnter<HighPoweredHomingLasers>()
            .ActivateOnEnter<RubyDynamics>()
            .ActivateOnEnter<Liquefaction>()
            .ActivateOnEnter<Undermine>()
            .ActivateOnEnter<RubySphereSpread>()
            .ActivateOnEnter<RubySphereMines>()
            .ActivateOnEnter<Ravensflight>()
            .ActivateOnEnter<CutAndRun>()
            .ActivateOnEnter<MeteorStream>()
            .ActivateOnEnter<NegativeAura>()
            .ActivateOnEnter<IronChariot>()
            .ActivateOnEnter<LunarDynamo>()
            .ActivateOnEnter<Screech>()
            .ActivateOnEnter<Burst>()
            .ActivateOnEnter<Landing>()
            .ActivateOnEnter<MagitekMeteor>()
            .ActivateOnEnter<NegativeAffect>()
            .ActivateOnEnter<Personae>()
            .Raw.Update = () =>
            {
                var nael = module.Enemies((uint)OID.NaelForm);
                return nael.Count != 0 && nael[0].IsDead || module.PrimaryActor.IsDestroyed && nael.Count == 0;
            };
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 718, NameID = 9250, PlanLevel = 80)]
public sealed class Ex4RubyWeapon(WorldState ws, Actor primary) : BossModule(ws, primary, new(100f, 100f), new ArenaBoundsCircle(20f))
{
    private static readonly uint[] _enemies = [(uint)OID.NaelForm, (uint)OID.RavensImageRage, (uint)OID.RavensImageGrief];

    protected override void CalculateModuleAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        var count = hints.PotentialTargets.Count;
        for (var i = 0; i < count; ++i)
        {
            var e = hints.PotentialTargets[i];
            if (e.Actor.OID is (uint)OID.RavensImageRage or (uint)OID.RavensImageGrief)
            {
                e.Priority = 1;
            }
        }
    }

    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        Arena.Actor(PrimaryActor);
        Arena.Actors(this, _enemies);
    }
}
