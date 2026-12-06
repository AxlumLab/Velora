// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Frame is a ContentControl with navigation and journaling capabilities, much like NavigationWindow.
//      It can use its own journal ("island frame") or its prent's, if available.
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.AppModel;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Internal.Utility;

namespace System.Windows.Navigation
{
    [Serializable]
    public enum JournalOwnership
    {
        Automatic = 0,

        OwnsJournal,

        UsesParentJournal
    }

    public enum NavigationUIVisibility
    {
        Automatic = 0,
        Visible,
        Hidden
    }
}

namespace System.Windows.Controls
{
    [DefaultProperty("Source")]
    [DefaultEvent("Navigated")]
    [Localizability(LocalizationCategory.Ignore)]
#if OLD_AUTOMATION
    [Automation(AccessibilityControlType = "Window")]
#endif
    [ContentProperty]
    [TemplatePart(Name = "PART_FrameCP", Type = typeof(ContentPresenter))]
    public class Frame : ContentControl, INavigator, INavigatorImpl, IJournalNavigationScopeHost, IDownloader,
        IJournalState, IAddChild, IUriContext
    {
        public Frame()
        {
            Init();
        }

        static Frame()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Frame), new FrameworkPropertyMetadata(typeof(Frame)));
            _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Frame));

            ContentProperty.OverrideMetadata(
                typeof(Frame),
                new FrameworkPropertyMetadata(
                    null,
                    CoerceContent));

            KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(Frame),
                new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));
            KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(typeof(Frame),
                new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));

            NavigationService.NavigationServiceProperty.OverrideMetadata(
                typeof(Frame),
                new FrameworkPropertyMetadata(OnParentNavigationServiceChanged));

            ControlsTraceLogger.AddControl(TelemetryControls.Frame);
        }

        private static object CoerceContent(DependencyObject d, object value)
        {
            // whenever content changes, defer the change until the Navigate comes in
            var f = (Frame)d;

            if (f._navigationService.Content == value) return value;

            f.Navigate(value);
            return DependencyProperty.UnsetValue;
        }

        private void Init()
        {
            InheritanceBehavior = InheritanceBehavior.SkipToAppNow;
            ContentIsNotLogical = true;
            _navigationService = new NavigationService(this);
            _navigationService.BPReady += _OnBPReady;
        }


        Uri IUriContext.BaseUri
        {
            get => BaseUri;
            set => BaseUri = value;
        }

        protected virtual Uri BaseUri
        {
            get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
            set => SetValue(BaseUriHelper.BaseUriProperty, value);
        }


        NavigationService IDownloader.Downloader => _navigationService;

        public event EventHandler ContentRendered;

        protected virtual void OnContentRendered(EventArgs args)
        {
            // After the content is rendered we want to check if there is an element that needs to be focused
            // If there is - set focus to it
            if (Content is DependencyObject doContent)
            {
                var focusedElement = FocusManager.GetFocusedElement(doContent);
                focusedElement?.Focus();
            }

            if (ContentRendered != null) ContentRendered(this, args);
        }

        public static readonly DependencyProperty SourceProperty =
            DependencyProperty.Register(
                "Source",
                typeof(Uri),
                typeof(Frame),
                new FrameworkPropertyMetadata(
                    null,
                    // The Journal flag tells the parser not to re-assign the property
                    // when doing journal navigation. See ParserContext.SkipJournaledProperties.
                    FrameworkPropertyMetadataOptions.Journal,
                    OnSourcePropertyChanged,
                    CoerceSource));

        private static object CoerceSource(DependencyObject d, object value)
        {
            var frame = (Frame)d;

            // If the Source property is coerced from NavService as a result of navigation, not from other
            // source, e.g, SetValue, DataBinding, Style..., we should use NavService.Source.
            if (frame._sourceUpdatedFromNavService)
            {
                Invariant.Assert(frame._navigationService != null, "_navigationService should never be null here");
                // Turn this Assert on after fix the issue that NavService.Source is not absolute for SiteOfOrigin.
                //Invariant.Assert(frame._navigationService.Source != null ? !frame._navigationService.Source.IsAbsoluteUri : true, "NavService's Source should always be relative");
                return frame._navigationService.Source;
            }

            return value;
        }

        private static void OnSourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var frame = (Frame)d;

            // Don't navigate if the Source value change is from NavService as a result of a navigation happening.
            if (!frame._sourceUpdatedFromNavService)
            {
                // We used to unhook first visual child here.
                // Since we enabled styling for Frame. We're relying on Content property and ContentPresenter in Frame's style
                // to add/remove content from VisualTree.
                Uri uriToNavigate =
                    BindUriHelper.GetUriToNavigate(frame, ((IUriContext)frame).BaseUri, (Uri)e.NewValue);

                // Calling the internal Navigate from Frame and NavWin's Source DP's property changed callbacks
                // We would not set value back in this case.
                frame._navigationService.Navigate(uriToNavigate, null, false, true /* navigateOnSourceChanged */);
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

        [Bindable(true)]
        [CustomCategory("Navigation")]
        public Uri Source
        {
            get => (Uri)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        public static readonly DependencyProperty CanGoBackProperty =
            JournalNavigationScope.CanGoBackProperty.AddOwner(typeof(Frame));

        public static readonly DependencyProperty CanGoForwardProperty =
            JournalNavigationScope.CanGoForwardProperty.AddOwner(typeof(Frame));

        public static readonly DependencyProperty BackStackProperty =
            JournalNavigationScope.BackStackProperty.AddOwner(typeof(Frame));

        public static readonly DependencyProperty ForwardStackProperty =
            JournalNavigationScope.ForwardStackProperty.AddOwner(typeof(Frame));

        public static readonly DependencyProperty NavigationUIVisibilityProperty =
            DependencyProperty.Register(
                "NavigationUIVisibility", typeof(NavigationUIVisibility), typeof(Frame),
                new PropertyMetadata(NavigationUIVisibility.Automatic));

        public NavigationUIVisibility NavigationUIVisibility
        {
            get => (NavigationUIVisibility)GetValue(NavigationUIVisibilityProperty);
            set => SetValue(NavigationUIVisibilityProperty, value);
        }

        public static readonly DependencyProperty SandboxExternalContentProperty =
            DependencyProperty.Register(
                "SandboxExternalContent",
                typeof(bool),
                typeof(Frame),
                new FrameworkPropertyMetadata(BooleanBoxes.FalseBox,
                    OnSandboxExternalContentPropertyChanged, CoerceSandBoxExternalContentValue));

        public bool SandboxExternalContent
        {
            get => (bool)GetValue(SandboxExternalContentProperty);
            set
            {
                var fSandBox = value;
                SetValue(SandboxExternalContentProperty, fSandBox);
            }
        }

        private static void OnSandboxExternalContentPropertyChanged(DependencyObject d,
            DependencyPropertyChangedEventArgs e)
        {
            var frame = (Frame)d;
            var fSandBox = (bool)e.NewValue;
            if (fSandBox && !(bool)e.OldValue) frame.NavigationService.Refresh();
        }

        private static object CoerceSandBoxExternalContentValue(DependencyObject d, object value)
        {
            var fSandBox = (bool)value;
            return fSandBox;
        }

        //
        // JournalOwnership

        public static readonly DependencyProperty JournalOwnershipProperty =
            DependencyProperty.Register(
                "JournalOwnership", typeof(JournalOwnership), typeof(Frame),
                new FrameworkPropertyMetadata(
                    JournalOwnership.Automatic,
                    OnJournalOwnershipPropertyChanged,
                    CoerceJournalOwnership),
                ValidateJournalOwnershipValue);

        private static bool ValidateJournalOwnershipValue(object value)
        {
            var jo = (JournalOwnership)value;
            return jo is JournalOwnership.Automatic or JournalOwnership.UsesParentJournal
                or JournalOwnership.OwnsJournal;
        }

        private static void OnJournalOwnershipPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((Frame)d).OnJournalOwnershipPropertyChanged((JournalOwnership)e.NewValue);
        }

        private void OnJournalOwnershipPropertyChanged(JournalOwnership newValue)
        {
            // NavigationService.InvalidateJournalNavigationScope() will be called (recursively)
            // when making an ownership change and will throw if there is a navigation in progress.

            switch (_journalOwnership /*previous value*/)
            {
                case JournalOwnership.Automatic:
                    switch (newValue)
                    {
                        case JournalOwnership.OwnsJournal:
                            SwitchToOwnJournal();
                            break;
                        case JournalOwnership.UsesParentJournal:
                            SwitchToParentJournal();
                            break;
                    }

                    break;
                case JournalOwnership.OwnsJournal:
                    Debug.Assert(_ownJournalScope != null);
                    switch (newValue)
                    {
                        case JournalOwnership.Automatic:
                            Debug.Fail(
                                "UsesOwnJournal->Automatic transition should be blocked by CoerceJournalOwnership().");
                            break;
                        case JournalOwnership.UsesParentJournal:
                            SwitchToParentJournal();
                            break;
                    }

                    break;
                case JournalOwnership.UsesParentJournal:
                    Debug.Assert(_ownJournalScope == null);
                    switch (newValue)
                    {
                        case JournalOwnership.Automatic:
                            // The effective journal ownership is not going to change unless the
                            // frame is reparented (or, more unlikely, the parent's journal becomes
                            // unavailable). This invalidation is done only so that the next
                            // navigation causes a switch to UsesParentJournal, to be consistent
                            // with the initial transition from Automatic.
                            _navigationService.InvalidateJournalNavigationScope();
                            break;
                        case JournalOwnership.OwnsJournal:
                            SwitchToOwnJournal();
                            break;
                    }

                    break;
            }

            _journalOwnership = newValue;
        }

        private static object CoerceJournalOwnership(DependencyObject d, object newValue)
        {
            var prevValue = ((Frame)d)._journalOwnership;
            // Switching from OwnsJournal to Automatic is not defined to have any useful effect.
            // (Even if reparented, Frame will not relinquish its own journal to start using its new
            // parent's one.) But in order to be able to maintain some stronger invariants, this transition
            // is blocked here.
            if (prevValue == JournalOwnership.OwnsJournal && (JournalOwnership)newValue == JournalOwnership.Automatic)
                return JournalOwnership.OwnsJournal;
            return newValue;
        }

        public JournalOwnership JournalOwnership
        {
            get
            {
                Debug.Assert(_journalOwnership == (JournalOwnership)GetValue(JournalOwnershipProperty));
                return _journalOwnership;
            }
            set
            {
                if (value != _journalOwnership) SetValue(JournalOwnershipProperty, value);
            }
        }

        public NavigationService NavigationService
        {
            get
            {
                VerifyAccess();
                return _navigationService;
            }
        }


        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new FrameAutomationPeer(this);
        }

        protected override void AddChild(object value)
        {
            throw new InvalidOperationException(SR.FrameNoAddChild);
        }

        protected override void AddText(string text)
        {
            XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
        }


        private void _OnBPReady(object o, BPReadyEventArgs e)
        {
            // update content property
            SetCurrentValueInternal(ContentProperty, e.Content);

            // Need to refresh everytime the child changed
            InvalidateMeasure();

            // We post a dispatcher work item to fire ContentRendered
            // only if this is Loaded in the tree.  If not, we will
            // post it from the LoadedHandler.  This guarantees that
            // we don't fire ContentRendered on a subtree that is not
            // connected to a PresentationSource
            if (IsLoaded)
            {
                PostContentRendered();
            }
            else
            {
                // _postContentRenderedFromLoadedHandler == true means
                // that we deferred to the Loaded event to PostConetentRendered
                // for the previous content change and Loaded has not fired yet.
                // Thus we don't want to hook up another event handler
                if (!_postContentRenderedFromLoadedHandler)
                {
                    Loaded += LoadedHandler;
                    _postContentRenderedFromLoadedHandler = true;
                }
            }
        }

        private void LoadedHandler(object sender, RoutedEventArgs args)
        {
            if (_postContentRenderedFromLoadedHandler)
            {
                PostContentRendered();
                _postContentRenderedFromLoadedHandler = false;
                Loaded -= LoadedHandler;
            }
        }

        private void PostContentRendered()
        {
            // Post the firing of ContentRendered as Input priority work item so
            // that ContentRendered will be fired after render query empties.
            // Content was changed again before the previous rendering completed (or at least
            // before the Dispatcher got to Input priority callbacks).
            _contentRenderedCallback?.Abort();
            _contentRenderedCallback = Dispatcher.BeginInvoke(DispatcherPriority.Input,
                (DispatcherOperationCallback)delegate(object arg)
                {
                    var thisRef = (Frame)arg;
                    thisRef._contentRenderedCallback = null;
                    thisRef.OnContentRendered(EventArgs.Empty);
                    return null;
                },
                this);
        }

        private void OnQueryGoBack(object sender, CanExecuteRoutedEventArgs e)
        {
            Debug.Assert(sender == this && _ownJournalScope != null);
            e.CanExecute = _ownJournalScope.CanGoBack;
            e.Handled = true;
        }

        private void OnGoBack(object sender, ExecutedRoutedEventArgs e)
        {
            Debug.Assert(sender == this && _ownJournalScope != null);
            _ownJournalScope.GoBack();
            e.Handled = true;
        }

        private void OnQueryGoForward(object sender, CanExecuteRoutedEventArgs e)
        {
            Debug.Assert(sender == this && _ownJournalScope != null);
            e.CanExecute = _ownJournalScope.CanGoForward;
            e.Handled = true;
        }

        private void OnGoForward(object sender, ExecutedRoutedEventArgs e)
        {
            Debug.Assert(sender == this && _ownJournalScope != null);
            _ownJournalScope.GoForward();
            e.Handled = true;
        }

        private void OnNavigateJournal(object sender, ExecutedRoutedEventArgs e)
        {
            Debug.Assert(sender == this && _ownJournalScope != null);

            // The following checks are needed because anyone could send the NavigateJournal command.
            if (e.Parameter is FrameworkElement journalEntryUIElem)
                if (journalEntryUIElem.DataContext is JournalEntry je)
                    if (_ownJournalScope.NavigateToEntry(je))
                        e.Handled = true;
        }

        private void OnQueryRefresh(object sender, CanExecuteRoutedEventArgs e)
        {
            Debug.Assert(sender == this && _ownJournalScope != null);
            e.CanExecute = Content != null;
        }

        private void OnRefresh(object sender, ExecutedRoutedEventArgs e)
        {
            Debug.Assert(sender == this && _ownJournalScope != null);
            _navigationService.Refresh();
            e.Handled = true;
        }

        private void OnBrowseStop(object sender, ExecutedRoutedEventArgs e)
        {
            Debug.Assert(sender == this && _ownJournalScope != null);
            _ownJournalScope.StopLoading();
            e.Handled = true;
        }


        internal override object AdjustEventSource(RoutedEventArgs e)
        {
            e.Source = this;
            return this;
        }


        internal override string GetPlainText()
        {
            if (Source != null) return Source.ToString();

            return string.Empty;
        }

        [EditorBrowsable(EditorBrowsableState.Never)]
        public override bool ShouldSerializeContent()
        {
            // When uri of NavigationService is valid and can be used to
            // relaod, we do not serialize content
            Invariant.Assert(_navigationService != null, "_navigationService should never be null here");
            return !_navigationService.CanReloadFromUri && Content != null;
        }


        private static void OnParentNavigationServiceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            Debug.Assert(d as Frame != null && ((Frame)d).NavigationService != null);
            ((Frame)d).NavigationService.OnParentNavigationServiceChanged();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // Get the root element of the style
            Visual v = TemplateChild;
            if (v != null) NavigationService.VisualTreeAvailable(v);
        }


        // Note: OnSourceUpdatedFromNavService is next to the other Source-related members of Frame.

        Visual INavigatorImpl.FindRootViewer()
        {
            return NavigationHelper.FindRootViewer(this, "PART_FrameCP");
        }


        JournalNavigationScope INavigator.GetJournal(bool create)
        {
            return GetJournal(create);
        }

        private JournalNavigationScope GetJournal(bool create)
        {
            Invariant.Assert((_ownJournalScope != null) ^ (_journalOwnership != JournalOwnership.OwnsJournal));

            if (_ownJournalScope != null)
                return _ownJournalScope;

            var jns = GetParentJournal(create);
            if (jns != null)
            {
                SetCurrentValueInternal(JournalOwnershipProperty, JournalOwnership.UsesParentJournal);
                return jns;
            }

            if (create && _journalOwnership == JournalOwnership.Automatic)
                SetCurrentValueInternal(JournalOwnershipProperty, JournalOwnership.OwnsJournal);
            return _ownJournalScope;
        }

        public bool CanGoForward
        {
            get
            {
                var canGoFwd = _ownJournalScope != null && _ownJournalScope.CanGoForward;
                Debug.Assert(canGoFwd == (bool)GetValue(CanGoForwardProperty));
                return canGoFwd;
            }
        }

        public bool CanGoBack
        {
            get
            {
                var canGoBack = _ownJournalScope != null && _ownJournalScope.CanGoBack;
                Debug.Assert(canGoBack == (bool)GetValue(CanGoBackProperty));
                return canGoBack;
            }
        }

        public void AddBackEntry(CustomContentState state)
        {
            VerifyAccess();
            _navigationService.AddBackEntry(state);
        }

        public JournalEntry RemoveBackEntry()
        {
            if (_ownJournalScope == null)
                throw new InvalidOperationException(SR.InvalidOperation_NoJournal);
            return _ownJournalScope.RemoveBackEntry();
        }

        public bool Navigate(Uri source)
        {
            VerifyAccess();
            return _navigationService.Navigate(source);
        }

        //
        //  INavigator.Navigate
        //
        public bool Navigate(Uri source, object extraData)
        {
            VerifyAccess();
            return _navigationService.Navigate(source, extraData);
        }

        public bool Navigate(object content)
        {
            VerifyAccess();
            return _navigationService.Navigate(content);
        }

        //
        //  INavigator.Navigate(object)
        //
        public bool Navigate(object content, object extraData)
        {
            VerifyAccess();
            return _navigationService.Navigate(content, extraData);
        }

        public void GoForward()
        {
            if (_ownJournalScope == null)
                throw new InvalidOperationException(SR.InvalidOperation_NoJournal);
            _ownJournalScope.GoForward();
        }

        public void GoBack()
        {
            if (_ownJournalScope == null)
                throw new InvalidOperationException(SR.InvalidOperation_NoJournal);
            _ownJournalScope.GoBack();
        }

        public void StopLoading()
        {
            VerifyAccess();
            _navigationService.StopLoading();
        }

        public void Refresh()
        {
            VerifyAccess();
            _navigationService.Refresh();
        }

        public Uri CurrentSource => _navigationService.CurrentSource;

        public IEnumerable BackStack
        {
            get
            {
                var backStack = _ownJournalScope?.BackStack;
                Debug.Assert(backStack == GetValue(BackStackProperty));
                return backStack;
            }
        }

        public IEnumerable ForwardStack
        {
            get
            {
                var fwdStack = _ownJournalScope?.ForwardStack;
                Debug.Assert(fwdStack == GetValue(ForwardStackProperty));
                return fwdStack;
            }
        }

        public event NavigatingCancelEventHandler Navigating
        {
            add => _navigationService.Navigating += value;
            remove => _navigationService.Navigating -= value;
        }

        public event NavigationProgressEventHandler NavigationProgress
        {
            add => _navigationService.NavigationProgress += value;
            remove => _navigationService.NavigationProgress -= value;
        }

        public event NavigationFailedEventHandler NavigationFailed
        {
            add => _navigationService.NavigationFailed += value;
            remove => _navigationService.NavigationFailed -= value;
        }

        public event NavigatedEventHandler Navigated
        {
            add => _navigationService.Navigated += value;
            remove => _navigationService.Navigated -= value;
        }

        //
        //  INavigator.LoadCompleted
        //
        public event LoadCompletedEventHandler LoadCompleted
        {
            add => _navigationService.LoadCompleted += value;
            remove => _navigationService.LoadCompleted -= value;
        }

        public event NavigationStoppedEventHandler NavigationStopped
        {
            add => _navigationService.NavigationStopped += value;
            remove => _navigationService.NavigationStopped -= value;
        }

        public event FragmentNavigationEventHandler FragmentNavigation
        {
            add => _navigationService.FragmentNavigation += value;
            remove => _navigationService.FragmentNavigation -= value;
        }


        void IJournalNavigationScopeHost.VerifyContextAndObjectState()
        {
            VerifyAccess();
        }

        void IJournalNavigationScopeHost.OnJournalAvailable()
        {
            // BackStackProperty & ForwardStackProperty should be set by JournalNavigationScope.
            Debug.Assert(GetValue(BackStackProperty) == _ownJournalScope.BackStack);
        }

        bool IJournalNavigationScopeHost.GoBackOverride()
        {
            return false; // not overriding here
        }

        bool IJournalNavigationScopeHost.GoForwardOverride()
        {
            return false;
        }


