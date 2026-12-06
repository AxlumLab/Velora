// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input;
using MS.Internal.Interop;

namespace System.Windows.Interop;

internal interface IStylusInputProvider : IInputProvider, IDisposable
{
    IntPtr FilterMessage(IntPtr hwnd, WindowMessage msg, IntPtr wParam, IntPtr lParam, ref bool handled);
}