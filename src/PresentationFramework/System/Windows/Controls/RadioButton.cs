// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

// Disable CS3001: Warning as Error: not CLS-compliant
#pragma warning disable CS3001

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.RadioButton)]
public class RadioButton : ToggleButton
{
    public static readonly DependencyProperty GroupNameProperty = DependencyProperty.Register(
        "GroupName",
        typeof(string),
        typeof(RadioButton),
        new FrameworkPropertyMetadata(string.Empty, OnGroupNameChanged));

    private static readonly DependencyObjectType _dType;


    [ThreadStatic] private static Hashtable _groupNameToElements;
    private static readonly UncommonField<string> _currentlyRegisteredGroupName = new();

    static RadioButton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(RadioButton),
            new FrameworkPropertyMetadata(typeof(RadioButton)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(RadioButton));

        KeyboardNavigation.AcceptsReturnProperty.OverrideMetadata(typeof(RadioButton),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        ControlsTraceLogger.AddControl(TelemetryControls.RadioButton);
    }

    [DefaultValue("")]
    [Localizability(LocalizationCategory.NeverLocalize)] // cannot be localized
    public string GroupName
    {
        get => (string)GetValue(GroupNameProperty);

        set => SetValue(GroupNameProperty, value);
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    private static void OnGroupNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var radioButton = (RadioButton)d;
        var groupName = e.NewValue as string;
        var currentlyRegisteredGroupName = _currentlyRegisteredGroupName.GetValue(radioButton);

        if (groupName != currentlyRegisteredGroupName)
        {
            // Unregister the old group name if set
            if (!string.IsNullOrEmpty(currentlyRegisteredGroupName))
                Unregister(currentlyRegisteredGroupName, radioButton);

            // Register the new group name is set
            if (!string.IsNullOrEmpty(groupName))
                Register(groupName, radioButton);
        }
    }

    private static void Register(string groupName, RadioButton radioButton)
    {
        _groupNameToElements ??= new Hashtable(1);

        lock (_groupNameToElements)
        {
            var elements = (ArrayList)_groupNameToElements[groupName];

            if (elements == null)
            {
                elements = new ArrayList(1);
                _groupNameToElements[groupName] = elements;
            }
            else
            {
                // There were some elements there, remove dead ones
                PurgeDead(elements, null);
            }

            elements.Add(new WeakReference(radioButton));
        }

        _currentlyRegisteredGroupName.SetValue(radioButton, groupName);
    }

    private static void Unregister(string groupName, RadioButton radioButton)
    {
        if (_groupNameToElements == null)
            return;

        lock (_groupNameToElements)
        {
            // Get all elements bound to this key and remove this element
            var elements = (ArrayList)_groupNameToElements[groupName];

            if (elements != null)
            {
                PurgeDead(elements, radioButton);
                if (elements.Count == 0) _groupNameToElements.Remove(groupName);
            }
        }

        _currentlyRegisteredGroupName.SetValue(radioButton, null);
    }

    private static void PurgeDead(ArrayList elements, object elementToRemove)
    {
        for (var i = 0; i < elements.Count;)
        {
            var weakReference = (WeakReference)elements[i];
            var element = weakReference.Target;
            if (element == null || element == elementToRemove)
                elements.RemoveAt(i);
            else
                i++;
        }
    }

    private void UpdateRadioButtonGroup()
    {
        var groupName = GroupName;
        if (!string.IsNullOrEmpty(groupName))
        {
            var rootScope = KeyboardNavigation.GetVisualRoot(this);
            _groupNameToElements ??= new Hashtable(1);
            lock (_groupNameToElements)
            {
                // Get all elements bound to this key and remove this element
                var elements = (ArrayList)_groupNameToElements[groupName];
                for (var i = 0; i < elements.Count;)
                {
                    var weakReference = (WeakReference)elements[i];
                    if (weakReference.Target is not RadioButton rb)
                    {
                        // Remove dead instances
                        elements.RemoveAt(i);
                    }
                    else
                    {
                        // Uncheck all checked RadioButtons different from the current one
                        if (rb != this && rb.IsChecked == true && rootScope == KeyboardNavigation.GetVisualRoot(rb))
                            rb.UncheckRadioButton();
                        i++;
                    }
                }
            }
        }
        else // Logical parent should be the group
        {
            var parent = Parent;
            if (parent != null)
            {
                // Traverse logical children
                var children = LogicalTreeHelper.GetChildren(parent);
                var itor = children.GetEnumerator();
                while (itor.MoveNext())
                    if (itor.Current is RadioButton rb && rb != this && string.IsNullOrEmpty(rb.GroupName) &&
                        rb.IsChecked == true)
                        rb.UncheckRadioButton();
            }
        }
    }

    private void UncheckRadioButton()
    {
        SetCurrentValueInternal(IsCheckedProperty, BooleanBoxes.FalseBox);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new RadioButtonAutomationPeer(this);
    }

    protected override void OnChecked(RoutedEventArgs e)
    {
        // If RadioButton is checked we should uncheck the others in the same group
        UpdateRadioButtonGroup();
        base.OnChecked(e);
    }

    protected internal override void OnToggle()
    {
        SetCurrentValueInternal(IsCheckedProperty, BooleanBoxes.TrueBox);
    }

    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        if (!IsKeyboardFocused) Focus();

        base.OnAccessKey(e);
    }
}