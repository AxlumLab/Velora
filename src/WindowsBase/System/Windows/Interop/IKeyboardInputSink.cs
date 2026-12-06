// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;

namespace System.Windows.Interop;

public interface IKeyboardInputSink
{
    IKeyboardInputSite KeyboardInputSite { get; set; }

    IKeyboardInputSite RegisterKeyboardInputSink(IKeyboardInputSink sink);

    bool TranslateAccelerator(ref MSG msg, ModifierKeys modifiers);

    bool TabInto(TraversalRequest request);

    bool OnMnemonic(ref MSG msg, ModifierKeys modifiers);

    bool TranslateChar(ref MSG msg, ModifierKeys modifiers);

    bool HasFocusWithin();
}