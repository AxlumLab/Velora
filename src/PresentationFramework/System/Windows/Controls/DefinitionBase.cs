// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Specs
//      Grid : Grid.mht
//      Size Sharing: Size Information Sharing.doc
//
// Misc
//      Grid Tutorial: Grid Tutorial.mht
//
// Description: Implementation of base abstract class for ColumnDefinition
//              and RowDefinition.
//

using System.Collections;
using MS.Internal;

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.Ignore)]
public abstract class DefinitionBase : FrameworkContentElement
{
    internal const bool ThisIsColumnDefinition = true;
    internal const bool ThisIsRowDefinition = false;


    internal static readonly DependencyProperty PrivateSharedSizeScopeProperty =
        DependencyProperty.RegisterAttached(
            "PrivateSharedSizeScope",
            typeof(SharedSizeScope),
            typeof(DefinitionBase),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty SharedSizeGroupProperty =
        DependencyProperty.Register(
            "SharedSizeGroup",
            typeof(string),
            typeof(DefinitionBase),
            new FrameworkPropertyMetadata(OnSharedSizeGroupPropertyChanged),
            SharedSizeGroupPropertyValueValid);


    private readonly bool
        _isColumnDefinition; //  when "true", this is a ColumnDefinition; when "false" this is a RowDefinition (faster than a type check)

    private Flags _flags; //  flags reflecting various aspects of internal state

    private int _parentIndex; //  this instance's index in parent's children collection

    private SharedSizeState _sharedState; //  reference to shared state object this instance is registered with

    static DefinitionBase()
    {
        PrivateSharedSizeScopeProperty.OverrideMetadata(
            typeof(DefinitionBase),
            new FrameworkPropertyMetadata(OnPrivateSharedSizeScopePropertyChanged));
    }


    internal DefinitionBase(bool isColumnDefinition)
    {
        _isColumnDefinition = isColumnDefinition;
        _parentIndex = -1;
    }


    public string SharedSizeGroup
    {
        get => (string)GetValue(SharedSizeGroupProperty);
        set => SetValue(SharedSizeGroupProperty, value);
    }


    internal bool IsShared => _sharedState != null;

    internal GridLength UserSize => _sharedState != null ? _sharedState.UserSize : UserSizeValueCache;

    internal double UserMinSize => UserMinSizeValueCache;

    internal double UserMaxSize => UserMaxSizeValueCache;

    internal int Index
    {
        get => _parentIndex;
        set
        {
            Debug.Assert(value >= -1 && _parentIndex != value);
            _parentIndex = value;
        }
    }

    internal Grid.LayoutTimeSizeType SizeType { get; set; }

    internal double MeasureSize { get; set; }

    internal double PreferredSize
    {
        get
        {
            var preferredSize = MinSize;
            if (SizeType != Grid.LayoutTimeSizeType.Auto
                && preferredSize < MeasureSize)
                preferredSize = MeasureSize;
            return preferredSize;
        }
    }

    internal double SizeCache { get; set; }

    internal double MinSize
    {
        get
        {
            var minSize = RawMinSize;
            if (UseSharedMinimum
                && _sharedState != null
                && minSize < _sharedState.MinSize)
                minSize = _sharedState.MinSize;
            return minSize;
        }
    }

    internal double MinSizeForArrange
    {
        get
        {
            var minSize = RawMinSize;
            if (_sharedState != null
                && (UseSharedMinimum || !LayoutWasUpdated)
                && minSize < _sharedState.MinSize)
                minSize = _sharedState.MinSize;
            return minSize;
        }
    }

    internal double RawMinSize { get; private set; }

    internal double FinalOffset { get; set; }

    internal GridLength UserSizeValueCache =>
        (GridLength)GetValue(
            _isColumnDefinition ? ColumnDefinition.WidthProperty : RowDefinition.HeightProperty);

    internal double UserMinSizeValueCache =>
        (double)GetValue(
            _isColumnDefinition ? ColumnDefinition.MinWidthProperty : RowDefinition.MinHeightProperty);

    internal double UserMaxSizeValueCache =>
        (double)GetValue(
            _isColumnDefinition ? ColumnDefinition.MaxWidthProperty : RowDefinition.MaxHeightProperty);

    internal bool InParentLogicalTree => _parentIndex != -1;


    private SharedSizeScope PrivateSharedSizeScope => (SharedSizeScope)GetValue(PrivateSharedSizeScopeProperty);

    private bool UseSharedMinimum
    {
        get => CheckFlagsAnd(Flags.UseSharedMinimum);
        set => SetFlags(value, Flags.UseSharedMinimum);
    }

    private bool LayoutWasUpdated
    {
        get => CheckFlagsAnd(Flags.LayoutWasUpdated);
        set => SetFlags(value, Flags.LayoutWasUpdated);
    }


    internal void OnEnterParentTree()
    {
        if (_sharedState == null)
        {
            //  start with getting SharedSizeGroup value.
            //  this property is NOT inhereted which should result in better overall perf.
            var sharedSizeGroupId = SharedSizeGroup;
            if (sharedSizeGroupId != null)
            {
                var privateSharedSizeScope = PrivateSharedSizeScope;
                if (privateSharedSizeScope != null)
                {
                    _sharedState = privateSharedSizeScope.EnsureSharedState(sharedSizeGroupId);
                    _sharedState.AddMember(this);
                }
            }
        }
    }

    internal void OnExitParentTree()
    {
        FinalOffset = 0;
        _sharedState?.RemoveMember(this);
        _sharedState = null;
    }

    internal void OnBeforeLayout(Grid grid)
    {
        //  reset layout state.
        RawMinSize = 0;
        LayoutWasUpdated = true;

        //  defer verification for shared definitions
        _sharedState?.EnsureDeferredValidation(grid);
    }

    internal void UpdateMinSize(double minSize)
    {
        RawMinSize = Math.Max(RawMinSize, minSize);
    }

    internal void SetMinSize(double minSize)
    {
        RawMinSize = minSize;
    }

    internal static void OnUserSizePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var definition = (DefinitionBase)d;

        if (definition.InParentLogicalTree)
        {
            if (definition._sharedState != null)
            {
                definition._sharedState.Invalidate();
            }
            else
            {
                var parentGrid = (Grid)definition.Parent;

                if (((GridLength)e.OldValue).GridUnitType != ((GridLength)e.NewValue).GridUnitType)
                    parentGrid.Invalidate();
                else
                    parentGrid.InvalidateMeasure();
            }
        }
    }