#pragma warning disable SYSLIB0050
        [Serializable]
        private class FramePersistState : CustomJournalStateInternal
        {
            internal Journal Journal;
            internal JournalEntry JournalEntry;
            internal JournalOwnership JournalOwnership;
            internal Guid NavSvcGuid;

            internal override void PrepareForSerialization()
            {
                if (JournalEntry != null)
                {
                    if (JournalEntry.IsAlive()) // not serializable
                        JournalEntry = null;
                    // Only the NavigationService GUID will be restored.
                    // See related case and explanation in Frame.GetJournalState().
                    else
                        Debug.Assert(JournalEntry.GetType().IsSerializable);
                }

                Journal?.PruneKeepAliveEntries();
            }
        }
#pragma warning restore SYSLIB0050
        CustomJournalStateInternal IJournalState.GetJournalState(JournalReason journalReason)
        {
            if (journalReason != JournalReason.NewContentNavigation) return null;

            FramePersistState state = new()
            {
                // Save a JournalEntry for the current content.
                JournalEntry = _navigationService.MakeJournalEntry(JournalReason.NewContentNavigation),
                // The current Content may be null or may not want to be journaled (=> JournalEntry=null).
                // But we still need to save and then restore the NS GUID - there may be other JEs keyed
                // by this GUID value.
                // i. There is a somewhat similar case in ApplicationProxyInternal._GetSaveHistoryBytesDelegate().
                NavSvcGuid = _navigationService.GuidId,

                JournalOwnership = _journalOwnership
            };
            if (_ownJournalScope != null)
            {
                Debug.Assert(_journalOwnership == JournalOwnership.OwnsJournal);
                // No need to make a copy here because this Frame object will be discarded.
                // (Supposedly the parent container is navigating away.)
                state.Journal = _ownJournalScope.Journal;
            }

            return state;
        }

        void IJournalState.RestoreJournalState(CustomJournalStateInternal cjs)
        {
            var state = (FramePersistState)cjs;

            _navigationService.GuidId = state.NavSvcGuid;

            // Because the JournalOwnershipProperty doesn't have the FrameworkPropertyMetadataOptions.Journal
            // flag, the parser will always set the value specified in markup, which may be different from
            // state.JournalOwnership. So, at this point JournalOwnership is not necessarily Automatic
            // (the default).
            JournalOwnership = state.JournalOwnership;
            if (_journalOwnership == JournalOwnership.OwnsJournal)
            {
                Invariant.Assert(state.Journal != null);
                _ownJournalScope.Journal = state.Journal;
            }

            state.JournalEntry?.Navigate(this, NavigationMode.Back);
        }


        internal override void OnPreApplyTemplate()
        {
            base.OnPreApplyTemplate();

            // This causes the Journal instance to be created. BackStackProperty and ForwardStackProperty
            // should be set before the navigation chrome data-binds to them but after any Journal is
            // restored from FramePersistState.
            _ownJournalScope?.EnsureJournal();
        }

        // Invalidate resources on the frame content if the content isn't
        // reachable via the visual/logical tree
        internal override void OnThemeChanged()
        {
            // If the frame does not have a template generated tree then its
            // content is not reachable via a tree walk.
            if (!HasTemplateGeneratedSubTree && Content is DependencyObject d)
            {
                Helper.DowncastToFEorFCE(d, out var fe, out var fce, false);

                if (fe != null || fce != null)
                    TreeWalkHelper.InvalidateOnResourcesChange(fe, fce, ResourcesChangeInfo.ThemeChangeInfo);
            }
        }


        private JournalNavigationScope GetParentJournal(bool create)
        {
            JournalNavigationScope jns = null;
            var parentNS = _navigationService.ParentNavigationService;
            if (parentNS != null) jns = parentNS.INavigatorHost.GetJournal(create);
            return jns;
        }

        private void SwitchToOwnJournal()
        {
            Debug.Assert((_ownJournalScope == null) ^ (_journalOwnership == JournalOwnership.OwnsJournal));
            if (_ownJournalScope == null)
            {
                // Entries created for this frame in the parent's journal have to be removed.
                var parentJns = GetParentJournal(false /*don't create*/);
                parentJns?.Journal.RemoveEntries(_navigationService.GuidId);

                _ownJournalScope = new JournalNavigationScope(this);
                _navigationService.InvalidateJournalNavigationScope();

                // BackStackProperty & ForwardStackProperty should become available immediately if
                // OwnsJournal is set *after* Frame is already loaded.
                // See comment in OnPreApplyTemplate().
                if (IsLoaded) _ownJournalScope.EnsureJournal();

                AddCommandBinding(new CommandBinding(NavigationCommands.BrowseBack, OnGoBack, OnQueryGoBack));
                AddCommandBinding(new CommandBinding(NavigationCommands.BrowseForward, OnGoForward, OnQueryGoForward));
                AddCommandBinding(new CommandBinding(NavigationCommands.NavigateJournal, OnNavigateJournal));
                AddCommandBinding(new CommandBinding(NavigationCommands.Refresh, OnRefresh, OnQueryRefresh));
                AddCommandBinding(new CommandBinding(NavigationCommands.BrowseStop, OnBrowseStop));
            }

            _journalOwnership = JournalOwnership.OwnsJournal;
        }

        private void SwitchToParentJournal()
        {
            Debug.Assert((_ownJournalScope == null) ^ (_journalOwnership == JournalOwnership.OwnsJournal));
            if (_ownJournalScope != null)
            {
                _ownJournalScope = null;
                _navigationService.InvalidateJournalNavigationScope();

                JournalNavigationScope.ClearDPValues(this);

                foreach (var cb in _commandBindings) CommandBindings.Remove(cb);
                _commandBindings = null;
            }

            _journalOwnership = JournalOwnership.UsesParentJournal;
        }

        private void AddCommandBinding(CommandBinding b)
        {
            CommandBindings.Add(b);

            // Store the CommandBinding reference so that it can be removed in case the frame loses
            // its JournalNavigationScope.
            _commandBindings ??= new List<CommandBinding>(6);
            _commandBindings.Add(b);
        }


        private bool _postContentRenderedFromLoadedHandler;
        private DispatcherOperation _contentRenderedCallback;
        private NavigationService _navigationService;
        private bool _sourceUpdatedFromNavService;

        private JournalOwnership _journalOwnership = JournalOwnership.Automatic;
        private JournalNavigationScope _ownJournalScope;
        private List<CommandBinding> _commandBindings;


        // Returns the DependencyObjectType for the registered ThemeStyleKey's default
        // value. Controls will override this method to return approriate types.
        internal override DependencyObjectType DTypeThemeStyleKey => _dType;

        private static readonly DependencyObjectType _dType;
    }
}