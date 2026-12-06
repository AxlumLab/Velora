namespace Wpf.Backend.Impeller.Interop;

public static class NativeResultExtensions
{
    public static void ThrowIfFailed(this WpfResult result, string operation)
    {
        switch (result)
        {
            case WpfResult.Ok:
                return;
            case WpfResult.NotImplemented:
                throw new NotImplementedException($"Native backend operation '{operation}' is not implemented.");
            case WpfResult.InvalidArgument:
                throw new ArgumentException($"Invalid argument passed to native backend operation '{operation}'.");
            case WpfResult.InvalidHandle:
                throw new ObjectDisposedException(operation, $"Invalid or disposed native handle in '{operation}'.");
            case WpfResult.BufferTooSmall:
                throw new InvalidOperationException(
                    $"Output buffer was too small for native backend operation '{operation}'.");
            case WpfResult.BackendError:
            default:
                throw new InvalidOperationException(
                    $"Native backend operation '{operation}' failed with status {result}.");
        }
    }
}