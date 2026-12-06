// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Interface exposes a control's ability to manipulate text ranges

using System.Runtime.InteropServices;
using System.Windows.Automation.Text;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("5347ad7b-c355-46f8-aff5-909033582f63")] // review: an official guid source?
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface ITextRangeProvider
#else
public interface ITextRangeProvider
#endif
{
    ITextRangeProvider Clone();

    [return: MarshalAs(UnmanagedType.Bool)]
    bool Compare(ITextRangeProvider range);

    int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange,
        TextPatternRangeEndpoint targetEndpoint);

    void ExpandToEnclosingUnit(TextUnit unit);

    ITextRangeProvider FindAttribute(int attribute, object value, [MarshalAs(UnmanagedType.Bool)] bool backward);

    ITextRangeProvider FindText(string text, [MarshalAs(UnmanagedType.Bool)] bool backward,
        [MarshalAs(UnmanagedType.Bool)] bool ignoreCase);

    object GetAttributeValue(int attribute);

    double[] GetBoundingRectangles();

    IRawElementProviderSimple GetEnclosingElement();

    string GetText(int maxLength);

    int Move(TextUnit unit, int count);

    int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count);

    void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange,
        TextPatternRangeEndpoint targetEndpoint);

    void Select();

    void AddToSelection();

    void RemoveFromSelection();

    void ScrollIntoView([MarshalAs(UnmanagedType.Bool)] bool alignToTop);


    IRawElementProviderSimple[] GetChildren();
}