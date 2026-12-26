namespace BossMod.Dawntrail.Savage.M12SLindwurm;

[ConfigKey("encounter.m12slindwurm")]
[ConfigDisplay(Order = 0x170, Parent = typeof(DawntrailConfig))]
public sealed class M12SLindwurmConfig : ConfigNode
{
    public enum WTFDIGMortal
    {
        [PropertyDisplay("Roles (supports on the purple orb side)")]
        Roles,
        [PropertyDisplay("Toxic Friends (conga priority)")]
        Toxic
    }

    [PropertyDisplay("Use WTFDIG strats (wtfdig.info/74/m12s)", tooltip: "Draws your positions and shows hint text for the selected strat. Needs party roles to be assigned.")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG Mortal Slayer", depends: nameof(UseWTFDIG))]
    public WTFDIGMortal WTFDIGMortalSlayer = WTFDIGMortal.Roles;
}
