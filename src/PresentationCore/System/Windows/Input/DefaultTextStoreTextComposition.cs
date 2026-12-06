// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: DefaultTextStoreTextComposition class is the composition 
//              object for the input in DefaultTextStore.
//              Cicero's composition injected to DefaulteTextStore is
//              represent by this DefaultTextStoreTextComposition.
//              This has custom Complete method to control
//              Cicero's composiiton.
//
//

using MS.Win32;

namespace System.Windows.Input;

internal class DefaultTextStoreTextComposition : TextComposition
{
    internal DefaultTextStoreTextComposition(InputManager inputManager, IInputElement source, string text,
        TextCompositionAutoComplete autoComplete) : base(inputManager, source, text, autoComplete)
    {
    }


    public override void Complete()
    {
        //             VerifyAccess();

        UnsafeNativeMethods.ITfContext context = GetTransitoryContext();
        UnsafeNativeMethods.ITfContextOwnerCompositionServices compositionService =
            context as UnsafeNativeMethods.ITfContextOwnerCompositionServices;
        UnsafeNativeMethods.ITfCompositionView composition = GetComposition(context);

        if (composition != null)
        {
            // Terminate composition if there is a composition view.
            compositionService.TerminateComposition(composition);
#if !WPF_XPLAT
            Marshal.ReleaseComObject(composition);
#endif
        }

#if !WPF_XPLAT
        Marshal.ReleaseComObject(context);
#endif
    }


    private UnsafeNativeMethods.ITfContext GetTransitoryContext()
    {
        var defaultTextStore = DefaultTextStore.Current;
        UnsafeNativeMethods.ITfDocumentMgr doc = defaultTextStore.TransitoryDocumentManager;

        doc.GetBase(out UnsafeNativeMethods.ITfContext context);

#if !WPF_XPLAT
        Marshal.ReleaseComObject(doc);
#endif
        return context;
    }

    private UnsafeNativeMethods.ITfCompositionView GetComposition(UnsafeNativeMethods.ITfContext context)
    {
        UnsafeNativeMethods.ITfContextComposition contextComposition;
        UnsafeNativeMethods.ITfCompositionView[] compositionViews = new UnsafeNativeMethods.ITfCompositionView[1];

        contextComposition = (UnsafeNativeMethods.ITfContextComposition)context;
        contextComposition.EnumCompositions(out UnsafeNativeMethods.IEnumITfCompositionView enumCompositionView);

        enumCompositionView.Next(1, compositionViews, out int fetched);

#if !WPF_XPLAT
        Marshal.ReleaseComObject(enumCompositionView);
#endif
        return compositionViews[0];
    }
}