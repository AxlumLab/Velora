// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Windows.Media;

namespace System.Windows.Input.StylusPlugIns;

public sealed class StylusPlugInCollection : Collection<StylusPlugIn>
{
    private readonly DependencyPropertyChangedEventHandler _isEnabledChangedEventHandler;
    private readonly DependencyPropertyChangedEventHandler _isHitTestVisibleChangedEventHandler;
    private readonly DependencyPropertyChangedEventHandler _isVisibleChangedEventHandler;
    private readonly EventHandler _layoutChangedEventHandler;
    private readonly SourceChangedEventHandler _sourceChangedEventHandler;

    private readonly StylusPlugInCollectionBase _stylusPlugInCollectionImpl;
    private Transform _lastRenderTransform;
    private Rect _rc; // In window root measured units
    private EventHandler _renderTransformChangedEventHandler;


    internal StylusPlugInCollection(UIElement element)
    {
        _stylusPlugInCollectionImpl = StylusPlugInCollectionBase.Create(this);

        Element = element;

        _isEnabledChangedEventHandler = OnIsEnabledChanged;
        _isVisibleChangedEventHandler = OnIsVisibleChanged;
        _isHitTestVisibleChangedEventHandler = OnIsHitTestVisibleChanged;
        _sourceChangedEventHandler = OnSourceChanged;
        _layoutChangedEventHandler = OnLayoutUpdated;
    }

    internal UIElement Element { get; }

    internal GeneralTransform ViewToElement { get; private set; }
    internal Rect Rect => _rc;

    internal bool IsActiveForInput => _stylusPlugInCollectionImpl.IsActiveForInput;
    internal object SyncRoot => _stylusPlugInCollectionImpl.SyncRoot;

    protected override void InsertItem(int index, StylusPlugIn plugIn)
    {
        // Verify it's called from the app dispatcher
        Element.VerifyAccess();

        // Validate the input parameter
        if (null == plugIn) throw new ArgumentNullException(nameof(plugIn), SR.Stylus_PlugInIsNull);

        if (IndexOf(plugIn) != -1) throw new ArgumentException(SR.Stylus_PlugInIsDuplicated, nameof(plugIn));

        // Disable processing of the queue during blocking operations to prevent unrelated reentrancy
        // which a call to Lock() can cause.
        ExecuteWithPotentialDispatcherDisable(() =>
        {
            if (_stylusPlugInCollectionImpl.IsActiveForInput)
            {
                // If we are currently active for input then we have a _penContexts that we must lock!
                ExecuteWithPotentialLock(() =>
                {
                    Debug.Assert(Count > 0); // If active must have more than one plugin already
                    base.InsertItem(index, plugIn);
                    plugIn.Added(this);
                });
            }
            else
            {
                EnsureEventsHooked(); // Hook up events to track changes to the plugin's element
                base.InsertItem(index, plugIn);
                try
                {
                    plugIn.Added(this); // Notify plugin that it has been added to collection
                }
                finally
                {
                    _stylusPlugInCollectionImpl
                        .UpdateState(
                            Element); // Add to PenContexts if element is in proper state (can fire isactiveforinput).
                }
            }
        });
    }

    protected override void ClearItems()
    {
        // Verify it's called from the app dispatcher
        Element.VerifyAccess();

        if (Count != 0)
            // Disable processing of the queue during blocking operations to prevent unrelated reentrancy
            // which a call to Lock() can cause.
            ExecuteWithPotentialDispatcherDisable(() =>
            {
                if (_stylusPlugInCollectionImpl.IsActiveForInput)
                    // If we are currently active for input then we have a _penContexts that we must lock!
                    ExecuteWithPotentialLock(() =>
                    {
                        while
                            (Count > 0)
                            RemoveItem(0); // Does work to fire event and remove from collection and pencontexts
                    });
                else
                    while (Count > 0)
                        RemoveItem(0); // Does work to fire event and remove from collection.
            });
    }

    protected override void RemoveItem(int index)
    {
        // Verify it's called from the app dispatcher
        Element.VerifyAccess();

        // Disable processing of the queue during blocking operations to prevent unrelated reentrancy
        // which a call to Lock() can cause.
        ExecuteWithPotentialDispatcherDisable(() =>
        {
            if (_stylusPlugInCollectionImpl.IsActiveForInput)
            {
                // If we are currently active for input then we have a _penContexts that we must lock!
                ExecuteWithPotentialLock(() =>
                {
                    var removedItem = base[index];
                    base.RemoveItem(index);
                    try
                    {
                        EnsureEventsUnhooked(); // Clean up events and remove from pencontexts
                    }
                    finally
                    {
                        removedItem.Removed(); // Notify plugin it has been removed
                    }
                });
            }
            else
            {
                var removedItem = base[index];
                base.RemoveItem(index);
                try
                {
                    EnsureEventsUnhooked(); // Clean up events and remove from pencontexts
                }
                finally
                {
                    removedItem.Removed(); // Notify plugin it has been removed
                }
            }
        });
    }

