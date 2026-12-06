// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
// Implementation of Path shape element.
//

using System.Windows.Media;
using MS.Internal.PresentationFramework;

namespace System.Windows.Shapes;

public sealed class Path : Shape
{
    [CommonDependencyProperty] public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        "Data",
        typeof(Geometry),
        typeof(Path),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        null);

    public Geometry Data
    {
        get => (Geometry)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }


    protected override Geometry DefiningGeometry
    {
        get
        {
            var data = Data;

            data ??= Geometry.Empty;

            return data;
        }
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 13;
}