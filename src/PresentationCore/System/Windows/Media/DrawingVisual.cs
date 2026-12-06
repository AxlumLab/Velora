// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

public class DrawingVisual : ContainerVisual
{
    // bbox in inner coordinate space. Note that this bbox does not
    // contain the childrens extent.
    private IDrawingContent _content;

    public DrawingGroup Drawing => GetDrawing();

    protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);

        if (_content != null)
            if (_content.HitTestPoint(hitTestParameters.HitPoint))
                return new PointHitTestResult(this, hitTestParameters.HitPoint);

        return null;
    }

    protected override GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);

        if (_content != null && GetHitTestBounds().IntersectsWith(hitTestParameters.Bounds))
        {
            IntersectionDetail intersectionDetail;

            intersectionDetail = _content.HitTestGeometry(hitTestParameters.InternalHitGeometry);
            Debug.Assert(intersectionDetail != IntersectionDetail.NotCalculated);

            if (intersectionDetail != IntersectionDetail.Empty)
                return new GeometryHitTestResult(this, intersectionDetail);
        }

        return null;
    }


    public DrawingContext RenderOpen()
    {
        VerifyAPIReadWrite();

        return new VisualDrawingContext(this);
    }

    internal override void RenderClose(IDrawingContent newContent)
    {
        IDrawingContent oldContent;

        //
        // First cleanup the old content and the state associate with this node
        // related to it's content.
        //

        oldContent = _content;
        _content = null;

        if (oldContent != null)
        {
            //
            // Remove the notification handlers.
            //

            oldContent.PropagateChangedHandler(ContentsChangedHandler, false);


            //
            // Disconnect the old content from this visual.
            //

            DisconnectAttachedResource(
                VisualProxyFlags.IsContentConnected,
                oldContent);
        }


        //
        // Prepare the new content.
        // 

        // Propagate notification handlers.
        newContent?.PropagateChangedHandler(ContentsChangedHandler, true);

        _content = newContent;


        //
        // Mark the visual dirty on all channels and propagate 
        // the flags up the parent chain.
        //

        SetFlagsOnAllChannels(true, VisualProxyFlags.IsContentDirty);

        PropagateFlags(
            this,
            VisualFlags.IsSubtreeDirtyForPrecompute,
            VisualProxyFlags.IsSubtreeDirtyForRender);
    }

    internal override void FreeContent(DUCE.Channel channel)
    {
        Debug.Assert(_proxy.IsOnChannel(channel));

        if (_content != null)
            if (CheckFlagsAnd(channel, VisualProxyFlags.IsContentConnected))
            {
                DUCE.CompositionNode.SetContent(
                    _proxy.GetHandle(channel),
                    DUCE.ResourceHandle.Null,
                    channel);

                SetFlags(
                    channel,
                    false,
                    VisualProxyFlags.IsContentConnected);

                _content.ReleaseOnChannel(channel);
            }

        // Call the base method too
        base.FreeContent(channel);
    }

    internal override Rect GetContentBounds()
    {
        if (_content != null)
        {
            var resultRect = Rect.Empty;
            var mediaContext = MediaContext.From(Dispatcher);
            var ctx = mediaContext.AcquireBoundsDrawingContextWalker();

            resultRect = _content.GetContentBounds(ctx);
            mediaContext.ReleaseBoundsDrawingContextWalker(ctx);

            return resultRect;
        }

        return Rect.Empty;
    }

    internal void WalkContent(DrawingContextWalker walker)
    {
        VerifyAPIReadOnly();

        _content?.WalkContent(walker);
    }

    internal override void RenderContent(RenderContext ctx, bool isOnChannel)
    {
        var channel = ctx.Channel;

        Debug.Assert(!CheckFlagsAnd(channel, VisualProxyFlags.IsContentConnected));
        Debug.Assert(_proxy.IsOnChannel(channel));


        //
        // Create the content on the channel.
        //

        if (_content != null)
        {
            DUCE.CompositionNode.SetContent(
                _proxy.GetHandle(channel),
                _content.AddRefOnChannel(channel),
                channel);

            SetFlags(
                channel,
                true,
                VisualProxyFlags.IsContentConnected);
        }
        else if (isOnChannel) /*_content == null*/
        {
            DUCE.CompositionNode.SetContent(
                _proxy.GetHandle(channel),
                DUCE.ResourceHandle.Null,
                channel);
        }
    }

    internal override DrawingGroup GetDrawing()
    {
        // Need to determine if Visual.Drawing should return mutable content    

        VerifyAPIReadOnly();

        DrawingGroup drawingGroupContent = null;

        // Convert our content to a DrawingGroup, if content exists
        if (_content != null) drawingGroupContent = DrawingServices.DrawingGroupFromRenderData((RenderData)_content);

        return drawingGroupContent;
    }
}