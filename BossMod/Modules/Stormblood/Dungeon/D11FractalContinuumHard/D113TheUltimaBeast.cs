namespace BossMod.Stormblood.Dungeon.D11FractalContinuumHard.D113TheUltimaBeast;

public enum OID : uint
{
    Boss = 0x20C8,
    FlareStar = 0x20C9,
    Helper = 0x18D6,
    MagmaPuddle = 0x1EA8BB
}

public enum AID : uint
{
    AutoAttack = 870,
    DeathSpin1 = 10157,
    DeathSpin2 = 10158,
    AetherBend1 = 10159,
    AetherBend2 = 10160,
    ForbornBeast = 10161,
    DemiUltima = 10162,
    DemiUltimaEnrage = 10163,
    AllaganFlareVisual = 10164,
    AllaganGravityVisual = 10165,
    FlareStarVisual = 10166,
    LightPillarVisual = 10167,
    AllaganFlare = 10168,
    AllaganGravity = 10169,
    LightPillarCenter = 10170,
    LightPillarSpoke = 10171,
    LightPillarTravel = 10172,
    FlareStar = 10173
}

public enum SID : uint
{
    DamageUp = 290,
    VulnerabilityUp = 202
}

public enum IconID : uint
{
    AllaganGravity = 28,
    AllaganFlare = 87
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
            if (zones[i].EventState != 7)
                res.Add(zones[i]);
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
                ++explosions;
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
                        Lines.RemoveAt(i);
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
