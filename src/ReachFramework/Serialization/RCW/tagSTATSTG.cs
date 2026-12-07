// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Xps.Serialization.RCW
{

    internal struct tagSTATSTG
    {
        internal string pwcsName;

        internal uint type;

        internal _ULARGE_INTEGER cbSize;

        internal _FILETIME mtime;

        internal _FILETIME ctime;

        internal _FILETIME atime;

        internal uint grfMode;

        internal uint grfLocksSupported;

        internal Guid clsid;

        internal uint grfStateBits;

        internal uint reserved;
    }
}
