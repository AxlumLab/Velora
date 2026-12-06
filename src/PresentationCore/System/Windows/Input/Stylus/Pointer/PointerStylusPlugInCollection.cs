// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input.StylusPlugIns;

namespace System.Windows.Input.StylusPointer;

internal class PointerStylusPlugInCollection : StylusPlugInCollectionBase
{
    private PointerStylusPlugInManager _manager;

    internal override bool IsActiveForInput => _manager != null;

    internal override object SyncRoot => null;


    internal override void UpdateState(UIElement element)
    {
        var unhook = true;

        // See if we should be enabled
        if (element.IsVisible && element.IsEnabled && element.IsHitTestVisible)
        {
            var presentationSource = PresentationSource.CriticalFromVisual(element);

            if (presentationSource != null)
            {
                unhook = false;

                // Are we currently hooked up?  If not then hook up.
                if (_manager == null)
                {
                    _manager = StylusLogic.GetCurrentStylusLogicAs<PointerLogic>().PlugInManagers[presentationSource];

                    // _manager must be non null or don't do anything.
                    if (_manager != null)
                    {
                        _manager.AddStylusPlugInCollection(Wrapper);

                        foreach (var spi in Wrapper) spi.InvalidateIsActiveForInput();
                        // 
                        // Normally the Rect will be updated when we receive the LayoutUpdate. 
                        // However there could be a race condition which the LayoutUpdate gets received 
                        // before the properties like IsVisible being set.
                        // So we should always force to call OnLayoutUpdated whenever the input is active.
                        Wrapper.OnLayoutUpdated(Wrapper, EventArgs.Empty);
                    }
                }
            }
        }

        if (unhook) Unhook();
    }

    internal override void Unhook()
    {
        // Are we currently unhooked?  If not then unhook.
        if (_manager != null)
        {
            _manager.RemoveStylusPlugInCollection(Wrapper);

            // Can't recieve any more input now!
            _manager = null;

            // Notify after input is disabled to the PlugIns.
            foreach (var spi in Wrapper) spi.InvalidateIsActiveForInput();
        }
    }
}