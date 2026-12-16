namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterTimeline(BossModuleManager bossmod)
    {
        Register("HasModuleByDataId", static (uint dataId) => BossModuleRegistry.FindByOID(dataId) != null);

        // Timeline IPC endpoints for external plugin integration (e.g. RotationSolverReborn)
        Register("HasActiveModule", () => bossmod.ActiveModule?.StateMachine.ActiveState != null);
        Register("ActiveModuleName", () => bossmod.ActiveModule?.PrimaryActor.Name.ToString());
        Register("ActiveModuleType", () => bossmod.ActiveModule?.GetType().FullName);

        Register("Crucible.PreferredKinships", CruciblePreferredKinships.Json);
        // Debug endpoint: walks the state machine and reports what it finds
        Register("Debug.TimelineWalk", () =>
        {
            var module = bossmod.ActiveModule;
            if (module == null)
            {
                return "No active module";
            }

            var sm = module.StateMachine;
            var activestate = sm.ActiveState;
            if (activestate == null)
            {
                return "ActiveState is null";
            }

            var sb = new StringBuilder();
            sb.Append($"Phase={sm.ActivePhaseIndex} State={activestate.ID:X}({activestate.Name}) Dur={activestate.Duration:F1}s Hint={activestate.EndHint}");
            var count = 0;
            var next = activestate;
            var foundRW = false;
            var foundTB = false;
            while (next != null && count < 20)
            {
                if (!foundRW && (next.EndHint & StateMachine.StateHint.Raidwide) != 0)
                {
                    foundRW = true;
                    sb.Append($" | RW@{next.ID:X}({next.Name})");
                }
                if (!foundTB && (next.EndHint & StateMachine.StateHint.Tankbuster) != 0)
                {
                    foundTB = true;
                    sb.Append($" | TB@{next.ID:X}({next.Name})");
                }
                next = next.NextStates?.Length == 1 ? next.NextStates[0] : null;
                ++count;
            }
            if (!foundRW)
            {
                sb.Append(" | RW=NONE");
            }

            if (!foundTB)
            {
                sb.Append(" | TB=NONE");
            }

            if (next == null && count < 20)
            {
                sb.Append($" | Chain ended at {count} states");
            }

            if (count >= 20)
            {
                sb.Append(" | Walked 20+ states");
            }

            return sb.ToString();
        });

        Register("Timeline.NextRaidwideIn", () =>
        {
            var module = bossmod.ActiveModule;
            if (module?.StateMachine.ActiveState == null)
            {
                return float.MaxValue;
            }

            var next = module.StateMachine.NextTransitionWithFlag(StateMachine.StateHint.Raidwide);
            return next == DateTime.MaxValue ? float.MaxValue : (float)(next - bossmod.WorldState.CurrentTime).TotalSeconds;
        });

        Register("Timeline.NextTankbusterIn", () =>
        {
            var module = bossmod.ActiveModule;
            if (module?.StateMachine.ActiveState == null)
            {
                return float.MaxValue;
            }

            var next = module.StateMachine.NextTransitionWithFlag(StateMachine.StateHint.Tankbuster);
            return next == DateTime.MaxValue ? float.MaxValue : (float)(next - bossmod.WorldState.CurrentTime).TotalSeconds;
        });

        Register("Timeline.NextKnockbackIn", () =>
        {
            var module = bossmod.ActiveModule;
            if (module?.StateMachine.ActiveState == null)
            {
                return float.MaxValue;
            }

            var next = module.StateMachine.NextTransitionWithFlag(StateMachine.StateHint.Knockback);
            return next == DateTime.MaxValue ? float.MaxValue : (float)(next - bossmod.WorldState.CurrentTime).TotalSeconds;
        });

        Register("Timeline.NextDowntimeIn", () =>
        {
            var module = bossmod.ActiveModule;
            if (module?.StateMachine.ActiveState == null)
            {
                return float.MaxValue;
            }

            var next = module.StateMachine.NextTransitionWithFlag(StateMachine.StateHint.DowntimeStart);
            return next == DateTime.MaxValue ? float.MaxValue : (float)(next - bossmod.WorldState.CurrentTime).TotalSeconds;
        });

        Register("Timeline.NextDowntimeEndIn", () =>
        {
            var module = bossmod.ActiveModule;
            if (module?.StateMachine.ActiveState == null)
            {
                return float.MaxValue;
            }

            var next = module.StateMachine.NextTransitionWithFlag(StateMachine.StateHint.DowntimeEnd);
            return next == DateTime.MaxValue ? float.MaxValue : (float)(next - bossmod.WorldState.CurrentTime).TotalSeconds;
        });

        Register("Timeline.NextVulnerableIn", () =>
        {
            var module = bossmod.ActiveModule;
            if (module?.StateMachine.ActiveState == null)
            {
                return float.MaxValue;
            }

            var next = module.StateMachine.NextTransitionWithFlag(StateMachine.StateHint.VulnerableStart);
            return next == DateTime.MaxValue ? float.MaxValue : (float)(next - bossmod.WorldState.CurrentTime).TotalSeconds;
        });

        Register("Timeline.NextVulnerableEndIn", () =>
        {
            var module = bossmod.ActiveModule;
            if (module?.StateMachine.ActiveState == null)
            {
                return float.MaxValue;
            }

            var next = module.StateMachine.NextTransitionWithFlag(StateMachine.StateHint.VulnerableEnd);
            return next == DateTime.MaxValue ? float.MaxValue : (float)(next - bossmod.WorldState.CurrentTime).TotalSeconds;
        });
    }
}
