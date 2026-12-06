// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Context used to communicate with PTS component.
//

using System.Collections;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using System.Windows.Threading;
using MS.Internal.PtsHost.UnsafeNativeMethods;
// ArrayList
// Interlocked
// TextFormatter
// DispatcherObject
// PTS

namespace MS.Internal.PtsHost;

internal sealed class PtsContext : DispatcherObject, IDisposable
{
    private const int _defaultHandlesCapacity = 16;

    private bool _disposeCompleted;

    private bool _disposed;

    private ArrayList _pageBreakRecords;

    private ArrayList _pages;

    private PtsHost _ptsHost;


    private HandleIndex[] _unmanagedHandles;


    internal PtsContext(bool isOptimalParagraphEnabled, TextFormattingMode textFormattingMode)
    {
        _pages = new ArrayList(1);
        _pageBreakRecords = new ArrayList(1);
        _unmanagedHandles = new HandleIndex[_defaultHandlesCapacity]; // Limit initial size
        IsOptimalParagraphEnabled = isOptimalParagraphEnabled;

        BuildFreeList(1); // 1 is the first free index in UnmanagedHandles array

        // Acquire PTS Context
        _ptsHost = PtsCache.AcquireContext(this, textFormattingMode);
    }


    internal bool Disposed => _disposed;

    internal IntPtr Context => _ptsHost.Context;

    internal bool IsOptimalParagraphEnabled { get; }

    internal TextFormatter TextFormatter { get; set; }

    internal Exception CallbackException { get; set; }


    public void Dispose()
    {
        int index;

        // Do actual dispose only once.
        if (!Interlocked.CompareExchange(ref _disposed, true, false))
        {
            // Destroy all page break records. The collection is allocated during creation
            // of the context, and can be only destroyed during dispose process.
            // It is necessary to enter PTS Context when executing any PTS methods.
            try
            {
                Enter();
                for (index = 0; index < _pageBreakRecords.Count; index++)
                {
                    Invariant.Assert((IntPtr)_pageBreakRecords[index] != IntPtr.Zero, "Invalid break record object");
                    PTS.Validate(PTS.FsDestroyPageBreakRecord(_ptsHost.Context, (IntPtr)_pageBreakRecords[index]));
                }
            }
            finally
            {
                Leave();
                _pageBreakRecords = null;
            }

            // Destroy all pages. The collection is allocated during creation
            // of the context, and can be only destroyed during dispose process.
            // It is necessary to enter PTS Context when executing any PTS methods.
            try
            {
                Enter();
                for (index = 0; index < _pages.Count; index++)
                {
                    Invariant.Assert((IntPtr)_pages[index] != IntPtr.Zero, "Invalid break record object");
                    PTS.Validate(PTS.FsDestroyPage(_ptsHost.Context, (IntPtr)_pages[index]));
                }
            }
            finally
            {
                Leave();
                _pages = null;
            }

            if (Invariant.Strict && _unmanagedHandles != null)
                // Verify that PtsContext does not contain any reference to objects.
                // Because order of finalizers is not deterministic, only objects
                // that can be part of the NameTable are allowed here.
                for (index = 0; index < _unmanagedHandles.Length; ++index)
                {
                    var obj = _unmanagedHandles[index].Obj;
                    if (obj != null)
                    {
                        Invariant.Assert(
                            obj is BaseParagraph or
                                Section or
                                LineBreakRecord, // Suppress line break record leak, looks like a PTS issue but we cannot 
                            // get a firm repro for now. Workaround for bug #1294210.
                            "One of PTS Client objects is not properly disposed.");

#if DEBUG
                        // Make sure that FigureParagraphs are only used by TextParagraph
                        if (obj is FigureParagraph or FloaterParagraph)
                        {
                            var found = false;
                            for (var i = 0; i < _unmanagedHandles.Length; ++i)
                            {
                                var objDbg = _unmanagedHandles[i].Obj;
                                if (objDbg is TextParagraph)
                                {
                                    var attachedObjects = ((TextParagraph)objDbg).AttachedObjectDbg;
                                    if (attachedObjects != null)
                                        foreach (var attachedObject in attachedObjects)
                                            if (attachedObject.Para == obj)
                                            {
                                                found = true;
                                                break;
                                            }

                                    if (found) break;
                                }
                            }

                            Invariant.Assert(found, "FigureParagraph is not properly disposed.");
                        }
#endif
                    }
                }

            _ptsHost = null;
            _unmanagedHandles = null;
            CallbackException = null;
            _disposeCompleted = true;
        }
    }

