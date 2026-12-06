// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Input.StylusPlugIns;

namespace System.Windows.Input.StylusWisp;

internal class WispStylusPlugInCollection : StylusPlugInCollectionBase
{
    // Note that this is only set when the Element is in a state to receive input (visible,enabled,in tree).

    internal override bool IsActiveForInput => PenContexts != null;

    internal override object SyncRoot => PenContexts?.SyncRoot;

    internal PenContexts PenContexts { get; private set; }


    internal override void UpdateState(UIElement element)
    {
        var unhookPenContexts = true;

        // Disable processing of the queue during blocking operations to prevent unrelated reentrancy
        // which a call to Lock() can cause.
        using (element.Dispatcher.DisableProcessing())
        {
            // See if we should be enabled
            if (element.IsVisible && element.IsEnabled && element.IsHitTestVisible)
            {
                var presentationSource = PresentationSource.CriticalFromVisual(element);

                if (presentationSource != null)
                {
                    unhookPenContexts = false;

                    // Are we currently hooked up?  If not then hook up.
                    if (PenContexts == null)
                    {
                        var inputManager = (InputManager)element.Dispatcher.InputManager;
                        var penContexts = StylusLogic.GetCurrentStylusLogicAs<WispLogic>()
                            .GetPenContextsFromHwnd(presentationSource);

                        // _penContexts must be non null or don't do anything.
                        if (penContexts != null)
                        {
                            PenContexts = penContexts;

                            lock (penContexts.SyncRoot)
                            {
                                penContexts.AddStylusPlugInCollection(Wrapper);

                                foreach (var spi in
                                         Wrapper)
                                    spi.InvalidateIsActiveForInput(); // Uses _penContexts being set to determine active state.
                                // Normally the Rect will be updated when we receive the LayoutUpdate. 
                                // However there could be a race condition which the LayoutUpdate gets received 
                                // before the properties like IsVisible being set.
                                // So we should always force to call OnLayoutUpdated whenever the input is active.
                                Wrapper.OnLayoutUpdated(Wrapper, EventArgs.Empty);
                            }
                        }
                    }
                }
            }

            if (unhookPenContexts) Unhook();
        }
    }

    internal override void Unhook()
    {
        // Are we currently unhooked?  If not then unhook.
        if (PenContexts != null)
            lock (PenContexts.SyncRoot)
            {
                PenContexts.RemoveStylusPlugInCollection(Wrapper);

                // Can't recieve any more input now!
                PenContexts = null;

                // Notify after input is disabled to the PlugIns.
                foreach (var spi in Wrapper) spi.InvalidateIsActiveForInput();
            }
    }
}