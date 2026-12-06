// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//              The NavigationWindow extends the base window class to provide Navigation functionality.
//
//              Using the navigation window it's possible to set the Uri of a Navigation Window, and the
//              Content region of the window displays the markup at that Uri.
//
//              It's also possible to change the outermost "chrome" of markup that hosts the content region
//              of the window.
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal.AppModel;
using MS.Internal.KnownBoxes;
using MS.Internal.Utility;

namespace System.Windows.Navigation;

[ContentProperty]
[TemplatePart(Name = "PART_NavWinCP", Type = typeof(ContentPresenter))]
public class NavigationWindow : Window, INavigator, INavigatorImpl, IDownloader, IJournalNavigationScopeHost,
    IUriContext
{
    public static readonly DependencyProperty SandboxExternalContentProperty =
        Frame.SandboxExternalContentProperty.AddOwner(typeof(NavigationWindow));


    public static readonly DependencyProperty ShowsNavigationUIProperty =
        DependencyProperty.Register(
            "ShowsNavigationUI",
            typeof(bool),
            typeof(NavigationWindow),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

    public static readonly DependencyProperty BackStackProperty =
        JournalNavigationScope.BackStackProperty.AddOwner(typeof(NavigationWindow));

    public static readonly DependencyProperty ForwardStackProperty =
        JournalNavigationScope.ForwardStackProperty.AddOwner(typeof(NavigationWindow));

    public static readonly DependencyProperty CanGoBackProperty =
        JournalNavigationScope.CanGoBackProperty.AddOwner(typeof(NavigationWindow));

    public static readonly DependencyProperty CanGoForwardProperty =
        JournalNavigationScope.CanGoForwardProperty.AddOwner(typeof(NavigationWindow));

    public static readonly DependencyProperty SourceProperty =
        Frame.SourceProperty.AddOwner(
            typeof(NavigationWindow),
            new FrameworkPropertyMetadata(
                null,
                OnSourcePropertyChanged));

    private static readonly DependencyObjectType _dType;
    private JournalNavigationScope _JNS;

    // Framelet stuff

    private bool _fFramelet;


    private NavigationService _navigationService;
    private bool _sourceUpdatedFromNavService;


    static NavigationWindow()
    {
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(NavigationWindow));

        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(NavigationWindow),
            new FrameworkPropertyMetadata(typeof(NavigationWindow)));

        ContentProperty.OverrideMetadata(
            typeof(NavigationWindow),
            new FrameworkPropertyMetadata(
                null,
                CoerceContent));

        SandboxExternalContentProperty.OverrideMetadata(
            typeof(NavigationWindow),
            new FrameworkPropertyMetadata(OnSandboxExternalContentPropertyChanged,
                CoerceSandBoxExternalContentValue));


        CommandManager.RegisterClassCommandBinding(
            typeof(NavigationWindow),
            new CommandBinding(
                NavigationCommands.BrowseBack,
                OnGoBack,
                OnQueryGoBack));

        CommandManager.RegisterClassCommandBinding(
            typeof(NavigationWindow),
            new CommandBinding(
                NavigationCommands.BrowseForward,
                OnGoForward,
                OnQueryGoForward));

        CommandManager.RegisterClassCommandBinding(
            typeof(NavigationWindow),
            new CommandBinding(NavigationCommands.NavigateJournal, OnNavigateJournal));

        CommandManager.RegisterClassCommandBinding(
            typeof(NavigationWindow),
            new CommandBinding(
                NavigationCommands.Refresh,
                OnRefresh,
                OnQueryRefresh));

        CommandManager.RegisterClassCommandBinding(
            typeof(NavigationWindow),
            new CommandBinding(
                NavigationCommands.BrowseStop,
                OnBrowseStop,
                OnQueryBrowseStop));
    }

    public NavigationWindow()
    {
        Initialize();
    }

    internal NavigationWindow(bool inRbw) : base(inRbw)
    {
        Initialize();
    }


    public bool SandboxExternalContent
    {
        get => (bool)GetValue(SandboxExternalContentProperty);
        set
        {
            var fSandBox = value;
            SetValue(SandboxExternalContentProperty, fSandBox);
        }
    }


    public NavigationService NavigationService
    {
#if DEBUG
        [DebuggerStepThrough]
#endif
        get
        {
            VerifyContextAndObjectState();
            return _navigationService;
        }
    }

    public bool ShowsNavigationUI
    {
        get
        {
            VerifyContextAndObjectState();
            return (bool)GetValue(ShowsNavigationUIProperty);
        }

        set
        {
            VerifyContextAndObjectState();
            SetValue(ShowsNavigationUIProperty, value);
        }
    }


