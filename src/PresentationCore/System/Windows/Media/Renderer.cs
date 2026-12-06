// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      Though called "Renderer", this is used only for the 'rendering
//      to a BitmapImage' case, and not when rendering to an HwndTarget.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

internal static class Renderer
{
    public static void Render(
        IntPtr pRenderTarget,
        DUCE.Channel channel,
        Visual visual,
        int width,
        int height,
        double dpiX,
        double dpiY)
    {
        Render(pRenderTarget, channel, visual, width, height, dpiX, dpiY, Matrix.Identity, Rect.Empty);
    }

    internal static void Render(
        IntPtr pRenderTarget,
        DUCE.Channel channel,
        Visual visual,
        int width,
        int height,
        double dpiX,
        double dpiY,
        Matrix worldTransform,
        Rect windowClip
    )
    {
        DUCE.Resource target =
            new();
        DUCE.Resource root =
            new();

        var targetHandle = DUCE.ResourceHandle.Null;
        var rootHandle = DUCE.ResourceHandle.Null;

        Matrix deviceTransform = new(
            dpiX * (1.0 / 96.0), 0,
            0, dpiY * (1.0 / 96.0),
            0, 0);

        deviceTransform = worldTransform * deviceTransform;
        MatrixTransform mtDeviceTransform = new(deviceTransform);

        var deviceTransformHandle =
            ((DUCE.IResource)mtDeviceTransform).AddRefOnChannel(channel);


        try
        {
            //   Create the composition target and root visual resources.

            target.CreateOrAddRefOnChannel(target, channel, DUCE.ResourceType.TYPE_GENERICRENDERTARGET);
            targetHandle = target.Handle;

            DUCE.CompositionTarget.PrintInitialize(
                targetHandle,
                pRenderTarget,
                width,
                height,
                channel);

            root.CreateOrAddRefOnChannel(root, channel, DUCE.ResourceType.TYPE_VISUAL);
            rootHandle = root.Handle;

            DUCE.CompositionNode.SetTransform(
                rootHandle,
                deviceTransformHandle,
                channel);

            DUCE.CompositionTarget.SetRoot(
                targetHandle,
                rootHandle,
                channel);

            channel.CloseBatch();
            channel.Commit();


            //   Render the freshly created target.

            RenderContext renderContext = new();

            renderContext.Initialize(channel, rootHandle);

            visual.Precompute();

            visual.Render(renderContext, 0);

            //   Flush the channel and present the composition target.

            channel.CloseBatch();
            channel.Commit();
            channel.Present();

            var mediaContext = MediaContext.CurrentMediaContext;
            mediaContext.NotifySyncChannelMessage(channel);
        }
        finally
        {
            //   Clean up and release the root visual.

            if (!rootHandle.IsNull)
            {
                DUCE.CompositionNode.RemoveAllChildren(
                    rootHandle,
                    channel);

                ((DUCE.IResource)visual).ReleaseOnChannel(channel);

                root.ReleaseOnChannel(channel);
            }


            //   Release the world transform.

            if (!deviceTransformHandle.IsNull) ((DUCE.IResource)mtDeviceTransform).ReleaseOnChannel(channel);


            //   Clean up and release the composition target.

            if (!targetHandle.IsNull)
            {
                DUCE.CompositionTarget.SetRoot(
                    targetHandle,
                    DUCE.ResourceHandle.Null,
                    channel);

                target.ReleaseOnChannel(channel);
            }

            //   Flush the channel and present the composition target.

            channel.CloseBatch();
            channel.Commit();
            channel.Present();

            var mediaContext = MediaContext.CurrentMediaContext;
            mediaContext.NotifySyncChannelMessage(channel);
        }
    }
}