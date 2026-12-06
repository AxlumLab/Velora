// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal.KnownBoxes;

namespace System.Windows.Automation;

public static class AutomationProperties
{
    internal const int AutomationPositionInSetDefault = -1;
    internal const int AutomationSizeOfSetDefault = -1;

    public static readonly DependencyProperty AutomationIdProperty =
        DependencyProperty.RegisterAttached(
            "AutomationId",
            typeof(string),
            typeof(AutomationProperties),
            new UIPropertyMetadata(string.Empty),
            IsNotNull);

    public static readonly DependencyProperty NameProperty =
        DependencyProperty.RegisterAttached(
            "Name",
            typeof(string),
            typeof(AutomationProperties),
            new UIPropertyMetadata(string.Empty),
            IsNotNull);

    public static readonly DependencyProperty HelpTextProperty =
        DependencyProperty.RegisterAttached(
            "HelpText",
            typeof(string),
            typeof(AutomationProperties),
            new UIPropertyMetadata(string.Empty),
            IsNotNull);

    public static readonly DependencyProperty AcceleratorKeyProperty =
        DependencyProperty.RegisterAttached(
            "AcceleratorKey",
            typeof(string),
            typeof(AutomationProperties),
            new UIPropertyMetadata(string.Empty),
            IsNotNull);

    public static readonly DependencyProperty AccessKeyProperty =
        DependencyProperty.RegisterAttached(
            "AccessKey",
            typeof(string),
            typeof(AutomationProperties),
            new UIPropertyMetadata(string.Empty),
            IsNotNull);

    public static readonly DependencyProperty ItemStatusProperty =
        DependencyProperty.RegisterAttached(
            "ItemStatus",
            typeof(string),
            typeof(AutomationProperties),
            new UIPropertyMetadata(string.Empty),
            IsNotNull);

    public static readonly DependencyProperty ItemTypeProperty =
        DependencyProperty.RegisterAttached(
            "ItemType",
            typeof(string),
            typeof(AutomationProperties),
            new UIPropertyMetadata(string.Empty),
            IsNotNull);

    public static readonly DependencyProperty IsColumnHeaderProperty =
        DependencyProperty.RegisterAttached(
            "IsColumnHeader",
            typeof(bool),
            typeof(AutomationProperties),
            new UIPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsRowHeaderProperty =
        DependencyProperty.RegisterAttached(
            "IsRowHeader",
            typeof(bool),
            typeof(AutomationProperties),
            new UIPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsRequiredForFormProperty =
        DependencyProperty.RegisterAttached(
            "IsRequiredForForm",
            typeof(bool),
            typeof(AutomationProperties),
            new UIPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty LabeledByProperty =
        DependencyProperty.RegisterAttached(
            "LabeledBy",
            typeof(UIElement),
            typeof(AutomationProperties),
            new UIPropertyMetadata((UIElement)null));

    public static readonly DependencyProperty IsOffscreenBehaviorProperty =
        DependencyProperty.RegisterAttached(
            "IsOffscreenBehavior",
            typeof(IsOffscreenBehavior),
            typeof(AutomationProperties),
            new UIPropertyMetadata(IsOffscreenBehavior.Default));

    public static readonly DependencyProperty LiveSettingProperty =
        DependencyProperty.RegisterAttached(
            "LiveSetting",
            typeof(AutomationLiveSetting),
            typeof(AutomationProperties),
            new UIPropertyMetadata(AutomationLiveSetting.Off));

    public static readonly DependencyProperty PositionInSetProperty =
        DependencyProperty.RegisterAttached(
            "PositionInSet",
            typeof(int),
            typeof(AutomationProperties),
            new UIPropertyMetadata(AutomationPositionInSetDefault));

    public static readonly DependencyProperty SizeOfSetProperty =
        DependencyProperty.RegisterAttached(
            "SizeOfSet",
            typeof(int),
            typeof(AutomationProperties),
            new UIPropertyMetadata(AutomationSizeOfSetDefault));

    public static readonly DependencyProperty HeadingLevelProperty =
        DependencyProperty.RegisterAttached(
            "HeadingLevel",
            typeof(AutomationHeadingLevel),
            typeof(AutomationProperties),
            new UIPropertyMetadata(AutomationHeadingLevel.None));

    public static readonly DependencyProperty IsDialogProperty =
        DependencyProperty.RegisterAttached(
            "IsDialog",
            typeof(bool),
            typeof(AutomationProperties),
            new UIPropertyMetadata(false));

    public static void SetAutomationId(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(AutomationIdProperty, value);
    }

    public static string GetAutomationId(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (string)element.GetValue(AutomationIdProperty);
    }

    public static void SetName(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(NameProperty, value);
    }

    public static string GetName(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (string)element.GetValue(NameProperty);
    }

    public static void SetHelpText(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(HelpTextProperty, value);
    }

    public static string GetHelpText(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (string)element.GetValue(HelpTextProperty);
    }

    public static void SetAcceleratorKey(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(AcceleratorKeyProperty, value);
    }

    public static string GetAcceleratorKey(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (string)element.GetValue(AcceleratorKeyProperty);
    }

    public static void SetAccessKey(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(AccessKeyProperty, value);
    }

    public static string GetAccessKey(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (string)element.GetValue(AccessKeyProperty);
    }

    public static void SetItemStatus(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ItemStatusProperty, value);
    }

    public static string GetItemStatus(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (string)element.GetValue(ItemStatusProperty);
    }

    public static void SetItemType(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ItemTypeProperty, value);
    }

    public static string GetItemType(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (string)element.GetValue(ItemTypeProperty);
    }

    public static void SetIsColumnHeader(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsColumnHeaderProperty, value);
    }

