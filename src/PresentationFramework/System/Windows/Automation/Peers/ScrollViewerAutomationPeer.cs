// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using MS.Internal;

namespace System.Windows.Automation.Peers;

public class ScrollViewerAutomationPeer : FrameworkElementAutomationPeer, IScrollProvider
{
    public ScrollViewerAutomationPeer(ScrollViewer owner) : base(owner)
    {
    }

    // Private *Scrollable properties used to determine scrollability for IScrollProvider implemenation.
    private bool HorizontallyScrollable
    {
        get
        {
            var owner = (ScrollViewer)Owner;
            return owner.ScrollInfo != null && DoubleUtil.GreaterThan(owner.ExtentWidth, owner.ViewportWidth);
        }
    }

    private bool VerticallyScrollable
    {
        get
        {
            var owner = (ScrollViewer)Owner;
            return owner.ScrollInfo != null && DoubleUtil.GreaterThan(owner.ExtentHeight, owner.ViewportHeight);
        }
    }


    void IScrollProvider.Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount)
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var scrollHorizontally = horizontalAmount != ScrollAmount.NoAmount;
        var scrollVertically = verticalAmount != ScrollAmount.NoAmount;

        var owner = (ScrollViewer)Owner;

        if ((scrollHorizontally && !HorizontallyScrollable) || (scrollVertically && !VerticallyScrollable))
            throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);

        switch (horizontalAmount)
        {
            case ScrollAmount.LargeDecrement:
                owner.PageLeft();
                break;
            case ScrollAmount.SmallDecrement:
                owner.LineLeft();
                break;
            case ScrollAmount.SmallIncrement:
                owner.LineRight();
                break;
            case ScrollAmount.LargeIncrement:
                owner.PageRight();
                break;
            case ScrollAmount.NoAmount:
                break;
            default:
                throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);
        }

        switch (verticalAmount)
        {
            case ScrollAmount.LargeDecrement:
                owner.PageUp();
                break;
            case ScrollAmount.SmallDecrement:
                owner.LineUp();
                break;
            case ScrollAmount.SmallIncrement:
                owner.LineDown();
                break;
            case ScrollAmount.LargeIncrement:
                owner.PageDown();
                break;
            case ScrollAmount.NoAmount:
                break;
            default:
                throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);
        }
    }

    void IScrollProvider.SetScrollPercent(double horizontalPercent, double verticalPercent)
    {
        if (!IsEnabled())
            throw new ElementNotEnabledException();

        var scrollHorizontally = horizontalPercent != ScrollPatternIdentifiers.NoScroll;
        var scrollVertically = verticalPercent != ScrollPatternIdentifiers.NoScroll;

        var owner = (ScrollViewer)Owner;

        if ((scrollHorizontally && !HorizontallyScrollable) || (scrollVertically && !VerticallyScrollable))
            throw new InvalidOperationException(SR.UIA_OperationCannotBePerformed);

        if ((scrollHorizontally && horizontalPercent < 0.0) || horizontalPercent > 100.0)
            throw new ArgumentOutOfRangeException(nameof(horizontalPercent),
                SR.Format(SR.ScrollViewer_OutOfRange, "horizontalPercent",
                    horizontalPercent.ToString(CultureInfo.InvariantCulture), "0", "100"));
        if ((scrollVertically && verticalPercent < 0.0) || verticalPercent > 100.0)
            throw new ArgumentOutOfRangeException(nameof(verticalPercent),
                SR.Format(SR.ScrollViewer_OutOfRange, "verticalPercent",
                    verticalPercent.ToString(CultureInfo.InvariantCulture), "0", "100"));

        if (scrollHorizontally)
            owner.ScrollToHorizontalOffset((owner.ExtentWidth - owner.ViewportWidth) * horizontalPercent * 0.01);
        if (scrollVertically)
            owner.ScrollToVerticalOffset((owner.ExtentHeight - owner.ViewportHeight) * verticalPercent * 0.01);
    }

    double IScrollProvider.HorizontalScrollPercent
    {
        get
        {
            if (!HorizontallyScrollable) return ScrollPatternIdentifiers.NoScroll;
            var owner = (ScrollViewer)Owner;
            return owner.HorizontalOffset * 100.0 / (owner.ExtentWidth - owner.ViewportWidth);
        }
    }

    double IScrollProvider.VerticalScrollPercent
    {
        get
        {
            if (!VerticallyScrollable) return ScrollPatternIdentifiers.NoScroll;
            var owner = (ScrollViewer)Owner;
            return owner.VerticalOffset * 100.0 / (owner.ExtentHeight - owner.ViewportHeight);
        }
    }

    double IScrollProvider.HorizontalViewSize
    {
        get
        {
            var owner = (ScrollViewer)Owner;
            if (owner.ScrollInfo == null || DoubleUtil.IsZero(owner.ExtentWidth)) return 100.0;
            return Math.Min(100.0, owner.ViewportWidth * 100.0 / owner.ExtentWidth);
        }
    }

    double IScrollProvider.VerticalViewSize
    {
        get
        {
            var owner = (ScrollViewer)Owner;
            if (owner.ScrollInfo == null || DoubleUtil.IsZero(owner.ExtentHeight)) return 100f;
            return Math.Min(100.0, owner.ViewportHeight * 100.0 / owner.ExtentHeight);
        }
    }

    bool IScrollProvider.HorizontallyScrollable => HorizontallyScrollable;

    bool IScrollProvider.VerticallyScrollable => VerticallyScrollable;

    protected override string GetClassNameCore()
    {
        return "ScrollViewer";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Pane;
    }

    protected override bool IsControlElementCore()
    {
        // Return false if ScrollViewer is part of a ControlTemplate, otherwise return the base method
        var sv = (ScrollViewer)Owner;
        var templatedParent = sv.TemplatedParent;

        // If the templatedParent is a ContentPresenter, this ScrollViewer is generated from a DataTemplate
        if (templatedParent is null or ContentPresenter) return base.IsControlElementCore();

        return false;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Scroll) return this;

        return base.GetPattern(patternInterface);
    }

    private static bool AutomationIsScrollable(double extent, double viewport)
    {
        return DoubleUtil.GreaterThan(extent, viewport);
    }

    private static double AutomationGetScrollPercent(double extent, double viewport, double actualOffset)
    {
        if (!AutomationIsScrollable(extent, viewport)) return ScrollPatternIdentifiers.NoScroll;
        return actualOffset * 100.0 / (extent - viewport);
    }

    private static double AutomationGetViewSize(double extent, double viewport)
    {
        if (DoubleUtil.IsZero(extent)) return 100.0;
        return Math.Min(100.0, viewport * 100.0 / extent);
    }

    // This helper synchronously fires automation PropertyChange events for every IScrollProvider property that has changed.
    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseAutomationEvents(double extentX,
        double extentY,
        double viewportX,
        double viewportY,
        double offsetX,
        double offsetY)
    {
        var isp = (IScrollProvider)this;

        if (AutomationIsScrollable(extentX, viewportX) != isp.HorizontallyScrollable)
            RaisePropertyChangedEvent(
                ScrollPatternIdentifiers.HorizontallyScrollableProperty,
                AutomationIsScrollable(extentX, viewportX),
                isp.HorizontallyScrollable);
        if (AutomationIsScrollable(extentY, viewportY) != isp.VerticallyScrollable)
            RaisePropertyChangedEvent(
                ScrollPatternIdentifiers.VerticallyScrollableProperty,
                AutomationIsScrollable(extentY, viewportY),
                isp.VerticallyScrollable);
        if (AutomationGetViewSize(extentX, viewportX) != isp.HorizontalViewSize)
            RaisePropertyChangedEvent(
                ScrollPatternIdentifiers.HorizontalViewSizeProperty,
                AutomationGetViewSize(extentX, viewportX),
                isp.HorizontalViewSize);
        if (AutomationGetViewSize(extentY, viewportY) != isp.VerticalViewSize)
            RaisePropertyChangedEvent(
                ScrollPatternIdentifiers.VerticalViewSizeProperty,
                AutomationGetViewSize(extentY, viewportY),
                isp.VerticalViewSize);
        if (AutomationGetScrollPercent(extentX, viewportX, offsetX) != isp.HorizontalScrollPercent)
            RaisePropertyChangedEvent(
                ScrollPatternIdentifiers.HorizontalScrollPercentProperty,
                AutomationGetScrollPercent(extentX, viewportX, offsetX),
                isp.HorizontalScrollPercent);
        if (AutomationGetScrollPercent(extentY, viewportY, offsetY) != isp.VerticalScrollPercent)
            RaisePropertyChangedEvent(
                ScrollPatternIdentifiers.VerticalScrollPercentProperty,
                AutomationGetScrollPercent(extentY, viewportY, offsetY),
                isp.VerticalScrollPercent);
    }
}