// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using MS.Internal;
using MS.Win32;
using UnsafeNativeMethods = MS.Win32.PresentationCore.UnsafeNativeMethods;

namespace System.Windows.Media.Imaging;

public class BitmapMetadata : ImageMetadata, IEnumerable, IEnumerable<string>
{
    private const string policy_Author = "System.Author";
    private const string policy_Title = "System.Title";
    private const string policy_Subject = "System.Subject";
    private const string policy_Comment = "System.Comment";
    private const string policy_Keywords = "System.Keywords";
    private const string policy_DateTaken = "System.Photo.DateTaken";
    private const string policy_ApplicationName = "System.ApplicationName";
    private const string policy_Copyright = "System.Copyright";
    private const string policy_CameraManufacturer = "System.Photo.CameraManufacturer";
    private const string policy_CameraModel = "System.Photo.CameraModel";
    private const string policy_Rating = "System.SimpleRating";

    private bool _fixedSize;

    private bool _readOnly;
    private string _setQueryString;

    // Stores the last query -- this is for debugging stress failures
    private object _setQueryValue;


    public BitmapMetadata(string containerFormat)
    {
        ArgumentNullException.ThrowIfNull(containerFormat);

        Guid guid = new();

        // Find the length of the string needed
        HRESULT.Check(UnsafeNativeMethods.WICCodec.WICMapShortNameToGuid(
            containerFormat,
            ref guid
        ));

        Init(guid, false, false);
    }

    internal BitmapMetadata()
    {
        InternalMetadataHandle = null;
        _readOnly = true;
        _fixedSize = false;
        BlockWriter = null;
    }

    internal BitmapMetadata(
        SafeMILHandle metadataHandle,
        bool readOnly,
        bool fixedSize,
        object syncObject
    )
    {
        InternalMetadataHandle = metadataHandle;
        _readOnly = readOnly;
        _fixedSize = fixedSize;
        BlockWriter = null;
        SyncObject = syncObject;
    }

    internal BitmapMetadata(BitmapMetadata bitmapMetadata)
    {
        ArgumentNullException.ThrowIfNull(bitmapMetadata);

        Init(bitmapMetadata.GuidFormat, false, bitmapMetadata._fixedSize);
    }


    public string Format
    {
        get
        {
            EnsureBitmapMetadata();
            StringBuilder format = null;
            uint length = 0;

            // This calls EnsureBitmapMetadata()
            var guid = GuidFormat;

            // Find the length of the string needed
            lock (SyncObject)
            {
                HRESULT.Check(UnsafeNativeMethods.WICCodec.WICMapGuidToShortName(
                    ref guid,
                    0,
                    format,
                    ref length
                ));

                Debug.Assert(length >= 0);

                // get the string back
                if (length > 0)
                {
                    format = new StringBuilder((int)length);

                    HRESULT.Check(UnsafeNativeMethods.WICCodec.WICMapGuidToShortName(
                        ref guid,
                        length,
                        format,
                        ref length
                    ));
                }
            }

            return format.ToString();
        }
    }

    public string Location
    {
        get
        {
            StringBuilder location = null;
            uint length = 0;

            EnsureBitmapMetadata();

            // Find the length of the string needed
            lock (SyncObject)
            {
                HRESULT.Check(UnsafeNativeMethods.WICMetadataQueryReader.GetLocation(
                    InternalMetadataHandle,
                    0,
                    location,
                    out length
                ));

                Debug.Assert(length >= 0);

                // get the string back
                if (length > 0)
                {
                    location = new StringBuilder((int)length);

                    HRESULT.Check(UnsafeNativeMethods.WICMetadataQueryReader.GetLocation(
                        InternalMetadataHandle,
                        length,
                        location,
                        out length
                    ));
                }
            }

            return location.ToString();
        }
    }


    public bool IsReadOnly
    {
        get
        {
            EnsureBitmapMetadata();

            return _readOnly;
        }
    }

