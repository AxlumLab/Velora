// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: The MouseAction class is used to create Gestures for Mouse Device 
//
//              See spec at : http://avalon/coreUI/Specs/Commanding%20--%20design.htm 
// 
//
//

using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

[TypeConverter(typeof(MouseActionConverter))]
[ValueSerializer(typeof(MouseActionValueSerializer))]
public enum MouseAction : byte
{
    None,
    LeftClick,
    RightClick,
    MiddleClick,
    WheelClick,
    LeftDoubleClick,
    RightDoubleClick,
    MiddleDoubleClick
}