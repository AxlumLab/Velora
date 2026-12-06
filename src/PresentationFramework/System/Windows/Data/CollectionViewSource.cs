// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines CollectionViewSource object, the markup-accessible entry
//              point to CollectionView.
//
// See spec at CollectionViewSource.mht
//

using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using MS.Internal;
using MS.Internal.Data;
// IEnumerable
// ObservableCollection<T>
// NotifyCollectionChanged*
// CultureInfo
// ICollectionView
// XmlLanguage
// Invariant.Assert

// DataBindEngine

namespace System.Windows.Data;

public class CollectionViewSource : DependencyObject, ISupportInitialize, IWeakEventListener
{
    //
    //  Public Properties
    //

    private static readonly DependencyPropertyKey ViewPropertyKey
        = DependencyProperty.RegisterReadOnly(
            "View",
            typeof(ICollectionView),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata((ICollectionView)null));

    public static readonly DependencyProperty ViewProperty
        = ViewPropertyKey.DependencyProperty;


    public static readonly DependencyProperty SourceProperty
        = DependencyProperty.Register(
            "Source",
            typeof(object),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata(
                null,
                OnSourceChanged),
            IsSourceValid);


    public static readonly DependencyProperty CollectionViewTypeProperty
        = DependencyProperty.Register(
            "CollectionViewType",
            typeof(Type),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata(
                null,
                OnCollectionViewTypeChanged),
            IsCollectionViewTypeValid);


