// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Automation.Peers;

public abstract class ButtonBaseAutomationPeer : FrameworkElementAutomationPeer
{
    protected ButtonBaseAutomationPeer(ButtonBase owner) : base(owner)
    {
    }

    protected override string GetAcceleratorKeyCore()
    {
        var acceleratorKey = base.GetAcceleratorKeyCore();
        if (acceleratorKey == string.Empty)
            if (((ButtonBase)Owner).Command is RoutedUICommand uiCommand && !string.IsNullOrEmpty(uiCommand.Text))
                acceleratorKey = uiCommand.Text;

        return acceleratorKey;
    }

    protected override string GetAutomationIdCore()
    {
        var result = base.GetAutomationIdCore();
        if (string.IsNullOrEmpty(result))
        {
            var owner = (ButtonBase)Owner;
            if (owner.Command is RoutedCommand command)
            {
                var commandName = command.Name;
                if (!string.IsNullOrEmpty(commandName)) result = commandName;
            }
        }

        return result ?? string.Empty;
    }


    // Return the base without the AccessKey character
    protected override string GetNameCore()
    {
        var result = base.GetNameCore();
        var bb = (ButtonBase)Owner;
        if (!string.IsNullOrEmpty(result))
        {
            if (bb.Content is string) result = AccessText.RemoveAccessKeyMarker(result);
        }
        else
        {
            if (bb.Command is RoutedUICommand uiCommand && !string.IsNullOrEmpty(uiCommand.Text))
                result = uiCommand.Text;
        }

        return result;
    }
}