    public bool IsFixedSize
    {
        get
        {
            EnsureBitmapMetadata();

            return _fixedSize;
        }
    }


    public ReadOnlyCollection<string> Author
    {
        get =>
            GetQuery(policy_Author) is not string[] strAuthors
                ? null
                : new ReadOnlyCollection<string>(strAuthors);
        set
        {
            string[] strAuthors = null;
            if (value != null)
            {
                strAuthors = new string[value.Count];
                value.CopyTo(strAuthors, 0);
            }

            SetQuery(policy_Author, strAuthors);
        }
    }

    public string Title
    {
        get => GetQuery(policy_Title) as string;
        set => SetQuery(policy_Title, value);
    }

    public int Rating
    {
        get
        {
            var rating = GetQuery(policy_Rating);

            if (rating != null && rating.GetType() == typeof(ushort))
                return Convert.ToInt32(rating, CultureInfo.InvariantCulture);

            return 0;
        }
        set => SetQuery(policy_Rating, Convert.ToUInt16(value, CultureInfo.InvariantCulture));
    }

    public string Subject
    {
        get => GetQuery(policy_Subject) as string;
        set => SetQuery(policy_Subject, value);
    }

    public string Comment
    {
        get => GetQuery(policy_Comment) as string;
        set => SetQuery(policy_Comment, value);
    }

    public string DateTaken
    {
        get
        {
            var fileTime = GetQuery(policy_DateTaken);
            if (fileTime != null && fileTime.GetType() == typeof(FILETIME))
            {
                var time = (FILETIME)fileTime;
                var dateTime = DateTime.FromFileTime(((long)time.dwHighDateTime << 32) + (uint)time.dwLowDateTime);
                return dateTime.ToString();
            }

            return null;
        }
        set
        {
            var dt = Convert.ToDateTime(value, CultureInfo.InvariantCulture);
            PROPVARIANT propVar = new()
            {
                varType = (ushort)VarEnum.VT_FILETIME
            };
            var longFileTime = dt.ToFileTime();
            propVar.filetime.dwLowDateTime = (int)longFileTime;
            propVar.filetime.dwHighDateTime = (int)((longFileTime >> 32) & 0xFFFFFFFF);

            var objValue = propVar.ToObject(SyncObject);

            SetQuery(policy_DateTaken, objValue);
        }
    }

    public string ApplicationName
    {
        get => GetQuery(policy_ApplicationName) as string;
        set => SetQuery(policy_ApplicationName, value);
    }

    public string Copyright
    {
        get => GetQuery(policy_Copyright) as string;
        set => SetQuery(policy_Copyright, value);
    }

    public string CameraManufacturer
    {
        get => GetQuery(policy_CameraManufacturer) as string;
        set => SetQuery(policy_CameraManufacturer, value);
    }

    public string CameraModel
    {
        get => GetQuery(policy_CameraModel) as string;
        set => SetQuery(policy_CameraModel, value);
    }

    public ReadOnlyCollection<string> Keywords
    {
        get =>
            GetQuery(policy_Keywords) is not string[] strKeywords
                ? null
                : new ReadOnlyCollection<string>(strKeywords);
        set
        {
            string[] strKeywords = null;
            if (value != null)
            {
                strKeywords = new string[value.Count];
                value.CopyTo(strKeywords, 0);
            }

            SetQuery(policy_Keywords, strKeywords);
        }
    }

    internal Guid GuidFormat
    {
        get
        {
            Guid guid = new();

            EnsureBitmapMetadata();

            HRESULT.Check(UnsafeNativeMethods.WICMetadataQueryReader.GetContainerFormat(
                InternalMetadataHandle,
                out guid
            ));

            return guid;
        }
    }

    internal SafeMILHandle InternalMetadataHandle { get; private set; }

    internal object SyncObject { get; private set; } = new();

    internal BitmapMetadataBlockWriter BlockWriter { get; private set; }

    IEnumerator IEnumerable.GetEnumerator()
    {
        EnsureBitmapMetadata();

        return new BitmapMetadataEnumerator(InternalMetadataHandle);
    }

