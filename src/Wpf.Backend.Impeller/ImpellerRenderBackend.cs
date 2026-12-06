using Wpf.Backend.Impeller.Interop;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;

namespace Wpf.Backend.Impeller;

internal sealed class ImpellerRenderBackend : IRenderBackend
{
    private readonly ImpellerPlatformHost _host;

    public ImpellerRenderBackend(ImpellerPlatformHost host)
    {
        _host = host;
    }

    public SurfaceId CreateSurfaceForWindow(WindowId window)
    {
        NativeMethods.RenderCreateSurface(_host.HostHandle, window.Value, out var surfaceId)
            .ThrowIfFailed(nameof(CreateSurfaceForWindow));
        return new SurfaceId(surfaceId);
    }

    public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight)
    {
        NativeMethods.RenderResizeSurface(_host.HostHandle, surface.Value, physicalWidth, physicalHeight)
            .ThrowIfFailed(nameof(ResizeSurface));
    }

    public void DestroySurface(SurfaceId surface)
    {
        NativeMethods.RenderDestroySurface(_host.HostHandle, surface.Value)
            .ThrowIfFailed(nameof(DestroySurface));
    }

    public IDisplayListBuilder CreateDisplayListBuilder()
    {
        return new ImpellerDisplayListBuilder(_host);
    }

    public void DestroyDisplayList(DisplayListId displayList)
    {
        NativeMethods.DisplayListDestroy(_host.HostHandle, displayList.Value)
            .ThrowIfFailed(nameof(DestroyDisplayList));
    }

    public PathId CreatePath()
    {
        NativeMethods.PathCreate(_host.HostHandle, out var pathId)
            .ThrowIfFailed(nameof(CreatePath));
        return new PathId(pathId);
    }

    public void DestroyPath(PathId path)
    {
        NativeMethods.PathDestroy(_host.HostHandle, path.Value)
            .ThrowIfFailed(nameof(DestroyPath));
    }

    public void Present(SurfaceId surface, DisplayListId displayList)
    {
        NativeMethods.RenderPresent(_host.HostHandle, surface.Value, displayList.Value)
            .ThrowIfFailed(nameof(Present));
    }
}