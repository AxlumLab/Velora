// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Provides a view port for content of FlowDocument formatted
//              bottomless area.
//

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.PtsHost;
using MS.Internal.Text;
// Size
// ScrollViewer
// IScrollInfo
// FlowDocument
// Visual
// FlowDocumentPage

// TextDpi

namespace MS.Internal.Documents;

internal class FlowDocumentView : FrameworkElement, IScrollInfo, IServiceProvider
{
    private FlowDocument _document; // Hosted FlowDocument
    private FlowDocumentFormatter _formatter; // Bottomless formatter associated with FlowDocument
    private PageVisual _pageVisual; // Visual representing the content
    private ScrollData _scrollData; // IScrollInfo related data, if hosted by ScrollViewer
    private bool _suspendLayout; // Layout of the page is suspended.
    private DocumentPageTextView _textView; // TextView associated with this element.


    static FlowDocumentView()
    {
    }


    protected override int VisualChildrenCount => _pageVisual == null ? 0 : 1;


    internal FlowDocument Document
    {
        get => _document;
        set
        {
            if (_formatter != null) HandleFormatterSuspended(_formatter, EventArgs.Empty);
            _suspendLayout = false;
            _textView = null;
            _document = value;
            InvalidateMeasure();
            InvalidateVisual(); //ensure re-rendering
        }
    }

    internal FlowDocumentPage DocumentPage
    {
        get
        {
            if (_document != null)
            {
                EnsureFormatter();
                return _formatter.DocumentPage;
            }

            return null;
        }
    }


    void IScrollInfo.LineUp()
    {
        _scrollData?.LineUp(this);
    }

    void IScrollInfo.LineDown()
    {
        _scrollData?.LineDown(this);
    }

    void IScrollInfo.LineLeft()
    {
        _scrollData?.LineLeft(this);
    }

    void IScrollInfo.LineRight()
    {
        _scrollData?.LineRight(this);
    }

    void IScrollInfo.PageUp()
    {
        _scrollData?.PageUp(this);
    }

    void IScrollInfo.PageDown()
    {
        _scrollData?.PageDown(this);
    }

    void IScrollInfo.PageLeft()
    {
        _scrollData?.PageLeft(this);
    }

    void IScrollInfo.PageRight()
    {
        _scrollData?.PageRight(this);
    }

    void IScrollInfo.MouseWheelUp()
    {
        _scrollData?.MouseWheelUp(this);
    }

    void IScrollInfo.MouseWheelDown()
    {
        _scrollData?.MouseWheelDown(this);
    }

    void IScrollInfo.MouseWheelLeft()
    {
        _scrollData?.MouseWheelLeft(this);
    }

    void IScrollInfo.MouseWheelRight()
    {
        _scrollData?.MouseWheelRight(this);
    }

    void IScrollInfo.SetHorizontalOffset(double offset)
    {
        _scrollData?.SetHorizontalOffset(this, offset);
    }

    void IScrollInfo.SetVerticalOffset(double offset)
    {
        _scrollData?.SetVerticalOffset(this, offset);
    }

    Rect IScrollInfo.MakeVisible(Visual visual, Rect rectangle)
    {
        if (_scrollData == null)
            rectangle = Rect.Empty;
        else
            rectangle = _scrollData.MakeVisible(this, visual, rectangle);

        return rectangle;
    }

    bool IScrollInfo.CanVerticallyScroll
    {
        get => _scrollData != null ? _scrollData.CanVerticallyScroll : false;
        set => _scrollData?.CanVerticallyScroll = value;
    }

    bool IScrollInfo.CanHorizontallyScroll
    {
        get => _scrollData != null ? _scrollData.CanHorizontallyScroll : false;
        set => _scrollData?.CanHorizontallyScroll = value;
    }

    double IScrollInfo.ExtentWidth => _scrollData != null ? _scrollData.ExtentWidth : 0;

    double IScrollInfo.ExtentHeight => _scrollData != null ? _scrollData.ExtentHeight : 0;

    double IScrollInfo.ViewportWidth => _scrollData != null ? _scrollData.ViewportWidth : 0;

