namespace Wpf.Platform.Imaging;

public readonly record struct ImageId(ulong Value);

public readonly record struct ImageInfo(
    int PixelWidth,
    int PixelHeight,
    uint StrideBytes);

public interface IImageBackend
{
    ImageId DecodeFromMemory(ReadOnlySpan<byte> encodedBytes, out ImageInfo info);
    ImageId CreateFromRgba8(ReadOnlySpan<byte> rgbaPixels, int width, int height);
    void DestroyImage(ImageId image);
}