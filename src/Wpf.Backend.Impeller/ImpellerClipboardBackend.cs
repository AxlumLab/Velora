using System.Runtime.InteropServices;
using Wpf.Backend.Impeller.Interop;
using Wpf.Platform.Clipboard;

namespace Wpf.Backend.Impeller;

internal sealed class ImpellerClipboardBackend(ImpellerPlatformHost host) : IClipboardBackend
{
    public string? GetText()
    {
        var ptr = nint.Zero;
        try
        {
            NativeMethods.ClipboardGetText(host.HostHandle, out ptr).ThrowIfFailed(nameof(GetText));
            return ptr == nint.Zero ? null : Marshal.PtrToStringUTF8(ptr);
        }
        finally
        {
            if (ptr != nint.Zero) NativeMethods.StringFree(ptr);
        }
    }

    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        NativeMethods.ClipboardSetText(host.HostHandle, text).ThrowIfFailed(nameof(SetText));
    }

    public void Clear()
    {
        NativeMethods.ClipboardClear(host.HostHandle).ThrowIfFailed(nameof(Clear));
    }
}