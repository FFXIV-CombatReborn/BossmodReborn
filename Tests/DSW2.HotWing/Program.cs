using BossMod;
using BossMod.Endwalker.Ultimate.DSW2;

var actor = new Actor();
var wing = new P6HotWingTail(new BossModule());
wing.OnCastStarted(actor, new(new((uint)AID.HotWingAOE), new(100, 80)));
wing.OnCastStarted(actor, new(new((uint)AID.HotWingAOE), new(100, 120)));
Console.WriteLine($"Hot Wings: {wing.NumAOEs} casts tracked, {wing.ActiveAOEs(0, actor).Length} danger zone exposed to drawing and hints");
if (wing.NumAOEs != 2 || wing.ActiveAOEs(0, actor).Length != 2)
    throw new Exception("Both Hot Wing hazards must be exposed");

var tail = new P6HotWingTail(new BossModule());
tail.OnCastStarted(actor, new(new((uint)AID.HotTailAOE), new(100, 100)));
Console.WriteLine($"Hot Tail control: {tail.NumAOEs} cast tracked, {tail.ActiveAOEs(0, actor).Length} danger zone exposed");
if (tail.NumAOEs != 1 || tail.ActiveAOEs(0, actor).Length != 1)
    throw new Exception("Hot Tail control failed");

wing.OnEventCast(actor, new(new((uint)AID.HotWingAOE)));
if (wing.ActiveAOEs(0, actor).Length != 1 || wing.NumCasts != 1) throw new Exception("First wing resolution");
wing.OnEventCast(actor, new(new((uint)AID.HotWingAOE)));
if (wing.ActiveAOEs(0, actor).Length != 0 || wing.NumCasts != 2) throw new Exception("Second wing resolution");
tail.OnEventCast(actor, new(new((uint)AID.HotTailAOE)));
if (tail.ActiveAOEs(0, actor).Length != 0) throw new Exception("Tail resolution");
Console.WriteLine("PASS: both wings visible; each resolution clears one hazard; tail unchanged.");

// Minimal host; the component under test is compiled directly from the dev repository.
namespace BossMod
{
    public readonly record struct WPos(float X, float Z);
    public readonly record struct ActionID(uint ID);
    public sealed class Actor;
    public sealed record ActorCastInfo(ActionID Action, WPos LocXZ, float Rotation = 0);
    public sealed record ActorCastEvent(ActionID Action);
    public sealed class BossModule
    {
        public DateTime CastFinishAt(ActorCastInfo spell) => DateTime.UnixEpoch.AddSeconds(6.5);
    }
    public abstract class AOEShape;
    public sealed class AOEShapeRect(float length, float halfWidth) : AOEShape
    {
        public readonly float Length = length, HalfWidth = halfWidth;
    }
}
namespace BossMod.Components
{
    public abstract class GenericAOEs(BossModule module)
    {
        protected BossModule Module => module;
        public int NumCasts;
        public readonly record struct AOEInstance(AOEShape Shape, WPos Origin, float Rotation, DateTime Activation);
        public abstract ReadOnlySpan<AOEInstance> ActiveAOEs(int slot, Actor actor);
        public virtual void OnCastStarted(Actor caster, ActorCastInfo spell) { }
        public virtual void OnEventCast(Actor caster, ActorCastEvent spell) { }
    }
}
namespace BossMod.Endwalker.Ultimate.DSW2
{
    public enum AID : uint { HotWingAOE = 27948, HotTailAOE = 27950 }
}
