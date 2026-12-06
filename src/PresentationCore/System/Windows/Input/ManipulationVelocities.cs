// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

namespace System.Windows.Input;

public class ManipulationVelocities
{
    public ManipulationVelocities(Vector linearVelocity, double angularVelocity, Vector expansionVelocity)
    {
        LinearVelocity = linearVelocity;
        AngularVelocity = angularVelocity;
        ExpansionVelocity = expansionVelocity;
    }

    public Vector LinearVelocity { get; private set; }

    public double AngularVelocity { get; private set; }

    public Vector ExpansionVelocity { get; private set; }
}