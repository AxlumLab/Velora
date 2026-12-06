// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Rtf token that will specify the rtf token type, control and name.
//

namespace System.Windows.Documents;

internal class RtfToken
{
    internal const long INVALID_PARAMETER = 0x10000000;

    private long _parameter;


    internal RtfTokenType Type { get; set; }

    internal RtfControlWordInfo RtfControlWordInfo { get; set; }

    internal long Parameter
    {
        get => HasParameter ? _parameter : 0;
        set => _parameter = value;
    }

    internal string Text { get; set; }

    internal long ToggleValue => HasParameter ? Parameter : 1;

    internal bool FlagValue => !HasParameter || (HasParameter && Parameter > 0) ? true : false;

    internal bool HasParameter => _parameter != INVALID_PARAMETER;


    internal void Empty()
    {
        Type = RtfTokenType.TokenInvalid;
        RtfControlWordInfo = null;
        _parameter = INVALID_PARAMETER;
        Text = "";
    }
}