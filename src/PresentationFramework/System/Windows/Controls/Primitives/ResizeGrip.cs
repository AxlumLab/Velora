// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implements the ResizeGrip control
//

#if OLD_AUTOMATION
using System.Windows.Automation.Provider;
#endif

namespace System.Windows.Controls.Primitives;

#if OLD_AUTOMATION
[Automation(AccessibilityControlType = "Thumb")]
#endif
public class ResizeGrip : Control
{
    private static readonly DependencyObjectType _dType;

    static ResizeGrip()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ResizeGrip), new FrameworkPropertyMetadata(typeof(ResizeGrip)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ResizeGrip));

        Window.IWindowServiceProperty.OverrideMetadata(
            typeof(ResizeGrip),
            new FrameworkPropertyMetadata(_OnWindowServiceChanged));
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 28;


    private static void _OnWindowServiceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var rg = d as ResizeGrip;
        Debug.Assert(rg != null, "DependencyObject must be of type ResizeGrip.");

        rg.OnWindowServiceChanged(e.OldValue as Window, e.NewValue as Window);
    }

    private void OnWindowServiceChanged(Window oldWindow, Window newWindow)
    {
        if (oldWindow != null && oldWindow != newWindow) oldWindow.ClearResizeGripControl(this);

        newWindow?.SetResizeGripControl(this);
    }
}