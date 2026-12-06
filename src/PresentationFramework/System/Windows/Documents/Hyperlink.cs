// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
// Implementation of Underline element.
//

using System.ComponentModel;
using System.Threading;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using MS.Internal.AppModel;
using MS.Internal.Commands;
using MS.Internal.PresentationFramework;

namespace System.Windows.Documents;

[TextElementEditingBehaviorAttribute(IsMergeable = false, IsTypographicOnly = false)]
public class Hyperlink : Span, ICommandSource, IUriContext
{
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            "Command",
            typeof(ICommand),
            typeof(Hyperlink),
            new FrameworkPropertyMetadata(null,
                OnCommandChanged));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            "CommandParameter",
            typeof(object),
            typeof(Hyperlink),
            new FrameworkPropertyMetadata(
                null,
                OnCommandParameterChanged));

    public static readonly DependencyProperty CommandTargetProperty =
        DependencyProperty.Register(
            "CommandTarget",
            typeof(IInputElement),
            typeof(Hyperlink),
            new FrameworkPropertyMetadata((IInputElement)null));


    [CommonDependencyProperty] public static readonly DependencyProperty NavigateUriProperty =
        DependencyProperty.Register(
            "NavigateUri",
            typeof(Uri),
            typeof(Hyperlink),
            new FrameworkPropertyMetadata(
                null,
                OnNavigateUriChanged,
                CoerceNavigateUri));

    public static readonly DependencyProperty TargetNameProperty
        = DependencyProperty.Register("TargetName", typeof(string), typeof(Hyperlink),
            new FrameworkPropertyMetadata(string.Empty));


    // **  The right solution is to have NavigationService define the event DP.
    // Once the event is defined on
    // NavigationService and RequestNavigateEventArgs is modified to set its ID to the new event,
    // the event ID below must be modified to reflect the change.

    public static readonly RoutedEvent RequestNavigateEvent = EventManager.RegisterRoutedEvent(
        "RequestNavigate",
        RoutingStrategy.Bubble,
        typeof(RequestNavigateEventHandler),
        typeof(Hyperlink));

    public static readonly RoutedEvent ClickEvent = ButtonBase.ClickEvent.AddOwner(typeof(Hyperlink));

    internal static readonly RoutedEvent RequestSetStatusBarEvent = EventManager.RegisterRoutedEvent(
        "RequestSetStatusBar",
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(Hyperlink));


    [ThreadStatic] private static Uri s_cachedNavigateUri;

    [ThreadStatic] private static int? s_criticalNavigateUriProtectee;

    private static bool? s_shouldPreventUriSpoofing;


    private static readonly DependencyProperty IsHyperlinkPressedProperty =
        DependencyProperty.Register(
            "IsHyperlinkPressed",
            typeof(bool),
            typeof(Hyperlink),
            new FrameworkPropertyMetadata(false));

    private static readonly DependencyObjectType _dType;


    private bool _canExecute = true;


    //
    // Static Ctor to create default style sheet
    //
    static Hyperlink()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Hyperlink), new FrameworkPropertyMetadata(typeof(Hyperlink)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Hyperlink));
        FocusableProperty.OverrideMetadata(typeof(Hyperlink), new FrameworkPropertyMetadata(true));
        EventManager.RegisterClassHandler(typeof(Hyperlink), Mouse.QueryCursorEvent,
            new QueryCursorEventHandler(OnQueryCursor));
    }

    public Hyperlink()
    {
    }

    public Hyperlink(Inline childInline) : base(childInline)
    {
    }

    public Hyperlink(Inline childInline, TextPointer insertionPosition) : base(childInline, insertionPosition)
    {
    }

    public Hyperlink(TextPointer start, TextPointer end) : base(start, end)
    {
        // After inserting this Hyperlink, we need to extract any child Hyperlinks.

        var navigator = ContentStart.CreatePointer();
        var stop = ContentEnd;

        while (navigator.CompareTo(stop) < 0)
            if (navigator.GetAdjacentElement(LogicalDirection.Forward) is Hyperlink hyperlink)
                hyperlink.Reposition(null, null);
            else
                navigator.MoveToNextContextPosition(LogicalDirection.Forward);
    }

    private bool CanExecute
    {
        get => _canExecute;
        set
        {
            if (_canExecute != value)
            {
                _canExecute = value;
                CoerceValue(IsEnabledProperty);
            }
        }
    }

    // Returns true when this Hyperlink is hosted by an enabled
    // TextEditor (eg, within a RichTextBox).
    private bool IsEditable =>
        TextContainer.TextSelection != null &&
        !TextContainer.TextSelection.TextEditor.IsReadOnly;

    protected override bool IsEnabledCore => base.IsEnabledCore && CanExecute;

    [Bindable(true)]
    [CustomCategory("Navigation")]
    [Localizability(LocalizationCategory.Hyperlink)]
    public Uri NavigateUri
    {
        get => (Uri)GetValue(NavigateUriProperty);
        set => SetValue(NavigateUriProperty, value);
    }

    [Bindable(true)]
    [CustomCategory("Navigation")]
    [Localizability(
        LocalizationCategory.None,
        Modifiability = Modifiability.Unmodifiable)]
    public string TargetName
    {
        get => (string)GetValue(TargetNameProperty);
        set => SetValue(TargetNameProperty, value);
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 19;

    protected virtual Uri BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal string Text => TextRangeBase.GetTextInternal(ContentStart, ContentEnd);


    private static bool ShouldPreventUriSpoofing
    {
        get
        {
            if (!s_shouldPreventUriSpoofing.HasValue) s_shouldPreventUriSpoofing = false;
            return (bool)s_shouldPreventUriSpoofing;
        }
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    [Bindable(true)]
    [Category("Action")]
    [Localizability(LocalizationCategory.NeverLocalize)]
    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    [Bindable(true)]
    [Category("Action")]
    [Localizability(LocalizationCategory.NeverLocalize)]
    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    [Bindable(true)]
    [Category("Action")]
    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }


    Uri IUriContext.BaseUri
    {
        get => BaseUri;
        set => BaseUri = value;
    }


    public void DoClick()
    {
        DoNonUserInitiatedNavigation(this);
    }

    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var h = (Hyperlink)d;
        h.OnCommandChanged((ICommand)e.OldValue, (ICommand)e.NewValue);
    }

    private void OnCommandChanged(ICommand oldCommand, ICommand newCommand)
    {
        if (oldCommand != null) UnhookCommand(oldCommand);
        if (newCommand != null) HookCommand(newCommand);
    }

    private void UnhookCommand(ICommand command)
    {
        CanExecuteChangedEventManager.RemoveHandler(command, OnCanExecuteChanged);
        UpdateCanExecute();
    }

    private void HookCommand(ICommand command)
    {
        CanExecuteChangedEventManager.AddHandler(command, OnCanExecuteChanged);
        UpdateCanExecute();
    }

    private void OnCanExecuteChanged(object sender, EventArgs e)
    {
        UpdateCanExecute();
    }

    private void UpdateCanExecute()
    {
        if (Command != null)
            CanExecute = CommandHelpers.CanExecuteCommandSource(this);
        else
            CanExecute = true;
    }

    private static void OnCommandParameterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var h = (Hyperlink)d;
        h.UpdateCanExecute();
    }

    internal static object CoerceNavigateUri(DependencyObject d, object value)
    {
        //
        // If the element for which NavigateUri is being changed is the protected element,
        // we don't let the update go through. This cancels NavigateUri modifications in
        // the critical period when the URI is shown on the status bar.
        // An example attack:
        //      void hl_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        //      {
        //          hl.NavigateUri = null;
        //          hl.DoClick();
        //          hl.NavigateUri = new Uri("http://www.evil.com");
        //      }
        // (Or, instead of setting NavigateUri=null, add a handler for Hyperlink.RequestNavigateEvent and
        //  set e.Handled=true.)
        //
        if (s_criticalNavigateUriProtectee == d.GetHashCode() && ShouldPreventUriSpoofing)
            value = DependencyProperty.UnsetValue;

        return value;
    }

    public event RequestNavigateEventHandler RequestNavigate
    {
        add => AddHandler(RequestNavigateEvent, value);
        remove => RemoveHandler(RequestNavigateEvent, value);
    }

    [Category("Behavior")]
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }


    protected internal override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        if (IsEnabled && (!IsEditable || (Keyboard.Modifiers & ModifierKeys.Control) != 0))
            OnMouseLeftButtonDown(this, e);
    }

    protected internal override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);

        OnMouseLeftButtonUp(this, e);
    }

    private static void CacheNavigateUri(DependencyObject d, Uri targetUri)
    {
        //
        // This prevents against multi-threaded spoofing attacks.
        //
        d.VerifyAccess();

        s_cachedNavigateUri = targetUri;
    }

    private static void NavigateToUri(IInputElement sourceElement, Uri targetUri, string targetWindow)
    {
        Debug.Assert(targetUri != null);

        //
        // This prevents against multi-threaded spoofing attacks.
        //
        var dObj = (DependencyObject)sourceElement;
        dObj.VerifyAccess();

        //
        // Spoofing countermeasure makes sure the URI hasn't changed since display in the status bar.
        //
        var cachedUri = s_cachedNavigateUri;
        // ShouldPreventUriSpoofing is checked last in order to avoid incurring a first-chance SecurityException
        // in common scenarios.
        if (cachedUri == null || cachedUri.Equals(targetUri) || !ShouldPreventUriSpoofing)
        {
            // Need to mark as visited

            // We treat FixedPage seperately to maintain backward compatibility
            // with the original separate FixedPage implementation of this, which
            // calls the GetLinkUri method.
            if (sourceElement is not Hyperlink) targetUri = FixedPage.GetLinkUri(sourceElement, targetUri);

            RequestNavigateEventArgs navigateArgs = new(targetUri, targetWindow)
            {
                Source = sourceElement
            };
            sourceElement.RaiseEvent(navigateArgs);

            if (navigateArgs.Handled)
                //
                // The browser's status bar should be cleared. Otherwise it will still show the
                // hyperlink address after navigation has completed.
                // !! We have to do this after the current callstack is unwound in order to keep
                // the anti-spoofing state valid. A particular attach is to do a bogus call to
                // DoClick() in a mouse click preview event and then change the NavigateUri.
                //
                dObj.Dispatcher.BeginInvoke(DispatcherPriority.Send,
                    new SendOrPostCallback(ClearStatusBarAndCachedUri), sourceElement);
        }
    }

    private static void UpdateStatusBar(object sender)
    {
        var element = (IInputElement)sender;
        var dObject = (DependencyObject)sender;

        var targetUri = (Uri)dObject.GetValue(GetNavigateUriProperty(element));

        //
        // Keep the identification code for the element that's to be protected against spoofing
        // attacks because its URI is shown on the status bar.
        //
        s_criticalNavigateUriProtectee = dObject.GetHashCode();

        //
        // Cache URI for spoofing countermeasures.
        //
        CacheNavigateUri(dObject, targetUri);

        RequestSetStatusBarEventArgs args = new(targetUri);
        element.RaiseEvent(args);
    }

    // The implementation of Hyperlink.NavigateUri and FixedPage.NavigateUri are unified,
    // but the DPs themselves are not. FixedPage.NavigateUri is attached; Hyperlink.Navigate
    // is a regular DP. Use this method to get the property DP based on the element.
    private static DependencyProperty GetNavigateUriProperty(object element)
    {
        return element is not Hyperlink hl ? FixedPage.NavigateUriProperty : NavigateUriProperty;
    }

    private static void ClearStatusBarAndCachedUri(object sender)
    {
        var element = (IInputElement)sender;

        //
        // Clear the status bar first, from this point on we're not protecting against spoofing
        // anymore.
        //
        element.RaiseEvent(RequestSetStatusBarEventArgs.Clear);

        //
        // Invalidate cache URI for spoofing countermeasures.
        //
        CacheNavigateUri((DependencyObject)sender, null);

        //
        // Clear the identification code for the element that was protected against spoofing.
        //
        s_criticalNavigateUriProtectee = null;
    }


    protected virtual void OnClick()
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            var peer = ContentElementAutomationPeer.CreatePeerForElement(this);
            peer?.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
        }

        DoNavigation(this);
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));

        CommandHelpers.ExecuteCommandSource(this);
    }

    protected internal override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled && e.Key == Key.Enter)
            OnKeyDown(this, e);
        else
            base.OnKeyDown(e);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new HyperlinkAutomationPeer(this);
    }


    // QueryCursorEvent callback.
    // If this Hyperlink is editable, use the editor cursor unless
    // the control key is down.
    private static void OnQueryCursor(object sender, QueryCursorEventArgs e)
    {
        var link = (Hyperlink)sender;

        if (link.IsEnabled && link.IsEditable)
            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
            {
                e.Cursor = link.TextContainer.TextSelection.TextEditor._cursor;
                e.Handled = true;
            }
    }

    internal static void OnNavigateUriChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        //
        // We only set up spoofing prevention for known objects that are IInputElements.
        // However, for backward compatibility we shouldn't make this callback fail since
        // other places such as FixedTextBuilder use NavigateUri e.g. for serialization.
        //
        if (d is IInputElement element)
        {
            var navigateUri = (Uri)e.NewValue;

            //
            // We use a different code path for Path, Canvas, Glyphs and FixedPage to maintain backward compatibility
            // with the original separate Hyperlink implementation of this (which didn't execute CanNavigateToUri).
            //
            if (navigateUri != null)
            {
                var fe = d as FrameworkElement;

                if (fe is not null and (Path or Canvas or Glyphs or FixedPage))
                {
                    SetUpNavigationEventHandlers(element);
                    fe.Cursor = Cursors.Hand;
                }
                else
                {
                    var fce = d as FrameworkContentElement;

                    if (fce is not null and Hyperlink) SetUpNavigationEventHandlers(element);
                }
            }
        }
    }

    private static void SetUpNavigationEventHandlers(IInputElement element)
    {
        //
        // We only support FixedPage.NavigateUri to be attached to those four elements (aka pseudo-hyperlinks):
        // Path, Canvas, Glyph, FixedPage.
        //
        // We can get away with the UIElement events event for the Hyperlink which is a ContentElement
        // because of the aliasing present on those.
        //

        //
        // Hyperlink already has instance handlers for the following events. To avoid handling the event twice,
        // we only hook up the static handlers for pseudo-hyperlinks.
        //
        if (element is not Hyperlink)
        {
            SetUpEventHandler(element, UIElement.KeyDownEvent, new KeyEventHandler(OnKeyDown)); //initiates navigation
            SetUpEventHandler(element, UIElement.MouseLeftButtonDownEvent,
                new MouseButtonEventHandler(OnMouseLeftButtonDown)); //capture hyperlink pressed state
            SetUpEventHandler(element, UIElement.MouseLeftButtonUpEvent,
                new MouseButtonEventHandler(OnMouseLeftButtonUp)); //can initiate navigation
        }

        SetUpEventHandler(element, UIElement.MouseEnterEvent, new MouseEventHandler(OnMouseEnter)); //set status bar
        SetUpEventHandler(element, UIElement.MouseLeaveEvent, new MouseEventHandler(OnMouseLeave)); //clear status bar
    }

    private static void SetUpEventHandler(IInputElement element, RoutedEvent routedEvent, Delegate handler)
    {
        //
        // Setting NavigateUri causes navigation event handlers to be set up.
        // Doing this repeatedly would keep adding handlers; therefore remove any handler first.
        //
        element.RemoveHandler(routedEvent, handler);
        element.AddHandler(routedEvent, handler);
    }

    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (!e.Handled && e.Key == Key.Enter)
        {
            //
            // Keyboard navigation doesn't reveal the URL on the status bar, so there's no spoofing
            // attack possible. We clear the cache here and allow navigation to go through.
            //
            CacheNavigateUri((DependencyObject)sender, null);

            if (e.UserInitiated)
                DoUserInitiatedNavigation(sender);
            else
                DoNonUserInitiatedNavigation(sender);

            e.Handled = true;
        }
    }

    private static void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var element = (IInputElement)sender;
        var dp = (DependencyObject)sender;

        // Hyperlink should take focus when left mouse button is clicked on it
        // This is consistent with all ButtonBase controls and current Win32 behavior
        element.Focus();

        // It is possible that the mouse state could have changed during all of
        // the call-outs that have happened so far.
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            // Capture the mouse, and make sure we got it.
            Mouse.Capture(element);
            if (element.IsMouseCaptured)
            {
                // Though we have already checked this state, our call to CaptureMouse
                // could also end up changing the state, so we check it again.

                //
                // ISSUE - Leave this here because of 1111993.
                //
                if (e.ButtonState == MouseButtonState.Pressed)
                    dp.SetValue(IsHyperlinkPressedProperty, true);
                else
                    // Release capture since we decided not to press the button.
                    element.ReleaseMouseCapture();
            }
        }

        e.Handled = true;
    }

    private static void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var element = (IInputElement)sender;
        var dp = (DependencyObject)sender;

        if (element.IsMouseCaptured) element.ReleaseMouseCapture();

        //
        // ISSUE - Leave this here because of 1111993.
        //
        if ((bool)dp.GetValue(IsHyperlinkPressedProperty))
        {
            dp.SetValue(IsHyperlinkPressedProperty, false);

            // Make sure we're mousing up over the hyperlink
            if (element.IsMouseOver)
            {
                if (e.UserInitiated)
                    DoUserInitiatedNavigation(sender);
                else
                    DoNonUserInitiatedNavigation(sender);
            }
        }

        e.Handled = true;
    }

    private static void OnMouseEnter(object sender, MouseEventArgs e)
    {
        UpdateStatusBar(sender);
    }

    private static void OnMouseLeave(object sender, MouseEventArgs e)
    {
        var ee = (IInputElement)sender;

        //
        // Prevent against replay attacks. We expect the mouse not to be over the
        // element, otherwise someone tries to circumvent the spoofing countermeasures
        // while we're in the critical period between OnMouseEnter and OnMouseLeave.
        //
        if (!ee.IsMouseOver) ClearStatusBarAndCachedUri(sender);
    }

    private static void DoUserInitiatedNavigation(object sender)
    {
        DispatchNavigation(sender);
    }

    private static void DoNonUserInitiatedNavigation(object sender)
    {
        CacheNavigateUri((DependencyObject)sender, null);
        DispatchNavigation(sender);
    }

    private static void DispatchNavigation(object sender)
    {
        if (sender is Hyperlink hl)
            //
            // Call the virtual OnClick on Hyperlink to keep old behavior.
            //
            hl.OnClick();
        else
            DoNavigation(sender);
    }

    private static void DoNavigation(object sender)
    {
        var element = (IInputElement)sender;
        var dObject = (DependencyObject)sender;

        var inputUri = (Uri)dObject.GetValue(GetNavigateUriProperty(element));
        var targetWindow = (string)dObject.GetValue(TargetNameProperty);
        RaiseNavigate(element, inputUri, targetWindow);
    }

    internal static void RaiseNavigate(IInputElement element, Uri targetUri, string targetWindow)
    {
        //
        // Do secure (spoofing countermeasures) navigation.
        //
        if (targetUri != null) NavigateToUri(element, targetUri, targetWindow);
    }
}