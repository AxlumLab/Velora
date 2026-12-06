using Wpf.Backend.Impeller.Interop;
using Wpf.Platform.Imaging;

namespace Wpf.Backend.Impeller;

internal sealed class ImpellerImageBackend : IImageBackend
{
    private readonly ImpellerPlatformHost _host;

    public ImpellerImageBackend(ImpellerPlatformHost host)
    {
        _host = host;
    }

    public unsafe ImageId DecodeFromMemory(ReadOnlySpan<byte> encodedBytes, out ImageInfo info)
    {
        if (encodedBytes.IsEmpty)
            throw new ArgumentException("Encoded image buffer must not be empty.", nameof(encodedBytes));

        fixed (byte* ptr = encodedBytes)
        {
            NativeMethods.ImageDecodeMemory(
                _host.HostHandle,
                ptr,
                (nuint)encodedBytes.Length,
                out var imageId,
                out var nativeInfo).ThrowIfFailed(nameof(DecodeFromMemory));

            info = new ImageInfo(nativeInfo.PixelWidth, nativeInfo.PixelHeight, nativeInfo.StrideBytes);
            return new ImageId(imageId);
        }
    }

    public unsafe ImageId CreateFromRgba8(ReadOnlySpan<byte> rgbaPixels, int width, int height)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        fixed (byte* ptr = rgbaPixels)
        {
            NativeMethods.ImageCreateRgba8(
                _host.HostHandle,
                ptr,
                (nuint)rgbaPixels.Length,
                width,
                height,
                out var imageId).ThrowIfFailed(nameof(CreateFromRgba8));

            return new ImageId(imageId);
        }
    }

    public void DestroyImage(ImageId image)
    {
        NativeMethods.ImageDestroy(_host.HostHandle, image.Value).ThrowIfFailed(nameof(DestroyImage));
    }
}