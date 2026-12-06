// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public class ManipulationPivot
{
    public ManipulationPivot()
    {
    }

    public ManipulationPivot(Point center, double radius)
    {
        Center = center;
        Radius = radius;
    }

    public Point Center { get; set; }

    public double Radius { get; set; }
}