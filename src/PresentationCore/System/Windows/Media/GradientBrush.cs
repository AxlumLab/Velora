// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of GradientBrush.
//              The GradientBrush is an abstract class of Brushes which describes
//              a way to fill a region by a gradient.  Derived classes describe different
//              ways of interpreting gradient stops.
//
//

using System.Windows.Markup;

namespace System.Windows.Media;

[ContentProperty("GradientStops")]
public abstract partial class GradientBrush : Brush
{
    protected GradientBrush()
    {
    }

    protected GradientBrush(GradientStopCollection gradientStopCollection)
    {
        GradientStops = gradientStopCollection;
    }
}