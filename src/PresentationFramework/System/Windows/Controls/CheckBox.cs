// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

// Disable CS3001: Warning as Error: not CLS-compliant
#pragma warning disable CS3001

namespace System.Windows.Controls;

[DefaultEvent("CheckStateChanged")]
[Localizability(LocalizationCategory.CheckBox)]
public class CheckBox : ToggleButton
{
    private static readonly DependencyObjectType _dType;

    static CheckBox()
    {
        // Set the default Style
        DefaultStyleKeyProperty.OverrideMetadata(typeof(CheckBox), new FrameworkPropertyMetadata(typeof(CheckBox)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(CheckBox));

        KeyboardNavigation.AcceptsReturnProperty.OverrideMetadata(typeof(CheckBox),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        ControlsTraceLogger.AddControl(TelemetryControls.CheckBox);
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new CheckBoxAutomationPeer(this);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Add aditional keys "+" and "-" when we are not in IsThreeState mode
        if (!IsThreeState)
        {
            if (e.Key is Key.OemPlus or Key.Add)
            {
                e.Handled = true;
                ClearValue(IsPressedPropertyKey);
                SetCurrentValueInternal(IsCheckedProperty, BooleanBoxes.TrueBox);
            }
            else if (e.Key is Key.OemMinus or Key.Subtract)
            {
                e.Handled = true;
                ClearValue(IsPressedPropertyKey);
                SetCurrentValueInternal(IsCheckedProperty, BooleanBoxes.FalseBox);
            }
        }
    }

    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        if (!IsKeyboardFocused) Focus();

        base.OnAccessKey(e);
    }
}