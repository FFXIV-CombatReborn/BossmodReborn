namespace BossMod.Stormblood.Dungeon.D07KuganeCastle.D072DojunMaru;

public enum OID : uint
{
    Boss = 0x1A76, // R=2.800
    EliteOnmitsuClone = 0x1A77, // R=2.000
    EliteOnmitsuTatami = 0x1BC8, // R=2.000
    Helper = 0x18D6 // R=0.500
}

public enum AID : uint
{
    AutoAttack = 870, // Boss/EliteOnmitsuClone->player, no cast, single-target

    Issen = 7831, // Boss->player, no cast, single-target
    JujiShuriken = 7832, // Boss->self, 3.0s cast, range 60+R width 3 rect
    JujiShurikenClone = 7840, // 62y line, 3y wide
    ClockworkMedium = 7833, // Boss->self, 3.0s cast, single-target
    ClockworkRaitonVisual = 7835, // Boss->self, 5.0s cast, single-target
    ClockworkRaiton = 7836, // Helper->player, no cast, range 8 circle
    TatamiGaeshiVisual = 7837, // EliteOnmitsuTatami->self, 3.0s cast, single-target
    TatamiGaeshi = 7838, // Helper->self, 3.0s cast, range 42+R width 10 rect
    Harakiri = 7839 // EliteOnmitsuClone->self, 8.0s cast, range 50+R circle
}

public enum IconID : uint
{
    ClockworkRaiton = 95 // player->self
}

sealed class JujiShuriken(BossModule module) : Components.SimpleAOEs(module, (uint)AID.JujiShuriken, new AOEShapeRect(62.8f, 1.5f));
sealed class JujiShurikenClone(BossModule module) : Components.SimpleAOEs(module, (uint)AID.JujiShurikenClone, new AOEShapeRect(62f, 1.5f));
sealed class Harakiri(BossModule module) : Components.RaidwideCast(module, (uint)AID.Harakiri);
sealed class ClockworkRaiton(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.ClockworkRaiton, (uint)AID.ClockworkRaiton, 8f, 5.7d);

sealed class TatamiGaeshi(BossModule module) : Components.GenericAOEs(module, (uint)AID.TatamiGaeshi)
{
    private static readonly AOEShapeRect _shape = new(42f, 5f);
    private readonly List<(ulong VisualID, ulong HelperID, AOEInstance AOE)> _aoes = [];

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor)
    {
        var count = _aoes.Count;
        if (count == 0)
        {
            return [];
        }

        var res = new AOEInstance[count];
        for (var i = 0; i < count; ++i)
        {
            res[i] = _aoes[i].AOE;
        }

        return res;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.TatamiGaeshiVisual)
        {
            _aoes.Add((caster.InstanceID, 0ul, new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell, 0.15d))));
        }
        else if (spell.Action.ID == (uint)AID.TatamiGaeshi)
        {
            for (var i = 0; i < _aoes.Count; ++i)
            {
                var entry = _aoes[i];
                if (entry.HelperID == 0ul && (entry.AOE.Origin - spell.LocXZ).LengthSq() < 1f)
                {
                    _aoes[i] = (entry.VisualID, caster.InstanceID, new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell)));
                    return;
                }
            }
            _aoes.Add((0ul, caster.InstanceID, new(_shape, spell.LocXZ, spell.Rotation, Module.CastFinishAt(spell))));
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID == (uint)AID.TatamiGaeshi)
        {
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (_aoes[i].HelperID == caster.InstanceID)
                {
                    _aoes.RemoveAt(i);
                    return;
                }
            }
        }
        else if (spell.Action.ID == (uint)AID.TatamiGaeshiVisual)
        {
            for (var i = _aoes.Count - 1; i >= 0; --i)
            {
                if (_aoes[i].VisualID == caster.InstanceID && _aoes[i].HelperID == 0ul)
                {
                    _aoes.RemoveAt(i);
                    return;
                }
            }
        }
    }
}

sealed class EliteOnmitsuClone(BossModule module) : Components.Adds(module, (uint)OID.EliteOnmitsuClone, 2)
{
    public override void AddGlobalHints(Actor actor, GlobalHints hints)
    {
        if (ActiveActorsCount != 0)
        {
            hints.Add("Kill the clones quickly!");
        }
    }
}

sealed class D072DojunMaruStates : StateMachineBuilder
{
    public D072DojunMaruStates(BossModule module) : base(module)
    {
        TrivialPhase()
            .ActivateOnEnter<JujiShuriken>()
            .ActivateOnEnter<JujiShurikenClone>()
            .ActivateOnEnter<TatamiGaeshi>()
            .ActivateOnEnter<Harakiri>()
            .ActivateOnEnter<ClockworkRaiton>()
            .ActivateOnEnter<EliteOnmitsuClone>();
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "LTS", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 262, NameID = 6087)]
public sealed class D072DojunMaru(WorldState ws, Actor primary) : BossModule(ws, primary, new(280f, 50f), new ArenaBoundsRect(19.8f, 19.95f));