    IEnumerator<string> IEnumerable<string>.GetEnumerator()
    {
        EnsureBitmapMetadata();

        return new BitmapMetadataEnumerator(InternalMetadataHandle);
    }

    private void Init(Guid containerFormat, bool readOnly, bool fixedSize)
    {
        var hr = 0;
        var /* IWICMetadataQueryWriter */
            queryWriter = IntPtr.Zero;

        using (FactoryMaker factoryMaker = new())
        {
            Guid vendorMicrosoft = new(MILGuidData.GUID_VendorMicrosoft);

            // If it's a metadata format, create a Query Writer to wrap it.
            hr = UnsafeNativeMethods.WICImagingFactory.CreateQueryWriter(
                factoryMaker.ImagingFactoryPtr,
                ref containerFormat,
                ref vendorMicrosoft,
                out queryWriter
            );
        }

        if (HRESULT.Succeeded(hr))
        {
            _readOnly = readOnly;
            _fixedSize = fixedSize;
            BlockWriter = null;

            InternalMetadataHandle = new SafeMILHandle(queryWriter);
            SyncObject = InternalMetadataHandle;
        }
        else
        {
            InitializeFromBlockWriter(containerFormat, readOnly, fixedSize);
        }
    }

    private void InitializeFromBlockWriter(Guid containerFormat, bool readOnly, bool fixedSize)
    {
        var /* IWICMetadataBlockWriter */
            blockWriter = IntPtr.Zero;
        var /* IWICMetadataQueryWriter */
            queryWriter = IntPtr.Zero;

        using FactoryMaker factoryMaker = new();
        try
        {
            // Otherwise, simulate a metadata block writer for this imaging container format.
            BlockWriter = new BitmapMetadataBlockWriter(containerFormat, fixedSize);

#if WPF_XPLAT
            blockWriter = IntPtr.Zero;
#else
                blockWriter = Marshal.GetComInterfaceForObject(
                    _blockWriter,
                    typeof(System.Windows.Media.Imaging.BitmapMetadata.IWICMetadataBlockWriter));
#endif

            HRESULT.Check(UnsafeNativeMethods.WICComponentFactory.CreateQueryWriterFromBlockWriter(
                factoryMaker.ImagingFactoryPtr,
                blockWriter,
                ref queryWriter
            ));

            _readOnly = readOnly;
            _fixedSize = fixedSize;

            InternalMetadataHandle = new SafeMILHandle(queryWriter);
            queryWriter = IntPtr.Zero;

            SyncObject = InternalMetadataHandle;
        }
        finally
        {
            if (blockWriter != IntPtr.Zero)
                // Return value ignored on purpose.
                UnsafeNativeMethods.MILUnknown.Release(blockWriter);
            if (queryWriter != IntPtr.Zero)
                // Return value ignored on purpose.
                UnsafeNativeMethods.MILUnknown.Release(queryWriter);
        }
    }

    private void InitializeFromBlockWriter(BitmapMetadataBlockWriter sourceBlockWriter, object syncObject)
    {
        var /* IWICMetadataBlockWriter */
            blockWriter = IntPtr.Zero;
        var /* IWICMetadataQueryWriter */
            queryWriter = IntPtr.Zero;

        using FactoryMaker factoryMaker = new();
        try
        {
            // Otherwise, simulate a metadata block writer for this imaging container format.
            BlockWriter = new BitmapMetadataBlockWriter(sourceBlockWriter, syncObject);

#if WPF_XPLAT
            blockWriter = IntPtr.Zero;
#else
                blockWriter = Marshal.GetComInterfaceForObject(
                    _blockWriter,
                    typeof(System.Windows.Media.Imaging.BitmapMetadata.IWICMetadataBlockWriter));
#endif

            HRESULT.Check(UnsafeNativeMethods.WICComponentFactory.CreateQueryWriterFromBlockWriter(
                factoryMaker.ImagingFactoryPtr,
                blockWriter,
                ref queryWriter
            ));

            _readOnly = false;
            _fixedSize = false;

            InternalMetadataHandle = new SafeMILHandle(queryWriter);
            queryWriter = IntPtr.Zero;

            SyncObject = InternalMetadataHandle;
        }
        finally
        {
            if (blockWriter != IntPtr.Zero)
                // Return value ignored on purpose.
                UnsafeNativeMethods.MILUnknown.Release(blockWriter);
            if (queryWriter != IntPtr.Zero)
                // Return value ignored on purpose.
                UnsafeNativeMethods.MILUnknown.Release(queryWriter);
        }
    }

