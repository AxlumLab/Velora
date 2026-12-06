// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
//
// Description: PTS structural cache related data. 
//


using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.PtsHost.UnsafeNativeMethods;

namespace MS.Internal.PtsHost;

internal sealed class StructuralCache
{
    private FlowDocumentPage _currentPage;

    private Flags _flags;

    private NaturalLanguageHyphenator _hyphenator;

    private bool _illegalTreeChangeDetected;

    private PtsContext _ptsContext;

    private Section _section;

    private TextFormatterHost _textFormatterHost;


    internal StructuralCache(FlowDocument owner, TextContainer textContainer)
    {
        Invariant.Assert(owner != null);
        Invariant.Assert(textContainer != null);
        Invariant.Assert(textContainer.Parent != null);

        FormattingOwner = owner;
        TextContainer = textContainer;
        BackgroundFormatInfo = new BackgroundFormatInfo(this);
    }


    internal DependencyObject PropertyOwner => TextContainer.Parent;

    internal FlowDocument FormattingOwner { get; }

    internal Section Section
    {
        get
        {
            EnsurePtsContext();
            return _section;
        }
    }

    internal NaturalLanguageHyphenator Hyphenator
    {
        get
        {
            EnsureHyphenator();
            return _hyphenator;
        }
    }

    internal PtsContext PtsContext
    {
        get
        {
            EnsurePtsContext();
            return _ptsContext;
        }
    }

    internal DocumentFormatContext CurrentFormatContext { get; private set; }

    internal DocumentArrangeContext CurrentArrangeContext { get; private set; }

    internal TextFormatterHost TextFormatterHost
    {
        get
        {
            EnsurePtsContext();
            return _textFormatterHost;
        }
    }

    internal TextContainer TextContainer { get; }

    internal FlowDirection PageFlowDirection { get; set; }

    internal bool ForceReformat { get; set; }

    internal bool DestroyStructure { get; private set; }

    internal DtrList DtrList { get; private set; }

    internal bool IsDeferredVisualCreationSupported => _currentPage != null && !_currentPage.FinitePage;

    internal BackgroundFormatInfo BackgroundFormatInfo { get; }

    internal bool IsOptimalParagraphEnabled
    {
        get
        {
            if (PtsContext.IsOptimalParagraphEnabled)
                return (bool)PropertyOwner.GetValue(FlowDocument.IsOptimalParagraphEnabledProperty);
            return false;
        }
    }

    internal bool IsFormattingInProgress
    {
        get => CheckFlags(Flags.FormattingInProgress);
        set => SetFlags(value, Flags.FormattingInProgress);
    }

    internal bool IsContentChangeInProgress
    {
        get => CheckFlags(Flags.ContentChangeInProgress);
        set => SetFlags(value, Flags.ContentChangeInProgress);
    }

    internal bool IsFormattedOnce
    {
        get => CheckFlags(Flags.FormattedOnce);
        set => SetFlags(value, Flags.FormattedOnce);
    }

    ~StructuralCache()
    {
        // Notify the PtsCache about the fact that PtsContext needs to be destroyed.
        // NOTE: It is safe to access PtsContext, because the PtsContext
        //       does not have a finalizer.
        if (_ptsContext != null) PtsCache.ReleaseContext(_ptsContext);
    }


    internal IDisposable SetDocumentFormatContext(FlowDocumentPage currentPage)
    {
        if (!CheckFlags(Flags.FormattedOnce))
        {
            SetFlags(true, Flags.FormattedOnce);
            FormattingOwner.InitializeForFirstFormatting();
        }

        return new DocumentFormatContext(this, currentPage);
    }

    internal IDisposable SetDocumentArrangeContext(FlowDocumentPage currentPage)
    {
        return new DocumentArrangeContext(this, currentPage);
    }

    internal IDisposable SetDocumentVisualValidationContext(FlowDocumentPage currentPage)
    {
        return new DocumentVisualValidationContext(this, currentPage);
    }

