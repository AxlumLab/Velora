// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.ObjectModel;

namespace System.Windows.Input;

public class StylusButtonCollection : ReadOnlyCollection<StylusButton>
{
    internal StylusButtonCollection(StylusButton[] buttons)
        : base(new List<StylusButton>(buttons))
    {
    }

    internal StylusButtonCollection(List<StylusButton> buttons)
        : base(buttons)
    {
    }

    public StylusButton GetStylusButtonByGuid(Guid guid)
    {
        for (var x = 0; x < Count; x++)
            if (this[x].Guid == guid)
                return this[x];

        return null;
    }
}