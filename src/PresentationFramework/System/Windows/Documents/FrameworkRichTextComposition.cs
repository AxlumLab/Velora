// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: the TextComposition class
//

using System.Windows.Input;

namespace System.Windows.Documents;

public sealed class FrameworkRichTextComposition : FrameworkTextComposition
{
    internal FrameworkRichTextComposition(InputManager inputManager, IInputElement source, object owner) : base(
        inputManager, source, owner)
    {
    }


    public TextPointer ResultStart => _ResultStart == null
        ? null
        : (TextPointer)_ResultStart.GetFrozenPointer(LogicalDirection.Backward);

    public TextPointer ResultEnd =>
        _ResultEnd == null ? null : (TextPointer)_ResultEnd.GetFrozenPointer(LogicalDirection.Forward);

    public TextPointer CompositionStart => _CompositionStart == null
        ? null
        : (TextPointer)_CompositionStart.GetFrozenPointer(LogicalDirection.Backward);

    public TextPointer CompositionEnd => _CompositionEnd == null
        ? null
        : (TextPointer)_CompositionEnd.GetFrozenPointer(LogicalDirection.Forward);
}