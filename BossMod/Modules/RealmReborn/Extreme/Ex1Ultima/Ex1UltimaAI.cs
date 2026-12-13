namespace BossMod.RealmReborn.Extreme.Ex1Ultima;

sealed class Ex1UltimaAI(BossModule module) : BossComponent(module)
{
    private readonly ViscousAetheroplasm? _viscousAetheroplasm = module.FindComponent<ViscousAetheroplasm>();

    private const float _meleeRange = 7f;
    private const float _rangedRange = 15f; // outside ceruleum vent range, which is 14

    private bool AnyBitAlive()
    {
        var bits = Module.Enemies((uint)OID.MagitekBit);
        for (var i = 0; i < bits.Count; ++i)
        {
            if (!bits[i].IsDead)
            {
                return true;
            }
        }
        return false;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Module.PrimaryActor.TargetID != actor.InstanceID && hints.ForbiddenZones.Count == 1 && !AnyBitAlive()) // for non-mt, there is always a cleave
        {
            // default positions: tank boss at the edge facing N, OT south of boss, M1/M2 to the left/right (so that they can slightly adjust for positionals), H1/H2/R1/R2 to S outside ceruleum vent range, all spread somewhat to avoid homing lasers
            // when tanks need to swap, OT moves between boss and MT and taunts; OT needs to ignore diffractive lasers at this point
            var hintOffset = assignment switch
            {
                PartyRolesConfig.Assignment.M1 => _meleeRange * 45f.Degrees().ToDirection(),
                PartyRolesConfig.Assignment.M2 => _meleeRange * (-45f).Degrees().ToDirection(),
                PartyRolesConfig.Assignment.R1 => _rangedRange * 30f.Degrees().ToDirection(),
                PartyRolesConfig.Assignment.R2 => _rangedRange * (-30f).Degrees().ToDirection(),
                PartyRolesConfig.Assignment.H1 => _rangedRange * 10f.Degrees().ToDirection(),
                PartyRolesConfig.Assignment.H2 => _rangedRange * (-10f).Degrees().ToDirection(),
                _ => new(0f, _viscousAetheroplasm!.NeedTankSwap ? -2f : _meleeRange)
            };
            hints.AddForbiddenZone(new SDInvertedCircle(Module.PrimaryActor.Position + hintOffset, 1.5f), DateTime.MaxValue);
        }

        foreach (var e in hints.PotentialTargets)
        {
            e.StayAtLongRange = true;
            switch (e.Actor.OID)
            {
                case (uint)OID.Boss:
                    e.Priority = 1;
                    e.AttackStrength = 0.25f;
                    e.DesiredPosition = new(0f, -10f);
                    e.DesiredRotation = 180f.Degrees();
                    e.PreferProvoking = e.ShouldBeTanked = Module.PrimaryActor.TargetID == actor.InstanceID ? !_viscousAetheroplasm!.NeedTankSwap : _viscousAetheroplasm!.NeedTankSwap && actor.Role == Role.Tank && actor.PosRot.Z < Module.PrimaryActor.PosRot.Z;
                    break;
                case (uint)OID.MagitekBit:
                    e.Priority = 2;
                    e.AttackStrength = 0f;
                    e.ShouldBeTanked = false;
                    break;
            }
        }
    }
}
