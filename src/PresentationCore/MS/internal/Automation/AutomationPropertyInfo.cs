// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: class containing information about an automation property
//
//

using System.Windows;
using System.Windows.Automation;

namespace MS.Internal.Automation;

// class containing information about an automation property
internal class AutomationPropertyInfo
{
    internal AutomationPropertyInfo(
        AutomationProperty id,
        DependencyProperty dependencyProperty,
        DependencyProperty overrideDP
    )
    {
        ID = id;
        DependencyProperty = dependencyProperty;
        OverrideDP = overrideDP;
    }


    internal AutomationProperty ID { get; }

    internal DependencyProperty DependencyProperty { get; }

    internal DependencyProperty OverrideDP { get; }
}