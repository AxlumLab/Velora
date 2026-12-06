// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Provider side interface for n-level UI

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

[ComVisible(true)]
[Guid("670c3006-bf4c-428b-8534-e1848f645122")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum NavigateDirection
#else
public enum NavigateDirection
#endif
{
    Parent,
    NextSibling,
    PreviousSibling,
    FirstChild,
    LastChild
}

[ComVisible(true)]
[Guid("f7063da8-8359-439c-9297-bbc5299a7d87")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
#if NO_INTERNAL_COMPILE_BUG1080665
internal interface IRawElementProviderFragment : IRawElementProviderSimple
#else
public interface IRawElementProviderFragment : IRawElementProviderSimple
#endif
{
    IRawElementProviderFragment Navigate(NavigateDirection direction);


    int[] GetRuntimeId();

    Rect BoundingRectangle { get; }

    IRawElementProviderSimple[] GetEmbeddedFragmentRoots();

    void SetFocus();

    IRawElementProviderFragmentRoot FragmentRoot { get; }
}