// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of VisualBrush.
//              The VisualBrush is a TileBrush which defines its tile content
//              by use of a Visual.
//
//

using System.Windows.Media.Composition;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace System.Windows.Media;

public sealed partial class VisualBrush : TileBrush, ICyclicBrush
{
    private DispatcherOperation _DispatcherLayoutResult;

    // Keep our content bounds cached.
    private Rect _bbox = Rect.Empty;

    private bool _isAsyncRenderRegistered;

    // Whether we need to re-calculate our content bounds.
    private bool _isCacheDirty = true;
    private bool _pendingLayout;
    private bool _reentrancyFlag;

    public VisualBrush()
    {
    }

    public VisualBrush(Visual visual)
    {
        if (Dispatcher != null)
        {
            MediaSystem.AssertSameContext(this, visual);
            Visual = visual;
        }
    }

    void ICyclicBrush.FireOnChanged()
    {
        // Simple loop detection to avoid stack overflow in cyclic VisualBrush
        // scenarios. This fix is only aimed at mitigating a very common 
        // VisualBrush scenario. 

        var canEnter = Enter();

        if (canEnter)
            try
            {
                _isCacheDirty = true;
                FireChanged();

                // Register brush's visual tree for Render().
                RegisterForAsyncRenderForCyclicBrush();
            }
            finally
            {
                Exit();
            }
    }

    void ICyclicBrush.RenderForCyclicBrush(DUCE.Channel channel, bool skipChannelCheck)
    {
        var vVisual = Visual;

        // The Visual may have been registered for an asynchronous render, but may have been
        // disconnected from the VisualBrush since then.  If so, don't bother to render here, if
        // the Visual is visible it will be rendered elsewhere.
        if (vVisual != null && vVisual.CheckFlagsAnd(VisualFlags.NodeIsCyclicBrushRoot))
        {
            // 1) Prepare the visual for rendering.
            //
            // Updates bounding boxes.
            //

            vVisual.Precompute();


            // 2) Prepare the render context.
            //

            RenderContext rc = new();

            rc.Initialize(channel, DUCE.ResourceHandle.Null);


            // 3) Compile the scene.

            if (channel.IsConnected)
                vVisual.Render(rc, 0);
            else
                // We can issue the release here instead of putting it in queue
                // since we are already in Render walk.
                ((DUCE.IResource)vVisual).ReleaseOnChannel(channel);
        }

        _isAsyncRenderRegistered = false;
    }

    private void RegisterForAsyncRenderForCyclicBrush()
    {
        if (this is DUCE.IResource resource)
            if (Dispatcher != null && !_isAsyncRenderRegistered)
            {
                var mediaContext = MediaContext.From(Dispatcher);

                //
                // Only register for a deferred render if this visual brush
                // is actually on the channel.
                //
                if (!resource.GetHandle(mediaContext.Channel).IsNull)
                {
                    // Add this handler to this event means that the handler will be
                    // called on the next UIThread render for this Dispatcher.
                    var cyclicBrush = this as ICyclicBrush;
                    mediaContext.ResourcesUpdated += cyclicBrush.RenderForCyclicBrush;
                    _isAsyncRenderRegistered = true;
                }
            }
    }


    // Implement functions used to addref and release resources in codegen that need
    // to be specialized for Visual which doesn't implement DUCE.IResource
    internal void AddRefResource(Visual visual, DUCE.Channel channel)
    {
        visual?.AddRefOnChannelForCyclicBrush(this, channel);
    }

