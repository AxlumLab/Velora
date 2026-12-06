// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Utility;

namespace System.Windows;

public abstract class PresentationSource : DispatcherObject
{
    // We use a private DP for the RootSource (the connection from the root
    // element in a tree to the source it is displayed in).  Use the public
    // API FromVisual to get the source that a visual is displayed in.
    private static readonly DependencyProperty RootSourceProperty
        = DependencyProperty.RegisterAttached("RootSource", typeof(PresentationSource), typeof(PresentationSource),
            new PropertyMetadata((PresentationSource)null));

    // We use a private DP for the CachedSource (stored on the elements 
    // that we are watching, so that we can send a change notification).
    // Use the public API FromVisual to get the source that a visual is
    // displayed in.
    private static readonly DependencyProperty CachedSourceProperty
        = DependencyProperty.RegisterAttached("CachedSource", typeof(PresentationSource), typeof(PresentationSource),
            new PropertyMetadata((PresentationSource)null));

    // We use a private DP to mark elements that we are watchin.
    private static readonly DependencyProperty GetsSourceChangedEventProperty =
        DependencyProperty.RegisterAttached("IsBeingWatched", typeof(bool), typeof(PresentationSource),
            new PropertyMetadata(false));

    // We use a private direct-only event to notify elements of when the
    // source changes.  Use the public APIs AddSourceChangedHandler and
    // RemoveSourceChangedHandler to listen to this event.
    private static readonly RoutedEvent SourceChangedEvent = EventManager.RegisterRoutedEvent("SourceChanged",
        RoutingStrategy.Direct, typeof(SourceChangedEventHandler), typeof(PresentationSource));

    // The lock we use to protect our static data.
    private static readonly object _globalLock = new();

    // An array of weak-references to sources that we know about.

    // An array of weak-references to elements that need to know
    // about source changes.
    private static readonly WeakReferenceList _watchers = new(_globalLock);

    private int _menuModeCount;

    static PresentationSource()
    {
    }


    public CompositionTarget CompositionTarget => GetCompositionTargetCore();

    public abstract Visual RootVisual { get; set; }

    public abstract bool IsDisposed { get; }


    public static IEnumerable CurrentSources => CriticalCurrentSources;


    // None

    // None


    internal static WeakReferenceList CriticalCurrentSources { get; } = new(_globalLock);


    internal virtual IInputProvider GetInputProvider(Type inputDevice)
    {
        return null;
    }


    public static PresentationSource FromVisual(Visual visual)
    {
        return CriticalFromVisual(visual);
    }

    public static PresentationSource FromDependencyObject(DependencyObject dependencyObject)
    {
        return CriticalFromVisual(dependencyObject);
    }

    public static void AddSourceChangedHandler(IInputElement element, SourceChangedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);

        // Either UIElement, ContentElement or UIElement3D.
        if (!InputElement.IsValid(element))
            throw new ArgumentException(SR.Format(SR.Invalid_IInputElement, element.GetType()), nameof(element));
        var o = (DependencyObject)element;

        //             o.VerifyAccess();


