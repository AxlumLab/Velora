// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;

namespace System.Windows.Media;

public sealed partial class Pen : Animatable, DUCE.IResource
{
    internal const double c_Thickness = 1.0;
    internal const PenLineCap c_StartLineCap = PenLineCap.Flat;
    internal const PenLineCap c_EndLineCap = PenLineCap.Flat;
    internal const PenLineCap c_DashCap = PenLineCap.Square;
    internal const PenLineJoin c_LineJoin = PenLineJoin.Miter;
    internal const double c_MiterLimit = 10.0;


    public static readonly DependencyProperty BrushProperty;
    public static readonly DependencyProperty ThicknessProperty;
    public static readonly DependencyProperty StartLineCapProperty;
    public static readonly DependencyProperty EndLineCapProperty;
    public static readonly DependencyProperty DashCapProperty;
    public static readonly DependencyProperty LineJoinProperty;
    public static readonly DependencyProperty MiterLimitProperty;
    public static readonly DependencyProperty DashStyleProperty;
    internal static DashStyle s_DashStyle = DashStyles.Solid;


    internal DUCE.MultiChannelResource _duceResource;


    static Pen()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_DashStyle == null || s_DashStyle.IsFrozen,
            "Detected context bound default value Pen.s_DashStyle (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(Pen);
        BrushProperty =
            RegisterProperty("Brush",
                typeof(Brush),
                typeofThis,
                null,
                BrushPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        ThicknessProperty =
            RegisterProperty("Thickness",
                typeof(double),
                typeofThis,
                1.0,
                ThicknessPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        StartLineCapProperty =
            RegisterProperty("StartLineCap",
                typeof(PenLineCap),
                typeofThis,
                PenLineCap.Flat,
                StartLineCapPropertyChanged,
                ValidateEnums.IsPenLineCapValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        EndLineCapProperty =
            RegisterProperty("EndLineCap",
                typeof(PenLineCap),
                typeofThis,
                PenLineCap.Flat,
                EndLineCapPropertyChanged,
                ValidateEnums.IsPenLineCapValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        DashCapProperty =
            RegisterProperty("DashCap",
                typeof(PenLineCap),
                typeofThis,
                PenLineCap.Square,
                DashCapPropertyChanged,
                ValidateEnums.IsPenLineCapValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        LineJoinProperty =
            RegisterProperty("LineJoin",
                typeof(PenLineJoin),
                typeofThis,
                PenLineJoin.Miter,
                LineJoinPropertyChanged,
                ValidateEnums.IsPenLineJoinValid,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        MiterLimitProperty =
            RegisterProperty("MiterLimit",
                typeof(double),
                typeofThis,
                10.0,
                MiterLimitPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        DashStyleProperty =
            RegisterProperty("DashStyle",
                typeof(DashStyle),
                typeofThis,
                DashStyles.Solid,
                DashStylePropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Brush Brush
    {
        get => (Brush)GetValue(BrushProperty);
        set => SetValueInternal(BrushProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValueInternal(ThicknessProperty, value);
    }

    public PenLineCap StartLineCap
    {
        get => (PenLineCap)GetValue(StartLineCapProperty);
        set => SetValueInternal(StartLineCapProperty, value);
    }

    public PenLineCap EndLineCap
    {
        get => (PenLineCap)GetValue(EndLineCapProperty);
        set => SetValueInternal(EndLineCapProperty, value);
    }

    public PenLineCap DashCap
    {
        get => (PenLineCap)GetValue(DashCapProperty);
        set => SetValueInternal(DashCapProperty, value);
    }

    public PenLineJoin LineJoin
    {
        get => (PenLineJoin)GetValue(LineJoinProperty);
        set => SetValueInternal(LineJoinProperty, value);
    }

    public double MiterLimit
    {
        get => (double)GetValue(MiterLimitProperty);
        set => SetValueInternal(MiterLimitProperty, value);
    }

    public DashStyle DashStyle
    {
        get => (DashStyle)GetValue(DashStyleProperty);
        set => SetValueInternal(DashStyleProperty, value);
    }

    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_PEN))
            {
                var vBrush = Brush;
                if (vBrush != null) ((DUCE.IResource)vBrush).AddRefOnChannel(channel);
                var vDashStyle = DashStyle;
                if (vDashStyle != null) ((DUCE.IResource)vDashStyle).AddRefOnChannel(channel);

                AddRefOnChannelAnimations(channel);


                UpdateResource(channel, true /* skip "on channel" check - we already know that we're on channel */);
            }

            return _duceResource.GetHandle(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            Debug.Assert(_duceResource.IsOnChannel(channel));

            if (_duceResource.ReleaseOnChannel(channel))
            {
                var vBrush = Brush;
                if (vBrush != null) ((DUCE.IResource)vBrush).ReleaseOnChannel(channel);
                var vDashStyle = DashStyle;
                if (vDashStyle != null) ((DUCE.IResource)vDashStyle).ReleaseOnChannel(channel);

                ReleaseOnChannelAnimations(channel);
            }
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        DUCE.ResourceHandle h;
        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            h = _duceResource.GetHandle(channel);
        }

        return h;
    }

    int DUCE.IResource.GetChannelCount()
    {
        // must already be in composition lock here
        return _duceResource.GetChannelCount();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        // in a lock already
        return _duceResource.GetChannel(index);
    }


    public new Pen Clone()
    {
        return (Pen)base.Clone();
    }

    public new Pen CloneCurrentValue()
    {
        return (Pen)base.CloneCurrentValue();
    }


    private static void BrushPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        var target = (Pen)d;


        var oldV = (Brush)e.OldValue;
        var newV = (Brush)e.NewValue;
        var dispatcher = target.Dispatcher;

        if (dispatcher != null)
        {
            var targetResource = (DUCE.IResource)target;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);
                    target.ReleaseResource(oldV, channel);
                    target.AddRefResource(newV, channel);
                }
            }
        }

        target.PropertyChanged(BrushProperty);
    }

    private static void ThicknessPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (Pen)d;


        target.PropertyChanged(ThicknessProperty);
    }

    private static void StartLineCapPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (Pen)d;


        target.PropertyChanged(StartLineCapProperty);
    }

