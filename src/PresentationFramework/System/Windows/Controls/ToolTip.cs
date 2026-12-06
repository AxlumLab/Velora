// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls;

[DefaultEvent("Opened")]
[Localizability(LocalizationCategory.ToolTip)]
public class ToolTip : ContentControl
{
    internal static readonly DependencyProperty FromKeyboardProperty =
        DependencyProperty.Register(
            "FromKeyboard",
            typeof(bool),
            typeof(ToolTip),
            new FrameworkPropertyMetadata(
                false));

    public static readonly DependencyProperty HorizontalOffsetProperty =
        ToolTipService.HorizontalOffsetProperty.AddOwner(typeof(ToolTip),
            new FrameworkPropertyMetadata(null,
                CoerceHorizontalOffset));

    public static readonly DependencyProperty VerticalOffsetProperty =
        ToolTipService.VerticalOffsetProperty.AddOwner(typeof(ToolTip),
            new FrameworkPropertyMetadata(null,
                CoerceVerticalOffset));

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            "IsOpen",
            typeof(bool),
            typeof(ToolTip),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsOpenChanged));

    public static readonly DependencyProperty HasDropShadowProperty =
        ToolTipService.HasDropShadowProperty.AddOwner(
            typeof(ToolTip),
            new FrameworkPropertyMetadata(null,
                CoerceHasDropShadow));

    public static readonly DependencyProperty PlacementTargetProperty =
        ToolTipService.PlacementTargetProperty.AddOwner(typeof(ToolTip),
            new FrameworkPropertyMetadata(null,
                CoercePlacementTarget));

    public static readonly DependencyProperty PlacementRectangleProperty =
        ToolTipService.PlacementRectangleProperty.AddOwner(typeof(ToolTip),
            new FrameworkPropertyMetadata(null,
                CoercePlacementRectangle));

    public static readonly DependencyProperty PlacementProperty =
        ToolTipService.PlacementProperty.AddOwner(typeof(ToolTip),
            new FrameworkPropertyMetadata(null,
                CoercePlacement));

    public static readonly DependencyProperty CustomPopupPlacementCallbackProperty =
        Popup.CustomPopupPlacementCallbackProperty.AddOwner(typeof(ToolTip));

    public static readonly DependencyProperty StaysOpenProperty =
        Popup.StaysOpenProperty.AddOwner(typeof(ToolTip));

    public static readonly DependencyProperty ShowsToolTipOnKeyboardFocusProperty =
        ToolTipService.ShowsToolTipOnKeyboardFocusProperty.AddOwner(typeof(ToolTip));


    public static readonly RoutedEvent OpenedEvent =
        EventManager.RegisterRoutedEvent("Opened", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ToolTip));

    public static readonly RoutedEvent ClosedEvent =
        EventManager.RegisterRoutedEvent("Closed", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ToolTip));

    private static readonly DependencyObjectType _dType;


    private Popup _parentPopup;

    static ToolTip()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToolTip), new FrameworkPropertyMetadata(typeof(ToolTip)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ToolTip));
        BackgroundProperty.OverrideMetadata(typeof(ToolTip), new FrameworkPropertyMetadata(SystemColors.InfoBrush));
        FocusableProperty.OverrideMetadata(typeof(ToolTip), new FrameworkPropertyMetadata(false));
    }

    [Bindable(true)]
    [Category("Behavior")]
    internal bool FromKeyboard
    {
        get => (bool)GetValue(FromKeyboardProperty);
        set => SetValue(FromKeyboardProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    [Bindable(true)]
    [Category("Layout")]
    public double HorizontalOffset
    {
        get => (double)GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    [Bindable(true)]
    [Category("Layout")]
    public double VerticalOffset
    {
        get => (double)GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, value);
    }

    [Bindable(true)]
    [Browsable(false)]
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public bool HasDropShadow
    {
        get => (bool)GetValue(HasDropShadowProperty);
        set => SetValue(HasDropShadowProperty, value);
    }


    [Bindable(true)]
    [Category("Layout")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UIElement PlacementTarget
    {
        get => (UIElement)GetValue(PlacementTargetProperty);
        set => SetValue(PlacementTargetProperty, value);
    }

    [Bindable(true)]
    [Category("Layout")]
    public Rect PlacementRectangle
    {
        get => (Rect)GetValue(PlacementRectangleProperty);
        set => SetValue(PlacementRectangleProperty, value);
    }

    [Bindable(true)]
    [Category("Layout")]
    public PlacementMode Placement
    {
        get => (PlacementMode)GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    [Bindable(false)]
    [Category("Layout")]
    public CustomPopupPlacementCallback CustomPopupPlacementCallback
    {
        get => (CustomPopupPlacementCallback)GetValue(CustomPopupPlacementCallbackProperty);
        set => SetValue(CustomPopupPlacementCallbackProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public bool StaysOpen
    {
        get => (bool)GetValue(StaysOpenProperty);
        set => SetValue(StaysOpenProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public bool? ShowsToolTipOnKeyboardFocus
    {
        get => (bool?)GetValue(ShowsToolTipOnKeyboardFocusProperty);
        set => SetValue(ShowsToolTipOnKeyboardFocusProperty, BooleanBoxes.Box(value));
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static object CoerceHorizontalOffset(DependencyObject d, object value)
    {
        return PopupControlService.CoerceProperty(d, value, ToolTipService.HorizontalOffsetProperty);
    }

    private static object CoerceVerticalOffset(DependencyObject d, object value)
    {
        return PopupControlService.CoerceProperty(d, value, ToolTipService.VerticalOffsetProperty);
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var t = (ToolTip)d;

        if ((bool)e.NewValue)
        {
            if (t._parentPopup == null) t.HookupParentPopup();
        }
        else
        {
            // When ToolTip is about to close but still hooked up - we need to raise Accessibility event
            if (AutomationPeer.ListenerExists(AutomationEvents.ToolTipClosed))
            {
                var peer = UIElementAutomationPeer.CreatePeerForElement(t);
                peer?.RaiseAutomationEvent(AutomationEvents.ToolTipClosed);
            }
        }

        OnVisualStatePropertyChanged(d, e);
    }

    private static object CoerceHasDropShadow(DependencyObject d, object value)
    {
        var tt = (ToolTip)d;

        if (tt._parentPopup == null || !tt._parentPopup.AllowsTransparency || !SystemParameters.DropShadow)
            return BooleanBoxes.FalseBox;

        return PopupControlService.CoerceProperty(d, value, ToolTipService.HasDropShadowProperty);
    }

    private static object CoercePlacementTarget(DependencyObject d, object value)
    {
        return PopupControlService.CoerceProperty(d, value, ToolTipService.PlacementTargetProperty);
    }

    private static object CoercePlacementRectangle(DependencyObject d, object value)
    {
        return PopupControlService.CoerceProperty(d, value, ToolTipService.PlacementRectangleProperty);
    }

    private static object CoercePlacement(DependencyObject d, object value)
    {
        return PopupControlService.CoerceProperty(d, value, ToolTipService.PlacementProperty);
    }

    public event RoutedEventHandler Opened
    {
        add => AddHandler(OpenedEvent, value);
        remove => RemoveHandler(OpenedEvent, value);
    }

    protected virtual void OnOpened(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    public event RoutedEventHandler Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    protected virtual void OnClosed(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        if (IsOpen)
            VisualStateManager.GoToState(this, VisualStates.StateOpen, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateClosed, useTransitions);

        base.ChangeVisualState(useTransitions);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ToolTipAutomationPeer(this);
    }

    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);

        if (!Popup.IsRootedInPopup(_parentPopup, this))
            throw new InvalidOperationException(SR.Format(SR.ElementMustBeInPopup, "ToolTip"));
    }

    internal override void OnAncestorChanged()
    {
        base.OnAncestorChanged();

        if (!Popup.IsRootedInPopup(_parentPopup, this))
            throw new InvalidOperationException(SR.Format(SR.ElementMustBeInPopup, "ToolTip"));
    }


    protected override void OnContentChanged(object oldContent, object newContent)
    {
        var popupControlService = PopupControlService.Current;

        // Whenever the tooltip for a control is not an instance of a ToolTip, the framework creates a wrapper 
        // ToolTip instance. Such a ToolTip is tagged ServiceOwned and its Content property is bound to the 
        // ToolTipProperty of the Owner element. So while such a ServiceOwned ToolTip is visible if the 
        // ToolTipProperty on the Owner changes to be a real ToolTip instance then it causes a crash 
        // complaining that the ServiceOwned ToolTip is wrapping another nested ToolTip. The condition here 
        // detects this case and merely dismisses the old ToolTip and displays the new ToolTip instead thus 
        // avoiding the use of a wrapper ToolTip.

        if (this == popupControlService.CurrentToolTip &&
            (bool)GetValue(PopupControlService.ServiceOwnedProperty) &&
            newContent is ToolTip)
            popupControlService.ReplaceCurrentToolTip();
        else
            base.OnContentChanged(oldContent, newContent);
    }

    private void HookupParentPopup()
    {
        Debug.Assert(_parentPopup == null, "_parentPopup should be null");

        _parentPopup = new Popup
        {
            AllowsTransparency = true,

            // When StaysOpen is true (default), make the popup window WS_EX_Transparent
            // to allow mouse input to go through the tooltip
            HitTestable = !StaysOpen
        };

        // Coerce HasDropShadow property in case popup can't be transparent
        CoerceValue(HasDropShadowProperty);

        // Listening to the Opened and Closed events lets us guarantee that
        // the popup is actually opened when we perform those functions.
        _parentPopup.Opened += OnPopupOpened;
        _parentPopup.Closed += OnPopupClosed;
        _parentPopup.PopupCouldClose += OnPopupCouldClose;

        _parentPopup.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ToolTipPopupAnimationKey);

        // Hooks up the popup properties from this menu to the popup so that
        // setting them on this control will also set them on the popup.
        Popup.CreateRootPopupInternal(_parentPopup, this, true);
    }

    internal void ForceClose()
    {
        _parentPopup?.ForceClose();
    }

    private void OnPopupCouldClose(object sender, EventArgs e)
    {
        SetCurrentValueInternal(IsOpenProperty, BooleanBoxes.FalseBox);
    }

    private void OnPopupOpened(object source, EventArgs e)
    {
        // Raise Accessibility event
        if (AutomationPeer.ListenerExists(AutomationEvents.ToolTipOpened))
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(this);
            if (peer != null)
                // We raise the event async to allow PopupRoot to hookup
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new DispatcherOperationCallback(delegate
                {
                    peer.RaiseAutomationEvent(AutomationEvents.ToolTipOpened);
                    return null;
                }), null);
        }

        OnOpened(new RoutedEventArgs(OpenedEvent, this));
    }

    private void OnPopupClosed(object source, EventArgs e)
    {
        OnClosed(new RoutedEventArgs(ClosedEvent, this));
    }

    // return the tooltip's bounding rectangle, in screen coords.
    // used by PopupControlService while building the SafeArea
    internal Rect GetScreenRect()
    {
        if (_parentPopup != null) return _parentPopup.GetWindowRect();

        return Rect.Empty;
    }
}