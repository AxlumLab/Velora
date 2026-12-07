// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//    SignatureStatus enum for status of applied signatures.
namespace MS.Internal.Documents
{
    // SignatureResourceHelper.GetDrawingBrushFromStatus relies on these values.  It
    // assumes this to be of type int (default) and 0-indexed (default).
    // Any changes to the type or indexing of this enum will require updates to that code.
    internal enum SignatureStatus
    {
        Unknown,
        Undetermined,
        Invalid,
        Unverifiable,
        Valid,
        NotSigned
    }
}
