namespace BossMod.Autorotation;

public static class MitigationCatalog
{
    public enum Kind
    {
        None,
        Personal,
        Party
    }

    private static readonly Dictionary<ActionID, Kind> _kinds = Build();

    private static Dictionary<ActionID, Kind> Build()
    {
        Dictionary<ActionID, Kind> res = [];
        void Add<AID>(Kind kind, params AID[] ids) where AID : Enum
        {
            foreach (var id in ids)
            {
                res[ActionID.MakeSpell(id)] = kind;
            }
        }

        Add(Kind.Personal, ClassShared.AID.Rampart);
        Add(Kind.Party, ClassShared.AID.Reprisal, ClassShared.AID.Feint, ClassShared.AID.Addle);
        Add(Kind.Personal, PLD.AID.Sentinel, PLD.AID.Guardian, PLD.AID.Sheltron, PLD.AID.HolySheltron);
        Add(Kind.Party, PLD.AID.DivineVeil, PLD.AID.PassageOfArms);
        Add(Kind.Personal, WAR.AID.Vengeance, WAR.AID.Damnation, WAR.AID.RawIntuition, WAR.AID.Bloodwhetting);
        Add(Kind.Party, WAR.AID.ShakeItOff);
        Add(Kind.Personal, DRK.AID.ShadowWall, DRK.AID.ShadowedVigil, DRK.AID.TheBlackestNight);
        Add(Kind.Party, DRK.AID.DarkMissionary);
        Add(Kind.Personal, GNB.AID.Nebula, GNB.AID.GreatNebula, GNB.AID.HeartOfStone, GNB.AID.HeartOfCorundum, GNB.AID.Camouflage);
        Add(Kind.Party, GNB.AID.HeartOfLight);
        Add(Kind.Party, WHM.AID.Temperance, WHM.AID.PlenaryIndulgence);
        Add(Kind.Party, SCH.AID.SacredSoil, SCH.AID.Expedient, SCH.AID.FeyIllumination);
        Add(Kind.Party, AST.AID.CollectiveUnconscious, AST.AID.NeutralSect);
        Add(Kind.Party, SGE.AID.Kerachole, SGE.AID.Holos, SGE.AID.Panhaima);
        Add(Kind.Party, BRD.AID.Troubadour);
        Add(Kind.Party, MCH.AID.Tactician);
        Add(Kind.Party, DNC.AID.ShieldSamba);
        Add(Kind.Party, RDM.AID.MagickBarrier);
        return res;
    }

    public static Kind Classify(ActionID action) => _kinds.GetValueOrDefault(action);

    public static Kind Classify(StrategyConfigTrack config, int option)
        => option > 0 && PlanFactory.IsReadableByRotationSolver(config) ? Classify(config.AssociatedActions[option - 1]) : Kind.None;

    public static bool Covers(Kind kind, StateMachine.StateHint hint, Class cls)
    {
        if ((hint & StateMachine.StateHint.Raidwide) != 0 && kind == Kind.Party)
        {
            return true;
        }
        return (hint & StateMachine.StateHint.Tankbuster) != 0 && cls.GetRole() == Role.Tank && kind is Kind.Personal or Kind.Party;
    }

    public static bool Relevant(StateMachine.StateHint hint, Class cls)
        => (hint & StateMachine.StateHint.Raidwide) != 0 || (hint & StateMachine.StateHint.Tankbuster) != 0 && cls.GetRole() == Role.Tank;
}
