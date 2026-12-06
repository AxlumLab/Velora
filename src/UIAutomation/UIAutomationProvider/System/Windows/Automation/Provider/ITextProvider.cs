// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Interface exposes a control's ability to manipulate text
//
//

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("3589c92c-63f3-4367-99bb-ada653b77cf2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface ITextProvider
#else
public interface ITextProvider
#endif
{
    ITextRangeProvider[] GetSelection();

    ITextRangeProvider[] GetVisibleRanges();

    ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement);

    ITextRangeProvider RangeFromPoint(Point screenLocation);


    ITextRangeProvider DocumentRange { get; }

    SupportedTextSelection SupportedTextSelection { get; }
}