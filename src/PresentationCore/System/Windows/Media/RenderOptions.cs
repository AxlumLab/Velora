// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      The RenderOptions class provides definitions of attached properties
//      which will control rendering.
//

using System.ComponentModel;
using System.Windows.Interop;
using MS.Win32.PresentationCore;

namespace System.Windows.Media;

public static class RenderOptions
{
    //
    // EdgeMode
    //

    public static readonly DependencyProperty EdgeModeProperty =
        DependencyProperty.RegisterAttached("EdgeMode",
            typeof(EdgeMode),
            typeof(RenderOptions),
            new UIPropertyMetadata(EdgeMode.Unspecified),
            ValidateEnums.IsEdgeModeValid);

    //
    // BitmapScaling
    // 

    public static readonly DependencyProperty BitmapScalingModeProperty =
        DependencyProperty.RegisterAttached("BitmapScalingMode",
            typeof(BitmapScalingMode),
            typeof(RenderOptions),
            new UIPropertyMetadata(BitmapScalingMode.Unspecified),
            ValidateEnums.IsBitmapScalingModeValid);

    //
    // ClearTypeHint
    // 

    public static readonly DependencyProperty ClearTypeHintProperty =
        DependencyProperty.RegisterAttached("ClearTypeHint",
            typeof(ClearTypeHint),
            typeof(RenderOptions),
            new UIPropertyMetadata(ClearTypeHint.Auto),
            ValidateEnums.IsClearTypeHintValid);

    //
    // CachingHint
    //

    public static readonly DependencyProperty CachingHintProperty =
        DependencyProperty.RegisterAttached("CachingHint",
            typeof(CachingHint),
            typeof(RenderOptions),
            new UIPropertyMetadata(CachingHint.Unspecified),
            ValidateEnums.IsCachingHintValid);

    //
    // CacheInvalidationThresholdMinimum
    //

    public static readonly DependencyProperty CacheInvalidationThresholdMinimumProperty =
        DependencyProperty.RegisterAttached("CacheInvalidationThresholdMinimum",
            typeof(double),
            typeof(RenderOptions),
            new UIPropertyMetadata(0.707),
            null);

    //
    // CacheInvalidationThresholdMaximum
    //

    public static readonly DependencyProperty CacheInvalidationThresholdMaximumProperty =
        DependencyProperty.RegisterAttached("CacheInvalidationThresholdMaximum",
            typeof(double),
            typeof(RenderOptions),
            new UIPropertyMetadata(1.414),
            null);

    public static RenderMode ProcessRenderMode
    {
        get =>
            UnsafeNativeMethods.MilCoreApi.RenderOptions_IsSoftwareRenderingForcedForProcess()
                ? RenderMode.SoftwareOnly
                : RenderMode.Default;

        set
        {
            if (value is not RenderMode.Default and not RenderMode.SoftwareOnly)
                throw new InvalidEnumArgumentException("value", (int)value, typeof(RenderMode));

            UnsafeNativeMethods.MilCoreApi.RenderOptions_ForceSoftwareRenderingModeForProcess(
                value == RenderMode.SoftwareOnly
            );
        }
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static EdgeMode GetEdgeMode(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (EdgeMode)target.GetValue(EdgeModeProperty);
    }

    public static void SetEdgeMode(DependencyObject target, EdgeMode edgeMode)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(EdgeModeProperty, edgeMode);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static BitmapScalingMode GetBitmapScalingMode(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (BitmapScalingMode)target.GetValue(BitmapScalingModeProperty);
    }

    public static void SetBitmapScalingMode(DependencyObject target, BitmapScalingMode bitmapScalingMode)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(BitmapScalingModeProperty, bitmapScalingMode);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static ClearTypeHint GetClearTypeHint(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (ClearTypeHint)target.GetValue(ClearTypeHintProperty);
    }

    public static void SetClearTypeHint(DependencyObject target, ClearTypeHint clearTypeHint)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(ClearTypeHintProperty, clearTypeHint);
    }

    [AttachedPropertyBrowsableForType(typeof(TileBrush))]
    public static CachingHint GetCachingHint(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (CachingHint)target.GetValue(CachingHintProperty);
    }

    public static void SetCachingHint(DependencyObject target, CachingHint cachingHint)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(CachingHintProperty, cachingHint);
    }

    [AttachedPropertyBrowsableForType(typeof(TileBrush))]
    public static double GetCacheInvalidationThresholdMinimum(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (double)target.GetValue(CacheInvalidationThresholdMinimumProperty);
    }

    public static void SetCacheInvalidationThresholdMinimum(DependencyObject target,
        double cacheInvalidationThresholdMinimum)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(CacheInvalidationThresholdMinimumProperty, cacheInvalidationThresholdMinimum);
    }

    [AttachedPropertyBrowsableForType(typeof(TileBrush))]
    public static double GetCacheInvalidationThresholdMaximum(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (double)target.GetValue(CacheInvalidationThresholdMaximumProperty);
    }

    public static void SetCacheInvalidationThresholdMaximum(DependencyObject target,
        double cacheInvalidationThresholdMaximum)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(CacheInvalidationThresholdMaximumProperty, cacheInvalidationThresholdMaximum);
    }
}