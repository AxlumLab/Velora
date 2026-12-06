// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  TargetType property and event setting base class.
*
*
\***************************************************************************/

namespace System.Windows;

[Localizability(LocalizationCategory.Ignore)]
public abstract class SetterBase
{
    // Derived

    internal SetterBase()
    {
    }

    public bool IsSealed { get; private set; }

    internal virtual void Seal()
    {
        IsSealed = true;
    }

    protected void CheckSealed()
    {
        if (IsSealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "SetterBase"));
    }
}