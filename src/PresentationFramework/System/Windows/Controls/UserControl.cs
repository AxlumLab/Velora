// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Peers;
using System.Windows.Input;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls;

public class UserControl : ContentControl
{
    private static readonly DependencyObjectType _dType;

    static UserControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(UserControl),
            new FrameworkPropertyMetadata(typeof(UserControl)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(UserControl));

        FocusableProperty.OverrideMetadata(typeof(UserControl), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));
        KeyboardNavigation.IsTabStopProperty.OverrideMetadata(typeof(UserControl),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        HorizontalContentAlignmentProperty.OverrideMetadata(typeof(UserControl),
            new FrameworkPropertyMetadata(HorizontalAlignment.Stretch));
        VerticalContentAlignmentProperty.OverrideMetadata(typeof(UserControl),
            new FrameworkPropertyMetadata(VerticalAlignment.Stretch));
    }

    internal override FrameworkElement StateGroupsRoot => Content as FrameworkElement;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    // Set the EventArgs' source to be this UserControl
    internal override void AdjustBranchSource(RoutedEventArgs e)
    {
        e.Source = this;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new UserControlAutomationPeer(this);
    }
}