    private void InitializeFromMetadataWriter(SafeMILHandle metadataHandle, object syncObject)
    {
        int hr;
        var queryWriter = IntPtr.Zero;

        Guid guidVendor = new(MILGuidData.GUID_VendorMicrosoft);

        // Create a query writer for this metadata format
        try
        {
            using (FactoryMaker factoryMaker = new())
            {
                lock (syncObject)
                {
                    hr = UnsafeNativeMethods.WICImagingFactory.CreateQueryWriterFromReader(
                        factoryMaker.ImagingFactoryPtr,
                        metadataHandle,
                        ref guidVendor,
                        out queryWriter);
                }
            }

            if (HRESULT.Succeeded(hr))
            {
                _readOnly = false;
                _fixedSize = false;
                BlockWriter = null;

                InternalMetadataHandle = new SafeMILHandle(queryWriter);
                queryWriter = IntPtr.Zero;

                SyncObject = InternalMetadataHandle;
            }
            else if (!HRESULT.IsWindowsCodecError(hr))
            {
                HRESULT.Check(hr);
            }
        }
        finally
        {
            if (queryWriter != IntPtr.Zero)
                // Return value ignored on purpose.
                UnsafeNativeMethods.MILUnknown.Release(queryWriter);
        }
    }


    public new BitmapMetadata Clone()
    {
        return (BitmapMetadata)base.Clone();
    }

    protected override Freezable CreateInstanceCore()
    {
        return new BitmapMetadata();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceBitmapMetadata = (BitmapMetadata)sourceFreezable;
        base.CloneCore(sourceFreezable);

        CopyCommon(sourceBitmapMetadata);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceBitmapMetadata = (BitmapMetadata)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);

