// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Floater element. 
//

using System.ComponentModel;
using MS.Internal.PtsHost.UnsafeNativeMethods;

// PTS restrictions

namespace System.Windows.Documents;

public class Floater : AnchoredBlock
{
    public static readonly DependencyProperty HorizontalAlignmentProperty =
        FrameworkElement.HorizontalAlignmentProperty.AddOwner(
            typeof(Floater),
            new FrameworkPropertyMetadata(
                HorizontalAlignment.Stretch,
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty WidthProperty =
        DependencyProperty.Register(
            "Width",
            typeof(double),
            typeof(Floater),
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsValidWidth);


    static Floater()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Floater), new FrameworkPropertyMetadata(typeof(Floater)));
    }

    public Floater() : this(null, null)
    {
    }

    public Floater(Block childBlock) : this(childBlock, null)
    {
    }

    public Floater(Block childBlock, TextPointer insertionPosition) : base(childBlock, insertionPosition)
    {
    }

    public HorizontalAlignment HorizontalAlignment
    {
        get => (HorizontalAlignment)GetValue(HorizontalAlignmentProperty);
        set => SetValue(HorizontalAlignmentProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double Width
    {
        get => (double)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }


    private static bool IsValidWidth(object o)
    {
        var width = (double)o;
        double maxWidth = Math.Min(1000000, PTS.MaxPageSize);
        if (double.IsNaN(width))
            // Default value of width is NaN
            return true;
        if (width < 0 || width > maxWidth) return false;
        return true;
    }
}