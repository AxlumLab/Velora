// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// 
// Description: GiveFeedbackEventArgs for drag-and-drop operation.//
// 
//

namespace System.Windows;

public sealed class GiveFeedbackEventArgs : RoutedEventArgs
{
    internal GiveFeedbackEventArgs(DragDropEffects effects, bool useDefaultCursors)
    {
        if (!DragDrop.IsValidDragDropEffects(effects)) Debug.Fail("Invalid effects");

        Effects = effects;
        UseDefaultCursors = useDefaultCursors;
    }


    public DragDropEffects Effects { get; }

    public bool UseDefaultCursors { get; set; }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (GiveFeedbackEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}