// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable enable

using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Private.Windows.Ole;
using System.Reflection.Metadata;
using System.Windows.Media.Imaging;
using MS.Win32;
using Wpf.Platform;

namespace System.Windows;

public static class Clipboard
{
    public static void Clear()
    {
#if WPF_XPLAT
        if (WpfPlatform.IsInitialized)
        {
            WpfPlatform.Current.Clipboard.Clear();
            return;
        }
#endif
        ClipboardCore.Clear().ThrowOnFailure();
    }

    public static bool ContainsAudio()
    {
        return ContainsDataInternal(DataFormats.WaveAudio);
    }

    public static bool ContainsData(string format)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        return ContainsDataInternal(format);
    }

    public static bool ContainsFileDropList()
    {
        return ContainsDataInternal(DataFormats.FileDrop);
    }

    public static bool ContainsImage()
    {
        return ContainsDataInternal(DataFormats.Bitmap);
    }

    public static bool ContainsText()
    {
#if WPF_XPLAT
        if (WpfPlatform.IsInitialized) return WpfPlatform.Current.Clipboard.GetText() is not null;
#endif
        return ContainsDataInternal(DataFormats.UnicodeText);
    }

    public static bool ContainsText(TextDataFormat format)
    {
        if (!DataFormats.IsValidTextDataFormat(format))
            throw new InvalidEnumArgumentException(nameof(format), (int)format, typeof(TextDataFormat));

#if WPF_XPLAT
        if (WpfPlatform.IsInitialized) return WpfPlatform.Current.Clipboard.GetText() is not null;
#endif
        return ContainsDataInternal(DataFormats.ConvertToDataFormats(format));
    }

    public static void Flush()
    {
        ClipboardCore.Flush().ThrowOnFailure();
    }

    public static Stream? GetAudioStream()
    {
        return GetTypedDataIfAvailable<Stream>(DataFormatNames.WaveAudio);
    }

    public static object? GetData(string format)
    {
        ArgumentException.ThrowIfNullOrEmpty(format);
        return GetDataInternal(format);
    }

    private static T? GetTypedDataIfAvailable<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] T>(
        string format)
    {
        var data = GetDataObject();
        var autoConvert = IsDataFormatAutoConvert(format);

        // The composed clipboard wrapper implements ITypedDataObject even if its application source does not.
        // Avoid requiring typed support from that legacy source when using convenience getters.
        if (data is ITypedDataObject typed
            && (data is not DataObject wrapper
                || !wrapper.TryUnwrapUserDataObject(out var source)
                || source is ITypedDataObject))
            return typed.TryGetData(format, autoConvert, out T? value) ? value : default;

        if (data is IDataObject dataObject)
            // Read through the wrapper, not the unwrapped source, so native text synthesis remains available.
            return dataObject.GetData(format, autoConvert) is T value ? value : default;

        return default;
    }

    public static StringCollection GetFileDropList()
    {
        StringCollection result = [];

        if (GetTypedDataIfAvailable<string[]?>(DataFormatNames.FileDrop) is string[] strings) result.AddRange(strings);

        return result;
    }

    public static BitmapSource? GetImage()
    {
        return GetTypedDataIfAvailable<BitmapSource>(DataFormats.Bitmap);
    }

    public static string GetText()
    {
        return GetText(TextDataFormat.UnicodeText);
    }

    public static string GetText(TextDataFormat format)
    {
        if (!DataFormats.IsValidTextDataFormat(format))
            throw new InvalidEnumArgumentException(nameof(format), (int)format, typeof(TextDataFormat));

#if WPF_XPLAT
        if (WpfPlatform.IsInitialized) return WpfPlatform.Current.Clipboard.GetText() ?? string.Empty;
#endif
        return GetTypedDataIfAvailable<string>(DataFormats.ConvertToDataFormats(format)) is string text
            ? text
            : string.Empty;
    }

    public static void SetAudio(byte[] audioBytes)
    {
        ArgumentNullException.ThrowIfNull(audioBytes);
        SetAudio(new MemoryStream(audioBytes));
    }

    public static void SetAudio(Stream audioStream)
    {
        ArgumentNullException.ThrowIfNull(audioStream);
        SetDataInternal(DataFormats.WaveAudio, audioStream);
    }

    public static void SetData(string format, object data)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(format);
        ArgumentNullException.ThrowIfNull(data);
        SetDataInternal(format, data);
    }

    public static void SetFileDropList(StringCollection fileDropList)
    {
        ClipboardCore.SetFileDropList(fileDropList);
    }

    public static void SetImage(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        SetDataInternal(DataFormats.Bitmap, image);
    }

    public static void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        SetText(text, TextDataFormat.UnicodeText);
    }

    public static void SetText(string text, TextDataFormat format)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!DataFormats.IsValidTextDataFormat(format))
            throw new InvalidEnumArgumentException(nameof(format), (int)format, typeof(TextDataFormat));

