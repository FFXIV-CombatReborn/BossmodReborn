namespace BossMod.Stormblood.Alliance.A21Famfrit;

class TidePod(BossModule module) : Components.SingleTargetCast(module, (uint)AID.TidePod);
class WaterIV(BossModule module) : Components.RaidwideCast(module, (uint)AID.WaterIV);
class Explosion(BossModule module) : Components.RaidwideCast(module, (uint)AID.Explosion);
class DarkeningDeluge(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkeningDeluge, 8f);
class Tsunami9(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.Tsunami9, 15f, stopAtWall: true, kind: Kind.AwayFromOrigin);
class Materialize(BossModule module) : Components.SimpleAOEs(module, (uint)AID.Materialize, 6f);
class DarkRain2(BossModule module) : Components.SimpleAOEs(module, (uint)AID.DarkRain2, 8f);
class BrinyCannonade(BossModule module) : Components.SpreadFromIcon(module, (uint)IconID.Spreadmarker, (uint)AID.BrinyCannonade2, 6f, 5.2d);
class DarkCannonade(BossModule module) : Components.StackTogether(module, (uint)IconID.DoritoStack, 5.1f, 3f);
class Adds(BossModule module) : Components.Adds(module, (uint)OID.DarkRain, 1);

class DarkEwer(BossModule module) : Components.Voidzone(module, 6f, GetEwers, 4f)
{
    private static List<Actor> GetEwers(BossModule module)
    {
        var enemies = module.Enemies((uint)OID.DarkEwer);
        var count = enemies.Count;
        List<Actor> active = [with(count)];
        for (var i = 0; i < count; ++i)
        {
            var e = enemies[i];
            if (!e.IsDead && e.EventState != 7)
            {
                active.Add(e);
            }
        }
        return active;
    }
}

class TsunamiCone(BossModule module) : Components.GenericAOEs(module)
{
    private static readonly AOEShapeCone _shape = new(36.5f, 60f.Degrees());
    private readonly List<AOEInstance> _aoes = [];
    private int _hits;

    public override ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor) => CollectionsMarshal.AsSpan(_aoes);

    private void SetAOE(Angle direction, DateTime activation)
    {
        _aoes.Clear();
        _aoes.Add(new(_shape, Module.Center, direction, activation));
        _hits = 0;
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Tsunami1:
                SetAOE(spell.Rotation + 180f.Degrees(), WorldState.FutureTime(11.2d));
                break;
            case (uint)AID.Tsunami2:
                SetAOE(spell.Rotation, WorldState.FutureTime(11.2d));
                break;
            case (uint)AID.Tsunami3:
                SetAOE(spell.Rotation - 90f.Degrees(), WorldState.FutureTime(11.2d));
                break;
            case (uint)AID.Tsunami4:
                SetAOE(spell.Rotation + 90f.Degrees(), WorldState.FutureTime(11.2d));
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.Tsunami1:
            case (uint)AID.Tsunami5:
                SetAOE(spell.Rotation + 180f.Degrees(), WorldState.FutureTime(8.2d));
                break;
            case (uint)AID.Tsunami2:
            case (uint)AID.Tsunami7:
                SetAOE(spell.Rotation, WorldState.FutureTime(8.2d));
                break;
            case (uint)AID.Tsunami3:
            case (uint)AID.Tsunami8:
                SetAOE(spell.Rotation - 90f.Degrees(), WorldState.FutureTime(8.2d));
                break;
            case (uint)AID.Tsunami4:
            case (uint)AID.Tsunami6:
                SetAOE(spell.Rotation + 90f.Degrees(), WorldState.FutureTime(8.2d));
                break;
            case (uint)AID.Tsunami10:
                SetAOE(spell.Rotation, WorldState.CurrentTime);
                break;
            case (uint)AID.Tsunami11:
                if (++_hits >= 9)
                {
                    _aoes.Clear();
                    _hits = 0;
                }
                break;
        }
    }
}

[ModuleInfo(BossModuleInfo.Maturity.Contributed, Contributors = "The Combat Reborn Team (LTS)", GroupType = BossModuleInfo.GroupType.CFC, GroupID = 550, NameID = 7245, SortOrder = 1)]
public class A21Famfrit(WorldState ws, Actor primary) : BossModule(ws, primary, new(-200f, 70f), new ArenaBoundsCircle(35f));
