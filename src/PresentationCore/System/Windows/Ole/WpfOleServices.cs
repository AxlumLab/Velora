// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Private.Windows.Ole;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Windows.Win32;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.System.Ole;
using MS.Internal;
using Com = Windows.Win32.System.Com;
using HRESULT = Windows.Win32.Foundation.HRESULT;

namespace System.Windows.Ole;

internal sealed unsafe class WpfOleServices : IOleServices
{
    // Prevent instantiation
    private WpfOleServices()
    {
    }

    // Restore WPF's .NET 9 text synthesis even when shared clipboard retrieval unwraps the managed source.
    public static bool UseNativeClipboardTextFallback => true;

    public static void EnsureThreadState()
    {
        OleServicesContext.EnsureThreadState();
    }

    // WPF also provides enhanced metafiles, which are handled in GetDataHere.
    public static Com.TYMED AllowedTymeds =>
        Com.TYMED.TYMED_HGLOBAL | Com.TYMED.TYMED_ISTREAM | Com.TYMED.TYMED_GDI | Com.TYMED.TYMED_ENHMF;

    public static HRESULT GetDataHere(string format, object data, Com.FORMATETC* pformatetc, Com.STGMEDIUM* pmedium)
    {
        var mediumType = (Com.TYMED)pformatetc->tymed;

        // Handle bitmaps.
        if (mediumType.HasFlag(Com.TYMED.TYMED_GDI)
            && format.Equals(DataFormatNames.Bitmap)
            && (SystemDrawingHelper.IsBitmap(data) || data is BitmapSource))
        {
            pmedium->u.hBitmap = GetCompatibleBitmap(data);
            return HRESULT.S_OK;
        }

        // Handle enhanced metafiles.
        if (mediumType.HasFlag(Com.TYMED.TYMED_ENHMF) && format.Equals(DataFormatNames.Emf))
        {
            var hemf = HENHMETAFILE.Null;

            if (SystemDrawingHelper.IsMetafile(data))
            {
                hemf = SystemDrawingHelper.GetHandleFromMetafile(data);
            }
            else if (data is MemoryStream memoryStream && memoryStream.GetBuffer() is { } buffer && buffer.Length != 0)
            {
                hemf = PInvoke.SetEnhMetaFileBits(buffer);

                if (hemf.IsNull)
                    // Preserve .NET 9's exception when native EMF creation was attempted and failed.
                    throw new Win32Exception();
            }

            if (hemf.IsNull)
                // .NET 9 returned E_FAIL for matching EMF data that could not supply a handle.
                return HRESULT.E_FAIL;

            pmedium->tymed = Com.TYMED.TYMED_ENHMF;
            pmedium->u.hEnhMetaFile = hemf;
            return HRESULT.S_OK;
        }

        // A format/medium mismatch still returns DV_E_TYMED, as it did in .NET 9.
        return HRESULT.DV_E_TYMED;

        static HBITMAP GetCompatibleBitmap(object data)
        {
            var hbitmap = SystemDrawingHelper.GetHBitmap(data, out var width, out var height);

            return hbitmap.IsNull ? HBITMAP.Null : hbitmap.CreateCompatibleBitmap(width, height);
        }
    }

    static HRESULT IOleServices.OleGetClipboard(Com.IDataObject** dataObject)
    {
        return PInvokeCore.OleGetClipboard(dataObject);
    }

    static HRESULT IOleServices.OleSetClipboard(Com.IDataObject* dataObject)
    {
        return PInvokeCore.OleSetClipboard(dataObject);
    }

    static HRESULT IOleServices.OleFlushClipboard()
    {
        return PInvokeCore.OleFlushClipboard();
    }

    public static bool TryGetObjectFromDataObject<T>(
        Com.IDataObject* dataObject,
        string format,
        [NotNullWhen(true)] out T data)
    {
        data = default!;

        Com.TYMED mediumType;
        ushort formatId;

        if (format == DataFormatNames.Bitmap)
        {
            mediumType = Com.TYMED.TYMED_GDI;
            formatId = (ushort)CLIPBOARD_FORMAT.CF_BITMAP;
        }
        else if (format == DataFormatNames.Emf)
        {
            mediumType = Com.TYMED.TYMED_ENHMF;
            formatId = (ushort)CLIPBOARD_FORMAT.CF_ENHMETAFILE;
        }
        else
        {
            return false;
        }

        Com.FORMATETC formatEtc = new()
        {
            cfFormat = formatId,
            dwAspect = (uint)Com.DVASPECT.DVASPECT_CONTENT,
            lindex = -1,
            tymed = (uint)mediumType
        };

        var result = dataObject->QueryGetData(formatEtc);

        if (result.Failed) return false;

        result = dataObject->GetData(formatEtc, out var medium);

        try
        {
            if (result.Failed) return false;

            if (mediumType == Com.TYMED.TYMED_GDI)
            {
                // Get the bitmap from the handle of bitmap.
                object bitmap = Imaging.CreateBitmapSourceFromHBitmap(
                    (HBITMAP)(nint)medium.hGlobal,
                    0,
                    Int32Rect.Empty,
                    null);

                if (bitmap is T t)
                {
                    data = t;
                    return true;
                }
            }
            else
            {
                // Get the metafile object form the enhanced metafile handle.
                var metafile = SystemDrawingHelper.GetMetafileFromHemf((HENHMETAFILE)(nint)medium.hGlobal);
                if (metafile is T t)
                {
                    data = t;
                    return true;
                }
            }
        }
        finally
        {
            PInvokeCore.ReleaseStgMedium(ref medium);
        }

        return false;
    }

    public static bool AllowTypeWithoutResolver<T>()
    {
        // Image is a special case because we are reading bitmaps directly from the SerializationRecord.
        return typeof(T).FullName.Equals("System.Drawing.Image");
    }

    public static bool IsValidTypeForFormat(Type type, string format)
    {
        return format switch
        {
            DataFormatNames.Bitmap or DataFormatNames.BinaryFormatBitmap =>
                type == typeof(BitmapSource) || type.FullName is "System.Drawing.Bitmap" or "System.Drawing.Image",
            DataFormatNames.Emf or DataFormatNames.BinaryFormatMetafile =>
                type.FullName is "System.Drawing.Imaging.Metafile" or "System.Drawing.Image",

            // All else should fall through as valid.
            _ => true
        };
    }

    public static void ValidateDataStoreData(ref string format, bool autoConvert, object data)
    {
        // We do not have proper support for Dibs, so if the user explicitly asked
        // for Dib and provided a Bitmap object we can't convert.  Instead, publish as an HBITMAP
        // and let the system provide the conversion for us.
        if (format == DataFormats.Dib && autoConvert && (SystemDrawingHelper.IsBitmap(data) || data is BitmapSource))
            format = DataFormats.Bitmap;
    }

    public static IComVisibleDataObject CreateDataObject()
    {
        return new DataObject();
    }
}