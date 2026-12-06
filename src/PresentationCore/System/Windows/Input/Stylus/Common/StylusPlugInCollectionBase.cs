// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input.StylusPointer;
using System.Windows.Input.StylusWisp;

namespace System.Windows.Input.StylusPlugIns;

internal abstract class StylusPlugInCollectionBase
{
    internal StylusPlugInCollection Wrapper { get; private set; }

    internal abstract bool IsActiveForInput { get; }

    internal abstract object SyncRoot { get; }

    internal static StylusPlugInCollectionBase Create(StylusPlugInCollection wrapper)
    {
        StylusPlugInCollectionBase instance;

        if (StylusLogic.IsPointerStackEnabled)
            instance = new PointerStylusPlugInCollection();
        else
            instance = new WispStylusPlugInCollection();

        instance.Wrapper = wrapper;

        return instance;
    }


    internal abstract void UpdateState(UIElement element);

    internal abstract void Unhook();
}