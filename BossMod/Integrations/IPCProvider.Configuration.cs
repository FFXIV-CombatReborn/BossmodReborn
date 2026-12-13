namespace BossMod;

sealed partial class IPCProvider
{
    private void RegisterConfiguration()
    {
        Register("Configuration", (List<string> args, bool save) => Service.Config.ConsoleCommand(args.AsSpan(), save));
        // same arguments as Configuration, but the change is never saved; ClearTransient restores the user's values
        Register("Configuration.SetTransient", (List<string> args) => Service.Config.SetTransient(args.AsSpan()));
        Register("Configuration.ClearTransient", () => Service.Config.ClearTransient());

        var lastModified = DateTime.Now;
        Service.Config.Modified.Subscribe(() => lastModified = DateTime.Now);
        Register("Configuration.LastModified", () => lastModified);
    }
}
