// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Base definition of device font
//
//

namespace MS.Internal.FontFace;

internal unsafe interface IDeviceFont
{
    string Name { get; }

    bool ContainsCharacter(int unicodeScalar);

    void GetAdvanceWidths(
        char* characterString,
        int characterLength,
        double emSize,
        int* pAdvances
    );
}