    private static void EndLineCapPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (Pen)d;


        target.PropertyChanged(EndLineCapProperty);
    }

    private static void DashCapPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (Pen)d;


        target.PropertyChanged(DashCapProperty);
    }

    private static void LineJoinPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (Pen)d;


        target.PropertyChanged(LineJoinProperty);
    }

    private static void MiterLimitPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (Pen)d;


        target.PropertyChanged(MiterLimitProperty);
    }

    private static void DashStylePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The first change to the default value of a mutable collection property (e.g. GeometryGroup.Children) 
        // will promote the property value from a default value to a local value. This is technically a sub-property 
        // change because the collection was changed and not a new collection set (GeometryGroup.Children.
        // Add versus GeometryGroup.Children = myNewChildrenCollection). However, we never marshalled 
        // the default value to the compositor. If the property changes from a default value, the new local value 
        // needs to be marshalled to the compositor. We detect this scenario with the second condition 
        // e.OldValueSource != e.NewValueSource. Specifically in this scenario the OldValueSource will be 
        // Default and the NewValueSource will be Local.
        if (e.IsASubPropertyChange &&
            e.OldValueSource == e.NewValueSource)
            return;


        var target = (Pen)d;


        var oldV = (DashStyle)e.OldValue;
        var newV = (DashStyle)e.NewValue;
        var dispatcher = target.Dispatcher;

        if (dispatcher != null)
        {
            var targetResource = (DUCE.IResource)target;
            using (CompositionEngineLock.Acquire())
            {
                var channelCount = targetResource.GetChannelCount();

                for (var channelIndex = 0; channelIndex < channelCount; channelIndex++)
                {
                    var channel = targetResource.GetChannel(channelIndex);
                    Debug.Assert(!channel.IsOutOfBandChannel);
                    Debug.Assert(!targetResource.GetHandle(channel).IsNull);
                    target.ReleaseResource(oldV, channel);
                    target.AddRefResource(newV, channel);
                }
            }
        }

        target.PropertyChanged(DashStyleProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new Pen();
    }


    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
        {
            base.UpdateResource(channel, skipOnChannelCheck);

            // Read values of properties into local variables
            var vBrush = Brush;
            var vDashStyle = DashStyle;

            // Obtain handles for properties that implement DUCE.IResource
            var hBrush = vBrush != null ? ((DUCE.IResource)vBrush).GetHandle(channel) : DUCE.ResourceHandle.Null;
            var hDashStyle = vDashStyle != null
                ? ((DUCE.IResource)vDashStyle).GetHandle(channel)
                : DUCE.ResourceHandle.Null;

            // Obtain handles for animated properties
            var hThicknessAnimations = GetAnimationResourceHandle(ThicknessProperty, channel);

            // Pack & send command packet
            DUCE.MILCMD_PEN data;
            unsafe
            {
                data.Type = MILCMD.MilCmdPen;
                data.Handle = _duceResource.GetHandle(channel);
                data.hBrush = hBrush;
                if (hThicknessAnimations.IsNull) data.Thickness = Thickness;
                data.hThicknessAnimations = hThicknessAnimations;
                data.StartLineCap = StartLineCap;
                data.EndLineCap = EndLineCap;
                data.DashCap = DashCap;
                data.LineJoin = LineJoin;
                data.MiterLimit = MiterLimit;
                data.hDashStyle = hDashStyle;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_PEN));
            }
        }
    }
}