    internal IntPtr CreateHandle(object obj)
    {
        Invariant.Assert(obj != null, "Cannot create handle for non-existing object.");
        Invariant.Assert(!Disposed, "PtsContext is already disposed.");

        // Ensure the size of handle array. The first item of the
        // array contains index of the next free position. If this
        // index is 0, it means that the array is full and needs to
        // be resized.
        if (_unmanagedHandles[0].Index == 0) Resize();

        // Assign a handle to the Object and adjust free index.
        var handle = _unmanagedHandles[0].Index;
        _unmanagedHandles[0].Index = _unmanagedHandles[handle].Index;
        _unmanagedHandles[handle].Obj = obj;
        _unmanagedHandles[handle].Index = 0;

        return (IntPtr)handle;
    }

    internal void ReleaseHandle(IntPtr handle)
    {
        var handleLong = (long)handle;
        Invariant.Assert(!_disposeCompleted, "PtsContext is already disposed."); // May be called from Dispose.
        Invariant.Assert(handleLong > 0 && handleLong < _unmanagedHandles.Length, "Invalid object handle.");
        Invariant.Assert(_unmanagedHandles[handleLong].IsHandle(), "Handle has been already released.");
        _unmanagedHandles[handleLong].Obj = null;
        _unmanagedHandles[handleLong].Index = _unmanagedHandles[0].Index;
        _unmanagedHandles[0].Index = handleLong;
    }

    internal bool IsValidHandle(IntPtr handle)
    {
        var handleLong = (long)handle;
        Invariant.Assert(!_disposeCompleted, "PtsContext is already disposed."); // May be called from Dispose.
        if (handleLong < 0 || handleLong >= _unmanagedHandles.Length) return false;
        return _unmanagedHandles[handleLong].IsHandle();
    }

    internal object HandleToObject(IntPtr handle)
    {
        var handleLong = (long)handle;
        Invariant.Assert(!_disposeCompleted, "PtsContext is already disposed."); // May be called from Dispose.
        Invariant.Assert(handleLong > 0 && handleLong < _unmanagedHandles.Length, "Invalid object handle.");
        Invariant.Assert(_unmanagedHandles[handleLong].IsHandle(), "Handle has been already released.");
        return _unmanagedHandles[handleLong].Obj;
    }

    internal void Enter()
    {
        Invariant.Assert(!_disposeCompleted, "PtsContext is already disposed."); // May be called from Dispose.
        _ptsHost.EnterContext(this);
    }

    internal void Leave()
    {
        Invariant.Assert(!_disposeCompleted, "PtsContext is already disposed."); // May be called from Dispose.
        _ptsHost.LeaveContext(this);
    }

    internal void OnPageCreated(IntPtr ptsPage)
    {
        Invariant.Assert(ptsPage != IntPtr.Zero, "Invalid page object.");
        Invariant.Assert(!Disposed, "PtsContext is already disposed.");
        Invariant.Assert(!_pages.Contains(ptsPage), "Page already exists.");

        _pages.Add(ptsPage);
    }

