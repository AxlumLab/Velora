// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
* Description:
* Implements label control.
*
\***************************************************************************/

using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Markup;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.Label)]
public class Label : ContentControl
{
    public static readonly DependencyProperty TargetProperty =
        DependencyProperty.Register(
            "Target",
            typeof(UIElement),
            typeof(Label),
            new FrameworkPropertyMetadata(
                null,
                OnTargetChanged));

    private static readonly DependencyProperty LabeledByProperty =
        DependencyProperty.RegisterAttached(
            "LabeledBy",
            typeof(Label),
            typeof(Label),
            new FrameworkPropertyMetadata((Label)null));

    private static readonly DependencyObjectType _dType;

    static Label()
    {
        EventManager.RegisterClassHandler(typeof(Label), AccessKeyManager.AccessKeyPressedEvent,
            new AccessKeyPressedEventHandler(OnAccessKeyPressed));

        DefaultStyleKeyProperty.OverrideMetadata(typeof(Label), new FrameworkPropertyMetadata(typeof(Label)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Label));

        // prevent label from being a tab stop and focusable
        IsTabStopProperty.OverrideMetadata(typeof(Label), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));
        FocusableProperty.OverrideMetadata(typeof(Label), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        ControlsTraceLogger.AddControl(TelemetryControls.Label);
    }


    //The Target property can be a name reference.  <Label Target="myTextBox">First Name</Label>
    [TypeConverter(typeof(NameReferenceConverter))]
    public UIElement Target
    {
        get => (UIElement)GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static void OnTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var label = (Label)d;

        var oldElement = (UIElement)e.OldValue;
        var newElement = (UIElement)e.NewValue;

        // If the Target property has changed, set the LabeledByProperty on 
        // the new Target and clear the LabeledByProperty on the old Target.
        if (oldElement != null)
        {
            var oldValueLabeledBy = oldElement.GetValue(LabeledByProperty);

            // If this Label was actually labelling the oldValue 
            // then clear the LabeledByProperty
            if (oldValueLabeledBy == label) oldElement.ClearValue(LabeledByProperty);
        }

        newElement?.SetValue(LabeledByProperty, label);
    }

    internal static Label GetLabeledBy(DependencyObject o)
    {
        ArgumentNullException.ThrowIfNull(o);

        return (Label)o.GetValue(LabeledByProperty);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new LabelAutomationPeer(this);
    }


    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        var label = sender as Label;
        // ISSUE: if this is handled in Control then we need to check here as well
        if (!e.Handled && e.Scope == null && (e.Target == null || e.Target == label)) e.Target = label.Target;
    }
}