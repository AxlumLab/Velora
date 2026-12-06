// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/* SSS_DROP_BEGIN */

/*************************************************************************
 * 11/17/07 - bartde
 *
 * NOTICE: Code excluded from Developer Reference Sources.
 *         Don't remove the SSS_DROP_BEGIN directive on top of the file.
 *
 * Reason for exclusion: obscure PTLS interface
 *
 **************************************************************************/


//
// Description: Definition of class responsible for PTS Context lifetime
//              management.
//

using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using System.Windows.Threading;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;
using MS.Internal.TextFormatting;
// Interlocked
// WrapDirection
// TextFormatter
// Dispatcher
// TextDpi
// UnsafeTextPenaltyModule

// PTS

namespace MS.Internal.PtsHost;

internal sealed class PtsCache
{
    private readonly List<ContextDesc> _contextPool;

    private readonly object _lock = new();

    private bool _disposed;

    private List<PtsContext> _releaseQueue;


    private PtsCache(Dispatcher dispatcher)
    {
        // Initially allocate just one entry. The constructor gets called
        // when acquiring the first PTS Context, so it guarantees at least
        // one element in the collection.
        _contextPool = new List<ContextDesc>(1);

        // Register for ShutdownFinished event for the Dispatcher. When Dispatcher
        // finishes the shutdown process, all associated resources stored in its
        // PTS context pool need to be disposed as well.
        // NOTE: Cannot do this work during ShutdownStarted, because after this
        //       event is fired, layout process may still be executed.

        // Add an event handler for AppDomain unload. If Dispatcher is not running
        // we are not going to receive ShutdownFinished to do appropriate cleanup.
        // When an AppDomain is unloaded, we'll be called back on a worker thread.
        PtsCacheShutDownListener listener = new(this);
    }


    internal static PtsHost AcquireContext(PtsContext ptsContext, TextFormattingMode textFormattingMode)
    {
        if (ptsContext.Dispatcher.PtsCache is not PtsCache ptsCache)
        {
            ptsCache = new PtsCache(ptsContext.Dispatcher);
            ptsContext.Dispatcher.PtsCache = ptsCache;
        }

        return ptsCache.AcquireContextCore(ptsContext, textFormattingMode);
    }

    internal static void ReleaseContext(PtsContext ptsContext)
    {
        var ptsCache = ptsContext.Dispatcher.PtsCache as PtsCache;
        Invariant.Assert(ptsCache != null, "Cannot retrieve PtsCache from PtsContext object.");
        ptsCache.ReleaseContextCore(ptsContext);
    }

    internal static void GetFloaterHandlerInfo(PtsHost ptsHost, IntPtr pobjectinfo)
    {
        var ptsCache = Dispatcher.CurrentDispatcher.PtsCache as PtsCache;
        Invariant.Assert(ptsCache != null, "Cannot retrieve PtsCache from the current Dispatcher.");
        ptsCache.GetFloaterHandlerInfoCore(ptsHost, pobjectinfo);
    }

    internal static void GetTableObjHandlerInfo(PtsHost ptsHost, IntPtr pobjectinfo)
    {
        var ptsCache = Dispatcher.CurrentDispatcher.PtsCache as PtsCache;
        Invariant.Assert(ptsCache != null, "Cannot retrieve PtsCache from the current Dispatcher.");
        ptsCache.GetTableObjHandlerInfoCore(ptsHost, pobjectinfo);
    }

    internal static bool IsDisposed()
    {
        var disposed = true;
        var dispatcher = Dispatcher.CurrentDispatcher;
        if (dispatcher != null)
            if (Dispatcher.CurrentDispatcher.PtsCache is PtsCache ptsCache)
                disposed = ptsCache._disposed;

        return disposed;
    }

    ~PtsCache()
    {
        // After shutdown is initiated, do not allow Finalizer thread to the cleanup.
        if (!Interlocked.CompareExchange(ref _disposed, true, false))
            // Destroy all PTS contexts
            DestroyPTSContexts();
    }

    private PtsHost AcquireContextCore(PtsContext ptsContext, TextFormattingMode textFormattingMode)
    {
        int index;

        // Look for the first free PTS Context.
        for (index = 0; index < _contextPool.Count; index++)
            if (!_contextPool[index].InUse &&
                _contextPool[index].IsOptimalParagraphEnabled == ptsContext.IsOptimalParagraphEnabled)
                break;

#pragma warning disable IDE0017
        // Create new PTS Context, if cannot find free one.
        if (index == _contextPool.Count)
        {
            _contextPool.Add(new ContextDesc());
            _contextPool[index].IsOptimalParagraphEnabled = ptsContext.IsOptimalParagraphEnabled;
            _contextPool[index].PtsHost = new PtsHost();
            _contextPool[index].PtsHost.Context = CreatePTSContext(index, textFormattingMode);
        }
#pragma warning restore IDE0017

        // Initialize TextFormatter, if optimal paragraph is enabled.
        // Optimal paragraph requires new TextFormatter for every PTS Context.
        if (_contextPool[index].IsOptimalParagraphEnabled) ptsContext.TextFormatter = _contextPool[index].TextFormatter;

        // Assign PTS Context to new owner.
        _contextPool[index].InUse = true;
        _contextPool[index].Owner = new WeakReference(ptsContext);

        return _contextPool[index].PtsHost;
    }

