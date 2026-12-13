namespace BossMod;

public static class Transformation
{
    // list of status effects that disable the player's default action set, but do not disable *all* actions
    // in these cases, we want to prevent active rotation modules from queueing any actions, because they might affect positioning or rotation, or interfere with player's attempt to manually use an action
    // TODO can this be sourced entirely from sheet data? i can't find a field that uniquely identifies these statuses while excluding "stuns" and transformations that do not inhibit the use of actions
    public static readonly uint[] TransformationStatuses = [
        (uint)Roleplay.SID.RolePlaying, // used for almost all solo duties
        (uint)Roleplay.SID.BorrowedFlesh, // used specifically for In from the Cold (Endwalker)
        (uint)Roleplay.SID.FreshPerspective, // sapphire weapon quest

        // hacking intermission gimmick in Tower of Paradigm's Breach boss 3
        (uint)Shadowbringers.Alliance.A33RedGirl.SID.Program000000,
        (uint)Shadowbringers.Alliance.A33RedGirl.SID.ProgramFFFFFFF,

        (uint)Stormblood.Dungeon.D09DrownedCityOfSkalla.D092TheOldOne.SID.Transfiguration,

        565u, // "Transfiguration" from certain pomanders in Palace of the Dead
        439u, // "Toad", palace of the dead
        1546u, // "Odder", heaven-on-high
        3502u, // "Owlet", EO
        1284u, // "Out of the Action", bardam's mettle b2 and probably some others
        404u, // "Transporting", not a transformation but prevents actions
        4235u, // "Rage" status from Phantom Berserker, prevents all actions and movement
        4376u, // "Transporting", variant in Occult Crescent
        4586u, // "Away with the Fae", PT
        4708u, // "Transfiguration", PT
    ];

    public static bool IsTransformStatus(ActorStatus st) => TransformationStatuses.Contains(st.ID);

    public static bool HasTransformationStatus(Actor actor)
    {
        var statuses = actor.Statuses;
        for (var i = 0; i < statuses.Length; ++i)
        {
            if (statuses[i].ID != 0u && TransformationStatuses.Contains(statuses[i].ID))
            {
                return true;
            }
        }
        return false;
    }
}
