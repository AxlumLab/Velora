// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   IFilter interop definitions.
//
//   These structures and constants are managed equivalents to COM structures
//   constants required by the IFilter interface.
//


using System.Runtime.InteropServices;
using MS.Internal.IO.Packaging;

namespace MS.Internal.Interop
{

    internal enum FilterErrorCode : int
    {
        FILTER_E_END_OF_CHUNKS = unchecked((int)0x80041700),

        FILTER_E_NO_MORE_TEXT = unchecked((int)0x80041701),

        FILTER_E_NO_MORE_VALUES = unchecked((int)0x80041702),

        FILTER_E_ACCESS = unchecked((int)0x80041703),

        FILTER_W_MONIKER_CLIPPED = unchecked((int)0x00041704),

        FILTER_E_NO_TEXT = unchecked((int)0x80041705),

        FILTER_E_NO_VALUES = unchecked((int)0x80041706),

        FILTER_E_EMBEDDING_UNAVAILABLE = unchecked((int)0x80041707),

        FILTER_E_LINK_UNAVAILABLE = unchecked((int)0x80041708),

        FILTER_S_LAST_TEXT = unchecked((int)0x00041709),

        FILTER_S_LAST_VALUES = unchecked((int)0x0004170A),

        FILTER_E_PASSWORD = unchecked((int)0x8004170B),

        FILTER_E_UNKNOWNFORMAT = unchecked((int)0x8004170C),
    }

    [Flags]
    internal enum STGM_FLAGS
    {
        //
        // Mode
        //

        CREATE = 0x00001000,

        MODE = 0x00001000, // mask

        // 
        // Access
        //

        READ = 0x00000000,
        WRITE = 0x00000001,
        READWRITE = 0x00000002,
        ACCESS = 0x00000003, // mask

        // 
        // Sharing
        // 

        SHARE_DENY_NONE = 0x00000040,

        SHARE_DENY_READ = 0x00000030,

        SHARE_DENY_WRITE = 0x00000020,

        SHARE_EXCLUSIVE = 0x00000010,

        SHARING = 0x00000070, // mask
    }

    internal enum PID_STG : int
    {
        DIRECTORY = 0x02,

        CLASSID = 0x03,

        STORAGETYPE = 0x04,

        VOLUME_ID = 0x05,

        PARENT_WORKID = 0x06,

        SECONDARYSTORE = 0x07,

        FILEINDEX = 0x08,

        LASTCHANGEUSN = 0x09,

        NAME = 0x0a,

        PATH = 0x0b,

        SIZE = 0x0c,

        ATTRIBUTES = 0x0d,

        WRITETIME = 0x0e,

        CREATETIME = 0x0f,

        ACCESSTIME = 0x10,

        CHANGETIME = 0x11,

        ALLOCSIZE = 0x12,

        CONTENTS = 0x13,

        SHORTNAME = 0x14
    }

    [StructLayout(LayoutKind.Sequential, Pack = 0)]
    internal struct FULLPROPSPEC
    {
        internal Guid guid;

        internal PROPSPEC property;
    };

    [Flags]
    internal enum IFILTER_INIT : int
    {
        IFILTER_INIT_CANON_PARAGRAPHS = 0x01,
        IFILTER_INIT_HARD_LINE_BREAKS = 0x02,
        IFILTER_INIT_CANON_HYPHENS = 0x04,
        IFILTER_INIT_CANON_SPACES = 0x08,
        IFILTER_INIT_APPLY_INDEX_ATTRIBUTES = 0x10,
        IFILTER_INIT_APPLY_OTHER_ATTRIBUTES = 0x20,
        IFILTER_INIT_INDEXING_ONLY = 0x40,
        IFILTER_INIT_SEARCH_LINKS = 0x80,
        IFILTER_INIT_APPLY_CRAWL_ATTRIBUTES = 0x100,
        IFILTER_INIT_FILTER_OWNED_VALUE_OK = 0x200
    };

    [Flags]
    internal enum IFILTER_FLAGS : int
    {
        IFILTER_FLAGS_NONE = 0,

        IFILTER_FLAGS_OLE_PROPERTIES = 1
    };

