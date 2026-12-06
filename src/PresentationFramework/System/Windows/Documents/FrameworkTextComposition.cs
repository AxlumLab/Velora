// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: the TextComposition class
//

using System.Windows.Input;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Documents;

public class FrameworkTextComposition : TextComposition
{
    // TextStore or ImmComposition that created this object.

    // the end position of the composition text

    // the start position of the composition text

    // Composition or result length.
    private int _length;

    // Composition or result offset.
    private int _offset;

    // the end poisiotn of the result text


    // the start poisiotn of the result text


    //
    // Constructor for TextStore's TextComposition.
    //
    internal FrameworkTextComposition(InputManager inputManager, IInputElement source, object owner) : base(
        inputManager, source, string.Empty, TextCompositionAutoComplete.Off)
    {
        Owner = owner;
    }


    public int ResultOffset => _ResultStart == null ? -1 : _offset;

    public int ResultLength => _ResultStart == null ? -1 : _length;

    public int CompositionOffset => _CompositionStart == null ? -1 : _offset;

    public int CompositionLength => _CompositionStart == null ? -1 : _length;


    internal ITextPointer _ResultStart { get; private set; }

    internal ITextPointer _ResultEnd { get; private set; }

    internal ITextPointer _CompositionStart { get; private set; }

    internal ITextPointer _CompositionEnd { get; private set; }

    // True if Complete has been called.
    internal bool PendingComplete { get; private set; }

    // TextStore or ImmComposition that created this object.
    internal object Owner { get; }


    public override void Complete()
    {
        PendingComplete = true;
    }


    internal static void CompleteCurrentComposition(UnsafeNativeMethods.ITfDocumentMgr documentMgr)
    {
        documentMgr.GetBase(out UnsafeNativeMethods.ITfContext context);

        UnsafeNativeMethods.ITfCompositionView composition = GetComposition(context);

        if (composition != null)
        {
            UnsafeNativeMethods.ITfContextOwnerCompositionServices compositionService =
                context as UnsafeNativeMethods.ITfContextOwnerCompositionServices;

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

    internal static UnsafeNativeMethods.ITfCompositionView GetCurrentCompositionView(
        UnsafeNativeMethods.ITfDocumentMgr documentMgr)
    {
        documentMgr.GetBase(out UnsafeNativeMethods.ITfContext context);

        UnsafeNativeMethods.ITfCompositionView view = GetComposition(context);

#if !WPF_XPLAT
        Marshal.ReleaseComObject(context);
#endif

        return view;
    }

    // Set result string to TextComposition.
    internal void SetResultPositions(ITextPointer start, ITextPointer end, string text)
    {
        Invariant.Assert(start != null);
        Invariant.Assert(end != null);
        Invariant.Assert(text != null);

        _CompositionStart = null;
        _CompositionEnd = null;

        // We need to have another instances of TextPointer since we don't want to
        // freeze original TextPointers.
        _ResultStart = start.GetFrozenPointer(LogicalDirection.Backward);
        _ResultEnd = end.GetFrozenPointer(LogicalDirection.Forward);

        Text = text;
        CompositionText = string.Empty;

        // We must cache integer offsets -- public listeners won't expect
        // them to float like TextPointers if the document changes.
        _offset = _ResultStart == null ? -1 : _ResultStart.Offset;
        _length = _ResultStart == null ? -1 : _ResultStart.GetOffsetToPosition(_ResultEnd);
    }

    // Set composition string to TextComposition.
    internal void SetCompositionPositions(ITextPointer start, ITextPointer end, string text)
    {
        Invariant.Assert(start != null);
        Invariant.Assert(end != null);
        Invariant.Assert(text != null);

        // We need to have another instances of TextPointer since we don't want to
        // freeze original TextPointers.
        _CompositionStart = start.GetFrozenPointer(LogicalDirection.Backward);
        _CompositionEnd = end.GetFrozenPointer(LogicalDirection.Forward);

        _ResultStart = null;
        _ResultEnd = null;

        Text = string.Empty;
        CompositionText = text;

        // We must cache integer offsets -- public listeners won't expect
        // them to float like TextPointers if the document changes.
        _offset = _CompositionStart == null ? -1 : _CompositionStart.Offset;
        _length = _CompositionStart == null ? -1 : _CompositionStart.GetOffsetToPosition(_CompositionEnd);
    }


    private static UnsafeNativeMethods.ITfCompositionView GetComposition(UnsafeNativeMethods.ITfContext context)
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