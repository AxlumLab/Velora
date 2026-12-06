// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

public class UIElementAutomationPeer : AutomationPeer
{
    private SynchronizedInputAdaptor _synchronizedInputPattern;

    public UIElementAutomationPeer(UIElement owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        Owner = owner;
    }

    public UIElement Owner { get; }

    public static AutomationPeer CreatePeerForElement(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return element.CreateAutomationPeer();
    }

    public static AutomationPeer FromElement(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return element.GetAutomationPeer();
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        List<AutomationPeer> children = null;

        iterate(Owner,
            delegate(AutomationPeer peer)
            {
                children ??= new List<AutomationPeer>();

                children.Add(peer);
                return false;
            });

        return children;
    }

    internal static AutomationPeer GetRootAutomationPeer(Visual rootVisual, IntPtr hwnd)
    {
        AutomationPeer root = null;

        iterate(rootVisual,
            delegate(AutomationPeer peer)
            {
                root = peer;
                return true;
            });

        root?.Hwnd = hwnd;

        return root;
    }

    //
    private static bool iterate(DependencyObject parent, IteratorCallback callback)
    {
        var done = false;

        if (parent != null)
        {
            AutomationPeer peer = null;
            var count = VisualTreeHelper.GetChildrenCount(parent);
            for (var i = 0; i < count && !done; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child != null
                    && child is UIElement
                    && (peer = CreatePeerForElement((UIElement)child)) != null)
                    done = callback(peer);
                else if (child != null
                         && child is UIElement3D
                         && (peer = UIElement3DAutomationPeer.CreatePeerForElement((UIElement3D)child)) != null)
                    done = callback(peer);
                else
                    done = iterate(child, callback);
            }
        }

        return done;
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        //Support synchronized input
        if (patternInterface == PatternInterface.SynchronizedInput)
        {
            // Adaptor object is used here to avoid loading UIA assemblies in non-UIA scenarios.
            _synchronizedInputPattern ??= new SynchronizedInputAdaptor(Owner);
            return _synchronizedInputPattern;
        }

