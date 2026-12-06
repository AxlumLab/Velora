namespace Wpf.Platform;

public static class WpfPlatform
{
    private static IPlatformHost? _current;

    public static IPlatformHost Current =>
        Volatile.Read(ref _current)
        ?? throw new InvalidOperationException(
            "No IPlatformHost has been registered. Call WpfPlatform.Register(...) first.");

    public static bool IsInitialized => Volatile.Read(ref _current) is not null;

    public static void Register(IPlatformHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        Volatile.Write(ref _current, host);
    }

    public static void Reset()
    {
        Volatile.Write(ref _current, null);
    }
}