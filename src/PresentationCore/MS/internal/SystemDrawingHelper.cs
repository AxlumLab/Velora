// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable enable

// Description: Helper methods for code that uses types from System.Drawing.

using System.IO;
using Windows.Win32.Graphics.Gdi;

namespace MS.Internal;

internal static class SystemDrawingHelper
{
    internal static bool IsBitmap(object? data)
    {
        return AssemblyHelper.ExtensionsForSystemDrawing()?.IsBitmap(data) ?? false;
    }

    internal static bool IsImage(object? data)
    {
        return AssemblyHelper.ExtensionsForSystemDrawing()?.IsImage(data) ?? false;
    }

    internal static bool IsMetafile(object? data)
    {
        return AssemblyHelper.ExtensionsForSystemDrawing()?.IsMetafile(data) ?? false;
    }

    internal static HENHMETAFILE GetHandleFromMetafile(object? data)
    {
        return (HENHMETAFILE)(AssemblyHelper.ExtensionsForSystemDrawing()?.GetHandleFromMetafile(data) ?? 0);
    }

    internal static object? GetMetafileFromHemf(HENHMETAFILE hMetafile)
    {
        return AssemblyHelper.ExtensionsForSystemDrawing(true)?.GetMetafileFromHemf(hMetafile);
    }

    internal static object? GetBitmap(object? data)
    {
        return AssemblyHelper.ExtensionsForSystemDrawing(true)?.GetBitmap(data);
    }

    internal static HBITMAP GetHBitmap(object? data, out int width, out int height)
    {
        var extensions = AssemblyHelper.ExtensionsForSystemDrawing(true);
        if (extensions is not null) return (HBITMAP)extensions.GetHBitmap(data, out width, out height);

        width = height = 0;
        return HBITMAP.Null;
    }

    internal static HBITMAP GetHBitmapFromBitmap(object? data)
    {
        return (HBITMAP)(AssemblyHelper.ExtensionsForSystemDrawing()?.GetHBitmapFromBitmap(data) ?? HBITMAP.Null);
    }

    internal static HBITMAP ConvertMetafileToHBitmap(HENHMETAFILE handle)
    {
        return (HBITMAP)(AssemblyHelper.ExtensionsForSystemDrawing(true)?.ConvertMetafileToHBitmap(handle) ??
                         HBITMAP.Null);
    }

    internal static Stream? GetCommentFromGifStream(Stream stream)
    {
        return AssemblyHelper.ExtensionsForSystemDrawing(true)?.GetCommentFromGifStream(stream);
    }

    internal static void SaveMetafileToImageStream(MemoryStream metafileStream, Stream imageStream)
    {
        AssemblyHelper.ExtensionsForSystemDrawing(true)?.SaveMetafileToImageStream(metafileStream, imageStream);
    }

    internal static object? GetBitmapFromBitmapSource(object source)
    {
        return AssemblyHelper.ExtensionsForSystemDrawing(true)?.GetBitmapFromBitmapSource(source);
    }
}