    protected override void SetItem(int index, StylusPlugIn plugIn)
    {
        // Verify it's called from the app dispatcher
        Element.VerifyAccess();

        if (null == plugIn) throw new ArgumentNullException(nameof(plugIn), SR.Stylus_PlugInIsNull);

        if (IndexOf(plugIn) != -1) throw new ArgumentException(SR.Stylus_PlugInIsDuplicated, nameof(plugIn));

        // Disable processing of the queue during blocking operations to prevent unrelated reentrancy
        // which a call to Lock() can cause.
        ExecuteWithPotentialDispatcherDisable(() =>
        {
            if (_stylusPlugInCollectionImpl.IsActiveForInput)
            {
                // If we are currently active for input then we have a _penContexts that we must lock!
                ExecuteWithPotentialLock(() =>
                {
                    var originalPlugIn = base[index];
                    base.SetItem(index, plugIn);
                    try
                    {
                        originalPlugIn.Removed();
                    }
                    finally
                    {
                        plugIn.Added(this);
                    }
                });
            }
            else
            {
                var originalPlugIn = base[index];
                base.SetItem(index, plugIn);
                try
                {
                    originalPlugIn.Removed();
                }
                finally
                {
                    plugIn.Added(this);
                }
            }
        });
    }

    internal void UpdateRect()
    {
        // The RenderSize is only valid if IsArrangeValid is true.
        if (Element.IsArrangeValid && Element.IsEnabled && Element.IsVisible && Element.IsHitTestVisible)
        {
            _rc = new Rect(new Point(), Element.RenderSize); // _element.GetContentBoundingBox();
            var root = VisualTreeHelper.GetContainingVisual2D(InputElement.GetRootVisual(Element));

            try
            {
                ViewToElement = root.TransformToDescendant(Element);
            }
            catch (InvalidOperationException)
            {
                // This gets hit if the transform is not invertable.  In that case
                // we will just not allow this plugin to be hit.
                _rc = new Rect(); // empty rect so we don't hittest it.
                ViewToElement = Transform.Identity;
            }
        }
        else
        {
            _rc = new Rect(); // empty rect so we don't hittest it.
        }

        ViewToElement ??= Transform.Identity;
    }

    internal bool IsHit(Point pt)
    {
        var ptElement = pt;
        ViewToElement.TryTransform(ptElement, out ptElement);
        return _rc.Contains(ptElement);
    }

    internal void FireEnterLeave(bool isEnter, RawStylusInput rawStylusInput, bool confirmed)
    {
        if (_stylusPlugInCollectionImpl.IsActiveForInput)
            // If we are currently active for input then we have a _penContexts that we must lock!
            ExecuteWithPotentialLock(() =>
            {
                for (var i = 0; i < Count; i++) base[i].StylusEnterLeave(isEnter, rawStylusInput, confirmed);
            });
        else
            for (var i = 0; i < Count; i++)
                base[i].StylusEnterLeave(isEnter, rawStylusInput, confirmed);
    }

    internal void FireRawStylusInput(RawStylusInput args)
    {
        try
        {
            if (_stylusPlugInCollectionImpl.IsActiveForInput)
                // If we are currently active for input then we have a _penContexts that we must lock!
                ExecuteWithPotentialLock(() =>
                {
                    for (var i = 0; i < Count; i++)
                    {
                        var plugIn = base[i];
                        // set current plugin so any callback data gets an owner.
                        args.CurrentNotifyPlugIn = plugIn;
                        plugIn.RawStylusInput(args);
                    }
                });
            else
                for (var i = 0; i < Count; i++)
                {
                    var plugIn = base[i];
                    // set current plugin so any callback data gets an owner.
                    args.CurrentNotifyPlugIn = plugIn;
                    plugIn.RawStylusInput(args);
                }
        }
        finally
        {
            args.CurrentNotifyPlugIn = null;
        }
    }