        CopyCommon(sourceBitmapMetadata);
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmapMetadata = (BitmapMetadata)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmapMetadata);
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceBitmapMetadata = (BitmapMetadata)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        CopyCommon(sourceBitmapMetadata);
    }


    public void SetQuery(string query, object value)
    {
        WritePreamble();

        ArgumentNullException.ThrowIfNull(query);

        ArgumentNullException.ThrowIfNull(value);

        if (_readOnly) throw new InvalidOperationException(SR.Image_MetadataReadOnly);

        // Store these for debugging stress failures.
        _setQueryString = query;
        _setQueryValue = value;

        EnsureBitmapMetadata();

        PROPVARIANT propVar = new();

        try
        {
            propVar.Init(value);

            if (propVar.RequiresSyncObject)
            {
                var metadata = value as BitmapMetadata;
                Invariant.Assert(metadata != null);

                metadata.VerifyAccess();

                lock (metadata.SyncObject)
                {
                    lock (SyncObject)
                    {
                        HRESULT.Check(UnsafeNativeMethods.WICMetadataQueryWriter.SetMetadataByName(
                            InternalMetadataHandle,
                            query,
                            ref propVar
                        ));
                    }
                }
            }
            else
            {
                lock (SyncObject)
                {
                    HRESULT.Check(UnsafeNativeMethods.WICMetadataQueryWriter.SetMetadataByName(
                        InternalMetadataHandle,
                        query,
                        ref propVar
                    ));
                }
            }
        }
        finally
        {
            propVar.Clear();
        }

        WritePostscript();
    }

    public object GetQuery(string query)
    {
        int hr;

        ArgumentNullException.ThrowIfNull(query);

        EnsureBitmapMetadata();

        PROPVARIANT propVar = new();

        try
        {
            propVar.Init(null);

            lock (SyncObject)
            {
                hr = UnsafeNativeMethods.WICMetadataQueryReader.GetMetadataByName(
                    InternalMetadataHandle,
                    query,
                    ref propVar
                );
            }

            if (hr != (int)WinCodecErrors.WINCODEC_ERR_PROPERTYNOTFOUND)
            {
                HRESULT.Check(hr);

                var objValue = propVar.ToObject(SyncObject);

                if (IsFrozenInternal)
                {
                    var metadata = objValue as BitmapMetadata;

                    metadata?.Freeze();
                }

                return objValue;
            }
        }
        finally
        {
            propVar.Clear();
        }

        return null;
    }

    public void RemoveQuery(string query)
    {
        int hr;

        WritePreamble();

        ArgumentNullException.ThrowIfNull(query);

        if (_readOnly) throw new InvalidOperationException(SR.Image_MetadataReadOnly);

        EnsureBitmapMetadata();

        lock (SyncObject)
        {
            hr = UnsafeNativeMethods.WICMetadataQueryWriter.RemoveMetadataByName(
                InternalMetadataHandle,
                query
            );
        }

        if (hr != (int)WinCodecErrors.WINCODEC_ERR_PROPERTYNOTFOUND) HRESULT.Check(hr);
    }

    public bool ContainsQuery(string query)
    {
        int hr;

        ArgumentNullException.ThrowIfNull(query);

        EnsureBitmapMetadata();

        lock (SyncObject)
        {
            hr = UnsafeNativeMethods.WICMetadataQueryReader.ContainsMetadataByName(
                InternalMetadataHandle,
                query,
                IntPtr.Zero
            );
        }

        if (HRESULT.IsWindowsCodecError(hr)) return false;

        HRESULT.Check(hr);

        return true;
    }


    private void CopyCommon(BitmapMetadata sourceBitmapMetadata)
    {
        var blockWriter = sourceBitmapMetadata.BlockWriter;

        if (blockWriter == null)
            // If source is a metadata
            InitializeFromMetadataWriter(sourceBitmapMetadata.InternalMetadataHandle, sourceBitmapMetadata.SyncObject);

        if (InternalMetadataHandle == null)
        {
            if (blockWriter != null)
            {
                InitializeFromBlockWriter(blockWriter, sourceBitmapMetadata.SyncObject);
            }
            else
            {
                InitializeFromBlockWriter(sourceBitmapMetadata.GuidFormat, false, false);

                SetQuery("/", sourceBitmapMetadata);
            }
        }

        _fixedSize = sourceBitmapMetadata._fixedSize;
    }

    private void EnsureBitmapMetadata()
    {
        ReadPreamble();

        if (InternalMetadataHandle == null)
            throw new InvalidOperationException(SR.Image_MetadataInitializationIncomplete);
    }

    // Guid: IID_IWICMetadataBlockReader
    [ComImport]
    [Guid("FEAA2A8D-B3F3-43E4-B25C-D1DE990A1AE1")]
    [InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IWICMetadataBlockReader
    {
        [PreserveSig]
        int GetContainerFormat(
            out Guid containerFormat
        );

        [PreserveSig]
        int GetCount(
            out uint count
        );

        [PreserveSig]
        int GetReaderByIndex(
            uint index,
            out IntPtr /* IWICMetadataReader */ ppIMetadataReader
        );

        [PreserveSig]
        int GetEnumerator(
            out IntPtr /* IEnumUnknown */ pIEnumMetadata
        );
    }


    // Guid: IID_IWICMetadataBlockWriter
    [ComImport]
    [Guid("08FB9676-B444-41E8-8DBE-6A53A542BFF1")]
    [InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IWICMetadataBlockWriter : IWICMetadataBlockReader
    {
        [PreserveSig]
        new int GetContainerFormat(
            out Guid containerFormat
        );

        [PreserveSig]
        new int GetCount(
            out uint count
        );

        [PreserveSig]
        new int GetReaderByIndex(
            uint index,
            out IntPtr /* IWICMetadataReader */ ppIMetadataReader
        );

        [PreserveSig]
        new int GetEnumerator(
            out IntPtr /* IEnumUnknown */ pIEnumMetadata
        );

        [PreserveSig]
        int InitializeFromBlockReader(
            IntPtr /* IWICMetadataBlockReader */ pIBlockReader
        );

        [PreserveSig]
        int GetWriterByIndex(
            uint index,
            out IntPtr /* IWICMetadataWriter */ ppIMetadataWriter
        );

        [PreserveSig]
        int AddWriter(
            IntPtr /* IWICMetadataWriter */ pIMetadataWriter
        );

        [PreserveSig]
        int SetWriterByIndex(
            uint index,
            IntPtr /* IWICMetadataWriter */ pIMetadataWriter
        );

        [PreserveSig]
        int RemoveWriterByIndex(
            uint index
        );
    }


    [ClassInterface(ClassInterfaceType.None)]
    internal sealed class BitmapMetadataBlockWriter :
        IWICMetadataBlockWriter,
        IWICMetadataBlockReader
    {
        private readonly Guid _containerFormat;

        private readonly bool _fixedSize;

        internal BitmapMetadataBlockWriter(Guid containerFormat, bool fixedSize)
        {
            _fixedSize = fixedSize;
            _containerFormat = containerFormat;
            MetadataBlocks = new List<SafeMILHandle>();
        }

        internal BitmapMetadataBlockWriter(BitmapMetadataBlockWriter blockWriter, object syncObject)
        {
            Guid guidVendor = new(MILGuidData.GUID_VendorMicrosoft);

            _fixedSize = blockWriter._fixedSize;
            _containerFormat = blockWriter._containerFormat;
            MetadataBlocks = new List<SafeMILHandle>();

            var metadataBlocks = blockWriter.MetadataBlocks;

            using FactoryMaker factoryMaker = new();
            foreach (var metadataHandle in metadataBlocks)
                lock (syncObject)
                {
                    var pIMetadataWriter = IntPtr.Zero;

                    try
                    {
                        HRESULT.Check(UnsafeNativeMethods.WICComponentFactory.CreateMetadataWriterFromReader(
                            factoryMaker.ImagingFactoryPtr,
                            metadataHandle,
                            ref guidVendor,
                            out pIMetadataWriter
                        ));

                        SafeMILHandle metadataWriter = new(pIMetadataWriter);
                        pIMetadataWriter = IntPtr.Zero;

                        MetadataBlocks.Add(metadataWriter);
                    }
                    finally
                    {
                        if (pIMetadataWriter != IntPtr.Zero)
                            // Return value ignored on purpose.
                            UnsafeNativeMethods.MILUnknown.Release(pIMetadataWriter);
                    }
                }
        }

        internal List<SafeMILHandle> MetadataBlocks { get; private set; }

        public int GetContainerFormat(
            out Guid containerFormat
        )
        {
            containerFormat = _containerFormat;

            return NativeMethods.S_OK;
        }

        public int GetCount(
            out uint count
        )
        {
            count = (uint)MetadataBlocks.Count;

            return NativeMethods.S_OK;
        }

        public int GetReaderByIndex(
            uint index,
            out IntPtr /* IWICMetadataReader */ pIMetadataReader
        )
        {
            if (index >= MetadataBlocks.Count)
            {
                pIMetadataReader = IntPtr.Zero;
                return (int)WinCodecErrors.WINCODEC_ERR_PROPERTYNOTFOUND;
            }

            var metadataReader = MetadataBlocks[(int)index];

            var wicMetadataReader = MILGuidData.IID_IWICMetadataReader;
            return UnsafeNativeMethods.MILUnknown.QueryInterface(
                metadataReader,
                ref wicMetadataReader,
                out pIMetadataReader);
        }

        public int GetEnumerator(
            out IntPtr /* IEnumUnknown */ pIEnumMetadata
        )
        {
            BitmapMetadataBlockWriterEnumerator blockEnumerator;

            blockEnumerator = new BitmapMetadataBlockWriterEnumerator(this);

#if WPF_XPLAT
            pIEnumMetadata = IntPtr.Zero;
#else
            pIEnumMetadata = Marshal.GetComInterfaceForObject(
                blockEnumerator,
                typeof(System.Windows.Media.Imaging.BitmapMetadata.IEnumUnknown));
#endif

            return NativeMethods.S_OK;
        }

        public int InitializeFromBlockReader(
            IntPtr /* IWICMetadataBlockReader */ pIBlockReader
        )
        {
            Invariant.Assert(pIBlockReader != IntPtr.Zero);

            var hr = NativeMethods.S_OK;


            Guid guidVendor = new(MILGuidData.GUID_VendorMicrosoft);

            List<SafeMILHandle> metadataBlocks = new();

            hr = UnsafeNativeMethods.WICMetadataBlockReader.GetCount(
                pIBlockReader,
                out var count
            );

            if (HRESULT.Succeeded(hr))
            {
                using (FactoryMaker factoryMaker = new())
                {
                    for (uint i = 0; i < count; i++)
                    {
                        SafeMILHandle pIMetadataReader = null;
                        var pIMetadataWriter = IntPtr.Zero;

                        try
                        {
                            hr = UnsafeNativeMethods.WICMetadataBlockReader.GetReaderByIndex(
                                pIBlockReader,
                                i,
                                out pIMetadataReader
                            );

                            if (HRESULT.Failed(hr)) break;

                            hr = UnsafeNativeMethods.WICComponentFactory.CreateMetadataWriterFromReader(
                                factoryMaker.ImagingFactoryPtr,
                                pIMetadataReader,
                                ref guidVendor,
                                out pIMetadataWriter
                            );

                            if (HRESULT.Failed(hr)) break;

                            // pIMetadataWriter already has an active reference, give it to the safe handle.
                            SafeMILHandle metadataWriter = new(pIMetadataWriter);
                            pIMetadataWriter = IntPtr.Zero;

                            metadataBlocks.Add(metadataWriter);
                        }
                        finally
                        {
                            pIMetadataReader?.Dispose();
                            if (pIMetadataWriter != IntPtr.Zero)
                                // Return value ignored on purpose.
                                UnsafeNativeMethods.MILUnknown.Release(pIMetadataWriter);
                        }
                    }
                }

                MetadataBlocks = metadataBlocks;
            }

            return hr;
        }

        public int GetWriterByIndex(
            uint index,
            out IntPtr /* IWICMetadataWriter */ pIMetadataWriter
        )
        {
            if (index >= MetadataBlocks.Count)
            {
                pIMetadataWriter = IntPtr.Zero;
                return (int)WinCodecErrors.WINCODEC_ERR_PROPERTYNOTFOUND;
            }

            var metadataWriter = MetadataBlocks[(int)index];

            var wicMetadataWriter = MILGuidData.IID_IWICMetadataWriter;
            return UnsafeNativeMethods.MILUnknown.QueryInterface(
                metadataWriter,
                ref wicMetadataWriter,
                out pIMetadataWriter);
        }

        public int AddWriter(
            IntPtr /* IWICMetadataWriter */ pIMetadataWriter
        )
        {
            if (pIMetadataWriter == IntPtr.Zero) return (int)WinCodecErrors.WINCODEC_ERR_INVALIDPARAMETER;

            if (_fixedSize && MetadataBlocks.Count > 0) return (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDOPERATION;

            SafeMILHandle metadataWriter = new(pIMetadataWriter);

            UnsafeNativeMethods.MILUnknown.AddRef(metadataWriter);

            MetadataBlocks.Add(metadataWriter);

            return NativeMethods.S_OK;
        }

        public int SetWriterByIndex(
            uint index,
            IntPtr /* IWICMetadataWriter */ pIMetadataWriter
        )
        {
            if (index >= MetadataBlocks.Count) return (int)WinCodecErrors.WINCODEC_ERR_PROPERTYNOTFOUND;

            if (pIMetadataWriter == IntPtr.Zero) return (int)WinCodecErrors.WINCODEC_ERR_INVALIDPARAMETER;

            if (_fixedSize) return (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDOPERATION;

            SafeMILHandle metadataWriter = new(pIMetadataWriter);

            UnsafeNativeMethods.MILUnknown.AddRef(metadataWriter);

            MetadataBlocks[(int)index] = metadataWriter;

            return NativeMethods.S_OK;
        }

        public int RemoveWriterByIndex(
            uint index
        )
        {
            if (index >= MetadataBlocks.Count) return (int)WinCodecErrors.WINCODEC_ERR_PROPERTYNOTFOUND;

            if (_fixedSize) return (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDOPERATION;

            MetadataBlocks.RemoveAt((int)index);

            return NativeMethods.S_OK;
        }
    }


    // Guid: IID_IEnumUnknown
    [ComImport]
    [Guid("00000100-0000-0000-C000-000000000046")]
    [InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IEnumUnknown
    {
        [PreserveSig]
        int Next(
            uint celt,
            out IntPtr /* IUnknown ** */ rgelt,
            ref uint pceltFetched
        );

        [PreserveSig]
        int Skip(
            uint celt
        );

        [PreserveSig]
        int Reset();

        [PreserveSig]
        int Clone(
            ref IntPtr /* IEnumString ** */ ppEnum
        );
    }


    [ClassInterface(ClassInterfaceType.None)]
    internal sealed class BitmapMetadataBlockWriterEnumerator : IEnumUnknown
    {
        private readonly List<SafeMILHandle> _metadataBlocks;
        private uint _index;

        internal BitmapMetadataBlockWriterEnumerator(
            BitmapMetadataBlockWriter blockWriter
        )
        {
            Debug.Assert(blockWriter != null);
            Debug.Assert(blockWriter.MetadataBlocks != null);

            _metadataBlocks = blockWriter.MetadataBlocks;
            _index = 0;
        }

        public int Next(
            uint celt,
            out IntPtr /* IUnknown ** */ rgelt,
            ref uint pceltFetched
        )
        {
            // This implementation only supports single enumeration.
            if (celt > 1)
            {
                rgelt = IntPtr.Zero;
                pceltFetched = 0;
                return (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDOPERATION;
            }

            if (_index >= _metadataBlocks.Count || celt == 0)
            {
                rgelt = IntPtr.Zero;
                pceltFetched = 0;
                return NativeMethods.S_FALSE;
            }

            var metadataHandle = _metadataBlocks[(int)_index];

            var wicMetadataReader = MILGuidData.IID_IWICMetadataReader;
            var hr = UnsafeNativeMethods.MILUnknown.QueryInterface(
                metadataHandle,
                ref wicMetadataReader,
                out rgelt);

            if (HRESULT.Succeeded(hr))
            {
                pceltFetched = 1;
                _index++;
            }

            return hr;
        }

        public int Skip(
            uint celt
        )
        {
            var newIndex = _index + celt;

            if (newIndex > _metadataBlocks.Count)
            {
                _index = (uint)_metadataBlocks.Count;
                return NativeMethods.S_FALSE;
            }

            _index += celt;
            return NativeMethods.S_OK;
        }

        public int Reset()
        {
            _index = 0;
            return NativeMethods.S_OK;
        }

        public int Clone(
            ref IntPtr /* IEnumUnknown ** */ ppEnum
        )
        {
            ppEnum = IntPtr.Zero;
            return (int)WinCodecErrors.WINCODEC_ERR_UNSUPPORTEDOPERATION;
        }
    }
}