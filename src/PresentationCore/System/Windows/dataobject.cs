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
using System.Windows.Ole;
using HRESULT = Windows.Win32.Foundation.HRESULT;
using BOOL = Windows.Win32.Foundation.BOOL;
using Com = Windows.Win32.System.Com;
using ComTypes = System.Runtime.InteropServices.ComTypes;

namespace System.Windows;

public sealed unsafe class DataObject :
    ITypedDataObject,
    IDataObjectInternal<DataObject, IDataObject>,
    // Built-in COM interop chooses the first interface that implements an IID,
    // we want the CsWin32 to be chosen over System.Runtime.InteropServices.ComTypes
    // so it must come first.
    Com.IDataObject.Interface,
    ComTypes.IDataObject, Com.IManagedWrapper<Com.IDataObject>,
    IComVisibleDataObject
{
    public static readonly RoutedEvent CopyingEvent =
        EventManager.RegisterRoutedEvent(
            "Copying",
            RoutingStrategy.Bubble,
            typeof(DataObjectCopyingEventHandler),
            typeof(DataObject));

    public static readonly RoutedEvent PastingEvent =
        EventManager.RegisterRoutedEvent(
            "Pasting",
            RoutingStrategy.Bubble,
            typeof(DataObjectPastingEventHandler),
            typeof(DataObject));

    public static readonly RoutedEvent SettingDataEvent =
        EventManager.RegisterRoutedEvent(
            "SettingData",
            RoutingStrategy.Bubble,
            typeof(DataObjectSettingDataEventHandler),
            typeof(DataObject));

    private readonly bool _doNotUnwrap;
    private readonly Composition _innerData;

    public DataObject()
    {
        _innerData = Composition.Create();
    }

    public DataObject(object data)
    {
        _innerData = Composition.Create<DataObject, IDataObject>(data);
    }

    public DataObject(string format, object data) : this()
    {
        SetData(format, data.OrThrowIfNull());
    }

    public DataObject(Type format, object data) : this()
    {
        SetData(format.FullName.OrThrowIfNull(), data.OrThrowIfNull());
    }

    public DataObject(string format, object data, bool autoConvert) : this()
    {
        SetData(format, data.OrThrowIfNull(), autoConvert);
    }

    internal DataObject(Com.IDataObject* data)
    {
        _innerData = Composition.Create(data);
    }

    // Install the composed view directly so its captured native fallback and managed source are not rewrapped.
    private DataObject(Composition data)
    {
        _innerData = data;
    }

    private DataObject(object data, bool doNotUnwrap) : this(data)
    {
        _doNotUnwrap = doNotUnwrap;
    }

    int ComTypes.IDataObject.DAdvise(ref ComTypes.FORMATETC pFormatetc, ComTypes.ADVF advf,
        ComTypes.IAdviseSink pAdvSink, out int pdwConnection)
    {
        return _innerData.DAdvise(ref pFormatetc, advf, pAdvSink, out pdwConnection);
    }

    void ComTypes.IDataObject.DUnadvise(int dwConnection)
    {
        _innerData.DUnadvise(dwConnection);
    }

    int ComTypes.IDataObject.EnumDAdvise(out ComTypes.IEnumSTATDATA? enumAdvise)
    {
        return _innerData.EnumDAdvise(out enumAdvise);
    }

    ComTypes.IEnumFORMATETC ComTypes.IDataObject.EnumFormatEtc(ComTypes.DATADIR dwDirection)
    {
        return _innerData.EnumFormatEtc(dwDirection);
    }

    int ComTypes.IDataObject.GetCanonicalFormatEtc(ref ComTypes.FORMATETC pformatetcIn,
        out ComTypes.FORMATETC pformatetcOut)
    {
        return _innerData.GetCanonicalFormatEtc(ref pformatetcIn, out pformatetcOut);
    }

    void ComTypes.IDataObject.GetData(ref ComTypes.FORMATETC formatetc, out ComTypes.STGMEDIUM medium)
    {
        _innerData.GetData(ref formatetc, out medium);
    }

    void ComTypes.IDataObject.GetDataHere(ref ComTypes.FORMATETC formatetc, ref ComTypes.STGMEDIUM medium)
    {
        _innerData.GetDataHere(ref formatetc, ref medium);
    }

    int ComTypes.IDataObject.QueryGetData(ref ComTypes.FORMATETC formatetc)
    {
        return _innerData.QueryGetData(ref formatetc);
    }

    void ComTypes.IDataObject.SetData(ref ComTypes.FORMATETC pFormatetcIn, ref ComTypes.STGMEDIUM pmedium,
        bool fRelease)
    {
        _innerData.SetData(ref pFormatetcIn, ref pmedium, fRelease);
    }

    bool IDataObjectInternal.SupportsTypedData => true;

    static DataObject IDataObjectInternal<DataObject, IDataObject>.Create()
    {
        return new DataObject();
    }

    static DataObject IDataObjectInternal<DataObject, IDataObject>.Create(Com.IDataObject* dataObject)
    {
        return new DataObject(dataObject);
    }

    static DataObject IDataObjectInternal<DataObject, IDataObject>.Create(object data)
    {
        return new DataObject(data);
    }

    // Share the captured proxy's owning adapters while retaining the original managed payload.
    // Application IDataObject implementations need an adapter; built-in sources already expose the internal contract.
    static DataObject IDataObjectInternal<DataObject, IDataObject>.Create(DataObject clipboardData,
        IDataObject managedData)
    {
        return new DataObject(clipboardData._innerData.WithManagedDataObject(managedData as IDataObjectInternal ??
                                                                             new DataObjectAdapter(managedData)));
    }

    static IDataObjectInternal IDataObjectInternal<DataObject, IDataObject>.Wrap(IDataObject data)
    {
        return new DataObjectAdapter(data);
    }

    bool IDataObjectInternal<DataObject, IDataObject>.TryUnwrapUserDataObject(
        [NotNullWhen(true)] out IDataObject? dataObject)
    {
        return TryUnwrapUserDataObject(out dataObject);
    }

    // WinForms and WPF have these defined in a different order.
    void IDataObjectInternal.SetData(string format, bool autoConvert, object? data)
    {
        SetData(format, data, autoConvert);
    }

    public object? GetData(string format, bool autoConvert)
    {
        return _innerData.GetData(format, autoConvert);
    }

    public object? GetData(string format)
    {
        return GetData(format, true);
    }

    public object? GetData(Type format)
    {
        return GetData(format.OrThrowIfNull().FullName.OrThrowIfNull());
    }

    [CLSCompliant(false)]
    public bool TryGetData<T>(
        string format,
        Func<TypeName, Type?> resolver,
        bool autoConvert,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        data = default;
        resolver.OrThrowIfNull();

        return TryGetDataInternal(format, resolver, autoConvert, out data);
    }

    public bool TryGetData<T>(
        string format,
        bool autoConvert,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        return TryGetDataInternal(format, null, autoConvert, out data);
    }

    public bool TryGetData<T>(
        string format,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        return TryGetDataInternal(format, null, true, out data);
    }

    public bool TryGetData<T>(
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        return TryGetDataInternal(typeof(T).FullName!, null, true, out data);
    }

    public bool GetDataPresent(Type format)
    {
        return GetDataPresent(format.OrThrowIfNull().FullName.OrThrowIfNull());
    }

    public bool GetDataPresent(string format, bool autoConvert)
    {
        return _innerData.GetDataPresent(format, autoConvert);
    }

    public bool GetDataPresent(string format)
    {
        return GetDataPresent(format, true);
    }

    public string[] GetFormats(bool autoConvert)
    {
        return _innerData.GetFormats(autoConvert);
    }

    public string[] GetFormats()
    {
        return GetFormats(true);
    }

    public void SetData(object? data)
    {
        _innerData.SetData(data);
    }

    public void SetData(string format, object? data)
    {
        ArgumentNullException.ThrowIfNull(data);

        _innerData.SetData(format, data);
    }

    public void SetData(Type format, object? data)
    {
        ArgumentNullException.ThrowIfNull(data);

        _innerData.SetData(format, data);
    }

    public void SetData(string format, object? data, bool autoConvert)
    {
        ArgumentNullException.ThrowIfNull(data);

        _innerData.SetData(format, autoConvert, data);
    }


    HRESULT Com.IDataObject.Interface.DAdvise(Com.FORMATETC* pformatetc, uint advf, Com.IAdviseSink* pAdvSink,
        uint* pdwConnection)
    {
        return _innerData.DAdvise(pformatetc, advf, pAdvSink, pdwConnection);
    }

    HRESULT Com.IDataObject.Interface.DUnadvise(uint dwConnection)
    {
        return _innerData.DUnadvise(dwConnection);
    }

    HRESULT Com.IDataObject.Interface.EnumDAdvise(Com.IEnumSTATDATA** ppenumAdvise)
    {
        return _innerData.EnumDAdvise(ppenumAdvise);
    }

    HRESULT Com.IDataObject.Interface.EnumFormatEtc(uint dwDirection, Com.IEnumFORMATETC** ppenumFormatEtc)
    {
        return _innerData.EnumFormatEtc(dwDirection, ppenumFormatEtc);
    }

    HRESULT Com.IDataObject.Interface.GetData(Com.FORMATETC* pformatetcIn, Com.STGMEDIUM* pmedium)
    {
        return _innerData.GetData(pformatetcIn, pmedium);
    }

    HRESULT Com.IDataObject.Interface.GetDataHere(Com.FORMATETC* pformatetc, Com.STGMEDIUM* pmedium)
    {
        return _innerData.GetDataHere(pformatetc, pmedium);
    }

    HRESULT Com.IDataObject.Interface.QueryGetData(Com.FORMATETC* pformatetc)
    {
        return _innerData.QueryGetData(pformatetc);
    }

    HRESULT Com.IDataObject.Interface.GetCanonicalFormatEtc(Com.FORMATETC* pformatectIn, Com.FORMATETC* pformatetcOut)
    {
        return _innerData.GetCanonicalFormatEtc(pformatectIn, pformatetcOut);
    }

    HRESULT Com.IDataObject.Interface.SetData(Com.FORMATETC* pformatetc, Com.STGMEDIUM* pmedium, BOOL fRelease)
    {
        return _innerData.SetData(pformatetc, pmedium, fRelease);
    }

    internal static DataObject CreateFromClipboard(object data)
    {
        return new DataObject(data, data is not IDataObject);
    }

    internal bool TryUnwrapUserDataObject([NotNullWhen(true)] out IDataObject? dataObject)
    {
        if (_doNotUnwrap)
        {
            // We dont want to unwrap internally constructed DataObjects unless they were constructed from
            // a user provided IDataObject.
            dataObject = null;
            return false;
        }

        dataObject = _innerData.ManagedDataObject switch
        {
            DataObject data => data,
            DataObjectAdapter adapter => adapter.DataObject,
            DataStore<WpfOleServices> => this,
            _ => null
        };

        return dataObject is not null;
    }

    private bool TryGetDataInternal<T>(
        string format,
        Func<TypeName, Type?>? resolver,
        bool autoConvert,
        [NotNullWhen(true)] [MaybeNullWhen(false)]
        out T data)
    {
        data = default;

        if (!ClipboardCore.IsValidTypeForFormat(typeof(T), format))
            // Resolver implementation is specific to the overridden TryGetDataCore method,
            // can't validate if a non-null resolver is required for unbounded types.
            return false;

        // Invoke the appropriate overload so we don't fail a null check on a nested object if the resolver is null.
        return resolver is null
            ? _innerData.TryGetData(format, autoConvert, out data)
            : _innerData.TryGetData(format, resolver, autoConvert, out data);
    }


    public bool ContainsAudio()
    {
        return GetDataPresent(DataFormats.WaveAudio, false);
    }

    public bool ContainsFileDropList()
    {
        return GetDataPresent(DataFormats.FileDrop, false);
    }

    public bool ContainsImage()
    {
        return GetDataPresent(DataFormats.Bitmap, false);
    }

    public bool ContainsText()
    {
        return ContainsText(TextDataFormat.UnicodeText);
    }

    public bool ContainsText(TextDataFormat format)
    {
        if (!DataFormats.IsValidTextDataFormat(format))
            throw new InvalidEnumArgumentException(nameof(format), (int)format, typeof(TextDataFormat));

        return GetDataPresent(DataFormats.ConvertToDataFormats(format), false);
    }

    public Stream? GetAudioStream()
    {
        return GetData(DataFormats.WaveAudio, false) as Stream;
    }

    public StringCollection GetFileDropList()
    {
        StringCollection dropList = [];
        if (GetData(DataFormatNames.FileDrop, true) is string[] strings) dropList.AddRange(strings);

        return dropList;
    }

    public BitmapSource? GetImage()
    {
        return GetData(DataFormats.Bitmap, true) as BitmapSource;
    }

    public string GetText()
    {
        return GetText(TextDataFormat.UnicodeText);
    }

    public string GetText(TextDataFormat format)
    {
        if (!DataFormats.IsValidTextDataFormat(format))
            throw new InvalidEnumArgumentException(nameof(format), (int)format, typeof(TextDataFormat));

        return (string?)GetData(DataFormats.ConvertToDataFormats(format), false)
               ?? string.Empty;
    }

    public void SetAudio(byte[] audioBytes)
    {
        ArgumentNullException.ThrowIfNull(audioBytes);
        SetAudio(new MemoryStream(audioBytes));
    }

    public void SetAudio(Stream audioStream)
    {
        ArgumentNullException.ThrowIfNull(audioStream);
        SetData(DataFormats.WaveAudio, audioStream, false);
    }

    public void SetFileDropList(StringCollection fileDropList)
    {
        var strings = new string[fileDropList.OrThrowIfNull().Count];
        fileDropList.CopyTo(strings, 0);
        SetData(DataFormatNames.FileDrop, strings, true);
    }

    public void SetImage(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        SetData(DataFormats.Bitmap, image, true);
    }

    public void SetText(string textData)
    {
        ArgumentNullException.ThrowIfNull(textData);
        SetText(textData, TextDataFormat.UnicodeText);
    }

    public void SetText(string textData, TextDataFormat format)
    {
        ArgumentNullException.ThrowIfNull(textData);

        if (!DataFormats.IsValidTextDataFormat(format))
            throw new InvalidEnumArgumentException(nameof(format), (int)format, typeof(TextDataFormat));

        SetData(DataFormats.ConvertToDataFormats(format), textData, false);
    }

    public static void AddCopyingHandler(DependencyObject element, DataObjectCopyingEventHandler handler)
    {
        UIElement.AddHandler(element, CopyingEvent, handler);
    }

    public static void RemoveCopyingHandler(DependencyObject element, DataObjectCopyingEventHandler handler)
    {
        UIElement.RemoveHandler(element, CopyingEvent, handler);
    }

    public static void AddPastingHandler(DependencyObject element, DataObjectPastingEventHandler handler)
    {
        UIElement.AddHandler(element, PastingEvent, handler);
    }

    public static void RemovePastingHandler(DependencyObject element, DataObjectPastingEventHandler handler)
    {
        UIElement.RemoveHandler(element, PastingEvent, handler);
    }

    public static void AddSettingDataHandler(DependencyObject element, DataObjectSettingDataEventHandler handler)
    {
        UIElement.AddHandler(element, SettingDataEvent, handler);
    }

    public static void RemoveSettingDataHandler(DependencyObject element, DataObjectSettingDataEventHandler handler)
    {
        UIElement.RemoveHandler(element, SettingDataEvent, handler);
    }

    public void SetDataAsJson<T>(T data)
    {
        _innerData.SetDataAsJson<T, DataObject>(data);
    }

    public void SetDataAsJson<T>(string format, T data)
    {
        _innerData.SetDataAsJson<T, DataObject>(data, format);
    }
}