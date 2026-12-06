// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Composition;

namespace System.Windows.Media;

public sealed partial class MatrixTransform : Transform
{
    public static readonly DependencyProperty MatrixProperty;

    internal static Matrix s_Matrix = new();


    internal DUCE.MultiChannelResource _duceResource;


    static MatrixTransform()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.


        // Initializations
        var typeofThis = typeof(MatrixTransform);
        MatrixProperty =
            RegisterProperty("Matrix",
                typeof(Matrix),
                typeofThis,
                new Matrix(),
                MatrixPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
    }


    public Matrix Matrix
    {
        get => (Matrix)GetValue(MatrixProperty);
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


    public new MatrixTransform Clone()
    {
        return (MatrixTransform)base.Clone();
    }

    public new MatrixTransform CloneCurrentValue()
    {
        return (MatrixTransform)base.CloneCurrentValue();
    }


    private static void MatrixPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (MatrixTransform)d;


        target.PropertyChanged(MatrixProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new MatrixTransform();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Obtain handles for animated properties
            var hMatrixAnimations = GetAnimationResourceHandle(MatrixProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_MATRIXTRANSFORM data;
            unsafe
            {
                data.Type = MILCMD.MilCmdMatrixTransform;
                data.Handle = _duceResource.GetHandle(channel);
                if (hMatrixAnimations.IsNull) data.Matrix = CompositionResourceManager.MatrixToMilMatrix3x2D(Matrix);
                data.hMatrixAnimations = hMatrixAnimations;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_MATRIXTRANSFORM));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_MATRIXTRANSFORM))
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