// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media.Media3D;

public sealed partial class MatrixCamera : Camera
{
    public static readonly DependencyProperty ViewMatrixProperty;
    public static readonly DependencyProperty ProjectionMatrixProperty;

    internal static Matrix3D s_ViewMatrix = Matrix3D.Identity;
    internal static Matrix3D s_ProjectionMatrix = Matrix3D.Identity;


    internal DUCE.MultiChannelResource _duceResource;


    static MatrixCamera()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(MatrixCamera);
        ViewMatrixProperty =
            RegisterProperty("ViewMatrix",
                typeof(Matrix3D),
                typeofThis,
                Matrix3D.Identity,
                ViewMatrixPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        ProjectionMatrixProperty =
            RegisterProperty("ProjectionMatrix",
                typeof(Matrix3D),
                typeofThis,
                Matrix3D.Identity,
                ProjectionMatrixPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Matrix3D ViewMatrix
    {
        get => (Matrix3D)GetValue(ViewMatrixProperty);
        set => SetValueInternal(ViewMatrixProperty, value);
    }

    public Matrix3D ProjectionMatrix
    {
        get => (Matrix3D)GetValue(ProjectionMatrixProperty);
        set => SetValueInternal(ProjectionMatrixProperty, value);
    }


    public new MatrixCamera Clone()
    {
        return (MatrixCamera)base.Clone();
    }

    public new MatrixCamera CloneCurrentValue()
    {
        return (MatrixCamera)base.CloneCurrentValue();
    }


    private static void ViewMatrixPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (MatrixCamera)d;


        target.PropertyChanged(ViewMatrixProperty);
    }

    private static void ProjectionMatrixPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (MatrixCamera)d;


        target.PropertyChanged(ProjectionMatrixProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new MatrixCamera();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vTransform = Transform;

            // Obtain handles for properties that implement DUCE.IResource
            DUCE.ResourceHandle hTransform;
            if (vTransform == null ||
                ReferenceEquals(vTransform, Transform3D.Identity)
               )
                hTransform = DUCE.ResourceHandle.Null;
            else
                hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);

            // Pack & send command packet
            DUCE.MILCMD_MATRIXCAMERA data;
            unsafe
            {
                data.Type = MILCMD.MilCmdMatrixCamera;
                data.Handle = _duceResource.GetHandle(channel);
                data.htransform = hTransform;
                data.viewMatrix = CompositionResourceManager.Matrix3DToD3DMATRIX(ViewMatrix);
                data.projectionMatrix = CompositionResourceManager.Matrix3DToD3DMATRIX(ProjectionMatrix);

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_MATRIXCAMERA));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_MATRIXCAMERA))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);

            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).ReleaseOnChannel(channel);

            ReleaseOnChannelAnimations(channel);
        }
    }

    internal override DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetHandle(channel);
    }

    internal override int GetChannelCountCore()
    {
        // must already be in composition lock here
        return _duceResource.GetChannelCount();
    }

    internal override DUCE.Channel GetChannelCore(int index)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetChannel(index);
    }
}