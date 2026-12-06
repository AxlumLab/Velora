// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

public enum OverflowMode
{
    AsNeeded,

    Always,

    Never

    // NOTE: if you add or remove any values in this enum, be sure to update ToolBar.IsValidOverflowMode()
}

[TemplatePart(Name = "PART_ToolBarPanel", Type = typeof(ToolBarPanel))]
[TemplatePart(Name = "PART_ToolBarOverflowPanel", Type = typeof(ToolBarOverflowPanel))]
public class ToolBar : HeaderedItemsControl
{
    private const string ToolBarPanelTemplateName = "PART_ToolBarPanel";
    private const string ToolBarOverflowPanelTemplateName = "PART_ToolBarOverflowPanel";


    private static readonly DependencyPropertyKey OrientationPropertyKey =
        DependencyProperty.RegisterAttachedReadOnly(
            "Orientation",
            typeof(Orientation),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(
                Orientation.Horizontal,
                null,
                CoerceOrientation));

    public static readonly DependencyProperty OrientationProperty =
        OrientationPropertyKey.DependencyProperty;

    public static readonly DependencyProperty BandProperty =
        DependencyProperty.Register(
            "Band",
            typeof(int),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    public static readonly DependencyProperty BandIndexProperty =
        DependencyProperty.Register(
            "BandIndex",
            typeof(int),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(
                0,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    public static readonly DependencyProperty IsOverflowOpenProperty =
        DependencyProperty.Register(
            "IsOverflowOpen",
            typeof(bool),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnOverflowOpenChanged,
                CoerceIsOverflowOpen));


    internal static readonly DependencyPropertyKey HasOverflowItemsPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "HasOverflowItems",
            typeof(bool),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty HasOverflowItemsProperty =
        HasOverflowItemsPropertyKey.DependencyProperty;

    internal static readonly DependencyPropertyKey IsOverflowItemPropertyKey =
        DependencyProperty.RegisterAttachedReadOnly(
            "IsOverflowItem",
            typeof(bool),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsOverflowItemProperty =
        IsOverflowItemPropertyKey.DependencyProperty;


    public static readonly DependencyProperty OverflowModeProperty =
        DependencyProperty.RegisterAttached(
            "OverflowMode",
            typeof(OverflowMode),
            typeof(ToolBar),
            new FrameworkPropertyMetadata(
                OverflowMode.AsNeeded,
                OnOverflowModeChanged),
            IsValidOverflowMode);

    private static readonly DependencyObjectType _dType;

    private ToolBarOverflowPanel _toolBarOverflowPanel;


    private ToolBarPanel _toolBarPanel;

    static ToolBar()
    {
        // Disable tooltips on toolbar when the overflow is open
        ToolTipService.IsEnabledProperty.OverrideMetadata(typeof(ToolBar),
            new FrameworkPropertyMetadata(null, CoerceToolTipIsEnabled));

        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(typeof(ToolBar)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ToolBar));

        IsTabStopProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));
        FocusableProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(ToolBar),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(ToolBar),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));
        KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(typeof(ToolBar),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        FocusManager.IsFocusScopeProperty.OverrideMetadata(typeof(ToolBar),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

        EventManager.RegisterClassHandler(typeof(ToolBar), Mouse.MouseDownEvent,
            new MouseButtonEventHandler(OnMouseButtonDown), true);
        EventManager.RegisterClassHandler(typeof(ToolBar), ButtonBase.ClickEvent, new RoutedEventHandler(_OnClick));

        ControlsTraceLogger.AddControl(TelemetryControls.ToolBar);
    }

    public Orientation Orientation => (Orientation)GetValue(OrientationProperty);

    public int Band
    {
        get => (int)GetValue(BandProperty);
        set => SetValue(BandProperty, value);
    }

    public int BandIndex
    {
        get => (int)GetValue(BandIndexProperty);
        set => SetValue(BandIndexProperty, value);
    }

    [Bindable(true)]
    [Browsable(false)]
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOverflowOpen
    {
        get => (bool)GetValue(IsOverflowOpenProperty);
        set => SetValue(IsOverflowOpenProperty, BooleanBoxes.Box(value));
    }

    public bool HasOverflowItems => (bool)GetValue(HasOverflowItemsProperty);


    internal ToolBarPanel ToolBarPanel
    {
        get
        {
            _toolBarPanel ??= FindToolBarPanel();

            return _toolBarPanel;
        }
    }

    internal ToolBarOverflowPanel ToolBarOverflowPanel
    {
        get
        {
            _toolBarOverflowPanel ??= FindToolBarOverflowPanel();

            return _toolBarOverflowPanel;
        }
    }

    private ToolBarTray ToolBarTray => Parent as ToolBarTray;

    internal double MinLength { get; private set; }

    internal double MaxLength { get; private set; }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    public static ResourceKey ButtonStyleKey => SystemResourceKey.ToolBarButtonStyleKey;

    public static ResourceKey ToggleButtonStyleKey => SystemResourceKey.ToolBarToggleButtonStyleKey;

    public static ResourceKey SeparatorStyleKey => SystemResourceKey.ToolBarSeparatorStyleKey;

    public static ResourceKey CheckBoxStyleKey => SystemResourceKey.ToolBarCheckBoxStyleKey;

    public static ResourceKey RadioButtonStyleKey => SystemResourceKey.ToolBarRadioButtonStyleKey;

    public static ResourceKey ComboBoxStyleKey => SystemResourceKey.ToolBarComboBoxStyleKey;

    public static ResourceKey TextBoxStyleKey => SystemResourceKey.ToolBarTextBoxStyleKey;

    public static ResourceKey MenuStyleKey => SystemResourceKey.ToolBarMenuStyleKey;

    private static object CoerceOrientation(DependencyObject d, object value)
    {
        var toolBarTray = ((ToolBar)d).ToolBarTray;
        return toolBarTray != null ? toolBarTray.Orientation : value;
    }

    private static object CoerceIsOverflowOpen(DependencyObject d, object value)
    {
        if ((bool)value)
        {
            var tb = (ToolBar)d;
            if (!tb.IsLoaded)
            {
                tb.RegisterToOpenOnLoad();
                return BooleanBoxes.FalseBox;
            }
        }

        return value;
    }

    private static object CoerceToolTipIsEnabled(DependencyObject d, object value)
    {
        var tb = (ToolBar)d;
        return tb.IsOverflowOpen ? BooleanBoxes.FalseBox : value;
    }

    private void RegisterToOpenOnLoad()
    {
        Loaded += OpenOnLoad;
    }

    private void OpenOnLoad(object sender, RoutedEventArgs e)
    {
        // Open overflow after toolbar has rendered (Loaded is fired before 1st render)
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new DispatcherOperationCallback(delegate
        {
            CoerceValue(IsOverflowOpenProperty);

            return null;
        }), null);
    }

    private static void OnOverflowOpenChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        var toolBar = (ToolBar)element;

        if ((bool)e.NewValue)
        {
            // When the drop down opens, take capture
            Mouse.Capture(toolBar, CaptureMode.SubTree);
            toolBar.SetFocusOnToolBarOverflowPanel();
        }
        else
        {
            // If focus is still within the ToolBarOverflowPanel, make sure we the focus is restored to the main focus scope
            var overflow = toolBar.ToolBarOverflowPanel;
            if (overflow != null && overflow.IsKeyboardFocusWithin) Keyboard.Focus(null);

            if (Mouse.Captured == toolBar) Mouse.Capture(null);
        }

        toolBar.CoerceValue(ToolTipService.IsEnabledProperty);
    }

    private void SetFocusOnToolBarOverflowPanel()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new DispatcherOperationCallback(delegate
        {
            if (ToolBarOverflowPanel != null)
            {
                // If the overflow is opened by keyboard - focus the first item
                // otherwise - set focus on the panel itself
                if (KeyboardNavigation.IsKeyboardMostRecentInputDevice())
                    ToolBarOverflowPanel.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                else
                    ToolBarOverflowPanel.Focus();
            }

            return null;
        }), null);
    }

    internal static void SetIsOverflowItem(DependencyObject element, object value)
    {
        element.SetValue(IsOverflowItemPropertyKey, value);
    }

    public static bool GetIsOverflowItem(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsOverflowItemProperty);
    }

    private static void OnOverflowModeChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        // When OverflowMode changes on a child container of a ToolBar,
        // invalidate layout so that the child can be placed in the correct
        // location (in the main bar or the overflow menu).
        var toolBar = ItemsControlFromItemContainer(element) as ToolBar;
        toolBar?.InvalidateLayout();
    }

    private void InvalidateLayout()
    {
        // Reset the calculated min and max size
        MinLength = 0.0;
        MaxLength = 0.0;

        // Min and max sizes are calculated in ToolBar.MeasureOverride
        InvalidateMeasure();

        var toolBarPanel = ToolBarPanel;
        // Whether elements are in the overflow or not is decided
        // in ToolBarPanel.MeasureOverride.
        toolBarPanel?.InvalidateMeasure();
    }

    private static bool IsValidOverflowMode(object o)
    {
        var value = (OverflowMode)o;
        return value is OverflowMode.AsNeeded
            or OverflowMode.Always
            or OverflowMode.Never;
    }

    public static void SetOverflowMode(DependencyObject element, OverflowMode mode)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(OverflowModeProperty, mode);
    }

    [AttachedPropertyBrowsableForChildren(IncludeDescendants = true)]
    public static OverflowMode GetOverflowMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (OverflowMode)element.GetValue(OverflowModeProperty);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ToolBarAutomationPeer(this);
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        // For certain known types, automatically change their default style
        // to point to a ToolBar version.
        if (element is FrameworkElement fe)
        {
            var feType = fe.GetType();
            ResourceKey resourceKey = null;
            if (feType == typeof(Button))
                resourceKey = ButtonStyleKey;
            else if (feType == typeof(ToggleButton))
                resourceKey = ToggleButtonStyleKey;
            else if (feType == typeof(Separator))
                resourceKey = SeparatorStyleKey;
            else if (feType == typeof(CheckBox))
                resourceKey = CheckBoxStyleKey;
            else if (feType == typeof(RadioButton))
                resourceKey = RadioButtonStyleKey;
            else if (feType == typeof(ComboBox))
                resourceKey = ComboBoxStyleKey;
            else if (feType == typeof(TextBox))
                resourceKey = TextBoxStyleKey;
            else if (feType == typeof(Menu))
                resourceKey = MenuStyleKey;

            if (resourceKey != null)
            {
                var vs = fe.GetValueSource(StyleProperty, null, out var hasModifiers);

                if (vs <= BaseValueSourceInternal.ImplicitReference)
                    fe.SetResourceReference(StyleProperty, resourceKey);
                fe.DefaultStyleKey = resourceKey;
            }
        }
    }

    internal override void OnTemplateChangedInternal(FrameworkTemplate oldTemplate, FrameworkTemplate newTemplate)
    {
        // Invalidate template references
        _toolBarPanel = null;
        _toolBarOverflowPanel = null;

        base.OnTemplateChangedInternal(oldTemplate, newTemplate);
    }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        // When items change, invalidate layout so that the decision
        // regarding which items are in the overflow menu can be re-done.
        InvalidateLayout();

        base.OnItemsChanged(e);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        // Perform a normal layout
        var desiredSize = base.MeasureOverride(constraint);

        //
        // MinLength and MaxLength are used by ToolBarTray to determine
        // its layout. ToolBarPanel will calculate its version of these values.
        // ToolBar needs to add on the space used up by elements around the ToolBarPanel.
        //
        // Note: This calculation is not 100% accurate. If a scale transform is applied
        // within the template of the ToolBar (between the ToolBar and the ToolBarPanel),
        // then the coordinate spaces will not match and the values will be wrong.
        //
        // Note: If a ToolBarPanel is not contained within the ToolBar's template,
        // then these values will always be zero, and ToolBarTray will not layout correctly.
        //
        var toolBarPanel = ToolBarPanel;
        if (toolBarPanel != null)
        {
            // Calculate the extra length from the extra space allocated between the ToolBar and the ToolBarPanel.
            double extraLength;
            var margin = toolBarPanel.Margin;
            if (toolBarPanel.Orientation == Orientation.Horizontal)
                extraLength = Math.Max(0.0,
                    desiredSize.Width - toolBarPanel.DesiredSize.Width + margin.Left + margin.Right);
            else
                extraLength = Math.Max(0.0,
                    desiredSize.Height - toolBarPanel.DesiredSize.Height + margin.Top + margin.Bottom);

            // Add the calculated extra length to the lengths provided by ToolBarPanel
            MinLength = toolBarPanel.MinLength + extraLength;
            MaxLength = toolBarPanel.MaxLength + extraLength;
        }

        return desiredSize;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        // ToolBar has a capture when its overflow panel is open
        // close the overflow panel is case capture is set to null
        if (Mouse.Captured == null) Close();
    }

    private ToolBarPanel FindToolBarPanel()
    {
        var child = GetTemplateChild(ToolBarPanelTemplateName);
        var toolBarPanel = child as ToolBarPanel;
        if (child != null && toolBarPanel == null)
            throw new NotSupportedException(SR.Format(SR.ToolBar_InvalidStyle_ToolBarPanel, child.GetType()));
        return toolBarPanel;
    }

    private ToolBarOverflowPanel FindToolBarOverflowPanel()
    {
        var child = GetTemplateChild(ToolBarOverflowPanelTemplateName);
        var toolBarOverflowPanel = child as ToolBarOverflowPanel;
        if (child != null && toolBarOverflowPanel == null)
            throw new NotSupportedException(SR.Format(SR.ToolBar_InvalidStyle_ToolBarOverflowPanel, child.GetType()));
        return toolBarOverflowPanel;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        UIElement newFocusElement = null;
        if (e.Source is UIElement currentFocusElement && ItemsControlFromItemContainer(currentFocusElement) == this)
            // itemsHost should be either ToolBarPanel or ToolBarOverflowPanel
            if (VisualTreeHelper.GetParent(currentFocusElement) is Panel itemsHost)
            {
                switch (e.Key)
                {
                    // itemsHost.Children.Count is greater than zero because itemsHost is visual parent of currentFocusElement
                    case Key.Home:
                        newFocusElement = VisualTreeHelper.GetChild(itemsHost, 0) as UIElement;
                        break;
                    case Key.End:
                        newFocusElement =
                            VisualTreeHelper.GetChild(itemsHost, VisualTreeHelper.GetChildrenCount(itemsHost) - 1) as
                                UIElement;
                        break;
                    case Key.Escape:
                    {
                        // If focus is within ToolBarOverflowPanel - move focus the the toggle button
                        var overflow = ToolBarOverflowPanel;
                        if (overflow != null && overflow.IsKeyboardFocusWithin)
                            MoveFocus(new TraversalRequest(FocusNavigationDirection.Last));
                        else
                            Keyboard.Focus(null);

                        // Close the overflow the Esc is pressed
                        Close();
                    }
                        break;
                }

                if (newFocusElement != null)
                    if (newFocusElement.Focus())
                        e.Handled = true;
            }

        if (!e.Handled)
            base.OnKeyDown(e);
    }

    private static void OnMouseButtonDown(object sender, MouseButtonEventArgs e)
    {
        var toolBar = (ToolBar)sender;
        // Close the overflow for all unhandled mousedown in ToolBar
        if (!e.Handled)
        {
            toolBar.Close();
            e.Handled = true;
        }
    }

    // ButtonBase.Click class handler
    // When we get a click event from toolbar item - close the overflow panel
    private static void _OnClick(object e, RoutedEventArgs args)
    {
        var toolBar = (ToolBar)e;
        if (toolBar.IsOverflowOpen && args.OriginalSource is ButtonBase bb && bb.Parent == toolBar)
            toolBar.Close();
    }

    internal override void OnAncestorChanged()
    {
        // Orientation depends on the logical parent -- so invalidate it when that changes
        CoerceValue(OrientationProperty);
    }

    private void Close()
    {
        SetCurrentValueInternal(IsOverflowOpenProperty, BooleanBoxes.FalseBox);
    }
}