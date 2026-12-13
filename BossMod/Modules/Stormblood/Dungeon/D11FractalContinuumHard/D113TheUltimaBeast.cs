namespace BossMod.Stormblood.Dungeon.D11FractalContinuumHard.D113TheUltimaBeast;

public enum OID : uint
{
    Boss = 0x20C8, // R=8.120
    FlareStar = 0x20C9, // R=0.500
    Helper = 0x18D6, // R=0.500
    MagmaPuddle = 0x1EA8BB // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss->player, no cast, single-target
    DeathSpin1 = 10157, // Boss->self, 6.0s cast, range 13 circle
    DeathSpin2 = 10158, // Death Spin, 6.0s base cast, 13y circle
    AetherBend1 = 10159, // Boss->self, 6.0s cast, range 30 circle
    AetherBend2 = 10160, // Boss->self, 6.0s cast, range 30 circle
    ForbornBeast = 10161, // Boss->self, 3.0s cast, single-target
    DemiUltima = 10162, // Boss->self, 6.0s cast, range 40 circle
    DemiUltimaEnrage = 10163, // Boss->self, 40.0s cast, range 40 circle
    AllaganFlareVisual = 10164, // Boss->self, 3.0s cast, single-target
    AllaganGravityVisual = 10165, // Boss->self, 5.5s cast, single-target
    FlareStarVisual = 10166, // Boss->self, 2.0s cast, single-target
    LightPillarVisual = 10167, // Boss->self, 3.0s cast, single-target
    AllaganFlare = 10168, // Helper->player, 5.0s cast, range 80 circle
    AllaganGravity = 10169, // Helper->location, no cast, range 6 circle
    LightPillarCenter = 10170, // Helper->self, 2.2s cast, range 3 circle
    LightPillarSpoke = 10171, // Helper->self, 2.2s cast, range 3 circle
    LightPillarTravel = 10172, // Helper->self, no cast, range 3 circle
    FlareStar = 10173 // FlareStar->self, 7.0s cast, range 40+R circle
}

public enum SID : uint
{
    DamageUp = 290, // Boss->Helper/Boss, extra=0x0
    VulnerabilityUp = 202 // Damage taken is increased.
}

public enum IconID : uint
{
    AllaganGravity = 28, // player->self
    AllaganFlare = 87 // player->self
}

sealed class DeathSpin(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.DeathSpin1, (uint)AID.DeathSpin2], 13f);
sealed class AetherBend(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.AetherBend1, (uint)AID.AetherBend2], new AOEShapeDonut(8f, 30f));
sealed class DemiUltima(BossModule module) : Components.RaidwideCast(module, (uint)AID.DemiUltima);
sealed class DemiUltimaEnrage(BossModule module) : Components.CastHint(module, (uint)AID.DemiUltimaEnrage, "Enrage!", true);
sealed class AllaganGravity(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.AllaganGravity, (uint)AID.AllaganGravity, 6f, 6.5d);
sealed class AllaganFlare(BossModule module) : Components.BaitAwayCast(module, (uint)AID.AllaganFlare, new AOEShapeCircle(15f), true);
sealed class FlareStar(BossModule module) : Components.ProximityAOEs(module, (uint)AID.FlareStar, 20f);

sealed class MagmaPuddle(BossModule module) : Components.Voidzone(module, 10.5f, GetVoidzones)
{
    private static List<Actor> GetVoidzones(BossModule module)
    {
        var zones = module.Enemies((uint)OID.MagmaPuddle);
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

sealed class LightPillar(BossModule module) : Components.Exaflare(module, 3f)
{
    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        var id = spell.Action.ID;
        if (id == (uint)AID.LightPillarCenter)
        {
            Lines.Add(new(caster.Position, default, Module.CastFinishAt(spell), 0d, 1, 1));
        }
        else if (id == (uint)AID.LightPillarSpoke)
        {
            var pos = caster.Position;
            var step = 4.5f * spell.Rotation.ToDirection();
            var center = Arena.Center;
            var explosions = 1;
            while ((pos + explosions * step - center).LengthSq() < 331.24f)
            {
                ++explosions;
            }

            Lines.Add(new(pos, step, Module.CastFinishAt(spell), 1.03d, explosions, 3));
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.LightPillarCenter or (uint)AID.LightPillarSpoke or (uint)AID.LightPillarTravel)
        {
            ++NumCasts;
            var pos = caster.Position;
            var count = Lines.Count;
            for (var i = 0; i < count; ++i)
            {
                if (Lines[i].Next.AlmostEqual(pos, 1f))
                {
                    AdvanceLine(Lines[i], pos);
                    if (Lines[i].ExplosionsLeft <= 0)
                    {
                        Lines.RemoveAt(i);
                    }

                    return;
                }
            }
        }
    }
}

sealed class D113TheUltimaBeastStates : StateMachineBuilder
{
    public D113TheUltimaBeastStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<DeathSpin>()
            .ActivateOnEnter<AetherBend>()
            .ActivateOnEnter<DemiUltima>()
            .ActivateOnEnter<DemiUltimaEnrage>()
            .ActivateOnEnter<AllaganGravity>()
            .ActivateOnEnter<AllaganFlare>()
            .ActivateOnEnter<FlareStar>()
            .ActivateOnEnter<MagmaPuddle>()
            .ActivateOnEnter<LightPillar>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 285, NameID = 7058)]
public sealed class D113TheUltimaBeast(WorldState ws, Actor primary) : BossModule(ws, primary, new(0f, 300f), new ArenaBoundsCircle(19.5f));
