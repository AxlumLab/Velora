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

public sealed partial class MatrixTransform3D : Transform3D
{
    public static readonly DependencyProperty MatrixProperty;

    internal static Matrix3D s_Matrix = Matrix3D.Identity;


    internal DUCE.MultiChannelResource _duceResource;


    static MatrixTransform3D()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(MatrixTransform3D);
        MatrixProperty =
            RegisterProperty("Matrix",
                typeof(Matrix3D),
                typeofThis,
                Matrix3D.Identity,
                MatrixPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Matrix3D Matrix
    {
        get => (Matrix3D)GetValue(MatrixProperty);
        set => SetValueInternal(MatrixProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Matrix
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new MatrixTransform3D Clone()
    {
        return (MatrixTransform3D)base.Clone();
    }

    public new MatrixTransform3D CloneCurrentValue()
    {
        return (MatrixTransform3D)base.CloneCurrentValue();
    }


    private static void MatrixPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (MatrixTransform3D)d;


        target.PropertyChanged(MatrixProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new MatrixTransform3D();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Pack & send command packet
            DUCE.MILCMD_MATRIXTRANSFORM3D data;
            unsafe
            {
                data.Type = MILCMD.MilCmdMatrixTransform3D;
                data.Handle = _duceResource.GetHandle(channel);
                data.matrix = CompositionResourceManager.Matrix3DToD3DMATRIX(Matrix);

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_MATRIXTRANSFORM3D));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_MATRIXTRANSFORM3D))
        {
            AddRefOnChannelAnimations(channel);


            UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel)) ReleaseOnChannelAnimations(channel);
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