    internal void DetectInvalidOperation()
    {
        if (_illegalTreeChangeDetected) throw new InvalidOperationException(SR.IllegalTreeChangeDetectedPostAction);
    }

    internal void OnInvalidOperationDetected()
    {
        if (_currentPage != null) _illegalTreeChangeDetected = true;
    }

    internal void InvalidateFormatCache(bool destroyStructure)
    {
        if (_section != null)
        {
            _section.InvalidateFormatCache();
            DestroyStructure = DestroyStructure || destroyStructure;
            // Formatting caches are acquired during page formatting (full or incremental).
            // But since there is no DTR available, need to force reformatting 
            // to reacquire formatting caches.
            ForceReformat = true;
        }
    }

    internal void AddDirtyTextRange(DirtyTextRange dtr)
    {
        DtrList ??= new DtrList();
        DtrList.Merge(dtr);
    }

    internal DtrList DtrsFromRange(int dcpNew, int cchOld)
    {
        return DtrList?.DtrsFromRange(dcpNew, cchOld);
    }

    internal void ClearUpdateInfo(bool destroyStructureCache)
    {
        DtrList = null;
        ForceReformat = false;
        DestroyStructure = false;

        /*
         * Have to make sure the ptsContext is not disposed
         * as the resulting call to ReleaseHandle will throw an exception.
         *
         * This is possible when the dispatcher.Shutdown event fires before
         * the Visibility changed event fires.
         **/
        if (_section != null && !_ptsContext.Disposed)
        {
            if (destroyStructureCache) _section.DestroyStructure();
            _section.ClearUpdateInfo();
        }
    }

    internal void ThrottleBackgroundFormatting()
    {
        BackgroundFormatInfo.ThrottleBackgroundFormatting();
    }

    internal bool HasPtsContext()
    {
        return _ptsContext != null;
    }


    private void EnsureHyphenator()
    {
        _hyphenator ??= new NaturalLanguageHyphenator();
    }

    private void EnsurePtsContext()
    {
        if (_ptsContext == null)
        {
            var textFormattingMode = TextOptions.GetTextFormattingMode(PropertyOwner);
            _ptsContext = new PtsContext(true, textFormattingMode);
            _textFormatterHost = new TextFormatterHost(_ptsContext.TextFormatter, textFormattingMode,
                FormattingOwner.PixelsPerDip);

            _section = new Section(this);
        }
    }

    private void SetFlags(bool value, Flags flags)
    {
        _flags = value ? _flags | flags : _flags & ~flags;
    }

    private bool CheckFlags(Flags flags)
    {
        return (_flags & flags) == flags;
    }

    [Flags]
    private enum Flags
    {
        FormattedOnce = 0x001, // Element has been formatted at least once.
        ContentChangeInProgress = 0x002, // Content change is in progress.
        FormattingInProgress = 0x008 // Formatting operation in progress.
    }


    internal abstract class DocumentOperationContext
    {
        protected readonly StructuralCache _owner;

        internal DocumentOperationContext(StructuralCache owner, FlowDocumentPage page)
        {
            Invariant.Assert(owner != null, "Invalid owner object.");
            Invariant.Assert(page != null, "Invalid page object.");
            Invariant.Assert(owner._currentPage == null,
                "Page formatting reentrancy detected. Trying to create second _DocumentPageContext for the same StructuralCache.");

            _owner = owner;
            _owner._currentPage = page;
            _owner._illegalTreeChangeDetected = false;
            owner.PtsContext.Enter();
        }

        internal Size DocumentPageSize => _owner._currentPage.Size;

        internal Thickness DocumentPageMargin => _owner._currentPage.Margin;

        protected void Dispose()
        {
            Invariant.Assert(_owner._currentPage != null, "DocumentPageContext is already disposed.");

            try
            {
                _owner.PtsContext.Leave();
            }
            finally
            {
                _owner._currentPage = null;
            }
        }
    }

    internal class DocumentFormatContext : DocumentOperationContext, IDisposable
    {
        private readonly Stack<DocumentFormatInfo> _documentFormatInfoStack = new();