        return null;
    }


    //
    // P R O P E R T I E S 
    //

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override string GetAutomationIdCore()
    {
        return AutomationProperties.GetAutomationId(Owner);
    }

    protected override string GetNameCore()
    {
        return AutomationProperties.GetName(Owner);
    }

    protected override string GetHelpTextCore()
    {
        return AutomationProperties.GetHelpText(Owner);
    }

    protected override Rect GetBoundingRectangleCore()
    {
        var presentationSource = PresentationSource.CriticalFromVisual(Owner);

        // If there's no source, the element is not visible, return empty rect
        if (presentationSource == null)
            return Rect.Empty;


        // If the source isn't an HwnSource, there's not much we can do, return empty rect
        if (presentationSource is not HwndSource hwndSource)
            return Rect.Empty;

        Rect rectElement = new(new Point(0, 0), Owner.RenderSize);
        var rectRoot = PointUtil.ElementToRoot(rectElement, Owner, presentationSource);
        var rectClient = PointUtil.RootToClient(rectRoot, presentationSource);
        var rectScreen = PointUtil.ClientToScreen(rectClient, hwndSource);

        return rectScreen;
    }

    internal override Rect GetVisibleBoundingRectCore()
    {
        var presentationSource = PresentationSource.CriticalFromVisual(Owner);

        // If there's no source, the element is not visible, return empty rect
        if (presentationSource == null)
            return Rect.Empty;


        // If the source isn't an HwnSource, there's not much we can do, return empty rect
        if (presentationSource is not HwndSource hwndSource)
            return Rect.Empty;

        var rectElement = CalculateVisibleBoundingRect(Owner);
        var rectRoot = PointUtil.ElementToRoot(rectElement, Owner, presentationSource);
        var rectClient = PointUtil.RootToClient(rectRoot, presentationSource);
        var rectScreen = PointUtil.ClientToScreen(rectClient, hwndSource);

        return rectScreen;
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

            case IsOffscreenBehavior.FromClip:
            {
                var isOffscreen = !Owner.IsVisible;

                if (!isOffscreen)
                {
                    var boundingRect = CalculateVisibleBoundingRect(Owner);

                    isOffscreen = DoubleUtil.AreClose(boundingRect, Rect.Empty) ||
                                  DoubleUtil.AreClose(boundingRect.Height, 0) ||
                                  DoubleUtil.AreClose(boundingRect.Width, 0);
                }

                return isOffscreen;
            }

            default:
                return !Owner.IsVisible;
        }
    }


    internal static Rect CalculateVisibleBoundingRect(UIElement owner)
    {
        Rect boundingRect = new(owner.RenderSize);

        // Compute visible portion of the rectangle.

        var parent = VisualTreeHelper.GetParent(owner);

        while (parent != null &&
               !DoubleUtil.AreClose(boundingRect, Rect.Empty) &&
               !DoubleUtil.AreClose(boundingRect.Height, 0) &&
               !DoubleUtil.AreClose(boundingRect.Width, 0))
        {
            if (parent is Visual visualParent)
            {
                var clipGeometry = VisualTreeHelper.GetClip(visualParent);
                if (clipGeometry != null)
                {
                    var transform = owner.TransformToAncestor(visualParent).Inverse;
                    // Safer version of transform to descendent (doing the inverse ourself and saves us changing the co-ordinate space of the owner's bounding rectangle), 
                    // we want the rect inside of our space. (Which is always rectangular and much nicer to work with)
                    if (transform != null)
                    {
                        var clipBounds = clipGeometry.Bounds;
                        clipBounds = transform.TransformBounds(clipBounds);
                        boundingRect.Intersect(clipBounds);
                    }
                    else
                    {
                        // No visibility if non-invertable transform exists.
                        boundingRect = Rect.Empty;
                    }
                }
            }

            parent = VisualTreeHelper.GetParent(parent);
        }

        return boundingRect;
    }

    protected override AutomationOrientation GetOrientationCore()
    {
        return AutomationOrientation.None;
    }

    protected override string GetItemTypeCore()
    {
        return AutomationProperties.GetItemType(Owner);
    }

    protected override string GetClassNameCore()
    {
        return string.Empty;
    }

    protected override string GetItemStatusCore()
    {
        return AutomationProperties.GetItemStatus(Owner);
    }

    protected override bool IsRequiredForFormCore()
    {
        return AutomationProperties.GetIsRequiredForForm(Owner);
    }

    protected override bool IsKeyboardFocusableCore()
    {
        return Keyboard.IsFocusable(Owner);
    }

    protected override bool HasKeyboardFocusCore()
    {
        return Owner.IsKeyboardFocused;
    }

    protected override bool IsEnabledCore()
    {
        return Owner.IsEnabled;
    }

    protected override bool IsDialogCore()
    {
        return AutomationProperties.GetIsDialog(Owner);
    }

    protected override bool IsPasswordCore()
    {
        return false;
    }

    protected override bool IsContentElementCore()
    {
        return true;
    }

    protected override bool IsControlElementCore()
    {
        // We only want this peer to show up in the Control view if it is visible
        // For compat we allow falling back to legacy behavior (returning true always)
        // based on AppContext flags, IncludeInvisibleElementsInControlView evaluates them.
        return IncludeInvisibleElementsInControlView || Owner.IsVisible;
    }

    protected override AutomationPeer GetLabeledByCore()
    {
        var element = AutomationProperties.GetLabeledBy(Owner);
        if (element != null)
            return element.GetAutomationPeer();

        return null;
    }

    protected override string GetAcceleratorKeyCore()
    {
        return AutomationProperties.GetAcceleratorKey(Owner);
    }

    protected override string GetAccessKeyCore()
    {
        var result = AutomationProperties.GetAccessKey(Owner);
        if (string.IsNullOrEmpty(result))
            return AccessKeyManager.InternalGetAccessKeyCharacter(Owner);

        return string.Empty;
    }

    protected override AutomationLiveSetting GetLiveSettingCore()
    {
        return AutomationProperties.GetLiveSetting(Owner);
    }

    protected override int GetPositionInSetCore()
    {
        var positionInSet = AutomationProperties.GetPositionInSet(Owner);

        if (positionInSet == AutomationProperties.AutomationPositionInSetDefault)
        {
            // If a value has been set for <see cref="UIElement.PositionAndSizeOfSetController"/>
            // forward the call to that element, otherwise return the default value.
            var element = Owner.PositionAndSizeOfSetController;
            if (element != null)
            {
                var peer = FromElement(element);
                peer = peer.EventsSource ?? peer;
                if (peer != null)
                    try
                    {
                        positionInSet = peer.GetPositionInSet();
                    }
                    catch (ElementNotAvailableException)
                    {
                        positionInSet = AutomationProperties.AutomationPositionInSetDefault;
                    }
            }
        }

        return positionInSet;
    }

    protected override int GetSizeOfSetCore()
    {
        var sizeOfSet = AutomationProperties.GetSizeOfSet(Owner);

        if (sizeOfSet == AutomationProperties.AutomationSizeOfSetDefault)
        {
            // If a value has been set for <see cref="UIElement.PositionAndSizeOfSetController"/>
            // forward the call to that element, otherwise return the default value.
            var element = Owner.PositionAndSizeOfSetController;
            if (element != null)
            {
                var peer = FromElement(element);
                peer = peer.EventsSource ?? peer;
                if (peer != null)
                    try
                    {
                        sizeOfSet = peer.GetSizeOfSet();
                    }
                    catch (ElementNotAvailableException)
                    {
                        sizeOfSet = AutomationProperties.AutomationSizeOfSetDefault;
                    }
            }
        }

        return sizeOfSet;
    }

    protected override AutomationHeadingLevel GetHeadingLevelCore()
    {
        return AutomationProperties.GetHeadingLevel(Owner);
    }

    //
    // M E T H O D S
    //

    protected override Point GetClickablePointCore()
    {
        Point pt = new(double.NaN, double.NaN);

        var presentationSource = PresentationSource.CriticalFromVisual(Owner);

        // If there's no source, the element is not visible, return (double.NaN, double.NaN) point
        if (presentationSource == null)
            return pt;


        // If the source isn't an HwnSource, there's not much we can do, return (double.NaN, double.NaN) point
        if (presentationSource is not HwndSource hwndSource)
            return pt;

        Rect rectElement = new(new Point(0, 0), Owner.RenderSize);
        var rectRoot = PointUtil.ElementToRoot(rectElement, Owner, presentationSource);
        var rectClient = PointUtil.RootToClient(rectRoot, presentationSource);
        var rectScreen = PointUtil.ClientToScreen(rectClient, hwndSource);

        pt = new Point(rectScreen.Left + rectScreen.Width * 0.5, rectScreen.Top + rectScreen.Height * 0.5);

        return pt;
    }

    protected override void SetFocusCore()
    {
        if (!Owner.Focus())
            throw new InvalidOperationException(SR.SetFocusFailed);
    }

    private delegate bool IteratorCallback(AutomationPeer peer);
}