#if DEBUG
    // to prevent creating the Journal instance prematurely while debugging
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
#endif
    internal Journal Journal
    {
        get { return _JNS.Journal; }
    }

    internal JournalNavigationScope JournalNavigationScope
    {
#if DEBUG
        [DebuggerStepThrough]
#endif
        get { return _JNS; }
    }


    private bool InAppShutdown => Application.IsShuttingDown;

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 42;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    NavigationService IDownloader.Downloader => _navigationService;


    void IJournalNavigationScopeHost.VerifyContextAndObjectState()
    {
        VerifyContextAndObjectState();
    }

    void IJournalNavigationScopeHost.OnJournalAvailable()
    {
    }

    bool IJournalNavigationScopeHost.GoBackOverride()
    {
        return false; // not overriding here; RBW does
    }

    bool IJournalNavigationScopeHost.GoForwardOverride()
    {
        return false;
    }

    NavigationService IJournalNavigationScopeHost.NavigationService => _navigationService;

    public bool Navigate(Uri source)
    {
        VerifyContextAndObjectState();
        return NavigationService.Navigate(source);
    }

    public bool Navigate(Uri source, object extraData)
    {
        VerifyContextAndObjectState();

        // Close/update PS844614 to investigate why we need to delay create WNC instead of
        // creating and calling Navigate immediately here
        return NavigationService.Navigate(source, extraData);
    }

    public bool Navigate(object content)
    {
        VerifyContextAndObjectState();

        // Close/update PS844614 to investigate why we need to delay create WNC instead of
        // creating and calling Navigate immediately here
        return NavigationService.Navigate(content);
    }

    public bool Navigate(object content, object extraData)
    {
        VerifyContextAndObjectState();

        // Close/update PS844614 to investigate why we need to delay create WNC instead of
        // creating and calling Navigate immediately here
        return NavigationService.Navigate(content, extraData);
    }

    JournalNavigationScope INavigator.GetJournal(bool create)
    {
        Debug.Assert(_JNS != null);
        return _JNS;
    }

    public void GoForward()
    {
        _JNS.GoForward();
    }

    public void GoBack()
    {
        _JNS.GoBack();
    }

    public void StopLoading()
    {
        VerifyContextAndObjectState();

        if (InAppShutdown)
            return;

        NavigationService.StopLoading();
    }

    public void Refresh()
    {
        VerifyContextAndObjectState();

        if (InAppShutdown) return;

        NavigationService.Refresh();
    }

    public void AddBackEntry(CustomContentState state)
    {
        VerifyContextAndObjectState();
        NavigationService.AddBackEntry(state);
    }

    public JournalEntry RemoveBackEntry()
    {
        return _JNS.RemoveBackEntry();
    }

    public IEnumerable BackStack => _JNS.BackStack;

    public IEnumerable ForwardStack => _JNS.ForwardStack;

    [DefaultValue(null)]
    public Uri Source
    {
        get => (Uri)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public Uri CurrentSource
    {
        get
        {
            VerifyContextAndObjectState();
            return _navigationService?.CurrentSource;
        }
    }

    public bool CanGoForward => _JNS.CanGoForward;

    public bool CanGoBack => _JNS.CanGoBack;


    public event NavigatingCancelEventHandler Navigating
    {
        add
        {
            VerifyContextAndObjectState();
            NavigationService.Navigating += value;
        }
        remove
        {
            VerifyContextAndObjectState();
            NavigationService.Navigating -= value;
        }
    }

    public event NavigationProgressEventHandler NavigationProgress
    {
        add
        {
            VerifyContextAndObjectState();
            NavigationService.NavigationProgress += value;
        }
        remove
        {
            VerifyContextAndObjectState();
            NavigationService.NavigationProgress -= value;
        }
    }

    public event NavigationFailedEventHandler NavigationFailed
    {
        add
        {
            VerifyContextAndObjectState();
            NavigationService.NavigationFailed += value;
        }
        remove
        {
            VerifyContextAndObjectState();
            NavigationService.NavigationFailed -= value;
        }
    }

    public event NavigatedEventHandler Navigated
    {
        add
        {
            VerifyContextAndObjectState();
            NavigationService.Navigated += value;
        }
        remove
        {
            VerifyContextAndObjectState();
            NavigationService.Navigated -= value;
        }
    }

    public event LoadCompletedEventHandler LoadCompleted
    {
        add
        {
            VerifyContextAndObjectState();
            NavigationService.LoadCompleted += value;
        }
        remove
        {
            VerifyContextAndObjectState();
            NavigationService.LoadCompleted -= value;
        }
    }

    public event NavigationStoppedEventHandler NavigationStopped
    {
        add
        {
            VerifyContextAndObjectState();
            NavigationService.NavigationStopped += value;
        }
        remove
        {
            VerifyContextAndObjectState();
            NavigationService.NavigationStopped -= value;
        }
    }

    public event FragmentNavigationEventHandler FragmentNavigation
    {
        add
        {
            VerifyContextAndObjectState();
            NavigationService.FragmentNavigation += value;
        }
        remove
        {
            VerifyContextAndObjectState();
            NavigationService.FragmentNavigation -= value;
        }
    }

    // This method is called from NavService whenever the NavService's Source value is updated.
    // The INavigator uses this to update its SourceProperty.
    // <param name="journalOrCancel">It indicates whether the NavService's Source value is as a result of
    // calling Navigate API directly or from GoBack/GoForward, journal navigation, a cancellation</param>
    void INavigatorImpl.OnSourceUpdatedFromNavService(bool journalOrCancel)
    {
        try
        {
            _sourceUpdatedFromNavService = true;
            SetCurrentValueInternal(SourceProperty, _navigationService.Source);
        }
        finally
        {
            _sourceUpdatedFromNavService = false;
        }
    }


    // Note: OnSourceUpdatedFromNavService is next to the other Source-related members of NW.

    Visual INavigatorImpl.FindRootViewer()
    {
        return NavigationHelper.FindRootViewer(this, "PART_NavWinCP");
    }


    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }


    private static void OnSandboxExternalContentPropertyChanged(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        var window = (NavigationWindow)d;

        var fSandBox = (bool)e.NewValue;
        if (fSandBox && !(bool)e.OldValue) window.NavigationService.Refresh();
    }


    private static object CoerceSandBoxExternalContentValue(DependencyObject d, object value)
    {
        var fSandBox = (bool)value;
        return fSandBox;
    }

    private void Initialize()
    {
        Debug.Assert(_navigationService == null && _JNS == null);

        _navigationService = new NavigationService(this);
        _navigationService.BPReady += OnBPReady;

        _JNS = new JournalNavigationScope(this);

        _fFramelet = false;
    }

    public override void OnApplyTemplate()
    {
        VerifyContextAndObjectState();

        base.OnApplyTemplate();

        // base actually changed something.  sniff
        // around to see if there are any framelet
        // objects we need to hook up.

        // Get the root element of the style
        var root = GetVisualChild(0) as FrameworkElement;

        _navigationService?.VisualTreeAvailable(root);

        // did we just apply the framelet style?
        if (root != null && root.Name == "NavigationBarRoot")
        {
            if (!_fFramelet)
            {
                // transitioning to Framelet style

                // Use Window property for this once available
                // turn off drawing of title in window header
                // This is tracked in task # 12401.

#if WCP_SYSTEM_THEMES_ENABLED
                NativeMethods.WTA_OPTIONS wo = new NativeMethods.WTA_OPTIONS();
                wo.dwFlags =
 (NativeMethods.WTNCA_NODRAWCAPTION | NativeMethods.WTNCA_NODRAWICON | NativeMethods.WTNCA_NOSYSMENU);
                wo.dwMask = NativeMethods.WTNCA_VALIDBITS;

                // call to turn off theme parts
                UnsafeNativeMethods.SetWindowThemeAttribute( new HandleRef(this,Handle), NativeMethods.WINDOWTHEMEATTRIBUTETYPE.WTA_NONCLIENT, wo );
#endif // WCP_SYSTEM_THEMES_ENABLED
                _fFramelet = true;
            }
        }
        else
        {
            if (_fFramelet)
            {
                // Use Window property for this once available
                // turn on drawing of title in window header

#if WCP_SYSTEM_THEMES_ENABLED
                NativeMethods.WTA_OPTIONS wo = new NativeMethods.WTA_OPTIONS();
                wo.dwFlags = 0;
                wo.dwMask = NativeMethods.WTNCA_VALIDBITS;

                // call to turn off theme parts
                UnsafeNativeMethods.SetWindowThemeAttribute( new HandleRef(this,Handle), NativeMethods.WINDOWTHEMEATTRIBUTETYPE.WTA_NONCLIENT, wo );
#endif // WCP_SYSTEM_THEMES_ENABLED

                // no longer in framelet mode
                _fFramelet = false;
            }
        }
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public override bool ShouldSerializeContent()
    {
        // When uri of NavigationService is valid and can be used to
        // relaod, we do not serialize content
        if (_navigationService != null) return !_navigationService.CanReloadFromUri;

        return true;
    }

    private static void OnSourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var navWin = (NavigationWindow)d;

        // Don't navigate if the Source value change is from NavService as a result of a navigation happening.
        if (!navWin._sourceUpdatedFromNavService)
        {
            // We used not to need to resolve the Uri here because we did not allow navigating to a xaml rooted inside a NavWin.
            // Now after we allow this, we will need to support navigating to the following xaml,
            //        <NavigationWindow ... Source="a relative uri." ...>
            // When the xaml is rooted in a NavigationWindow with source pointing to a relative uri, the relative uri will need
            // to be resolved with its baseuri unless it is a fragment navigation or there is no baseuri.
            // In this case NavWin is always the root, parser will set the BaseUriProperty for the root element so NavWin doesn't need to
            // implement IUriContext.
            Uri uriToNavigate = BindUriHelper.GetUriToNavigate(navWin, d.GetValue(BaseUriHelper.BaseUriProperty) as Uri,
                (Uri)e.NewValue);

            // Calling the internal Navigate from Frame and NavWin's Source DP's property changed callbacks
            // We would not set value back in this case.
            navWin._navigationService.Navigate(uriToNavigate, null, false, true /* navigateOnSourceChanged */);
        }
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new NavigationWindowAutomationPeer(this);
    }

    protected override void AddChild(object value)
    {
        throw new InvalidOperationException(SR.NoAddChild);
    }

    protected override void AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    protected override void OnClosed(EventArgs args)
    {
        VerifyContextAndObjectState();
        // We override OnClosed here to Dispose of the NCTree.
        base.OnClosed(args);

        // detach the event handlers on the NC
        _navigationService?.Dispose();
    }


    internal override void OnPreApplyTemplate()
    {
        base.OnPreApplyTemplate();

        // This causes the Journal instance to be created. BackStackProperty and ForwardStackProperty
        // have to be set before the navigation chrome data-binds to them but after RootBrowserWindow
        // .SetJournalForBrowserInterop() is called.
        _JNS.EnsureJournal();
    }


    private static object CoerceContent(DependencyObject d, object value)
    {
        // whenever content changes, defer the change until the Navigate comes in
        var w = (NavigationWindow)d;

        if (w.NavigationService.Content == value) return value;

        w.Navigate(value);
        return DependencyProperty.UnsetValue;
    }

    private void OnBPReady(object sender, BPReadyEventArgs e)
    {
        // set Window.ContentProperty
        Content = e.Content;
    }


    private static void OnGoBack(object sender, ExecutedRoutedEventArgs args)
    {
        var nw = sender as NavigationWindow;
        Debug.Assert(nw != null, "sender must be of type NavigationWindow.");
        nw.GoBack();
    }

    private static void OnQueryGoBack(object sender, CanExecuteRoutedEventArgs e)
    {
        var nw = sender as NavigationWindow;
        Debug.Assert(nw != null, "sender must be of type NavigationWindow.");
        e.CanExecute = nw.CanGoBack;
        e.ContinueRouting = !nw.CanGoBack;
    }

    private static void OnGoForward(object sender, ExecutedRoutedEventArgs e)
    {
        var nw = sender as NavigationWindow;
        Debug.Assert(nw != null, "sender must be of type NavigationWindow.");
        nw.GoForward();
    }

    private static void OnQueryGoForward(object sender, CanExecuteRoutedEventArgs e)
    {
        var nw = sender as NavigationWindow;
        Debug.Assert(nw != null, "sender must be of type NavigationWindow.");
        e.CanExecute = nw.CanGoForward;
        e.ContinueRouting = !nw.CanGoForward;
    }

    private static void OnRefresh(object sender, ExecutedRoutedEventArgs e)
    {
        var nw = sender as NavigationWindow;
        Debug.Assert(nw != null, "sender must be of type NavigationWindow.");
        nw.Refresh();
    }

    private static void OnQueryRefresh(object sender, CanExecuteRoutedEventArgs e)
    {
        var nw = sender as NavigationWindow;
        Debug.Assert(nw != null, "sender must be of type NavigationWindow.");
        e.CanExecute = nw.Content != null;
    }

    private static void OnBrowseStop(object sender, ExecutedRoutedEventArgs e)
    {
        var nw = sender as NavigationWindow;
        Debug.Assert(nw != null, "sender must be of type NavigationWindow.");
        nw.StopLoading();
    }

    private static void OnQueryBrowseStop(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = true;
    }

    private static void OnNavigateJournal(object sender, ExecutedRoutedEventArgs e)
    {
        var nw = sender as NavigationWindow;
        Debug.Assert(nw != null, "sender must be of type NavigationWindow.");

        if (e.Parameter is FrameworkElement journalEntryUIElem)
            // Get journal entry from MenuItem
            if (journalEntryUIElem.DataContext is JournalEntry je)
                nw.JournalNavigationScope.NavigateToEntry(je);
    }
}