    internal void ReleaseResource(Visual visual, DUCE.Channel channel)
    {
        visual?.ReleaseOnChannelForCyclicBrush(this, channel);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.IsAValueChange || e.IsASubPropertyChange)
            if (e.Property == VisualProperty || e.Property == AutoLayoutContentProperty)
                // Should we initiate a layout on this Visual?
                // Yes, if AutoLayoutContent is true and if the Visual is a UIElement not already in
                // another tree (i.e. the parent is null) or its not the hwnd root.
                if (AutoLayoutContent)
                {
                    Debug.Assert(!_pendingLayout);

                    if (Visual is UIElement element
                        &&
                        ((VisualTreeHelper.GetParent(element) == null && !element.IsRootElement)
                         || VisualTreeHelper.GetParent(element) is Visual3D))
                    {
                        //
                        // We need 2 ways of initiating layout on the VisualBrush root.
                        // 1. We add a handler such that when the layout is done for the
                        // main tree and LayoutUpdated is fired, then we do layout for the
                        // VisualBrush tree.
                        // However, this can fail in the case where the main tree is composed
                        // of just Visuals and never does layout nor fires LayoutUpdated. So
                        // we also need the following approach.
                        // 2. We do a BeginInvoke to start layout on the Visual. This approach 
                        // alone, also falls short in the scenario where if we are already in 
                        // MediaContext.DoWork() then we will do layout (for main tree), then look
                        // at Loaded callbacks, then render, and then finally the Dispather will 
                        // fire us for layout. So during loaded callbacks we would not have done
                        // layout on the VisualBrush tree.
                        //
                        // Depending upon which of the two layout passes comes first, we cancel
                        // the other layout pass.
                        //
                        element.LayoutUpdated += OnLayoutUpdated;
                        _DispatcherLayoutResult = Dispatcher.BeginInvoke(
                            DispatcherPriority.Normal,
                            new DispatcherOperationCallback(LayoutCallback),
                            element);
                        _pendingLayout = true;
                    }
                }
    }

    private void DoLayout(UIElement element)
    {
        Debug.Assert(element != null);

        var parent = VisualTreeHelper.GetParent(element);
        if (!element.IsRootElement
            && (parent == null || parent is Visual3D))
        {
            //
            // PropagateResumeLayout sets the LayoutSuspended flag to false if it were true.
            //
            UIElement.PropagateResumeLayout(null, element);
            element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            element.Arrange(new Rect(element.DesiredSize));
        }
    }

    private void OnLayoutUpdated(object sender, EventArgs args)
    {
        Debug.Assert(_pendingLayout);

        // Visual has to be a UIElement since the handler was added to it.
        var element = (UIElement)Visual;
        Debug.Assert(element != null);

        // Unregister for the event
        element.LayoutUpdated -= OnLayoutUpdated;
        _pendingLayout = false;

        //
        // Since we are in this function that means that layoutUpdated fired before 
        // Dispatcher.BeginInvoke fired. So we can abort the DispatcherOperation as
        // we will do the layout here.
        //
        Debug.Assert(_DispatcherLayoutResult != null);
        Debug.Assert(_DispatcherLayoutResult.Status == DispatcherOperationStatus.Pending);
        var abortStatus = _DispatcherLayoutResult.Abort();
        Debug.Assert(abortStatus);

        DoLayout(element);
    }


    private object LayoutCallback(object arg)
    {
        Debug.Assert(_pendingLayout);

        var element = arg as UIElement;
        Debug.Assert(element != null);

        //
        // Since we are in this function that means that Dispatcher.BeginInvoke fired
        // before LayoutUpdated fired. So we can remove the LayoutUpdated handler as
        // we will do the layout here.
        //
        element.LayoutUpdated -= OnLayoutUpdated;
        _pendingLayout = false;

        DoLayout(element);

        return null;
    }

    internal bool Enter()
    {
        if (_reentrancyFlag) return false;

        _reentrancyFlag = true;
        return true;
    }

    internal void Exit()
    {
        Debug.Assert(_reentrancyFlag); // Exit must be matched with Enter. See Enter comments.
        _reentrancyFlag = false;
    }

    protected override void GetContentBounds(out Rect contentBounds)
    {
        // Obtain the current visual's outer space bounding box. We return the outer space
        // bounding box because we want to have the bounding box of the Visual tree including 
        // transform/offset at the root.
        if (_isCacheDirty)
        {
            _bbox = Visual.CalculateSubgraphBoundsOuterSpace();
            _isCacheDirty = false;
        }

        contentBounds = _bbox;
    }
}