namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterReplays(ReplayManagementWindow replays)
    {
        Register("Replay.IsRecording", replays.IsRecording);
        Register("Replay.GetRecordingPath", () => replays.RecordingPath);
        Register("Replay.Start", (string? prefix) =>
        {
            if (replays.IsRecording())
            {
                return false;
            }

            var name = Utils.StringToIdentifier(prefix ?? "");
            replays.StartRecording(name.Length > 0 ? $"{name}-" : "", true);
            return replays.IsRecording();
        }, true);
        Register("Replay.Stop", () =>
        {
            if (!replays.IsRecording())
            {
                return false;
            }

            replays.StopRecording();
            return true;
        }, true);
        Register("Replay.AddMarker", (string? text) =>
        {
            if (string.IsNullOrWhiteSpace(text) || !replays.IsRecording())
            {
                return false;
            }

            _bossmod.WorldState.Execute(new WorldState.OpUserMarker(text.ReplaceLineEndings(" ")));
            return true;
        }, true);
    }
}
