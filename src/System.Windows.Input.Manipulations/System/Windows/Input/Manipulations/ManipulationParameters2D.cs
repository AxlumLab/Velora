// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input.Manipulations
{
    public abstract class ManipulationParameters2D
    {
        internal ManipulationParameters2D()
        {
        }

        internal abstract void Set(ManipulationProcessor2D processor);
    }
}