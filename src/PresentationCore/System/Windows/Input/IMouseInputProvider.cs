// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

internal interface IMouseInputProvider : IInputProvider
{
    bool SetCursor(Cursor cursor);

    bool CaptureMouse();

    void ReleaseMouseCapture();

    int GetIntermediatePoints(IInputElement relativeTo, Point[] points);
}