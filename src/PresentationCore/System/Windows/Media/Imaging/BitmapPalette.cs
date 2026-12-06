// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public sealed class BitmapPalette : DispatcherObject
{
    // Note: We have a little trickery going on here. When a new BitmapPalette is
    // cloned, _palette isn't copied and so is reset to null. This means that the
    // next call to InternalPalette will create a new IWICPalette, which is exactly
    // the behavior that we want.
    private SafeMILHandle _palette; // IWICPalette*

    private BitmapPalette()
    {
    }

    public BitmapPalette(IList<Color> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);

        var count = colors.Count;

        if (count is < 1 or > 256) throw new InvalidOperationException(SR.Format(SR.Image_PaletteZeroColors, null));

        var colorArray = new Color[count];

        for (var i = 0; i < count; ++i) colorArray[i] = colors[i];

        Colors = new ReadOnlyCollection<Color>(colorArray);

        _palette = CreateInternalPalette();

        UpdateUnmanaged();
    }

    public BitmapPalette(BitmapSource bitmapSource, int maxColorCount)
    {
        // Note: we will never return a palette from BitmapPalettes.

        ArgumentNullException.ThrowIfNull(bitmapSource);

        SafeMILHandle unmanagedBitmap = bitmapSource.WicSourceHandle;

        _palette = CreateInternalPalette();

        lock (bitmapSource.SyncObject)
        {
            HRESULT.Check(UnsafeNativeMethods.WICPalette.InitializeFromBitmap(
                _palette,
                unmanagedBitmap,
                maxColorCount,
                false));
        }

        UpdateManaged();
    }

    internal BitmapPalette(WICPaletteType paletteType,
        bool addtransparentColor)
    {
        switch (paletteType)
        {
            case WICPaletteType.WICPaletteTypeFixedBW:
            case WICPaletteType.WICPaletteTypeFixedHalftone8:
            case WICPaletteType.WICPaletteTypeFixedHalftone27:
            case WICPaletteType.WICPaletteTypeFixedHalftone64:
            case WICPaletteType.WICPaletteTypeFixedHalftone125:
            case WICPaletteType.WICPaletteTypeFixedHalftone216:
            case WICPaletteType.WICPaletteTypeFixedHalftone252:
            case WICPaletteType.WICPaletteTypeFixedHalftone256:
            case WICPaletteType.WICPaletteTypeFixedGray4:
            case WICPaletteType.WICPaletteTypeFixedGray16:
            case WICPaletteType.WICPaletteTypeFixedGray256:
                break;

            default:
                throw new ArgumentException(SR.Format(SR.Image_PaletteFixedType, paletteType));
        }

        _palette = CreateInternalPalette();

        HRESULT.Check(UnsafeNativeMethods.WICPalette.InitializePredefined(
            _palette,
            paletteType,
            addtransparentColor));

        // Fill in the Colors property.
        UpdateManaged();
    }

    internal BitmapPalette(SafeMILHandle unmanagedPalette)
    {
        _palette = unmanagedPalette;

        // Fill in the Colors property.
        UpdateManaged();
    }


    public IList<Color> Colors { get; private set; } = ReadOnlyCollection<Color>.Empty;


    internal SafeMILHandle InternalPalette
    {
        get
        {
            if (_palette == null || _palette.IsInvalid) _palette = CreateInternalPalette();

            return _palette;
        }
    }


    internal static BitmapPalette CreateFromBitmapSource(BitmapSource source)
    {
        Debug.Assert(source != null);

        SafeMILHandle bitmapSource = source.WicSourceHandle;
        Debug.Assert(bitmapSource != null && !bitmapSource.IsInvalid);

        var unmanagedPalette = CreateInternalPalette();

        BitmapPalette palette;

        // Don't throw on the HRESULT from this method.  If it returns failure,
        // that likely means that the source doesn't have a palette.
        lock (source.SyncObject)
        {
            var hr = UnsafeNativeMethods.WICBitmapSource.CopyPalette(
                bitmapSource,
                unmanagedPalette);

            if (hr != HRESULT.S_OK) return null;
        }


        HRESULT.Check(UnsafeNativeMethods.WICPalette.GetType(unmanagedPalette, out var paletteType));
        HRESULT.Check(UnsafeNativeMethods.WICPalette.HasAlpha(unmanagedPalette, out var hasAlpha));

        if (paletteType is WICPaletteType.WICPaletteTypeCustom or
            WICPaletteType.WICPaletteTypeOptimal)
        {
            palette = new BitmapPalette(unmanagedPalette);
        }
        else
        {
            palette = BitmapPalettes.FromMILPaletteType(paletteType, hasAlpha);
            Debug.Assert(palette != null);
        }

        return palette;
    }


    internal static bool DoesPaletteHaveAlpha(BitmapPalette palette)
    {
        if (palette != null)
            foreach (var color in palette.Colors)
                if (color.A != 255)
                    return true;

        return false;
    }

    internal static SafeMILHandle CreateInternalPalette()
    {
        SafeMILHandle palette = null;

        using (FactoryMaker myFactory = new())
        {
            HRESULT.Check(UnsafeNativeMethods.WICImagingFactory.CreatePalette(
                myFactory.ImagingFactoryPtr,
                out palette));
            Debug.Assert(palette != null && !palette.IsInvalid);
        }

        return palette;
    }

    private unsafe void UpdateUnmanaged()
    {
        Debug.Assert(_palette != null && !_palette.IsInvalid);

        var numColors = Math.Min(256, Colors.Count);

        var paletteColorArray = new ImagePaletteColor[numColors];

        for (var i = 0; i < numColors; ++i)
        {
            var color = Colors[i];
            paletteColorArray[i].B = color.B;
            paletteColorArray[i].G = color.G;
            paletteColorArray[i].R = color.R;
            paletteColorArray[i].A = color.A;
        }

        fixed (void* paletteColorArrayPinned = paletteColorArray)
        {
            HRESULT.Check(UnsafeNativeMethods.WICPalette.InitializeCustom(
                _palette,
                (IntPtr)paletteColorArrayPinned,
                numColors));
        }
    }

    private unsafe void UpdateManaged()
    {
        Debug.Assert(_palette != null && !_palette.IsInvalid);

        var cActualColors = 0;
        HRESULT.Check(UnsafeNativeMethods.WICPalette.GetColorCount(_palette,
            out var numColors));

        List<Color> colors = new();

        if (numColors is < 1 or > 256) throw new InvalidOperationException(SR.Format(SR.Image_PaletteZeroColors, null));

        var paletteColorArray = new ImagePaletteColor[numColors];
        fixed (void* paletteColorArrayPinned = paletteColorArray)
        {
            HRESULT.Check(UnsafeNativeMethods.WICPalette.GetColors(
                _palette,
                numColors,
                (IntPtr)paletteColorArrayPinned,
                out cActualColors));

            Debug.Assert(cActualColors == numColors);
        }

        for (var i = 0; i < numColors; ++i)
        {
            var c = paletteColorArray[i];

            colors.Add(Color.FromArgb(c.A, c.R, c.G, c.B));
        }

        Colors = new ReadOnlyCollection<Color>(colors);
    }


    [StructLayout(LayoutKind.Sequential)]
    private struct ImagePaletteColor
    {
        public byte B;
        public byte G;
        public byte R;
        public byte A;
    }
}