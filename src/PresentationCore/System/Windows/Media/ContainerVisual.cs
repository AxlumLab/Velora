// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//              Created it.

using System.ComponentModel;
using System.Windows.Media.Effects;
using MS.Internal.Media;

namespace System.Windows.Media;

public class ContainerVisual : Visual
{
    private readonly VisualCollection _children;

    public ContainerVisual()
    {
        _children = new VisualCollection(this);
    }


    public VisualCollection Children
    {
        get
        {
            VerifyAPIReadOnly();

            return _children;
        }
    }

    public DependencyObject Parent => VisualParent;

    public Geometry Clip
    {
        get => VisualClip;
        set => VisualClip = value;
    }

    public double Opacity
    {
        get => VisualOpacity;
        set => VisualOpacity = value;
    }

    public Brush OpacityMask
    {
        get => VisualOpacityMask;
        set => VisualOpacityMask = value;
    }

    public CacheMode CacheMode
    {
        get => VisualCacheMode;
        set => VisualCacheMode = value;
    }

    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public BitmapEffect BitmapEffect
    {
        get => VisualBitmapEffect;
        set => VisualBitmapEffect = value;
    }


    [Obsolete(VisualTreeUtils.BitmapEffectObsoleteMessage)]
    public BitmapEffectInput BitmapEffectInput
    {
        get => VisualBitmapEffectInput;
        set => VisualBitmapEffectInput = value;
    }


    public Effect Effect
    {
        get => VisualEffect;
        set => VisualEffect = value;
    }

    [DefaultValue(null)]
    public DoubleCollection XSnappingGuidelines
    {
        get => VisualXSnappingGuidelines;
        set => VisualXSnappingGuidelines = value;
    }

    [DefaultValue(null)]
    public DoubleCollection YSnappingGuidelines
    {
        get => VisualYSnappingGuidelines;
        set => VisualYSnappingGuidelines = value;
    }

    public Rect ContentBounds => VisualContentBounds;

    public Transform Transform
    {
        get => VisualTransform;
        set => VisualTransform = value;
    }


    public Vector Offset
    {
        get => VisualOffset;
        set => VisualOffset = value;
    }

    public Rect DescendantBounds => VisualDescendantBounds;

    protected sealed override int VisualChildrenCount => _children.Count;

    public new HitTestResult HitTest(Point point)
    {
        return base.HitTest(point);
    }

    public new void HitTest(HitTestFilterCallback filterCallback, HitTestResultCallback resultCallback,
        HitTestParameters hitTestParameters)
    {
        base.HitTest(filterCallback, resultCallback, hitTestParameters);
    }


    protected sealed override Visual GetVisualChild(int index)
    {
        //VisualCollection does the range check for index
        return _children[index];
    }
}