    public static bool GetIsColumnHeader(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(IsColumnHeaderProperty);
    }

    public static void SetIsRowHeader(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsRowHeaderProperty, value);
    }

    public static bool GetIsRowHeader(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(IsRowHeaderProperty);
    }

    public static void SetIsRequiredForForm(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsRequiredForFormProperty, value);
    }

    public static bool GetIsRequiredForForm(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(IsRequiredForFormProperty);
    }

    public static void SetLabeledBy(DependencyObject element, UIElement value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(LabeledByProperty, value);
    }

    public static UIElement GetLabeledBy(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (UIElement)element.GetValue(LabeledByProperty);
    }

    public static void SetIsOffscreenBehavior(DependencyObject element, IsOffscreenBehavior value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(IsOffscreenBehaviorProperty, value);
    }

    public static IsOffscreenBehavior GetIsOffscreenBehavior(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (IsOffscreenBehavior)element.GetValue(IsOffscreenBehaviorProperty);
    }

    public static void SetLiveSetting(DependencyObject element, AutomationLiveSetting value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(LiveSettingProperty, value);
    }

    public static AutomationLiveSetting GetLiveSetting(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (AutomationLiveSetting)element.GetValue(LiveSettingProperty);
    }

    public static void SetPositionInSet(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(PositionInSetProperty, value);
    }

    public static int GetPositionInSet(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (int)element.GetValue(PositionInSetProperty);
    }

    public static void SetSizeOfSet(DependencyObject element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(SizeOfSetProperty, value);
    }

    public static int GetSizeOfSet(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (int)element.GetValue(SizeOfSetProperty);
    }

    public static void SetHeadingLevel(DependencyObject element, AutomationHeadingLevel value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(HeadingLevelProperty, value);
    }

    public static AutomationHeadingLevel GetHeadingLevel(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (AutomationHeadingLevel)element.GetValue(HeadingLevelProperty);
    }

    public static void SetIsDialog(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsDialogProperty, value);
    }

    public static bool GetIsDialog(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (bool)element.GetValue(IsDialogProperty);
    }

    // Validation callback for string properties
    private static bool IsNotNull(object value)
    {
        return value != null;
    }
}