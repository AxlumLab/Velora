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

public sealed partial class SpecularMaterial : Material
{
    internal const double c_SpecularPower = 40.0;


    public static readonly DependencyProperty ColorProperty;
    public static readonly DependencyProperty BrushProperty;
    public static readonly DependencyProperty SpecularPowerProperty;

    internal static Color s_Color = Colors.White;
    internal static Brush s_Brush = null;


    internal DUCE.MultiChannelResource _duceResource;


    static SpecularMaterial()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Brush == null || s_Brush.IsFrozen,
            "Detected context bound default value SpecularMaterial.s_Brush (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(SpecularMaterial);
        ColorProperty =
            RegisterProperty("Color",
                typeof(Color),
                typeofThis,
                Colors.White,
                ColorPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        BrushProperty =
            RegisterProperty("Brush",
                typeof(Brush),
                typeofThis,
                null,
                BrushPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        SpecularPowerProperty =
            RegisterProperty("SpecularPower",
                typeof(double),
                typeofThis,
                40.0,
                SpecularPowerPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValueInternal(ColorProperty, value);
    }

    public Brush Brush
    {
        get => (Brush)GetValue(BrushProperty);
        set => SetValueInternal(BrushProperty, value);
    }

    public double SpecularPower
    {
        get => (double)GetValue(SpecularPowerProperty);
        set => SetValueInternal(SpecularPowerProperty, value);
    }


    //
    //  This property finds the correct initial size for the _effectiveValues store on the
    //  current DependencyObject as a performance optimization
    //
    //  This includes:
    //    Brush
    //
    internal override int EffectiveValuesInitialSize => 1;


    public new SpecularMaterial Clone()
    {
        return (SpecularMaterial)base.Clone();
    }

    public new SpecularMaterial CloneCurrentValue()
    {
        return (SpecularMaterial)base.CloneCurrentValue();
    }


    private static void ColorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (SpecularMaterial)d;


        target.PropertyChanged(ColorProperty);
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


        var target = (SpecularMaterial)d;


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

    private static void SpecularPowerPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (SpecularMaterial)d;


        target.PropertyChanged(SpecularPowerProperty);
    }


    protected override Freezable CreateInstanceCore()
    {
        return new SpecularMaterial();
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

            // Obtain handles for properties that implement DUCE.IResource
            var hBrush = vBrush != null ? ((DUCE.IResource)vBrush).GetHandle(channel) : DUCE.ResourceHandle.Null;

            // Pack & send command packet
            DUCE.MILCMD_SPECULARMATERIAL data;
            unsafe
            {
                data.Type = MILCMD.MilCmdSpecularMaterial;
                data.Handle = _duceResource.GetHandle(channel);
                data.color = CompositionResourceManager.ColorToMilColorF(Color);
                data.hbrush = hBrush;
                data.specularPower = SpecularPower;

                // Send packed command structure
                channel.SendCommand(
                    (byte*)&data,
                    sizeof(DUCE.MILCMD_SPECULARMATERIAL));
            }
        }
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_SPECULARMATERIAL))
        {
            var vBrush = Brush;
            if (vBrush != null) ((DUCE.IResource)vBrush).AddRefOnChannel(channel);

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
            var vBrush = Brush;
            if (vBrush != null) ((DUCE.IResource)vBrush).ReleaseOnChannel(channel);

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