#if WPF_XPLAT
        if (WpfPlatform.IsInitialized)
        {
            WpfPlatform.Current.Clipboard.SetText(text);
            return;
        }
#endif
        SetDataInternal(DataFormats.ConvertToDataFormats(format), text);
    }

    public static IDataObject? GetDataObject()
    {
        ClipboardCore.GetDataObject<DataObject, IDataObject>(out var dataObject).ThrowOnFailure();
        return dataObject;
    }

    public static bool IsCurrent(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return ClipboardCore.IsObjectOnClipboard(data);
    }

    public static void SetDataObject(object data)
    {
        ArgumentNullException.ThrowIfNull(data);
        SetDataObject(data, false);
    }

    public static void SetDataObject(object data, bool copy)
    {
        ArgumentNullException.ThrowIfNull(data);

        // Wrap if we're not already a DataObject
        var dataObject = data as DataObject ?? DataObject.CreateFromClipboard(data);
        ClipboardCore.SetData(dataObject, copy).ThrowOnFailure();
    }

    private static bool ContainsDataInternal(string format)
    {
        // Restore native availability only for plain text; other formats keep their .NET 10 retrieval behavior.
        if (format.Equals(DataFormats.Text, StringComparison.OrdinalIgnoreCase)
            || format.Equals(DataFormats.UnicodeText, StringComparison.OrdinalIgnoreCase)
            || format.Equals(DataFormats.OemText, StringComparison.OrdinalIgnoreCase))
            // As in .NET 9, query Windows' published text formats, including native synthesis.
            // Later mutations of the unwrapped managed source do not publish new clipboard formats.
            return SafeNativeMethods.IsClipboardFormatAvailable(DataFormats.GetDataFormat(format).Id);

        return GetDataObject() is { } dataObject && dataObject.GetDataPresent(format, IsDataFormatAutoConvert(format));
    }

    private static object? GetDataInternal(string format)
    {
        return GetDataObject() is { } dataObject
            ? dataObject.GetData(format, IsDataFormatAutoConvert(format))
            : null;
    }

    private static void SetDataInternal(string format, object data)
    {
        DataObject dataObject = new();
        dataObject.SetData(format, data, IsDataFormatAutoConvert(format));
        SetDataObject(dataObject, true);
    }

    private static bool IsDataFormatAutoConvert(string format)
    {
        return format == DataFormats.FileDrop || format == DataFormats.Bitmap;
    }

    [CLSCompliant(false)]
    public static bool TryGetData<T>(
        string format,
        Func<TypeName, Type?> resolver,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        data = default;
        resolver.OrThrowIfNull();
        if (!ClipboardCore.IsValidTypeForFormat(typeof(T), format)
            || GetDataObject() is not { } dataObject)
            // Invalid format or no object on the clipboard at all.
            return false;

        return dataObject.TryGetData(format, resolver, false, out data);
    }

    public static bool TryGetData<T>(
        string format,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        data = default;
        if (!ClipboardCore.IsValidTypeForFormat(typeof(T), format)
            || GetDataObject() is not { } dataObject)
            // Invalid format or no object on the clipboard at all.
            return false;

        return dataObject.TryGetData(format, false, out data);
    }

    public static void SetDataAsJson<T>(string format, T data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrWhiteSpace(format);

        DataObject dataObject = new();
        dataObject.SetDataAsJson(format, data);
        SetDataObject(dataObject, true);
    }
}