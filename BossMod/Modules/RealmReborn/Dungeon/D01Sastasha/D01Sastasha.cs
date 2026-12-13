namespace BossMod.RealmReborn.Dungeon.D01Sastasha;

public enum OID : uint
{
    BloodyMemoBlue = 0x1E8554,
    BloodyMemoRed = 0x1E8A8C,
    BloodyMemoGreen = 0x1E8A8D,
    CoralFormationBlue = 0x1E8555,
    CoralFormationRed = 0x1E8556,
    CoralFormationGreen = 0x1E8557,
    InconspicuousSwitch = 0x1E8558,
}

[ZoneModuleInfo(BossModuleInfo.Maturity.Verified, 4)]
public class D01Sastasha(WorldState ws) : ZoneModule(ws)
{
    public enum Switch { Unknown, Blue, Red, Green, Resolved }

    private Switch _switchColor;

    public override void Update()
    {
        if (_switchColor == Switch.Resolved)
        {
            return;
        }

        var unknown = _switchColor == Switch.Unknown;
        foreach (var a in World.Actors)
        {
            if (!a.IsTargetable)
            {
                continue;
            }
            if (unknown)
            {
                var color = a.OID switch
                {
                    (uint)OID.BloodyMemoBlue => Switch.Blue,
                    (uint)OID.BloodyMemoRed => Switch.Red,
                    (uint)OID.BloodyMemoGreen => Switch.Green,
                    _ => Switch.Unknown
                };
                if (color != Switch.Unknown)
                {
                    _switchColor = color;
                    return;
                }
            }
            else if (a.OID == (uint)OID.InconspicuousSwitch)
            {
                _switchColor = Switch.Resolved;
                return;
            }
        }
    }

    public override bool WantDrawHints() => _switchColor != Switch.Resolved;
    public override List<string> CalculateGlobalHints() => [$"Correct switch: {_switchColor}"];
}
