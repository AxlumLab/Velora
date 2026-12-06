// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Rtf control word information that specify the Rtf control word, 
//              name and flag.
//

namespace System.Windows.Documents;

internal class RtfControlWordInfo
{
    internal RtfControlWordInfo(RtfControlWord controlWord, string controlName, uint flags)
    {
        Control = controlWord;
        ControlName = controlName;
        Flags = flags;
    }


    internal RtfControlWord Control { get; }

    internal string ControlName { get; }

    internal uint Flags { get; }
}