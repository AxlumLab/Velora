// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: AutomationPeer associated with flow and fixed documents.
//

using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Automation;
using MS.Internal.Documents;
// ITextContainer
// HwndSource
// Visual
// PointUtil
// TextAdaptor

// TextContainerHelper

namespace System.Windows.Automation.Peers;

public class DocumentAutomationPeer : ContentTextAutomationPeer
{
    private readonly ITextContainer _textContainer;
    private ITextPointer _childrenEnd;

    private ITextPointer _childrenStart;
    private TextAdaptor _textPattern;

    public DocumentAutomationPeer(FrameworkContentElement owner)
        : base(owner)
    {
        if (owner is IServiceProvider)
        {
            _textContainer = ((IServiceProvider)owner).GetService(typeof(ITextContainer)) as ITextContainer;
            if (_textContainer != null) _textPattern = new TextAdaptor(this, _textContainer);
        }
    }

    internal void OnDisconnected()
    {
        _textPattern?.Dispose();
        _textPattern = null;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        if (_childrenStart != null && _childrenEnd != null)
        {
            var textContainer = ((IServiceProvider)Owner).GetService(typeof(ITextContainer)) as ITextContainer;
            return TextContainerHelper.GetAutomationPeersFromRange(_childrenStart, _childrenEnd, textContainer.Start);
        }

        return null;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object returnValue = null;

        if (patternInterface == PatternInterface.Text)
        {
            if (_textPattern == null)
                if (Owner is IServiceProvider)
                    if (((IServiceProvider)Owner).GetService(typeof(ITextContainer)) is ITextContainer textContainer)
                        _textPattern = new TextAdaptor(this, textContainer);

            returnValue = _textPattern;
        }
        else
        {
            returnValue = base.GetPattern(patternInterface);
        }

        return returnValue;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Document;
    }

    protected override string GetClassNameCore()
    {
        return "Document";
    }

    protected override bool IsControlElementCore()
    {
        // We only want this peer to show up in the Control view if it is visible
        // For compat we allow falling back to legacy behavior (returning true always)
        // based on AppContext flags, IncludeInvisibleElementsInControlView evaluates them.
        if (IncludeInvisibleElementsInControlView) return true;

        var textView = _textContainer?.TextView;
        var uiElement = textView?.RenderScope;
        return uiElement?.IsVisible == true;
    }

    protected override Rect GetBoundingRectangleCore()
    {
        var boundingRect = CalculateBoundingRect(false, out var uiScope);
        if (boundingRect != Rect.Empty && uiScope != null)
            if (PresentationSource.CriticalFromVisual(uiScope) is HwndSource hwndSource)
            {
                boundingRect = PointUtil.ElementToRoot(boundingRect, uiScope, hwndSource);
                boundingRect = PointUtil.RootToClient(boundingRect, hwndSource);
                boundingRect = PointUtil.ClientToScreen(boundingRect, hwndSource);
            }

        return boundingRect;
    }

    protected override Point GetClickablePointCore()
    {
        Point point = new();
        var boundingRect = CalculateBoundingRect(true, out var uiScope);
        if (boundingRect != Rect.Empty && uiScope != null)
            if (PresentationSource.CriticalFromVisual(uiScope) is HwndSource hwndSource)
            {
                boundingRect = PointUtil.ElementToRoot(boundingRect, uiScope, hwndSource);
                boundingRect = PointUtil.RootToClient(boundingRect, hwndSource);
                boundingRect = PointUtil.ClientToScreen(boundingRect, hwndSource);
                point = new Point(boundingRect.Left + boundingRect.Width * 0.1,
                    boundingRect.Top + boundingRect.Height * 0.1);
            }

        return point;
    }

    protected override bool IsOffscreenCore()
    {
        var behavior = AutomationProperties.GetIsOffscreenBehavior(Owner);

        switch (behavior)
        {
            case IsOffscreenBehavior.Onscreen:
                return false;

            case IsOffscreenBehavior.Offscreen:
                return true;

            default:
            {
                var boundingRect = CalculateBoundingRect(true, out var uiScope);
                return DoubleUtil.AreClose(boundingRect, Rect.Empty) || uiScope == null;
            }
        }
    }

    internal override List<AutomationPeer> GetAutomationPeersFromRange(ITextPointer start, ITextPointer end)
    {
        _childrenStart = start.CreatePointer();
        _childrenEnd = end.CreatePointer();
        ResetChildrenCache();
        return GetChildren();
    }

    private Rect CalculateBoundingRect(bool clipToVisible, out UIElement uiScope)
    {
        uiScope = null;
        var boundingRect = Rect.Empty;
        if (Owner is IServiceProvider)
        {
            var textContainer = ((IServiceProvider)Owner).GetService(typeof(ITextContainer)) as ITextContainer;
            var textView = textContainer?.TextView;
            if (textView != null)
            {
                // Make sure TextView is updated
                if (!textView.IsValid)
                {
                    if (!textView.Validate()) textView = null;
                    if (textView != null && !textView.IsValid) textView = null;
                }

                // Get bounding rect from TextView.
                if (textView != null)
                {
                    boundingRect = new Rect(textView.RenderScope.RenderSize);
                    uiScope = textView.RenderScope;

                    // Compute visible portion of the rectangle.
                    if (clipToVisible)
                    {
                        Visual visual = textView.RenderScope;
                        while (visual != null && boundingRect != Rect.Empty)
                        {
                            if (VisualTreeHelper.GetClip(visual) != null)
                            {
                                var transform = textView.RenderScope.TransformToAncestor(visual).Inverse;
                                // Safer version of transform to descendent (doing the inverse ourself), 
                                // we want the rect inside of our space. (Which is always rectangular and much nicer to work with)
                                if (transform != null)
                                {
                                    var clipBounds = VisualTreeHelper.GetClip(visual).Bounds;
                                    clipBounds = transform.TransformBounds(clipBounds);
                                    boundingRect.Intersect(clipBounds);
                                }
                                else
                                {
                                    // No visibility if non-invertable transform exists.
                                    boundingRect = Rect.Empty;
                                }
                            }

                            visual = VisualTreeHelper.GetParent(visual) as Visual;
                        }
                    }
                }
            }
        }

        return boundingRect;
    }
}