    internal enum CHUNK_BREAKTYPE : int
    {
        CHUNK_NO_BREAK = 0,
        CHUNK_EOW = 1,
        CHUNK_EOS = 2,
        CHUNK_EOP = 3,
        CHUNK_EOC = 4
    }

    [Flags]
    internal enum CHUNKSTATE
    {
        CHUNK_TEXT = 0x1,
        CHUNK_VALUE = 0x2,
        CHUNK_FILTER_OWNED_VALUE = 0x4
    }

    [StructLayout(LayoutKind.Sequential, Pack = 0)]
    internal struct STAT_CHUNK
    {
        internal uint idChunk;

        internal CHUNK_BREAKTYPE breakType;

        internal CHUNKSTATE flags;

        internal uint locale;

        internal FULLPROPSPEC attribute;

        internal uint idChunkSource;

        internal uint cwcStartSource;

        internal uint cwcLenSource;
    };

    [StructLayout(LayoutKind.Sequential, Pack = 0)]
    internal struct FILTERREGION
    {
        private uint idChunk;

        private uint cwcStart;

        private uint cwcExtent;
    };

    [ComImport, ComVisible(true)]
    [Guid("89BCB740-6119-101A-BCB7-00DD010655AF")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IFilter
    {
        IFILTER_FLAGS Init(
            [In] IFILTER_INIT grfFlags,         // IFILTER_INIT value     
            [In] uint cAttributes,              // number of items in aAttributes
            [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] 
            FULLPROPSPEC[] aAttributes);        // restrict responses to the specified attributes

        STAT_CHUNK GetChunk();

        void GetText([In, Out] ref uint pcwcBuffer, [In] IntPtr pBuffer);

        IntPtr GetValue();

        IntPtr BindRegion([In]  FILTERREGION origPos, [In] ref Guid riid);
    }

    [ComImport, ComVisible(true)]
    [Guid("00000109-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPersistStream
    {
        void GetClassID(out Guid pClassID);

        [PreserveSig()]
        int IsDirty();

        void Load(IStream pstm);

        void Save(IStream pstm, [MarshalAs(UnmanagedType.Bool)] bool fRemember);

        void GetSizeMax([Out] out Int64 pcbSize);
    }

    [ComImport, ComVisible(true)]
    [Guid("0000000C-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IStream
    {
        void Read(IntPtr bufferBase, int sizeInBytes, IntPtr refToNumBytesRead);

        void Write(IntPtr bufferBase, int sizeInBytes, IntPtr refToNumBytesWritten);

        void Seek(long offset, int origin, IntPtr refToNewOffsetNullAllowed);

        void SetSize(long newSize);

        void CopyTo(
            MS.Internal.Interop.IStream targetStream,
            long bytesToCopy,
            IntPtr refToNumBytesRead,
            IntPtr refToNumBytesWritten);

        void Commit(int commitFlags);

        void Revert();

        void LockRegion(long offset, long sizeInBytes, int lockType);

        void UnlockRegion(long offset, long sizeInBytes, int lockType);

        void Stat(out System.Runtime.InteropServices.ComTypes.STATSTG statStructure, int statFlag);

        void Clone(out MS.Internal.Interop.IStream newStream);
    }

    [ComImport, ComVisible(true)]
    [Guid("00000109-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPersistStreamWithArrays
    {
        void GetClassID(out Guid pClassID);

        [PreserveSig()]
        int IsDirty();

        void Load(System.Runtime.InteropServices.ComTypes.IStream pstm);

        void Save(System.Runtime.InteropServices.ComTypes.IStream pstm, [MarshalAs(UnmanagedType.Bool)] bool fRemember);

        void GetSizeMax([Out] out Int64 pcbSize);
    }



    [ComImport, ComVisible(true)]
    [Guid("0000010b-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPersistFile
    {
        void GetClassID(out Guid pClassID);

        [PreserveSig]
        int IsDirty();

        void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, int dwMode);

        void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName,
                    [MarshalAs(UnmanagedType.Bool)] bool fRemember);

        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);

        [PreserveSig]
        int GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
    }

}