    internal void OnLayoutUpdated(object sender, EventArgs e)
    {
        // Make sure our rect and transform is up to date on layout changes.

        // NOTE: We need to make sure we do this under a lock if we are active for input since we don't
        // want the PenContexts code to get a mismatched set of state for this element.
        if (_stylusPlugInCollectionImpl.IsActiveForInput)
            // Disable processing of the queue during blocking operations to prevent unrelated reentrancy
            // which a call to Lock() can cause.
            ExecuteWithPotentialDispatcherDisable(() =>
            {
                // If we are currently active for input then we have a _penContexts that we must lock!
                ExecuteWithPotentialLock(UpdateRect);
            });
        else
            UpdateRect();

        if (_lastRenderTransform != Element.RenderTransform)
        {
            if (_renderTransformChangedEventHandler != null)
            {
                _lastRenderTransform.Changed -= _renderTransformChangedEventHandler;
                _renderTransformChangedEventHandler = null;
            }

            _lastRenderTransform = Element.RenderTransform;
        }

        if (_lastRenderTransform == null) return;
        if (_lastRenderTransform.IsFrozen)
        {
            if (_renderTransformChangedEventHandler != null) _renderTransformChangedEventHandler = null;
        }
        else
        {
            if (_renderTransformChangedEventHandler != null) return;
            _renderTransformChangedEventHandler = OnRenderTransformChanged;
            _lastRenderTransform.Changed += _renderTransformChangedEventHandler;
        }
    }

    internal void ExecuteWithPotentialLock(Action action)
    {
        // Only lock here if needed.
        // Our impl has provided a SyncRoot which indicates a lock being used.
        if (_stylusPlugInCollectionImpl.SyncRoot != null)
            lock (_stylusPlugInCollectionImpl.SyncRoot)
            {
                action.Invoke();
            }
        else
            action.Invoke();
    }

    internal void ExecuteWithPotentialDispatcherDisable(Action action)
    {
        // Only disable the dispatcher here if needed .
        // Our impl has provided a SyncRoot which indicates a lock being used.
        if (_stylusPlugInCollectionImpl.SyncRoot != null)
            using (Element.Dispatcher.DisableProcessing())
            {
                action.Invoke();
            }
        else
            action.Invoke();
    }


    private void EnsureEventsHooked()
    {
        if (Count != 0) return;
        // Grab current element info
        UpdateRect();
        // Now hook up events to track on this element.
        Element.IsEnabledChanged += _isEnabledChangedEventHandler;
        Element.IsVisibleChanged += _isVisibleChangedEventHandler;
        Element.IsHitTestVisibleChanged += _isHitTestVisibleChangedEventHandler;
        PresentationSource.AddSourceChangedHandler(Element, _sourceChangedEventHandler); // has a security linkdemand
        Element.LayoutUpdated += _layoutChangedEventHandler;

        if (Element.RenderTransform == null ||
            Element.RenderTransform.IsFrozen) return;
        if (_renderTransformChangedEventHandler != null) return;
        _renderTransformChangedEventHandler = OnRenderTransformChanged;
        Element.RenderTransform.Changed += _renderTransformChangedEventHandler;
    }

    private void EnsureEventsUnhooked()
    {
        if (Count != 0) return;
        // Unhook events.
        Element.IsEnabledChanged -= _isEnabledChangedEventHandler;
        Element.IsVisibleChanged -= _isVisibleChangedEventHandler;
        Element.IsHitTestVisibleChanged -= _isHitTestVisibleChangedEventHandler;
        if (_renderTransformChangedEventHandler != null)
            Element.RenderTransform.Changed -= _renderTransformChangedEventHandler;
        PresentationSource.RemoveSourceChangedHandler(Element, _sourceChangedEventHandler);
        Element.LayoutUpdated -= _layoutChangedEventHandler;

        // Disable processing of the queue during blocking operations to prevent unrelated reentrancy
        // which a call to Lock() can cause.
        ExecuteWithPotentialDispatcherDisable(() =>
        {
            // Make sure we are unhooked from PenContexts if we don't have any plugins.
            _stylusPlugInCollectionImpl.Unhook();
        });
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Debug.Assert(Element.IsEnabled == (bool)e.NewValue);
        _stylusPlugInCollectionImpl.UpdateState(Element);
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Debug.Assert(Element.IsVisible == (bool)e.NewValue);
        _stylusPlugInCollectionImpl.UpdateState(Element);
    }

    private void OnIsHitTestVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Debug.Assert(Element.IsHitTestVisible == (bool)e.NewValue);
        _stylusPlugInCollectionImpl.UpdateState(Element);
    }

    private void OnRenderTransformChanged(object sender, EventArgs e)
    {
        OnLayoutUpdated(sender, e);
    }

    private void OnSourceChanged(object sender, SourceChangedEventArgs e)
    {
        // This means that the element has been added or remvoed from its source.
        _stylusPlugInCollectionImpl.UpdateState(Element);
    }
}