        private DocumentFormatInfo _currentFormatInfo;

        internal DocumentFormatContext(StructuralCache owner, FlowDocumentPage page) : base(owner, page)
        {
            _owner.CurrentFormatContext = this;
        }

        internal double PageHeight => _currentFormatInfo.PageSize.Height;

        internal double PageWidth => _currentFormatInfo.PageSize.Width;

        internal Size PageSize => _currentFormatInfo.PageSize;

        internal Thickness PageMargin => _currentFormatInfo.PageMargin;

        internal bool IncrementalUpdate => _currentFormatInfo.IncrementalUpdate;

        internal bool FinitePage => _currentFormatInfo.FinitePage;

        internal PTS.FSRECT PageRect => new(new Rect(0, 0, PageWidth, PageHeight));

        internal PTS.FSRECT PageMarginRect =>
            new(new Rect(PageMargin.Left, PageMargin.Top,
                PageSize.Width - PageMargin.Left - PageMargin.Right,
                PageSize.Height - PageMargin.Top - PageMargin.Bottom));

        internal TextPointer DependentMax
        {
            set => _owner._currentPage.DependentMax = value;
        }

        void IDisposable.Dispose()
        {
            _owner.CurrentFormatContext = null;

            base.Dispose();
            GC.SuppressFinalize(this);
        }

        internal void OnFormatLine()
        {
            _owner._currentPage.OnFormatLine();
        }

        internal void PushNewPageData(Size pageSize, Thickness pageMargin, bool incrementalUpdate, bool finitePage)
        {
            _documentFormatInfoStack.Push(_currentFormatInfo);

            _currentFormatInfo.PageSize = pageSize;
            _currentFormatInfo.PageMargin = pageMargin;
            _currentFormatInfo.IncrementalUpdate = incrementalUpdate;
            _currentFormatInfo.FinitePage = finitePage;
        }

        internal void PopPageData()
        {
            _currentFormatInfo = _documentFormatInfoStack.Pop();
        }


        private struct DocumentFormatInfo
        {
            internal Size PageSize;
            internal Thickness PageMargin;
            internal bool IncrementalUpdate;
            internal bool FinitePage;
        }
    }

    internal class DocumentArrangeContext : DocumentOperationContext, IDisposable
    {
        private readonly Stack<DocumentArrangeInfo> _documentArrangeInfoStack = new();

        private DocumentArrangeInfo _currentArrangeInfo;

        internal DocumentArrangeContext(StructuralCache owner, FlowDocumentPage page) : base(owner, page)
        {
            _owner.CurrentArrangeContext = this;
        }


        internal PageContext PageContext => _currentArrangeInfo.PageContext;

        internal PTS.FSRECT ColumnRect => _currentArrangeInfo.ColumnRect;

        internal bool FinitePage => _currentArrangeInfo.FinitePage;

        void IDisposable.Dispose()
        {
            GC.SuppressFinalize(this);
            _owner.CurrentArrangeContext = null;

            base.Dispose();
        }

        internal void PushNewPageData(PageContext pageContext, PTS.FSRECT columnRect, bool finitePage)
        {
            _documentArrangeInfoStack.Push(_currentArrangeInfo);

            _currentArrangeInfo.PageContext = pageContext;
            _currentArrangeInfo.ColumnRect = columnRect;
            _currentArrangeInfo.FinitePage = finitePage;
        }

        internal void PopPageData()
        {
            _currentArrangeInfo = _documentArrangeInfoStack.Pop();
        }


        private struct DocumentArrangeInfo
        {
            internal PageContext PageContext;
            internal PTS.FSRECT ColumnRect;
            internal bool FinitePage;
        }
    }

    internal class DocumentVisualValidationContext : DocumentOperationContext, IDisposable
    {
        internal DocumentVisualValidationContext(StructuralCache owner, FlowDocumentPage page) : base(owner, page)
        {
        }


        void IDisposable.Dispose()
        {
            GC.SuppressFinalize(this);
            base.Dispose();
        }
    }
}