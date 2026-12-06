// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using System.Windows.Media.Composition;
using System.Windows.Media.Converters;

namespace System.Windows.Media;

[TypeConverter(typeof(BrushConverter))]
[ValueSerializer(typeof(BrushValueSerializer))] // Used by MarkupWriter
public abstract partial class Brush : Animatable, IFormattable, DUCE.IResource
{
    internal const double c_Opacity = 1.0;


    public static readonly DependencyProperty OpacityProperty;
    public static readonly DependencyProperty TransformProperty;
    public static readonly DependencyProperty RelativeTransformProperty;
    internal static Transform s_Transform = Transform.Identity;
    internal static Transform s_RelativeTransform = Transform.Identity;


    static Brush()
    {
        // We check our static default fields which are of type Freezable
        // to make sure that they are not mutable, otherwise we will throw
        // if these get touched by more than one thread in the lifetime
        // of your app.
        Debug.Assert(s_Transform == null || s_Transform.IsFrozen,
            "Detected context bound default value Brush.s_Transform (See OS Bug #947272).");


        Debug.Assert(s_RelativeTransform == null || s_RelativeTransform.IsFrozen,
            "Detected context bound default value Brush.s_RelativeTransform (See OS Bug #947272).");


        // Initializations
        var typeofThis = typeof(Brush);
        OpacityProperty =
            RegisterProperty("Opacity",
                typeof(double),
                typeofThis,
                1.0,
                OpacityPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ true,
                /* coerceValueCallback */ null);
        TransformProperty =
            RegisterProperty("Transform",
                typeof(Transform),
                typeofThis,
                Transform.Identity,
                TransformPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
        RelativeTransformProperty =
            RegisterProperty("RelativeTransform",
                typeof(Transform),
                typeofThis,
                Transform.Identity,
                RelativeTransformPropertyChanged,
                null,
                /* isIndependentlyAnimated  = */ false,
                /* coerceValueCallback */ null);
    }


    public double Opacity
    {
        get => (double)GetValue(OpacityProperty);
        set => SetValueInternal(OpacityProperty, value);
    }

    public Transform Transform
    {
        get => (Transform)GetValue(TransformProperty);
        set => SetValueInternal(TransformProperty, value);
    }

    public Transform RelativeTransform
    {
        get => (Transform)GetValue(RelativeTransformProperty);
        set => SetValueInternal(RelativeTransformProperty, value);
    }

    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(format, provider);
    }

    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            return AddRefOnChannelCore(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            ReleaseOnChannelCore(channel);
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        DUCE.ResourceHandle handle;

        using (CompositionEngineLock.Acquire())
        {
            handle = GetHandleCore(channel);
        }

        return handle;
    }

    int DUCE.IResource.GetChannelCount()
    {
        // must already be in composition lock here
        return GetChannelCountCore();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        // must already be in composition lock here
        return GetChannelCore(index);
    }


    public new Brush Clone()
    {
        return (Brush)base.Clone();
    }

    public new Brush CloneCurrentValue()
    {
        return (Brush)base.CloneCurrentValue();
    }


    private static void OpacityPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var target = (Brush)d;


        target.PropertyChanged(OpacityProperty);
    }

    private static void TransformPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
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


        var target = (Brush)d;


        var oldV = (Transform)e.OldValue;
        var newV = (Transform)e.NewValue;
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

        target.PropertyChanged(TransformProperty);
    }

    private static void RelativeTransformPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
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


        var target = (Brush)d;


        var oldV = (Transform)e.OldValue;
        var newV = (Transform)e.NewValue;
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

        target.PropertyChanged(RelativeTransformProperty);
    }


    internal abstract DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel);
    internal abstract void ReleaseOnChannelCore(DUCE.Channel channel);
    internal abstract DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel);
    internal abstract int GetChannelCountCore();
    internal abstract DUCE.Channel GetChannelCore(int index);


    public override string ToString()
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, null /* format provider */);
    }

    public string ToString(IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, provider);
    }

    internal virtual string ConvertToString(string format, IFormatProvider provider)
    {
        return base.ToString();
    }
}