    double IScrollInfo.ViewportHeight => _scrollData != null ? _scrollData.ViewportHeight : 0;

    double IScrollInfo.HorizontalOffset => _scrollData != null ? _scrollData.HorizontalOffset : 0;

    double IScrollInfo.VerticalOffset => _scrollData != null ? _scrollData.VerticalOffset : 0;

    ScrollViewer IScrollInfo.ScrollOwner
    {
        get => _scrollData?.ScrollOwner;

        set
        {
            // Create cached scroll info.
            _scrollData ??= new ScrollData();
            _scrollData.SetScrollOwner(this, value);
        }
    }


    object IServiceProvider.GetService(Type serviceType)
    {
        object service = null;

        if (serviceType == typeof(ITextView))
        {
            if (_textView == null && _document != null)
                _textView = new DocumentPageTextView(this, _document.StructuralCache.TextContainer);
            service = _textView;
        }
        else if (serviceType == typeof(ITextContainer))
        {
            if (Document != null) service = Document.StructuralCache.TextContainer;
        }

        return service;
    }


    protected sealed override Size MeasureOverride(Size constraint)
    {
        Size desiredSize = new();

        if (_suspendLayout)
        {
            desiredSize = DesiredSize;
        }
        else if (Document != null)
        {
            // Create bottomless formatter, if necessary.
            EnsureFormatter();

            // Format bottomless content.
            _formatter.Format(constraint);

            // DesiredSize is set to the calculated size of the page.
            // If hosted by ScrollViewer, desired size is limited to constraint.
            if (_scrollData != null)
            {
                desiredSize.Width = Math.Min(constraint.Width, _formatter.DocumentPage.Size.Width);
                desiredSize.Height = Math.Min(constraint.Height, _formatter.DocumentPage.Size.Height);
            }
            else
            {
                desiredSize = _formatter.DocumentPage.Size;
            }
        }

        return desiredSize;
    }

