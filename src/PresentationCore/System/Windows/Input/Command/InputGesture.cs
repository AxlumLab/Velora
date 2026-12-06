// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: InputGesture class acts as base class for all input device  gestures
//
//              See spec at : http://avalon/coreUI/Specs/Commanding%20--%20design.htm 
// 
//
//

namespace System.Windows.Input;

public abstract class InputGesture
{
    public abstract bool Matches(object targetElement, InputEventArgs inputEventArgs);
}