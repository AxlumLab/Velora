// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Defines InkCanvasEditingMode for InkCanvas
//

namespace System.Windows.Controls;

public enum InkCanvasEditingMode
{
    None = 0,
    Ink,
    GestureOnly,
    InkAndGesture,
    Select,
    EraseByPoint,
    EraseByStroke
}

// NOTICE-2004/10/13-WAYNEZEN,
// Whenever the InkCanvasEditingMode is modified, please update this EditingModeHelper.IsDefined.
internal static class EditingModeHelper
{
    // Helper like Enum.IsDefined,  for InkCanvasEditingMode.
    internal static bool IsDefined(InkCanvasEditingMode InkCanvasEditingMode)
    {
        return InkCanvasEditingMode is >= InkCanvasEditingMode.None and <= InkCanvasEditingMode.EraseByStroke;
    }
}