    private static readonly DependencyPropertyKey CanChangeLiveSortingPropertyKey
        = DependencyProperty.RegisterReadOnly(
            "CanChangeLiveSorting",
            typeof(bool),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty CanChangeLiveSortingProperty
        = CanChangeLiveSortingPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsLiveSortingRequestedProperty
        = DependencyProperty.Register(
            "IsLiveSortingRequested",
            typeof(bool),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata(false,
                OnIsLiveSortingRequestedChanged));

    private static readonly DependencyPropertyKey IsLiveSortingPropertyKey
        = DependencyProperty.RegisterReadOnly(
            "IsLiveSorting",
            typeof(bool?),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata((bool?)null));

    public static readonly DependencyProperty IsLiveSortingProperty
        = IsLiveSortingPropertyKey.DependencyProperty;


    private static readonly DependencyPropertyKey CanChangeLiveFilteringPropertyKey
        = DependencyProperty.RegisterReadOnly(
            "CanChangeLiveFiltering",
            typeof(bool),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty CanChangeLiveFilteringProperty
        = CanChangeLiveFilteringPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsLiveFilteringRequestedProperty
        = DependencyProperty.Register(
            "IsLiveFilteringRequested",
            typeof(bool),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata(false,
                OnIsLiveFilteringRequestedChanged));

    private static readonly DependencyPropertyKey IsLiveFilteringPropertyKey
        = DependencyProperty.RegisterReadOnly(
            "IsLiveFiltering",
            typeof(bool?),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata((bool?)null));

    public static readonly DependencyProperty IsLiveFilteringProperty
        = IsLiveFilteringPropertyKey.DependencyProperty;


    private static readonly DependencyPropertyKey CanChangeLiveGroupingPropertyKey
        = DependencyProperty.RegisterReadOnly(
            "CanChangeLiveGrouping",
            typeof(bool),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata(false));

    public static readonly DependencyProperty CanChangeLiveGroupingProperty
        = CanChangeLiveGroupingPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsLiveGroupingRequestedProperty
        = DependencyProperty.Register(
            "IsLiveGroupingRequested",
            typeof(bool),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata(false,
                OnIsLiveGroupingRequestedChanged));

    private static readonly DependencyPropertyKey IsLiveGroupingPropertyKey
        = DependencyProperty.RegisterReadOnly(
            "IsLiveGrouping",
            typeof(bool?),
            typeof(CollectionViewSource),
            new FrameworkPropertyMetadata((bool?)null));

    public static readonly DependencyProperty IsLiveGroupingProperty
        = IsLiveGroupingPropertyKey.DependencyProperty;

    // the placeholder source for all default views
    internal static readonly CollectionViewSource DefaultSource = new();

    // This uncommon field is used to store the handlers for the Filter event
    private static readonly UncommonField<FilterEventHandler> FilterHandlersField = new();


    //
    //  Private Data
    //

    // properties that get forwarded to the view
    private CultureInfo _culture;
    private DataSourceProvider _dataProvider; // DataSourceProvider whose DataChanged event we want
    private int _deferLevel; // counts nested calls to BeginDefer
    private FilterStub _filterStub; // used to support the Filter event
    private bool _hasMultipleInheritanceContexts;

    // Fields to implement DO's inheritance context
    private DependencyObject _inheritanceContext;

    // other state
    private bool _isInitializing;
    private bool _isViewInitialized; // view is initialized when it is first retrieved externally
    private ObservableCollection<string> _liveFilteringProperties;
    private ObservableCollection<string> _liveGroupingProperties;
    private ObservableCollection<string> _liveSortingProperties;
    private int _version; // timestamp of last change to a forwarded property

    //
    //  Constructors
    //

    public CollectionViewSource()
    {
        SortDescriptions = new SortDescriptionCollection();
        ((INotifyCollectionChanged)SortDescriptions).CollectionChanged += OnForwardedCollectionChanged;

        GroupDescriptions = new ObservableCollection<GroupDescription>();
        ((INotifyCollectionChanged)GroupDescriptions).CollectionChanged += OnForwardedCollectionChanged;
    }

    [ReadOnly(true)] public ICollectionView View => GetOriginalView(CollectionView);

    public object Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public Type CollectionViewType
    {
        get => (Type)GetValue(CollectionViewTypeProperty);
        set => SetValue(CollectionViewTypeProperty, value);
    }

    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    public CultureInfo Culture
    {
        get => _culture;
        set
        {
            _culture = value;
            OnForwardedPropertyChanged();
        }
    }

    public SortDescriptionCollection SortDescriptions { get; }

    public ObservableCollection<GroupDescription> GroupDescriptions { get; }

    [ReadOnly(true)]
    public bool CanChangeLiveSorting
    {
        get => (bool)GetValue(CanChangeLiveSortingProperty);
        private set => SetValue(CanChangeLiveSortingPropertyKey, value);
    }

    public bool IsLiveSortingRequested
    {
        get => (bool)GetValue(IsLiveSortingRequestedProperty);
        set => SetValue(IsLiveSortingRequestedProperty, value);
    }

    [ReadOnly(true)]
    public bool? IsLiveSorting
    {
        get => (bool?)GetValue(IsLiveSortingProperty);
        private set => SetValue(IsLiveSortingPropertyKey, value);
    }

    public ObservableCollection<string> LiveSortingProperties
    {
        get
        {
            if (_liveSortingProperties == null)
            {
                _liveSortingProperties = new ObservableCollection<string>();
                ((INotifyCollectionChanged)_liveSortingProperties).CollectionChanged += OnForwardedCollectionChanged;
            }

            return _liveSortingProperties;
        }
    }

    [ReadOnly(true)]
    public bool CanChangeLiveFiltering
    {
        get => (bool)GetValue(CanChangeLiveFilteringProperty);
        private set => SetValue(CanChangeLiveFilteringPropertyKey, value);
    }

    public bool IsLiveFilteringRequested
    {
        get => (bool)GetValue(IsLiveFilteringRequestedProperty);
        set => SetValue(IsLiveFilteringRequestedProperty, value);
    }

    [ReadOnly(true)]
    public bool? IsLiveFiltering
    {
        get => (bool?)GetValue(IsLiveFilteringProperty);
        private set => SetValue(IsLiveFilteringPropertyKey, value);
    }

    public ObservableCollection<string> LiveFilteringProperties
    {
        get
        {
            if (_liveFilteringProperties == null)
            {
                _liveFilteringProperties = new ObservableCollection<string>();
                ((INotifyCollectionChanged)_liveFilteringProperties).CollectionChanged += OnForwardedCollectionChanged;
            }

            return _liveFilteringProperties;
        }
    }

    [ReadOnly(true)]
    public bool CanChangeLiveGrouping
    {
        get => (bool)GetValue(CanChangeLiveGroupingProperty);
        private set => SetValue(CanChangeLiveGroupingPropertyKey, value);
    }

    public bool IsLiveGroupingRequested
    {
        get => (bool)GetValue(IsLiveGroupingRequestedProperty);
        set => SetValue(IsLiveGroupingRequestedProperty, value);
    }

    [ReadOnly(true)]
    public bool? IsLiveGrouping
    {
        get => (bool?)GetValue(IsLiveGroupingProperty);
        private set => SetValue(IsLiveGroupingPropertyKey, value);
    }

    public ObservableCollection<string> LiveGroupingProperties
    {
        get
        {
            if (_liveGroupingProperties == null)
            {
                _liveGroupingProperties = new ObservableCollection<string>();
                ((INotifyCollectionChanged)_liveGroupingProperties).CollectionChanged += OnForwardedCollectionChanged;
            }

            return _liveGroupingProperties;
        }
    }


    //
    //  Internal Properties
    //

    // Returns the CollectionView currently affiliate with this CollectionViewSource.
    // This may be a CollectionViewProxy over the original view.
    internal CollectionView CollectionView
    {
        get
        {
            var view = (ICollectionView)GetValue(ViewProperty);

            if (view != null && !_isViewInitialized)
            {
                // leak prevention: re-fetch ViewRecord instead of keeping a reference to it,
                // to be sure that we don't inadvertently keep it alive.
                var source = Source;

                // if the source is DataSourceProvider, use its Data instead
                if (source is DataSourceProvider dataProvider) source = dataProvider.Data;

                if (source != null)
                {
                    var engine = DataBindEngine.CurrentDataBindEngine;
                    var viewRecord = engine.GetViewRecord(source, this, CollectionViewType, true, null);
                    if (viewRecord != null)
                    {
                        viewRecord.InitializeView();
                        _isViewInitialized = true;
                    }
                }
            }

            return (CollectionView)view;
        }
    }

    // Returns the property through which inheritance context was established
    internal DependencyProperty PropertyForInheritanceContext { get; private set; }

    // Define the DO's inheritance context
    internal override DependencyObject InheritanceContext => _inheritanceContext;

    // Says if the current instance has multiple InheritanceContexts
    internal override bool HasMultipleInheritanceContexts => _hasMultipleInheritanceContexts;

    private Predicate<object> FilterWrapper
    {
        get
        {
            _filterStub ??= new FilterStub(this);

            return _filterStub.FilterWrapper;
        }
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 3;


    //
    //  Interfaces
    //


    void ISupportInitialize.BeginInit()
    {
        _isInitializing = true;
    }

    void ISupportInitialize.EndInit()
    {
        _isInitializing = false;
        EnsureView();
    }


    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return ReceiveWeakEvent(managerType, sender, e);
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (CollectionViewSource)d;

        ctrl.OnSourceChanged(e.OldValue, e.NewValue);
        ctrl.EnsureView();
    }

    protected virtual void OnSourceChanged(object oldSource, object newSource)
    {
    }

    private static bool IsSourceValid(object o)
    {
        return o is (null or
            IEnumerable or
            IListSource or
            DataSourceProvider) and
            not ICollectionView;
    }

    private static bool IsValidSourceForView(object o)
    {
        return o is IEnumerable or
            IListSource;
    }

    private static void OnCollectionViewTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (CollectionViewSource)d;

        var oldCollectionViewType = (Type)e.OldValue;
        var newCollectionViewType = (Type)e.NewValue;

        if (!ctrl._isInitializing)
            throw new InvalidOperationException(SR.CollectionViewTypeIsInitOnly);

        ctrl.OnCollectionViewTypeChanged(oldCollectionViewType, newCollectionViewType);
        ctrl.EnsureView();
    }

    protected virtual void OnCollectionViewTypeChanged(Type oldCollectionViewType, Type newCollectionViewType)
    {
    }

    private static bool IsCollectionViewTypeValid(object o)
    {
        var type = (Type)o;

        return type == null ||
               typeof(ICollectionView).IsAssignableFrom(type);
    }

    private static void OnIsLiveSortingRequestedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cvs = (CollectionViewSource)d;
        cvs.OnForwardedPropertyChanged();
    }

    private static void OnIsLiveFilteringRequestedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cvs = (CollectionViewSource)d;
        cvs.OnForwardedPropertyChanged();
    }

    private static void OnIsLiveGroupingRequestedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cvs = (CollectionViewSource)d;
        cvs.OnForwardedPropertyChanged();
    }


    public event FilterEventHandler Filter
    {
        add
        {
            // Get existing event hanlders
            var handlers = FilterHandlersField.GetValue(this);
            if (handlers != null)
                // combine to a multicast delegate
                handlers = (FilterEventHandler)Delegate.Combine(handlers, value);
            else
                handlers = value;
            // Set the delegate as an uncommon field
            FilterHandlersField.SetValue(this, handlers);

            OnForwardedPropertyChanged();
        }
        remove
        {
            // Get existing event hanlders
            var handlers = FilterHandlersField.GetValue(this);
            if (handlers != null)
            {
                // Remove the given handler
                handlers = (FilterEventHandler)Delegate.Remove(handlers, value);
                if (handlers == null)
                    // Clear the value for the uncommon field
                    // cause there are no more handlers
                    FilterHandlersField.ClearValue(this);
                else
                    // Set the remaining handlers as an uncommon field
                    FilterHandlersField.SetValue(this, handlers);
            }

            OnForwardedPropertyChanged();
        }
    }


    //
    //  Public Methods
    //

    public static ICollectionView GetDefaultView(object source)
    {
        return GetOriginalView(GetDefaultCollectionView(source, true));
    }

    // a version of the previous method that doesn't create the view (bug 108595)
    private static ICollectionView LazyGetDefaultView(object source)
    {
        return GetOriginalView(GetDefaultCollectionView(source, false));
    }

    public static bool IsDefaultView(ICollectionView view)
    {
        if (view != null)
        {
            object source = view.SourceCollection;
            return GetOriginalView(view) == LazyGetDefaultView(source);
        }

        return true;
    }

    public IDisposable DeferRefresh()
    {
        return new DeferHelper(this);
    }

    protected virtual bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        return false; // this method is no longer used (but must remain, for compat)
    }


    //
    //  Internal Methods
    //

    // Return the default view for the given source.  This view is never
    // affiliated with any CollectionViewSource.  It may be a
    // CollectionViewProxy over the original view
    internal static CollectionView GetDefaultCollectionView(object source, bool createView,
        Func<object, object> GetSourceItem = null)
    {
        if (!IsValidSourceForView(source))
            return null;

        var engine = DataBindEngine.CurrentDataBindEngine;
        var viewRecord = engine.GetViewRecord(source, DefaultSource, null, createView, GetSourceItem);

        return viewRecord != null ? (CollectionView)viewRecord.View : null;
    }

    internal static CollectionView GetDefaultCollectionView(object source, DependencyObject d,
        Func<object, object> GetSourceItem = null)
    {
        var view = GetDefaultCollectionView(source, true, GetSourceItem);

        // at first use of a view, set its culture from the xml:lang of the
        // element that's using the view
        if (view != null && view.Culture == null)
        {
            var language = d != null ? (XmlLanguage)d.GetValue(FrameworkElement.LanguageProperty) : null;
            if (language != null)
                try
                {
                    view.Culture = language.GetSpecificCulture();
                }
                catch (InvalidOperationException)
                {
                }
        }

        return view;
    }

    // Receive a new inheritance context (this will be a FE/FCE)
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        // remember which property caused the context - BindingExpression wants to know
        // (this must happen before calling AddInheritanceContext, so that the answer
        // is ready during the InheritanceContextChanged event)
        if (!_hasMultipleInheritanceContexts && _inheritanceContext == null)
            PropertyForInheritanceContext = property;
        else
            PropertyForInheritanceContext = null;

        InheritanceContextHelper.AddInheritanceContext(context,
            this,
            ref _hasMultipleInheritanceContexts,
            ref _inheritanceContext);
    }

    // Remove an inheritance context (this will be a FE/FCE)
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        InheritanceContextHelper.RemoveInheritanceContext(context,
            this,
            ref _hasMultipleInheritanceContexts,
            ref _inheritanceContext);

        // after removing a context, we don't know which property caused it
        PropertyForInheritanceContext = null;
    }

    // Replace this by the extensible version (see remark in
    // OptimizedTemplateContent.ReadSharedRecord.
    internal bool IsShareableInTemplate()
    {
        return false;
    }


    //
    //  Private Methods
    //

    // Obtain the view affiliated with the current source.  This may create
    // a new view, or re-use an existing one.
    private void EnsureView()
    {
        EnsureView(Source, CollectionViewType);
    }

    private void EnsureView(object source, Type collectionViewType)
    {
        if (_isInitializing || _deferLevel > 0)
            return;

        var dataProvider = source as DataSourceProvider;

        // listen for DataChanged events from an DataSourceProvider
        if (dataProvider != _dataProvider)
        {
            if (_dataProvider != null) DataChangedEventManager.RemoveHandler(_dataProvider, OnDataChanged);

            _dataProvider = dataProvider;

            if (_dataProvider != null)
            {
                DataChangedEventManager.AddHandler(_dataProvider, OnDataChanged);
                _dataProvider.InitialLoad();
            }
        }

        // if the source is DataSourceProvider, use its Data instead
        if (dataProvider != null) source = dataProvider.Data;

        // get the view
        ICollectionView view = null;

        if (source != null)
        {
            var engine = DataBindEngine.CurrentDataBindEngine;
            var viewRecord = engine.GetViewRecord(source, this, collectionViewType, true,
                x =>
                {
                    var beb = BindingOperations.GetBindingExpressionBase(this, SourceProperty);
                    return beb?.GetSourceItem(x);
                });

            if (viewRecord != null)
            {
                view = viewRecord.View;
                _isViewInitialized = viewRecord.IsInitialized;

                // bring view up to date with the CollectionViewSource
                if (_version != viewRecord.Version)
                {
                    ApplyPropertiesToView(view);
                    viewRecord.Version = _version;
                }
            }
        }

        // update the View property
        SetValue(ViewPropertyKey, view);
    }

    // Forward properties from the CollectionViewSource to the CollectionView
    private void ApplyPropertiesToView(ICollectionView view)
    {
        if (view == null || _deferLevel > 0)
            return;


        using (view.DeferRefresh())
        {
            int i, n;

            // Culture
            if (Culture != null) view.Culture = Culture;

            // Sort
            if (view.CanSort)
            {
                view.SortDescriptions.Clear();
                for (i = 0, n = SortDescriptions.Count; i < n; ++i) view.SortDescriptions.Add(SortDescriptions[i]);
            }
            else if (SortDescriptions.Count > 0)
            {
                throw new InvalidOperationException(SR.Format(SR.CannotSortView, view));
            }

            // Filter
            Predicate<object> filter;
            if (FilterHandlersField.GetValue(this) != null)
                filter = FilterWrapper;
            else
                filter = null;

            if (view.CanFilter)
                view.Filter = filter;
            else if (filter != null)
                throw new InvalidOperationException(SR.Format(SR.CannotFilterView, view));

            // GroupBy
            if (view.CanGroup)
            {
                view.GroupDescriptions.Clear();
                for (i = 0, n = GroupDescriptions.Count; i < n; ++i) view.GroupDescriptions.Add(GroupDescriptions[i]);
            }
            else if (GroupDescriptions.Count > 0)
            {
                throw new InvalidOperationException(SR.Format(SR.CannotGroupView, view));
            }

            // Live shaping
            if (view is ICollectionViewLiveShaping liveView)
            {
                ObservableCollection<string> properties;

                // sorting
                if (liveView.CanChangeLiveSorting)
                {
                    liveView.IsLiveSorting = IsLiveSortingRequested;
                    properties = liveView.LiveSortingProperties;
                    properties.Clear();

                    if (IsLiveSortingRequested)
                        foreach (var s in LiveSortingProperties)
                            properties.Add(s);
                }

                CanChangeLiveSorting = liveView.CanChangeLiveSorting;
                IsLiveSorting = liveView.IsLiveSorting;

                // filtering
                if (liveView.CanChangeLiveFiltering)
                {
                    liveView.IsLiveFiltering = IsLiveFilteringRequested;
                    properties = liveView.LiveFilteringProperties;
                    properties.Clear();

                    if (IsLiveFilteringRequested)
                        foreach (var s in LiveFilteringProperties)
                            properties.Add(s);
                }

                CanChangeLiveFiltering = liveView.CanChangeLiveFiltering;
                IsLiveFiltering = liveView.IsLiveFiltering;

                // grouping
                if (liveView.CanChangeLiveGrouping)
                {
                    liveView.IsLiveGrouping = IsLiveGroupingRequested;
                    properties = liveView.LiveGroupingProperties;
                    properties.Clear();

                    if (IsLiveGroupingRequested)
                        foreach (var s in LiveGroupingProperties)
                            properties.Add(s);
                }

                CanChangeLiveGrouping = liveView.CanChangeLiveGrouping;
                IsLiveGrouping = liveView.IsLiveGrouping;
            }
            else
            {
                CanChangeLiveSorting = false;
                IsLiveSorting = null;
                CanChangeLiveFiltering = false;
                IsLiveFiltering = null;
                CanChangeLiveGrouping = false;
                IsLiveGrouping = null;
            }
        }
    }

    // return the original (un-proxied) view for the given view
    private static ICollectionView GetOriginalView(ICollectionView view)
    {
        for (var proxy = view as CollectionViewProxy;
             proxy != null;
             proxy = view as CollectionViewProxy)
            view = proxy.ProxiedView;

        return view;
    }

    private bool WrapFilter(object item)
    {
        FilterEventArgs args = new(item);
        var handlers = FilterHandlersField.GetValue(this);

        if (handlers != null) handlers(this, args);

        return args.Accepted;
    }

    private void OnDataChanged(object sender, EventArgs e)
    {
        EnsureView();
    }

    // a change occurred in one of the collections that we forward to the view
    private void OnForwardedCollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        OnForwardedPropertyChanged();
    }

    // a change occurred in one of the properties that we forward to the view
    private void OnForwardedPropertyChanged()
    {
        // increment the version number.  This causes the change to get applied
        // to dormant views when they become active.
        unchecked
        {
            ++_version;
        }

        // apply the change to the current view
        ApplyPropertiesToView(View);
    }

    // defer changes
    private void BeginDefer()
    {
        ++_deferLevel;
    }

    private void EndDefer()
    {
        if (--_deferLevel == 0) EnsureView();
    }


    //
    //  Private Types
    //

    private class DeferHelper : IDisposable
    {
        private CollectionViewSource _target;

        public DeferHelper(CollectionViewSource target)
        {
            _target = target;
            _target.BeginDefer();
        }

        public void Dispose()
        {
            if (_target != null)
            {
                var target = _target;
                _target = null;
                target.EndDefer();
            }

            GC.SuppressFinalize(this);
        }
    }

    // This class is used to break the reference chain from a collection
    // view to a UI element (typically Window or Page), created when the
    // app adds a handler (belonging to the Window or Page) to the Filter
    // event.  This class uses a weak reference to the CollectionViewSource
    // to break the chain and avoid a leak (bug 123012)
    private class FilterStub
    {
        private readonly WeakReference _parent;

        public FilterStub(CollectionViewSource parent)
        {
            _parent = new WeakReference(parent);
            FilterWrapper = WrapFilter;
        }

        public Predicate<object> FilterWrapper { get; }

        private bool WrapFilter(object item)
        {
            var parent = (CollectionViewSource)_parent.Target;
            if (parent != null) return parent.WrapFilter(item);

            return true;
        }
    }
}