// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public class ManipulationDelta
{
    public ManipulationDelta(Vector translation, double rotation, Vector scale, Vector expansion)
    {
        Translation = translation;
        Rotation = rotation;
        Scale = scale;
        Expansion = expansion;
    }

    public Vector Translation { get; private set; }

    public double Rotation { get; private set; }

    public Vector Scale { get; private set; }

    public Vector Expansion { get; private set; }
}