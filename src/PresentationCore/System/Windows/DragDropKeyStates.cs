// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// 
// Description: Specifies the key and mouse states for drag-and-drop operation.
// 
//

namespace System.Windows;

[Flags]
public enum DragDropKeyStates
{
    None = 0,
    LeftMouseButton = 1,
    RightMouseButton = 2,
    ShiftKey = 4,
    ControlKey = 8,
    MiddleMouseButton = 16,
    AltKey = 32
}