    internal void OnPageDisposed(IntPtr ptsPage, bool disposing, bool enterContext)
    {
        Invariant.Assert(ptsPage != IntPtr.Zero, "Invalid page object.");

        // If explicitly disposing (not called during finalization), synchronously
        // destroy the page.
        if (disposing)
        {
            OnDestroyPage(ptsPage, enterContext);
        }
        else
        {
            // If PtsContext has been already disposed, ignore this call.
            if (!Disposed && !Dispatcher.HasShutdownStarted)
                // Schedule background operation to destroy the page.
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(OnDestroyPage),
                    ptsPage);
        }
    }

    internal void OnPageBreakRecordCreated(IntPtr br)
    {
        Invariant.Assert(br != IntPtr.Zero, "Invalid break record object.");
        Invariant.Assert(!Disposed, "PtsContext is already disposed.");
        Invariant.Assert(!_pageBreakRecords.Contains(br), "Break record already exists.");

        _pageBreakRecords.Add(br);
    }

    internal void OnPageBreakRecordDisposed(IntPtr br, bool disposing)
    {
        Invariant.Assert(br != IntPtr.Zero, "Invalid break record object.");

        // If explicitly disposing (not called during finalization), synchronously
        // destroy the page break record.
        if (disposing)
        {
            OnDestroyBreakRecord(br);
        }
        else
        {
            // If PtsContext has been already disposed, ignore this call.
            if (!Disposed && !Dispatcher.HasShutdownStarted)
                // Schedule background operation to destroy the page.
                Dispatcher.BeginInvoke(DispatcherPriority.Background,
                    new DispatcherOperationCallback(OnDestroyBreakRecord), br);
        }
    }


    private void BuildFreeList(int freeIndex)
    {
        // Point to the first empty slot
        _unmanagedHandles[0].Index = freeIndex;
        // Link all entries starting from freeIndex
        while (freeIndex < _unmanagedHandles.Length) _unmanagedHandles[freeIndex].Index = ++freeIndex;
        // End of free entries list
        _unmanagedHandles[freeIndex - 1].Index = 0;
    }

    private void Resize()
    {
        var freeIndex = _unmanagedHandles.Length;

        // Allocate new array and copy all existing entries into it
        var newItems = new HandleIndex[_unmanagedHandles.Length * 2];
        Array.Copy(_unmanagedHandles, newItems, _unmanagedHandles.Length);
        _unmanagedHandles = newItems;

        // Build list of free entries
        BuildFreeList(freeIndex);
    }

    private object OnDestroyPage(object args)
    {
        var ptsPage = (IntPtr)args;
        OnDestroyPage(ptsPage, true);
        return null;
    }

    private void OnDestroyPage(IntPtr ptsPage, bool enterContext)
    {
        Invariant.Assert(ptsPage != IntPtr.Zero, "Invalid page object.");

        // Dispatcher may invoke this operation when PtsContext is already explicitly
        // disposed.
        if (!Disposed)
        {
            Invariant.Assert(_pages != null, "Collection of pages does not exist.");
            Invariant.Assert(_pages.Contains(ptsPage), "Page does not exist.");

            // Destroy given page.
            // It is necessary to enter PTS Context when executing any PTS methods.
            try
            {
                if (enterContext) Enter();
                PTS.Validate(PTS.FsDestroyPage(_ptsHost.Context, ptsPage));
            }
            finally
            {
                if (enterContext) Leave();
                _pages.Remove(ptsPage);
            }
        }
    }

    private object OnDestroyBreakRecord(object args)
    {
        var br = (IntPtr)args;
        Invariant.Assert(br != IntPtr.Zero, "Invalid break record object.");

        // Dispatcher may invoke this operation when PtsContext is already explicitly
        // disposed.
        if (!Disposed)
        {
            Invariant.Assert(_pageBreakRecords != null, "Collection of break records does not exist.");
            Invariant.Assert(_pageBreakRecords.Contains(br), "Break record does not exist.");

            // Destroy given page break record.
            // It is necessary to enter PTS Context when executing any PTS methods.
            try
            {
                Enter();
                PTS.Validate(PTS.FsDestroyPageBreakRecord(_ptsHost.Context, br));
            }
            finally
            {
                Leave();
                _pageBreakRecords.Remove(br);
            }
        }

        return null;
    }


    private struct HandleIndex
    {
        internal long Index;
        internal object Obj;

        internal bool IsHandle()
        {
            return Obj != null && Index == 0;
        }
    }
}