    protected sealed override Size ArrangeOverride(Size arrangeSize)
    {
        var viewport = Rect.Empty;
        Vector offset;
        var invalidateScrollInfo = false;
        var safeArrangeSize = arrangeSize;

        if (!_suspendLayout)
        {
            // Convert to TextDpi and convert back to double, to make sure that we are not
            // getting rounding errors later.
            TextDpi.SnapToTextDpi(ref safeArrangeSize);

            if (Document != null)
            {
                // Create bottomless formatter, if necessary.
                EnsureFormatter();

                // Arrange bottomless content.
                if (_scrollData != null)
                {
                    if (!DoubleUtil.AreClose(_scrollData.Viewport, safeArrangeSize))
                    {
                        _scrollData.Viewport = safeArrangeSize;
                        invalidateScrollInfo = true;
                    }

                    if (!DoubleUtil.AreClose(_scrollData.Extent, _formatter.DocumentPage.Size))
                    {
                        _scrollData.Extent = _formatter.DocumentPage.Size;
                        invalidateScrollInfo = true;
                        // DocumentPage Size is calculated by converting double to int and then back to double.
                        // This conversion may produce rounding errors and force us to show scrollbars in cases
                        // when extent is within 1px from viewport. To workaround this issue, snap extent to viewport
                        // if we are within 1px range.
                        if (Math.Abs(_scrollData.ExtentWidth - _scrollData.ViewportWidth) < 1)
                            _scrollData.ExtentWidth = _scrollData.ViewportWidth;
                        if (Math.Abs(_scrollData.ExtentHeight - _scrollData.ViewportHeight) < 1)
                            _scrollData.ExtentHeight = _scrollData.ViewportHeight;
                    }

                    offset = new Vector(
                        Math.Max(0,
                            Math.Min(_scrollData.ExtentWidth - _scrollData.ViewportWidth,
                                _scrollData.HorizontalOffset)),
                        Math.Max(0,
                            Math.Min(_scrollData.ExtentHeight - _scrollData.ViewportHeight,
                                _scrollData.VerticalOffset)));
                    if (!DoubleUtil.AreClose(offset, _scrollData.Offset))
                    {
                        _scrollData.Offset = offset;
                        invalidateScrollInfo = true;
                    }

                    if (invalidateScrollInfo && _scrollData.ScrollOwner != null)
                        _scrollData.ScrollOwner.InvalidateScrollInfo();
                    viewport = new Rect(_scrollData.HorizontalOffset, _scrollData.VerticalOffset, safeArrangeSize.Width,
                        safeArrangeSize.Height);
                }

                _formatter.Arrange(safeArrangeSize, viewport);

                // Connect to visual tree.
                if (_pageVisual != _formatter.DocumentPage.Visual)
                {
                    _textView?.OnPageConnected();
                    if (_pageVisual != null) RemoveVisualChild(_pageVisual);
                    _pageVisual = (PageVisual)_formatter.DocumentPage.Visual;
                    AddVisualChild(_pageVisual);
                }

                // Set appropriate content offset
                if (_scrollData != null)
                    _pageVisual.Offset = new Vector(-_scrollData.HorizontalOffset, -_scrollData.VerticalOffset);

                // DocumentPage.Visual is always returned in LeftToRight FlowDirection. 
                // Hence, if the the current FlowDirection is RightToLeft, 
                // mirroring transform need to be applied to the content.
                PtsHelper.UpdateMirroringTransform(FlowDirection, FlowDirection.LeftToRight, _pageVisual,
                    safeArrangeSize.Width);
            }
            else
            {
                if (_pageVisual != null)
                {
                    _textView?.OnPageDisconnected();
                    RemoveVisualChild(_pageVisual);
                    _pageVisual = null;
                }

                // Arrange bottomless content.
                if (_scrollData != null)
                {
                    if (!DoubleUtil.AreClose(_scrollData.Viewport, safeArrangeSize))
                    {
                        _scrollData.Viewport = safeArrangeSize;
                        invalidateScrollInfo = true;
                    }

                    if (!DoubleUtil.AreClose(_scrollData.Extent, new Size()))
                    {
                        _scrollData.Extent = new Size();
                        invalidateScrollInfo = true;
                    }

                    if (!DoubleUtil.AreClose(_scrollData.Offset, new Vector()))
                    {
                        _scrollData.Offset = new Vector();
                        invalidateScrollInfo = true;
                    }

                    if (invalidateScrollInfo && _scrollData.ScrollOwner != null)
                        _scrollData.ScrollOwner.InvalidateScrollInfo();
                }
            }
        }

        return arrangeSize;
    }

    protected override Visual GetVisualChild(int index)
    {
        if (index != 0) throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
        return _pageVisual;
    }


    internal void SuspendLayout()
    {
        _suspendLayout = true;
        _pageVisual?.Opacity = 0.5;
    }

    internal void ResumeLayout()
    {
        _suspendLayout = false;
        _pageVisual?.Opacity = 1.0;
        InvalidateMeasure();
    }


    private void EnsureFormatter()
    {
        Invariant.Assert(_document != null);
        if (_formatter == null)
        {
            _formatter = _document.BottomlessFormatter;
            _formatter.ContentInvalidated += HandleContentInvalidated;
            _formatter.Suspended += HandleFormatterSuspended;
        }

        Invariant.Assert(_formatter == _document.BottomlessFormatter);
    }

    private void HandleContentInvalidated(object sender, EventArgs e)
    {
        Invariant.Assert(sender == _formatter);
        InvalidateMeasure();
        InvalidateVisual(); //ensure re-rendering
    }

    private void HandleFormatterSuspended(object sender, EventArgs e)
    {
        Invariant.Assert(sender == _formatter);

        // Disconnect formatter.
        _formatter.ContentInvalidated -= HandleContentInvalidated;
        _formatter.Suspended -= HandleFormatterSuspended;
        _formatter = null;

        // Disconnect any content associated with the formatter.
        if (_pageVisual != null && !_suspendLayout)
        {
            _textView?.OnPageDisconnected();
            RemoveVisualChild(_pageVisual);
            _pageVisual = null;
        }
    }
}