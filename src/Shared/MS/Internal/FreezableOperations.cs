// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows;

namespace MS.Internal;

internal static class FreezableOperations
{
    internal static Freezable Clone(Freezable freezable)
    {
        if (freezable == null) return null;

        return freezable.Clone();
    }

    public static Freezable GetAsFrozen(Freezable freezable)
    {
        if (freezable == null) return null;

        return freezable.GetAsFrozen();
    }

    internal static Freezable GetAsFrozenIfPossible(Freezable freezable)
    {
        if (freezable == null) return null;

        if (freezable.CanFreeze) freezable = freezable.GetAsFrozen();

        return freezable;
    }

    internal static void PropagateChangedHandlers(
        Freezable oldValue,
        Freezable newValue,
        EventHandler changedHandler)
    {
        if (newValue != null && !newValue.IsFrozen) newValue.Changed += changedHandler;

        if (oldValue != null && !oldValue.IsFrozen) oldValue.Changed -= changedHandler;
    }
}