// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Peers;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string    
public class Separator : Control
{
    private static readonly DependencyObjectType _dType;

    static Separator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Separator), new FrameworkPropertyMetadata(typeof(Separator)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Separator));

        IsEnabledProperty.OverrideMetadata(typeof(Separator), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        ControlsTraceLogger.AddControl(TelemetryControls.Separator);
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    internal static void PrepareContainer(Control container)
    {
        if (container != null)
        {
            // Disable the control and set the alignment to stretch
            container.IsEnabled = false;
            container.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SeparatorAutomationPeer(this);
    }
}