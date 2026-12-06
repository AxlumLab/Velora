// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

//
// Description: Thread local state for the TextEditor.
//

namespace System.Windows.Documents;

// Thread local state for the TextEditor.
internal class TextEditorThreadLocalStore
{
    // bidi caret for middle east(Hebrew, Arablic)

    // Currently active text selection - the one that owns a caret.

    // Set true while hiding the mouse cursor after typing.


    // Ref count for TextEditorTyping's InputLanguageChangeEventHandler.

    // Queue of pending KeyDownEvent/TextInputEvent items.
    // We store events here, and handle them at Background priority.
    // This has the effect of batching multiple events when layout
    // cannot keep up with the input stream.
    // A non-null value means a background queue item is pending.

    // Flag indicating that Shift key up happened immediately after Shift Down
    // without any intermediate key presses. This flag is used in
    // FlowDirection commands - Control+RightShift and Control+LeftShift (on KeyUp).

    // Manages registration of all TextStores in a thread.

    // Ref count for TextEditorTyping's InputLanguageChangeEventHandler.
    internal int InputLanguageChangeEventHandlerCount { get; set; }

    // Queue of pending KeyDownEvent/TextInputEvent items.
    // We store events here, and handle them at Background priority.
    // This has the effect of batching multiple events when layout
    // cannot keep up with the input stream.
    // A non-null value means a background queue item is pending.
    internal ArrayList PendingInputItems { get; set; }

    // Flag indicating that Shift key up happened immediately after Shift Down
    // without any intermediate key presses. This flag is used in
    // FlowDirection commands - Control+RightShift and Control+LeftShift (on KeyUp).
    internal bool PureControlShift { get; set; }

    // Bidirectional input
    internal bool Bidi { get; set; }


    // Currently active text selection - the one that owns a caret.
    internal TextSelection FocusedTextSelection { get; set; }

    // Manages registration of all TextStores in a thread.
    internal TextServicesHost TextServicesHost { get; set; }

    // Set true while hiding the mouse cursor after typing.
    internal bool HideCursor { get; set; }
}