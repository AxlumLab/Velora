// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Interface representing PTS segment. 
//

namespace MS.Internal.PtsHost;

internal interface ISegment
{
    void GetFirstPara(
        out int successful,
        out IntPtr firstParaName);

    void GetNextPara(
        BaseParagraph currentParagraph,
        out int found,
        out IntPtr nextParaName);

    void UpdGetFirstChangeInSegment(
        out int fFound,
        out int fChangeFirst,
        out IntPtr nmpBeforeChange);
}