    internal static bool IsUserSizePropertyValueValid(object value)
    {
        return ((GridLength)value).Value >= 0;
    }

    internal static void OnUserMinSizePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var definition = (DefinitionBase)d;

        if (definition.InParentLogicalTree)
        {
            var parentGrid = (Grid)definition.Parent;
            parentGrid.InvalidateMeasure();
        }
    }

    internal static bool IsUserMinSizePropertyValueValid(object value)
    {
        var v = (double)value;
        return !double.IsNaN(v) && v >= 0.0d && !double.IsPositiveInfinity(v);
    }

    internal static void OnUserMaxSizePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var definition = (DefinitionBase)d;

        if (definition.InParentLogicalTree)
        {
            var parentGrid = (Grid)definition.Parent;
            parentGrid.InvalidateMeasure();
        }
    }

    internal static bool IsUserMaxSizePropertyValueValid(object value)
    {
        var v = (double)value;
        return !double.IsNaN(v) && v >= 0.0d;
    }

    internal static void OnIsSharedSizeScopePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        //  is it possible to optimize here something like this:
        //  if ((bool)d.GetValue(Grid.IsSharedSizeScopeProperty) == (d.GetLocalValue(PrivateSharedSizeScopeProperty) != null)
        //  { /* do nothing */ }
        if ((bool)e.NewValue)
        {
            SharedSizeScope sharedStatesCollection = new();
            d.SetValue(PrivateSharedSizeScopeProperty, sharedStatesCollection);
        }
        else
        {
            d.ClearValue(PrivateSharedSizeScopeProperty);
        }
    }


    private void SetFlags(bool value, Flags flags)
    {
        _flags = value ? _flags | flags : _flags & ~flags;
    }

    private bool CheckFlagsAnd(Flags flags)
    {
        return (_flags & flags) == flags;
    }

    private static void OnSharedSizeGroupPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var definition = (DefinitionBase)d;

        if (definition.InParentLogicalTree)
        {
            var sharedSizeGroupId = (string)e.NewValue;

            //  if definition is already registered AND shared size group id is changing,
            //  then un-register the definition from the current shared size state object.
            definition._sharedState?.RemoveMember(definition);
            definition._sharedState = null;

            if (definition._sharedState == null && sharedSizeGroupId != null)
            {
                var privateSharedSizeScope = definition.PrivateSharedSizeScope;
                if (privateSharedSizeScope != null)
                {
                    //  if definition is not registered and both: shared size group id AND private shared scope
                    //  are available, then register definition.
                    definition._sharedState = privateSharedSizeScope.EnsureSharedState(sharedSizeGroupId);
                    definition._sharedState.AddMember(definition);
                }
            }
        }
    }

    private static bool SharedSizeGroupPropertyValueValid(object value)
    {
        //  null is default value
        if (value == null) return true;

        var id = (string)value;

        if (id != string.Empty)
        {
            var i = -1;
            while (++i < id.Length)
            {
                var isDigit = char.IsDigit(id[i]);

                if ((i == 0 && isDigit)
                    || !(isDigit
                         || char.IsLetter(id[i])
                         || '_' == id[i]))
                    break;
            }

            if (i == id.Length) return true;
        }

        return false;
    }

    private static void OnPrivateSharedSizeScopePropertyChanged(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        var definition = (DefinitionBase)d;

        if (definition.InParentLogicalTree)
        {
            var privateSharedSizeScope = (SharedSizeScope)e.NewValue;

            //  if definition is already registered And shared size scope is changing,
            //  then un-register the definition from the current shared size state object.
            definition._sharedState?.RemoveMember(definition);
            definition._sharedState = null;

            if (definition._sharedState == null && privateSharedSizeScope != null)
            {
                var sharedSizeGroup = definition.SharedSizeGroup;
                if (sharedSizeGroup != null)
                {
                    //  if definition is not registered and both: shared size group id AND private shared scope
                    //  are available, then register definition.
                    definition._sharedState = privateSharedSizeScope.EnsureSharedState(definition.SharedSizeGroup);
                    definition._sharedState.AddMember(definition);
                }
            }
        }
    }


    [Flags]
    private enum Flags : byte
    {
        //
        //  bool flags
        //
        UseSharedMinimum = 0x00000020, //  when "1", definition will take into account shared state's minimum
        LayoutWasUpdated = 0x00000040 //  set to "1" every time the parent grid is measured
    }

    private class SharedSizeScope
    {
        private readonly Hashtable _registry = new(); //  storage for shared state objects

        internal SharedSizeState EnsureSharedState(string sharedSizeGroup)
        {
            //  check that sharedSizeGroup is not default
            Debug.Assert(sharedSizeGroup != null);

            if (_registry[sharedSizeGroup] is not SharedSizeState sharedState)
            {
                sharedState = new SharedSizeState(this, sharedSizeGroup);
                _registry[sharedSizeGroup] = sharedState;
            }

            return sharedState;
        }

        internal void Remove(object key)
        {
            Debug.Assert(_registry.Contains(key));
            _registry.Remove(key);
        }
    }

    private class SharedSizeState
    {
        private readonly EventHandler _layoutUpdated; //  instance event handler for layout updated event
        private readonly List<DefinitionBase> _registry; //  registry of participating definitions
        private readonly string _sharedSizeGroupId; //  Id of the shared size group this object is servicing

        private readonly SharedSizeScope _sharedSizeScope; //  the scope this state belongs to
        private bool _broadcastInvalidation; //  "true" when broadcasting of invalidation is needed
        private UIElement _layoutUpdatedHost; //  UIElement for which layout updated event handler is registered
        private double _minSize; //  shared state
        private GridLength _userSize; //  shared state
        private bool _userSizeValid; //  "true" when _userSize is up to date

        internal SharedSizeState(SharedSizeScope sharedSizeScope, string sharedSizeGroupId)
        {
            Debug.Assert(sharedSizeScope != null && sharedSizeGroupId != null);
            _sharedSizeScope = sharedSizeScope;
            _sharedSizeGroupId = sharedSizeGroupId;
            _registry = new List<DefinitionBase>();
            _layoutUpdated = OnLayoutUpdated;
            _broadcastInvalidation = true;
        }

        internal double MinSize
        {
            get
            {
                if (!_userSizeValid) EnsureUserSizeValid();
                return _minSize;
            }
        }

        internal GridLength UserSize
        {
            get
            {
                if (!_userSizeValid) EnsureUserSizeValid();
                return _userSize;
            }
        }

        internal void AddMember(DefinitionBase member)
        {
            Debug.Assert(!_registry.Contains(member));
            _registry.Add(member);
            Invalidate();
        }

        internal void RemoveMember(DefinitionBase member)
        {
            Invalidate();
            _registry.Remove(member);

            if (_registry.Count == 0) _sharedSizeScope.Remove(_sharedSizeGroupId);
        }

        internal void Invalidate()
        {
            _userSizeValid = false;

            if (_broadcastInvalidation)
            {
                for (int i = 0, count = _registry.Count; i < count; ++i)
                {
                    var parentGrid = (Grid)_registry[i].Parent;
                    parentGrid.Invalidate();
                }

                _broadcastInvalidation = false;
            }
        }

        internal void EnsureDeferredValidation(UIElement layoutUpdatedHost)
        {
            if (_layoutUpdatedHost == null)
            {
                _layoutUpdatedHost = layoutUpdatedHost;
                _layoutUpdatedHost.LayoutUpdated += _layoutUpdated;
            }
        }

        private void EnsureUserSizeValid()
        {
            _userSize = new GridLength(1, GridUnitType.Auto);

            for (int i = 0, count = _registry.Count; i < count; ++i)
            {
                Debug.Assert(_userSize.GridUnitType is GridUnitType.Auto
                    or GridUnitType.Pixel);

                var currentGridLength = _registry[i].UserSizeValueCache;
                if (currentGridLength.GridUnitType == GridUnitType.Pixel)
                {
                    if (_userSize.GridUnitType == GridUnitType.Auto)
                        _userSize = currentGridLength;
                    else if (_userSize.Value < currentGridLength.Value) _userSize = currentGridLength;
                }
            }

            //  taking maximum with user size effectively prevents squishy-ness.
            //  this is a "solution" to avoid shared definitions from been sized to
            //  different final size at arrange time, if / when different grids receive
            //  different final sizes.
            _minSize = _userSize.IsAbsolute ? _userSize.Value : 0.0;

            _userSizeValid = true;
        }

        private void OnLayoutUpdated(object sender, EventArgs e)
        {
            double sharedMinSize = 0;

            //  accumulate min size of all participating definitions
            for (int i = 0, count = _registry.Count; i < count; ++i)
                sharedMinSize = Math.Max(sharedMinSize, _registry[i].RawMinSize);

            var sharedMinSizeChanged = !DoubleUtil.AreClose(_minSize, sharedMinSize);

            //  compare accumulated min size with min sizes of the individual definitions
            for (int i = 0, count = _registry.Count; i < count; ++i)
            {
                var definitionBase = _registry[i];

                // we'll set d.UseSharedMinimum to maintain the invariant:
                //      d.UseSharedMinimum iff d._minSize < this.MinSize
                // i.e. iff d is not a "long-pole" definition.
                //
                // Measure/Arrange of d's Grid uses d._minSize for long-pole
                // definitions, and max(d._minSize, shared size) for
                // short-pole definitions.  This distinction allows us to react
                // to changes in "long-pole-ness" more efficiently and correctly,
                // by avoiding remeasures when a long-pole definition changes.
                var useSharedMinimum = !DoubleUtil.AreClose(definitionBase.RawMinSize, sharedMinSize);

                // before doing that, determine whether d's Grid needs to be remeasured.
                // It's important _not_ to remeasure if the last measure is still
                // valid, otherwise infinite loops are possible
                bool measureIsValid;
                if (!definitionBase.UseSharedMinimum)
                    // d was a long-pole.  measure is valid iff it's still a long-pole,
                    // since previous measure didn't use shared size.
                    measureIsValid = !useSharedMinimum;
                else if (useSharedMinimum)
                    // d was a short-pole, and still is.  measure is valid
                    // iff the shared size didn't change
                    measureIsValid = !sharedMinSizeChanged;
                else
                    // d was a short-pole, but is now a long-pole.  This can
                    // happen in several ways:
                    //  a. d's minSize increased to or past the old shared size
                    //  b. other long-pole definitions decreased, leaving
                    //      d as the new winner
                    // In the former case, the measure is valid - it used
                    // d's new larger minSize.  In the latter case, the
                    // measure is invalid - it used the old shared size,
                    // which is larger than d's (possibly changed) minSize
                    measureIsValid = definitionBase.LayoutWasUpdated &&
                                     DoubleUtil.GreaterThanOrClose(definitionBase.RawMinSize, MinSize);

                if (!measureIsValid)
                {
                    var parentGrid = (Grid)definitionBase.Parent;
                    parentGrid.InvalidateMeasure();
                }
                else if (!DoubleUtil.AreClose(sharedMinSize, definitionBase.SizeCache))
                {
                    //  if measure is valid then also need to check arrange.
                    //  Note: definitionBase.SizeCache is volatile but at this point
                    //  it contains up-to-date final size
                    var parentGrid = (Grid)definitionBase.Parent;
                    parentGrid.InvalidateArrange();
                }

                // now we can restore the invariant, and clear the layout flag
                definitionBase.UseSharedMinimum = useSharedMinimum;
                definitionBase.LayoutWasUpdated = false;
            }

            _minSize = sharedMinSize;

            _layoutUpdatedHost.LayoutUpdated -= _layoutUpdated;
            _layoutUpdatedHost = null;

            _broadcastInvalidation = true;
        }
    }
}