    private void ReleaseContextCore(PtsContext ptsContext)
    {
        // _releaseQueue may be accessed from Finalizer thread or Dispatcher thread.
        lock (_lock)
        {
            // After shutdown is initiated, do not allow Finalizer thread to add any
            // items to _releaseQueue.
            if (!_disposed)
            {
                // Add PtsContext to collection of released PtsContexts.
                // If the queue is empty, schedule Dispatcher time to dispose
                // PtsContexts in the Dispatcher thread.
                // If the queue is not empty, there is already pending Dispatcher request.
                if (_releaseQueue == null)
                {
                    _releaseQueue = new List<PtsContext>();
                    ptsContext.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                        new DispatcherOperationCallback(OnPtsContextReleased), null);
                }

                _releaseQueue.Add(ptsContext);
            }
        }
    }

    private void GetFloaterHandlerInfoCore(PtsHost ptsHost, IntPtr pobjectinfo)
    {
        int index;
        for (index = 0; index < _contextPool.Count; index++)
            if (_contextPool[index].PtsHost == ptsHost)
                break;

        Invariant.Assert(index < _contextPool.Count, "Cannot find matching PtsHost in the Context pool.");
        PTS.Validate(PTS.GetFloaterHandlerInfo(ref _contextPool[index].FloaterInit, pobjectinfo));
    }

    private void GetTableObjHandlerInfoCore(PtsHost ptsHost, IntPtr pobjectinfo)
    {
        int index;
        for (index = 0; index < _contextPool.Count; index++)
            if (_contextPool[index].PtsHost == ptsHost)
                break;

        Invariant.Assert(index < _contextPool.Count, "Cannot find matching PtsHost in the context pool.");
        PTS.Validate(PTS.GetTableObjHandlerInfo(ref _contextPool[index].TableobjInit, pobjectinfo));
    }

    private void Shutdown()
    {
        // WeakReference.Target is NULL when object is in the finalization queue.
        // Hence there is possibility to destroy PTS Context before all pages are
        // destroyed from the finalizer of PtsContext.
        // Workaround: wait for all finalizers to run before destroying any PTS contexts.
        GC.WaitForPendingFinalizers();

        // After shutdown is initiated, do not allow Finalizer thread to add any
        // items to _releaseQueue.
        if (!Interlocked.CompareExchange(ref _disposed, true, false))
        {
            // Dispose any pending PtsContexts stored in _releaseQueue
            OnPtsContextReleased(false);

            // Destroy all PTS contexts
            DestroyPTSContexts();
        }
    }

    private void DestroyPTSContexts()
    {
        // Destroy all unused PTS Contexts.
        var index = 0;
        while (index < _contextPool.Count)
        {
            if (_contextPool[index].Owner.Target is PtsContext ptsContext)
            {
                Invariant.Assert(_contextPool[index].PtsHost.Context == ptsContext.Context, "PTS Context mismatch.");
                _contextPool[index].Owner = new WeakReference(null);
                _contextPool[index].InUse = false;

                Invariant.Assert(!ptsContext.Disposed, "PtsContext has been already disposed.");
                ptsContext.Dispose();
            }

            if (!_contextPool[index].InUse)
            {
                // Ignore any errors during shutdown. Reason:
                // * make sure that loop continues and all contexts have a chance to be destroyed.
                // * this is shutdown case, so even if memory is not disposed, the system will reclaim it.
                Invariant.Assert(_contextPool[index].PtsHost.Context != IntPtr.Zero,
                    "PTS Context handle is not valid.");
                PTS.IgnoreError(PTS.DestroyDocContext(_contextPool[index].PtsHost.Context));
                Invariant.Assert(_contextPool[index].InstalledObjects != IntPtr.Zero,
                    "Installed Objects handle is not valid.");
                PTS.IgnoreError(PTS.DestroyInstalledObjectsInfo(_contextPool[index].InstalledObjects));
                // Explicitly dispose the penalty module object to ensure proper destruction
                // order of PTSContext  and the penalty module (PTS context must be destroyed first).
                _contextPool[index].TextPenaltyModule?.Dispose();

                _contextPool.RemoveAt(index);
            }
            else
            {
                index++;
            }
        }
    }

    private object OnPtsContextReleased(object args)
    {
        OnPtsContextReleased(true);
        return null;
    }

    private void OnPtsContextReleased(bool cleanContextPool)
    {
        int index;

        // _releaseQueue may be accessed from Finalizer thread or Dispatcher thread.
        lock (_lock)
        {
            // Dispose any pending PtsContexts
            if (_releaseQueue != null)
            {
                foreach (var ptsContext in _releaseQueue)
                {
                    // Find the PtsContext in the context pool and detach it from PtsHost.
                    for (index = 0; index < _contextPool.Count; index++)
                        if (_contextPool[index].PtsHost.Context == ptsContext.Context)
                        {
                            _contextPool[index].Owner = new WeakReference(null);
                            _contextPool[index].InUse = false;
                            break;
                        }

                    Invariant.Assert(index < _contextPool.Count, "PtsContext not found in the context pool.");

                    // Dispose PtsContext.
                    Invariant.Assert(!ptsContext.Disposed, "PtsContext has been already disposed.");
                    ptsContext.Dispose();
                }

                _releaseQueue = null;
            }
        }

        // Remove all unused PTS Contexts. Leave at least 4 entries for future use.
        if (cleanContextPool && _contextPool.Count > 4)
        {
            // Destroy all unused PTS Contexts.
            index = 4;
            while (index < _contextPool.Count)
            {
                if (!_contextPool[index].InUse)
                {
                    Invariant.Assert(_contextPool[index].PtsHost.Context != IntPtr.Zero,
                        "PTS Context handle is not valid.");
                    PTS.Validate(PTS.DestroyDocContext(_contextPool[index].PtsHost.Context));
                    Invariant.Assert(_contextPool[index].InstalledObjects != IntPtr.Zero,
                        "Installed Objects handle is not valid.");
                    PTS.Validate(PTS.DestroyInstalledObjectsInfo(_contextPool[index].InstalledObjects));
                    // Explicitly dispose the penalty module object to ensure proper destruction
                    // order of PTSContext  and the penalty module (PTS context must be destroyed first).
                    _contextPool[index].TextPenaltyModule?.Dispose();
                    _contextPool.RemoveAt(index);
                    continue;
                }

                index++;
            }
        }
    }

    private IntPtr CreatePTSContext(int index, TextFormattingMode textFormattingMode)
    {
        PtsHost ptsHost;
        TextFormatterContext textFormatterContext;

        ptsHost = _contextPool[index].PtsHost;
        Invariant.Assert(ptsHost != null);

        // Create installed object info.
        InitInstalledObjectsInfo(ptsHost, ref _contextPool[index].SubtrackParaInfo,
            ref _contextPool[index].SubpageParaInfo, out var installedObjects, out var installedObjectsCount);
        _contextPool[index].InstalledObjects = installedObjects;

        // Create generic callbacks info.
        InitGenericInfo(ptsHost, index + 1, installedObjects, installedObjectsCount,
            ref _contextPool[index].ContextInfo);

        // Preallocated floater and table info.
        InitFloaterObjInfo(ptsHost, ref _contextPool[index].FloaterInit);
        InitTableObjInfo(ptsHost, ref _contextPool[index].TableobjInit);

        // Setup for optimal paragraph
        if (_contextPool[index].IsOptimalParagraphEnabled)
        {
            textFormatterContext = new TextFormatterContext();
            var penaltyModule = textFormatterContext.GetTextPenaltyModule();
            var ptsPenaltyModule = penaltyModule.DangerousGetHandle();

            _contextPool[index].TextPenaltyModule = penaltyModule;
            _contextPool[index].ContextInfo.ptsPenaltyModule = ptsPenaltyModule;
            _contextPool[index].TextFormatter =
                TextFormatter.CreateFromContext(textFormatterContext, textFormattingMode);

            // Explicitly take the penalty module object out of finalization queue;
            // PTSCache must manage lifetime of the penalty module explicitly by calling
            // TextPenaltyModule.Dispose to ensure proper destruction order of PTSContext
            // and the penalty module (PTS context must be destroyed first).
            GC.SuppressFinalize(_contextPool[index].TextPenaltyModule);
        }

        // Create PTS Context
        PTS.Validate(PTS.CreateDocContext(ref _contextPool[index].ContextInfo, out var context));

        return context;
    }

    private unsafe void InitGenericInfo(PtsHost ptsHost, IntPtr clientData, IntPtr installedObjects,
        int installedObjectsCount, ref PTS.FSCONTEXTINFO contextInfo)
    {
        // Validation
        Invariant.Assert((int)PTS.FSKREF.fskrefPage == 0);
        Invariant.Assert((int)PTS.FSKREF.fskrefMargin == 1);
        Invariant.Assert((int)PTS.FSKREF.fskrefParagraph == 2);
        Invariant.Assert((int)PTS.FSKREF.fskrefChar == 3);
        Invariant.Assert((int)PTS.FSKALIGNFIG.fskalfMin == 0);
        Invariant.Assert((int)PTS.FSKALIGNFIG.fskalfCenter == 1);
        Invariant.Assert((int)PTS.FSKALIGNFIG.fskalfMax == 2);
        Invariant.Assert((int)PTS.FSKWRAP.fskwrNone == (int)WrapDirection.None);
        Invariant.Assert((int)PTS.FSKWRAP.fskwrLeft == (int)WrapDirection.Left);
        Invariant.Assert((int)PTS.FSKWRAP.fskwrRight == (int)WrapDirection.Right);
        Invariant.Assert((int)PTS.FSKWRAP.fskwrBoth == (int)WrapDirection.Both);
        Invariant.Assert((int)PTS.FSKWRAP.fskwrLargest == 4);
        Invariant.Assert((int)PTS.FSKCLEAR.fskclearNone == 0);
        Invariant.Assert((int)PTS.FSKCLEAR.fskclearLeft == 1);
        Invariant.Assert((int)PTS.FSKCLEAR.fskclearRight == 2);
        Invariant.Assert((int)PTS.FSKCLEAR.fskclearBoth == 3);

        // Initialize context info
        contextInfo.version = 0;
        contextInfo.fsffi = PTS.fsffiUseTextQuickLoop
                            // This flag is added toward the end of WPF V1 project.
                            // PTS requires that break record is present in ReconstructLineVariant call,
                            // unfortunately TextFormatter can't give them that as it breaks single-line
                            // mode in Bidi scenario. Since break record is never a requirement before,
                            // PTS agrees to address this issue in the next version. The current solution
                            // for V1 is to temporary disable optimal formatting of the paragraph when
                            // figire is fully embedded within the paragraph with text on both sides of the
                            // figure. [Windows bug #1506821; WChao, 5/18/2006]
                            | PTS.fsffiAvalonDisableOptimalInChains;
        contextInfo.drMinColumnBalancingStep = TextDpi.ToTextDpi(10.0); // Assume 10px as minimal step
        contextInfo.cInstalledObjects = installedObjectsCount;
        contextInfo.pInstalledObjects = installedObjects;
        contextInfo.pfsclient = clientData;
        contextInfo.pfnAssertFailed = ptsHost.AssertFailed;
        // Initialize figure callbacks
        contextInfo.fscbk.cbkfig.pfnGetFigureProperties = ptsHost.GetFigureProperties;
        contextInfo.fscbk.cbkfig.pfnGetFigurePolygons = ptsHost.GetFigurePolygons;
        contextInfo.fscbk.cbkfig.pfnCalcFigurePosition = ptsHost.CalcFigurePosition;
        // Initialize generic callbacks
        contextInfo.fscbk.cbkgen.pfnFSkipPage = ptsHost.FSkipPage;
        contextInfo.fscbk.cbkgen.pfnGetPageDimensions = ptsHost.GetPageDimensions;
        contextInfo.fscbk.cbkgen.pfnGetNextSection = ptsHost.GetNextSection;
        contextInfo.fscbk.cbkgen.pfnGetSectionProperties = ptsHost.GetSectionProperties;
        contextInfo.fscbk.cbkgen.pfnGetJustificationProperties = ptsHost.GetJustificationProperties;
        contextInfo.fscbk.cbkgen.pfnGetMainTextSegment = ptsHost.GetMainTextSegment;
        contextInfo.fscbk.cbkgen.pfnGetHeaderSegment = ptsHost.GetHeaderSegment;
        contextInfo.fscbk.cbkgen.pfnGetFooterSegment = ptsHost.GetFooterSegment;
        contextInfo.fscbk.cbkgen.pfnUpdGetSegmentChange = ptsHost.UpdGetSegmentChange;
        contextInfo.fscbk.cbkgen.pfnGetSectionColumnInfo = ptsHost.GetSectionColumnInfo;
        contextInfo.fscbk.cbkgen.pfnGetSegmentDefinedColumnSpanAreaInfo = ptsHost.GetSegmentDefinedColumnSpanAreaInfo;
        contextInfo.fscbk.cbkgen.pfnGetHeightDefinedColumnSpanAreaInfo = ptsHost.GetHeightDefinedColumnSpanAreaInfo;
        contextInfo.fscbk.cbkgen.pfnGetFirstPara = ptsHost.GetFirstPara;
        contextInfo.fscbk.cbkgen.pfnGetNextPara = ptsHost.GetNextPara;
        contextInfo.fscbk.cbkgen.pfnUpdGetFirstChangeInSegment = ptsHost.UpdGetFirstChangeInSegment;
        contextInfo.fscbk.cbkgen.pfnUpdGetParaChange = ptsHost.UpdGetParaChange;
        contextInfo.fscbk.cbkgen.pfnGetParaProperties = ptsHost.GetParaProperties;
        contextInfo.fscbk.cbkgen.pfnCreateParaclient = ptsHost.CreateParaclient;
        contextInfo.fscbk.cbkgen.pfnTransferDisplayInfo = ptsHost.TransferDisplayInfo;
        contextInfo.fscbk.cbkgen.pfnDestroyParaclient = ptsHost.DestroyParaclient;
        contextInfo.fscbk.cbkgen.pfnFInterruptFormattingAfterPara = ptsHost.FInterruptFormattingAfterPara;
        contextInfo.fscbk.cbkgen.pfnGetEndnoteSeparators = ptsHost.GetEndnoteSeparators;
        contextInfo.fscbk.cbkgen.pfnGetEndnoteSegment = ptsHost.GetEndnoteSegment;
        contextInfo.fscbk.cbkgen.pfnGetNumberEndnoteColumns = ptsHost.GetNumberEndnoteColumns;
        contextInfo.fscbk.cbkgen.pfnGetEndnoteColumnInfo = ptsHost.GetEndnoteColumnInfo;
        contextInfo.fscbk.cbkgen.pfnGetFootnoteSeparators = ptsHost.GetFootnoteSeparators;
        contextInfo.fscbk.cbkgen.pfnFFootnoteBeneathText = ptsHost.FFootnoteBeneathText;
        contextInfo.fscbk.cbkgen.pfnGetNumberFootnoteColumns = ptsHost.GetNumberFootnoteColumns;
        contextInfo.fscbk.cbkgen.pfnGetFootnoteColumnInfo = ptsHost.GetFootnoteColumnInfo;
        contextInfo.fscbk.cbkgen.pfnGetFootnoteSegment = ptsHost.GetFootnoteSegment;
        contextInfo.fscbk.cbkgen.pfnGetFootnotePresentationAndRejectionOrder =
            ptsHost.GetFootnotePresentationAndRejectionOrder;
        contextInfo.fscbk.cbkgen.pfnFAllowFootnoteSeparation = ptsHost.FAllowFootnoteSeparation;
        //Initialize object callbacks
        //contextInfo.fscbk.cbkobj.pfnNewPtr                Handled by PTSWrapper
        //contextInfo.fscbk.cbkobj.pfnDisposePtr            Handled by PTSWrapper
        //contextInfo.fscbk.cbkobj.pfnReallocPtr            Handled by PTSWrapper
        contextInfo.fscbk.cbkobj.pfnDuplicateMcsclient = ptsHost.DuplicateMcsclient;
        contextInfo.fscbk.cbkobj.pfnDestroyMcsclient = ptsHost.DestroyMcsclient;
        contextInfo.fscbk.cbkobj.pfnFEqualMcsclient = ptsHost.FEqualMcsclient;
        contextInfo.fscbk.cbkobj.pfnConvertMcsclient = ptsHost.ConvertMcsclient;
        contextInfo.fscbk.cbkobj.pfnGetObjectHandlerInfo = ptsHost.GetObjectHandlerInfo;
        // Initialize text callbacks
        contextInfo.fscbk.cbktxt.pfnCreateParaBreakingSession = ptsHost.CreateParaBreakingSession;
        contextInfo.fscbk.cbktxt.pfnDestroyParaBreakingSession = ptsHost.DestroyParaBreakingSession;
        contextInfo.fscbk.cbktxt.pfnGetTextProperties = ptsHost.GetTextProperties;
        contextInfo.fscbk.cbktxt.pfnGetNumberFootnotes = ptsHost.GetNumberFootnotes;
        contextInfo.fscbk.cbktxt.pfnGetFootnotes = ptsHost.GetFootnotes;
        contextInfo.fscbk.cbktxt.pfnFormatDropCap = ptsHost.FormatDropCap;
        contextInfo.fscbk.cbktxt.pfnGetDropCapPolygons = ptsHost.GetDropCapPolygons;
        contextInfo.fscbk.cbktxt.pfnDestroyDropCap = ptsHost.DestroyDropCap;
        contextInfo.fscbk.cbktxt.pfnFormatBottomText = ptsHost.FormatBottomText;
        contextInfo.fscbk.cbktxt.pfnFormatLine = ptsHost.FormatLine;
        contextInfo.fscbk.cbktxt.pfnFormatLineForced = ptsHost.FormatLineForced;
        contextInfo.fscbk.cbktxt.pfnFormatLineVariants = ptsHost.FormatLineVariants;
        contextInfo.fscbk.cbktxt.pfnReconstructLineVariant = ptsHost.ReconstructLineVariant;
        contextInfo.fscbk.cbktxt.pfnDestroyLine = ptsHost.DestroyLine;
        contextInfo.fscbk.cbktxt.pfnDuplicateLineBreakRecord = ptsHost.DuplicateLineBreakRecord;
        contextInfo.fscbk.cbktxt.pfnDestroyLineBreakRecord = ptsHost.DestroyLineBreakRecord;
        contextInfo.fscbk.cbktxt.pfnSnapGridVertical = ptsHost.SnapGridVertical;
        contextInfo.fscbk.cbktxt.pfnGetDvrSuppressibleBottomSpace = ptsHost.GetDvrSuppressibleBottomSpace;
        contextInfo.fscbk.cbktxt.pfnGetDvrAdvance = ptsHost.GetDvrAdvance;
        contextInfo.fscbk.cbktxt.pfnUpdGetChangeInText = ptsHost.UpdGetChangeInText;
        contextInfo.fscbk.cbktxt.pfnUpdGetDropCapChange = ptsHost.UpdGetDropCapChange;
        contextInfo.fscbk.cbktxt.pfnFInterruptFormattingText = ptsHost.FInterruptFormattingText;
        contextInfo.fscbk.cbktxt.pfnGetTextParaCache = ptsHost.GetTextParaCache;
        contextInfo.fscbk.cbktxt.pfnSetTextParaCache = ptsHost.SetTextParaCache;
        contextInfo.fscbk.cbktxt.pfnGetOptimalLineDcpCache = ptsHost.GetOptimalLineDcpCache;
        contextInfo.fscbk.cbktxt.pfnGetNumberAttachedObjectsBeforeTextLine =
            ptsHost.GetNumberAttachedObjectsBeforeTextLine;
        contextInfo.fscbk.cbktxt.pfnGetAttachedObjectsBeforeTextLine = ptsHost.GetAttachedObjectsBeforeTextLine;
        contextInfo.fscbk.cbktxt.pfnGetNumberAttachedObjectsInTextLine = ptsHost.GetNumberAttachedObjectsInTextLine;
        contextInfo.fscbk.cbktxt.pfnGetAttachedObjectsInTextLine = ptsHost.GetAttachedObjectsInTextLine;
        contextInfo.fscbk.cbktxt.pfnUpdGetAttachedObjectChange = ptsHost.UpdGetAttachedObjectChange;
        contextInfo.fscbk.cbktxt.pfnGetDurFigureAnchor = ptsHost.GetDurFigureAnchor;
    }

    private unsafe void InitInstalledObjectsInfo(PtsHost ptsHost, ref PTS.FSIMETHODS subtrackParaInfo,
        ref PTS.FSIMETHODS subpageParaInfo, out IntPtr installedObjects, out int installedObjectsCount)
    {
        // Initialize subtrack para info
        subtrackParaInfo.pfnCreateContext = ptsHost.SubtrackCreateContext;
        subtrackParaInfo.pfnDestroyContext = ptsHost.SubtrackDestroyContext;
        subtrackParaInfo.pfnFormatParaFinite = ptsHost.SubtrackFormatParaFinite;
        subtrackParaInfo.pfnFormatParaBottomless = ptsHost.SubtrackFormatParaBottomless;
        subtrackParaInfo.pfnUpdateBottomlessPara = ptsHost.SubtrackUpdateBottomlessPara;
        subtrackParaInfo.pfnSynchronizeBottomlessPara = ptsHost.SubtrackSynchronizeBottomlessPara;
        subtrackParaInfo.pfnComparePara = ptsHost.SubtrackComparePara;
        subtrackParaInfo.pfnClearUpdateInfoInPara = ptsHost.SubtrackClearUpdateInfoInPara;
        subtrackParaInfo.pfnDestroyPara = ptsHost.SubtrackDestroyPara;
        subtrackParaInfo.pfnDuplicateBreakRecord = ptsHost.SubtrackDuplicateBreakRecord;
        subtrackParaInfo.pfnDestroyBreakRecord = ptsHost.SubtrackDestroyBreakRecord;
        subtrackParaInfo.pfnGetColumnBalancingInfo = ptsHost.SubtrackGetColumnBalancingInfo;
        subtrackParaInfo.pfnGetNumberFootnotes = ptsHost.SubtrackGetNumberFootnotes;
        subtrackParaInfo.pfnGetFootnoteInfo = ptsHost.SubtrackGetFootnoteInfo;
        subtrackParaInfo.pfnGetFootnoteInfoWord = IntPtr.Zero;
        subtrackParaInfo.pfnShiftVertical = ptsHost.SubtrackShiftVertical;
        subtrackParaInfo.pfnTransferDisplayInfoPara = ptsHost.SubtrackTransferDisplayInfoPara;

        // Initialize subpage para info
        subpageParaInfo.pfnCreateContext = ptsHost.SubpageCreateContext;
        subpageParaInfo.pfnDestroyContext = ptsHost.SubpageDestroyContext;
        subpageParaInfo.pfnFormatParaFinite = ptsHost.SubpageFormatParaFinite;
        subpageParaInfo.pfnFormatParaBottomless = ptsHost.SubpageFormatParaBottomless;
        subpageParaInfo.pfnUpdateBottomlessPara = ptsHost.SubpageUpdateBottomlessPara;
        subpageParaInfo.pfnSynchronizeBottomlessPara = ptsHost.SubpageSynchronizeBottomlessPara;
        subpageParaInfo.pfnComparePara = ptsHost.SubpageComparePara;
        subpageParaInfo.pfnClearUpdateInfoInPara = ptsHost.SubpageClearUpdateInfoInPara;
        subpageParaInfo.pfnDestroyPara = ptsHost.SubpageDestroyPara;
        subpageParaInfo.pfnDuplicateBreakRecord = ptsHost.SubpageDuplicateBreakRecord;
        subpageParaInfo.pfnDestroyBreakRecord = ptsHost.SubpageDestroyBreakRecord;
        subpageParaInfo.pfnGetColumnBalancingInfo = ptsHost.SubpageGetColumnBalancingInfo;
        subpageParaInfo.pfnGetNumberFootnotes = ptsHost.SubpageGetNumberFootnotes;
        subpageParaInfo.pfnGetFootnoteInfo = ptsHost.SubpageGetFootnoteInfo;
        subpageParaInfo.pfnShiftVertical = ptsHost.SubpageShiftVertical;
        subpageParaInfo.pfnTransferDisplayInfoPara = ptsHost.SubpageTransferDisplayInfoPara;

        // Create installed objects info
        PTS.Validate(PTS.CreateInstalledObjectsInfo(ref subtrackParaInfo, ref subpageParaInfo, out installedObjects,
            out installedObjectsCount));
    }

    private unsafe void InitFloaterObjInfo(PtsHost ptsHost, ref PTS.FSFLOATERINIT floaterInit)
    {
        floaterInit.fsfloatercbk.pfnGetFloaterProperties = ptsHost.GetFloaterProperties;
        floaterInit.fsfloatercbk.pfnFormatFloaterContentFinite = ptsHost.FormatFloaterContentFinite;
        floaterInit.fsfloatercbk.pfnFormatFloaterContentBottomless = ptsHost.FormatFloaterContentBottomless;
        floaterInit.fsfloatercbk.pfnUpdateBottomlessFloaterContent = ptsHost.UpdateBottomlessFloaterContent;
        floaterInit.fsfloatercbk.pfnGetFloaterPolygons = ptsHost.GetFloaterPolygons;
        floaterInit.fsfloatercbk.pfnClearUpdateInfoInFloaterContent = ptsHost.ClearUpdateInfoInFloaterContent;
        floaterInit.fsfloatercbk.pfnCompareFloaterContents = ptsHost.CompareFloaterContents;
        floaterInit.fsfloatercbk.pfnDestroyFloaterContent = ptsHost.DestroyFloaterContent;
        floaterInit.fsfloatercbk.pfnDuplicateFloaterContentBreakRecord = ptsHost.DuplicateFloaterContentBreakRecord;
        floaterInit.fsfloatercbk.pfnDestroyFloaterContentBreakRecord = ptsHost.DestroyFloaterContentBreakRecord;
        floaterInit.fsfloatercbk.pfnGetFloaterContentColumnBalancingInfo = ptsHost.GetFloaterContentColumnBalancingInfo;
        floaterInit.fsfloatercbk.pfnGetFloaterContentNumberFootnotes = ptsHost.GetFloaterContentNumberFootnotes;
        floaterInit.fsfloatercbk.pfnGetFloaterContentFootnoteInfo = ptsHost.GetFloaterContentFootnoteInfo;
        floaterInit.fsfloatercbk.pfnTransferDisplayInfoInFloaterContent = ptsHost.TransferDisplayInfoInFloaterContent;
        floaterInit.fsfloatercbk.pfnGetMCSClientAfterFloater = ptsHost.GetMCSClientAfterFloater;
        floaterInit.fsfloatercbk.pfnGetDvrUsedForFloater = ptsHost.GetDvrUsedForFloater;
    }

    private unsafe void InitTableObjInfo(PtsHost ptsHost, ref PTS.FSTABLEOBJINIT tableobjInit)
    {
        // FSTABLEOBJCBK
        tableobjInit.tableobjcbk.pfnGetTableProperties = ptsHost.GetTableProperties;
        tableobjInit.tableobjcbk.pfnAutofitTable = ptsHost.AutofitTable;
        tableobjInit.tableobjcbk.pfnUpdAutofitTable = ptsHost.UpdAutofitTable;
        tableobjInit.tableobjcbk.pfnGetMCSClientAfterTable = ptsHost.GetMCSClientAfterTable;
        tableobjInit.tableobjcbk.pfnGetDvrUsedForFloatTable = IntPtr.Zero;

        // FSTABLECBKFETCH
        tableobjInit.tablecbkfetch.pfnGetFirstHeaderRow = ptsHost.GetFirstHeaderRow;
        tableobjInit.tablecbkfetch.pfnGetNextHeaderRow = ptsHost.GetNextHeaderRow;
        tableobjInit.tablecbkfetch.pfnGetFirstFooterRow = ptsHost.GetFirstFooterRow;
        tableobjInit.tablecbkfetch.pfnGetNextFooterRow = ptsHost.GetNextFooterRow;
        tableobjInit.tablecbkfetch.pfnGetFirstRow = ptsHost.GetFirstRow;
        tableobjInit.tablecbkfetch.pfnGetNextRow = ptsHost.GetNextRow;
        tableobjInit.tablecbkfetch.pfnUpdFChangeInHeaderFooter = ptsHost.UpdFChangeInHeaderFooter;
        tableobjInit.tablecbkfetch.pfnUpdGetFirstChangeInTable = ptsHost.UpdGetFirstChangeInTable;
        tableobjInit.tablecbkfetch.pfnUpdGetRowChange = ptsHost.UpdGetRowChange;
        tableobjInit.tablecbkfetch.pfnUpdGetCellChange = ptsHost.UpdGetCellChange;
        tableobjInit.tablecbkfetch.pfnGetDistributionKind = ptsHost.GetDistributionKind;
        tableobjInit.tablecbkfetch.pfnGetRowProperties = ptsHost.GetRowProperties;
        tableobjInit.tablecbkfetch.pfnGetCells = ptsHost.GetCells;
        tableobjInit.tablecbkfetch.pfnFInterruptFormattingTable = ptsHost.FInterruptFormattingTable;
        tableobjInit.tablecbkfetch.pfnCalcHorizontalBBoxOfRow = ptsHost.CalcHorizontalBBoxOfRow;

        // FSTABLECBKCELL
        tableobjInit.tablecbkcell.pfnFormatCellFinite = ptsHost.FormatCellFinite;
        tableobjInit.tablecbkcell.pfnFormatCellBottomless = ptsHost.FormatCellBottomless;
        tableobjInit.tablecbkcell.pfnUpdateBottomlessCell = ptsHost.UpdateBottomlessCell;
        tableobjInit.tablecbkcell.pfnCompareCells = ptsHost.CompareCells;
        tableobjInit.tablecbkcell.pfnClearUpdateInfoInCell = ptsHost.ClearUpdateInfoInCell;
        tableobjInit.tablecbkcell.pfnSetCellHeight = ptsHost.SetCellHeight;
        tableobjInit.tablecbkcell.pfnDestroyCell = ptsHost.DestroyCell;
        tableobjInit.tablecbkcell.pfnDuplicateCellBreakRecord = ptsHost.DuplicateCellBreakRecord;
        tableobjInit.tablecbkcell.pfnDestroyCellBreakRecord = ptsHost.DestroyCellBreakRecord;
        tableobjInit.tablecbkcell.pfnGetCellNumberFootnotes = ptsHost.GetCellNumberFootnotes;
        tableobjInit.tablecbkcell.pfnGetCellFootnoteInfo = IntPtr.Zero;
        tableobjInit.tablecbkcell.pfnGetCellFootnoteInfoWord = IntPtr.Zero;
        tableobjInit.tablecbkcell.pfnGetCellMinColumnBalancingStep = ptsHost.GetCellMinColumnBalancingStep;
        tableobjInit.tablecbkcell.pfnTransferDisplayInfoCell = ptsHost.TransferDisplayInfoCell;

        /*
        // FSTABLECBKFETCHWORD -- lepfnDuplicateCellBreakRecord;gacy =)
        tableobjInit.tablecbkfetchword.pfnGetTablePropertiesWord  = IntPtr.Zero;
        tableobjInit.tablecbkfetchword.pfnGetRowPropertiesWord    = IntPtr.Zero;
        tableobjInit.tablecbkfetchword.pfnGetNumberFiguresForTableRow = IntPtr.Zero;
        tableobjInit.tablecbkfetchword.pfnGetRowWidthWord = IntPtr.Zero;
        tableobjInit.tablecbkfetchword.pfnGetFiguresForTableRow   = IntPtr.Zero;
        tableobjInit.tablecbkfetchword.pfnFStopBeforeTableRowLr   = IntPtr.Zero;
        tableobjInit.tablecbkfetchword.pfnFIgnoreCollisionForTableRow = IntPtr.Zero;
        tableobjInit.tablecbkfetchword.pfnChangeRowHeightRestriction = IntPtr.Zero;
        */
    }


    private class ContextDesc
    {
        internal PTS.FSCONTEXTINFO ContextInfo;
        internal PTS.FSFLOATERINIT FloaterInit;
        internal bool InUse;
        internal IntPtr InstalledObjects;
        internal bool IsOptimalParagraphEnabled;
        internal WeakReference Owner;
        internal PtsHost PtsHost;
        internal PTS.FSIMETHODS SubpageParaInfo;
        internal PTS.FSIMETHODS SubtrackParaInfo;
        internal PTS.FSTABLEOBJINIT TableobjInit;
        internal TextFormatter TextFormatter;
        internal TextPenaltyModule TextPenaltyModule;
    }

    private sealed class PtsCacheShutDownListener : ShutDownListener
    {
        public PtsCacheShutDownListener(PtsCache target) : base(target)
        {
        }

        internal override void OnShutDown(object target, object sender, EventArgs e)
        {
            var ptsCache = (PtsCache)target;
            ptsCache.Shutdown();
        }
    }
}