        // I would rather throw an exception here, but the CLR doesn't
        // so we won't either.
        if (handler != null)
        {
            FrugalObjectList<RoutedEventHandlerInfo> info;

            if (o is UIElement uie)
            {
                uie.AddHandler(SourceChangedEvent, handler);
                info = uie.EventHandlersStore[SourceChangedEvent];
                if (1 == info.Count)
                {
                    uie.VisualAncestorChanged += uie.OnVisualAncestorChanged;
                    AddElementToWatchList(uie);
                }
            }
            else if (o is UIElement3D uie3D)
            {
                uie3D.AddHandler(SourceChangedEvent, handler);
                info = uie3D.EventHandlersStore[SourceChangedEvent];
                if (1 == info.Count)
                {
                    uie3D.VisualAncestorChanged += uie3D.OnVisualAncestorChanged;
                    AddElementToWatchList(uie3D);
                }
            }
            else if (o is ContentElement ce)
            {
                ce.AddHandler(SourceChangedEvent, handler);
                info = ce.EventHandlersStore[SourceChangedEvent];
                if (1 == info.Count) AddElementToWatchList(ce);
            }
            else
            {
                throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, o.GetType()));
            }
        }
    }

    public static void RemoveSourceChangedHandler(IInputElement e, SourceChangedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(e);

        // Either UIElement, ContentElement or UIElement3D.
        if (!InputElement.IsValid(e))
            throw new ArgumentException(SR.Format(SR.Invalid_IInputElement, e.GetType()), nameof(e));
        var o = (DependencyObject)e;

        //             o.VerifyAccess();

        // I would rather throw an exception here, but the CLR doesn't
        // so we won't either.
        if (handler != null)
        {
            FrugalObjectList<RoutedEventHandlerInfo> info = null;
            EventHandlersStore store;


            // Either UIElement, ContentElement or UIElement3D.
            if (o is UIElement uie)

            {
                uie.RemoveHandler(SourceChangedEvent, handler);
                store = uie.EventHandlersStore;
                if (store != null) info = store[SourceChangedEvent];
                if (info == null || info.Count == 0)
                {
                    uie.VisualAncestorChanged -= uie.OnVisualAncestorChanged;
                    RemoveElementFromWatchList(uie);
                }
            }
            else if (o is UIElement3D uie3D)
            {
                uie3D.RemoveHandler(SourceChangedEvent, handler);
                store = uie3D.EventHandlersStore;
                if (store != null) info = store[SourceChangedEvent];
                if (info == null || info.Count == 0)
                {
                    uie3D.VisualAncestorChanged -= uie3D.OnVisualAncestorChanged;
                    RemoveElementFromWatchList(uie3D);
                }
            }
            else if (o is ContentElement ce)
            {
                ce.RemoveHandler(SourceChangedEvent, handler);
                store = ce.EventHandlersStore;
                if (store != null) info = store[SourceChangedEvent];
                if (info == null || info.Count == 0) RemoveElementFromWatchList(ce);
            }
            else
            {
                throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, o.GetType()));
            }
        }
    }

    internal static void OnAncestorChanged(ContentElement ce)
    {
        ArgumentNullException.ThrowIfNull(ce);


        if ((bool)ce.GetValue(GetsSourceChangedEventProperty)) UpdateSourceOfElement(ce, null, null);
    }

    internal void PushMenuMode()
    {
        _menuModeCount += 1;
        if (1 == _menuModeCount) OnEnterMenuMode();
    }

    internal void PopMenuMode()
    {
        if (_menuModeCount <= 0) throw new InvalidOperationException();

        _menuModeCount -= 1;
        if (0 == _menuModeCount) OnLeaveMenuMode();
    }

    internal virtual void OnEnterMenuMode()
    {
    }

    internal virtual void OnLeaveMenuMode()
    {
    }


    public event EventHandler ContentRendered;


    protected abstract CompositionTarget GetCompositionTargetCore();


    protected void RootChanged(Visual oldRoot, Visual newRoot)
    {
        PresentationSource oldSource = null;

        if (oldRoot == newRoot) return;

        // Always clear the RootSourceProperty on the old root.
        if (oldRoot != null)
        {
            oldSource = (PresentationSource)oldRoot.GetValue(RootSourceProperty);
            oldRoot.ClearValue(RootSourceProperty);
        }

        // Always set the SourceProperty on the new root.
        newRoot?.SetValue(RootSourceProperty, this);

        var oldRootUIElement = oldRoot as UIElement;
        var newRootUIElement = newRoot as UIElement;

        // The IsVisible property can only be true if root visual is connected to a presentation source.
        // For Read-Only force-inherited properties, use a private update method.
        oldRootUIElement?.UpdateIsVisibleCache();
        newRootUIElement?.UpdateIsVisibleCache();

        // Broadcast the Unloaded event starting at the old root visual
        oldRootUIElement?.OnPresentationSourceChanged(false);

        // Broadcast the Loaded event starting at the root visual
        newRootUIElement?.OnPresentationSourceChanged(true);

        // To fire PresentationSourceChanged when the RootVisual changes;
        // rather than simulate a "parent" pointer change, we just walk the
        // collection of all nodes that need the event.
        foreach (DependencyObject element in _watchers)
            // We only need to update those elements that are in the
            // same context as this presentation source.
            if (element.Dispatcher == Dispatcher)
            {
                var testSource = (PresentationSource)element.GetValue(CachedSourceProperty);
                // 1) If we are removing the rootvisual, then fire on any node whos old
                // PresetationSource was the oldSource.
                // 2) If we are attaching a rootvisual then fire on any node whos old
                // PresentationSource is null;
                if (oldSource == testSource || null == testSource) UpdateSourceOfElement(element, null, null);
            }
    }


    protected void AddSource()
    {
        CriticalCurrentSources.Add(this);
    }

    protected void RemoveSource()
    {
        CriticalCurrentSources.Remove(this);
    }

    protected void ClearContentRenderedListeners()
    {
        ContentRendered = null;
    }


    // None


    internal static void OnVisualAncestorChanged(DependencyObject uie, AncestorChangedEventArgs e)
    {
        Debug.Assert(uie is UIElement3D or UIElement);

        if ((bool)uie.GetValue(GetsSourceChangedEventProperty)) UpdateSourceOfElement(uie, e.Ancestor, e.OldParent);
    }

    internal static PresentationSource CriticalFromVisual(DependencyObject v)
    {
        return CriticalFromVisual(v, true);
    }

    internal static PresentationSource CriticalFromVisual(DependencyObject v, bool enable2DTo3DTransition)
    {
        ArgumentNullException.ThrowIfNull(v);

        var source = FindSource(v, enable2DTo3DTransition);

        // Don't hand out a disposed source.
        if (null != source && source.IsDisposed) source = null;

        return source;
    }

    internal static object FireContentRendered(object arg)
    {
        var ps = (PresentationSource)arg;
        if (ps.ContentRendered != null) ps.ContentRendered(arg, EventArgs.Empty);
        return null;
    }

    internal static bool IsUnderSamePresentationSource(params ReadOnlySpan<DependencyObject> visuals)
    {
        if (visuals.IsEmpty)
            return true;

        var baseSource = CriticalFromVisual(visuals[0]);
        for (var i = 1; i < visuals.Length; i++)
            if (baseSource != CriticalFromVisual(visuals[i]))
                return false;

        return true;
    }

    private static void AddElementToWatchList(DependencyObject element)
    {
        if (_watchers.Add(element))
        {
            element.SetValue(CachedSourceProperty, FindSource(element));
            element.SetValue(GetsSourceChangedEventProperty, true);
        }
    }


    private static void RemoveElementFromWatchList(DependencyObject element)
    {
        if (_watchers.Remove(element))
        {
            element.ClearValue(CachedSourceProperty);
            element.ClearValue(GetsSourceChangedEventProperty);
        }
    }

    private static PresentationSource FindSource(DependencyObject o)
    {
        return FindSource(o, true);
    }

    private static PresentationSource FindSource(DependencyObject o, bool enable2DTo3DTransition)
    {
        PresentationSource source = null;

        // For "Visual" nodes GetRootVisual() climbs to the top of the
        //       visual tree (parent==null)
        // For "ContentElements" it climbs the logical parent until it
        // reaches a visual then climbs to the top of the visual tree.
        var v = InputElement.GetRootVisual(o, enable2DTo3DTransition);
        if (v != null) source = (PresentationSource)v.GetValue(RootSourceProperty);
        return source;
    }

    private static bool UpdateSourceOfElement(DependencyObject doTarget,
        DependencyObject doAncestor,
        DependencyObject doOldParent)
    {
        var calledOut = false;

        var realSource = FindSource(doTarget);
        var cachedSource = (PresentationSource)doTarget.GetValue(CachedSourceProperty);
        if (cachedSource != realSource)
        {
            doTarget.SetValue(CachedSourceProperty, realSource);

            SourceChangedEventArgs args = new(cachedSource, realSource)
            {
                RoutedEvent = SourceChangedEvent
            };
            if (doTarget is UIElement uiElement)
                uiElement.RaiseEvent(args);
            else if (doTarget is ContentElement contentElement)
                contentElement.RaiseEvent(args);
            else if (doTarget is UIElement3D uiElement3D)
                uiElement3D.RaiseEvent(args);
            else
                throw new InvalidOperationException(SR.Format(SR.Invalid_IInputElement, doTarget.GetType()));

            calledOut = true;
        }

        return calledOut;
    }
}