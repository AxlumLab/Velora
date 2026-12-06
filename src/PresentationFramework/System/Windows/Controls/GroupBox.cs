// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implementation of the GroupBox Control
//

using System.Windows.Automation.Peers;
using System.Windows.Input;
using MS.Internal.Telemetry.PresentationFramework;
// Access Key support

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string
public class GroupBox : HeaderedContentControl
{
    static GroupBox()
    {
        FocusableProperty.OverrideMetadata(typeof(GroupBox), new FrameworkPropertyMetadata(false));
        IsTabStopProperty.OverrideMetadata(typeof(GroupBox), new FrameworkPropertyMetadata(false));
        DefaultStyleKeyProperty.OverrideMetadata(typeof(GroupBox), new FrameworkPropertyMetadata(typeof(GroupBox)));
        EventManager.RegisterClassHandler(typeof(GroupBox), AccessKeyManager.AccessKeyPressedEvent,
            new AccessKeyPressedEventHandler(OnAccessKeyPressed));

        ControlsTraceLogger.AddControl(TelemetryControls.GroupBox);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new GroupBoxAutomationPeer(this);
    }

    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        if (!e.Handled && e.Scope == null && e.Target == null) e.Target = sender as GroupBox;
    }
}