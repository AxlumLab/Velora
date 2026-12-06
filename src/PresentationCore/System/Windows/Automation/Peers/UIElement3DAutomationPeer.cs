// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

public class UIElement3DAutomationPeer : AutomationPeer
{
    private SynchronizedInputAdaptor _synchronizedInputPattern;

    public UIElement3DAutomationPeer(UIElement3D owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        Owner = owner;
    }

    public UIElement3D Owner { get; }

    public static AutomationPeer CreatePeerForElement(UIElement3D element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return element.CreateAutomationPeer();
    }

    public static AutomationPeer FromElement(UIElement3D element)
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
                    && (peer = UIElementAutomationPeer.CreatePeerForElement((UIElement)child)) != null)
                    done = callback(peer);
                else if (child != null
                         && child is UIElement3D
                         && (peer = CreatePeerForElement((UIElement3D)child)) != null)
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
        if (!ComputeBoundingRectangle(out var rectScreen)) rectScreen = Rect.Empty;

        return rectScreen;
    }

    private bool ComputeBoundingRectangle(out Rect rect)
    {
        rect = Rect.Empty;

        var presentationSource = PresentationSource.CriticalFromVisual(Owner);

        // If there's no source, the element is not visible, return empty rect
        if (presentationSource == null)
            return false;


        // If the source isn't an HwndSource, there's not much we can do, return empty rect
        if (presentationSource is not HwndSource hwndSource)
            return false;

        var rectElement = Owner.Visual2DContentBounds;
        // we use VisualTreeHelper.GetContainingVisual2D to transform from the containing Viewport3DVisual
        var rectRoot = PointUtil.ElementToRoot(rectElement, VisualTreeHelper.GetContainingVisual2D(Owner),
            presentationSource);
        var rectClient = PointUtil.RootToClient(rectRoot, presentationSource);
        rect = PointUtil.ClientToScreen(rectClient, hwndSource);

        return true;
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
                    var containingUIElement = GetContainingUIElement(Owner);
                    if (containingUIElement != null)
                    {
                        var boundingRect = UIElementAutomationPeer.CalculateVisibleBoundingRect(containingUIElement);

                        isOffscreen = DoubleUtil.AreClose(boundingRect, Rect.Empty) ||
                                      DoubleUtil.AreClose(boundingRect.Height, 0) ||
                                      DoubleUtil.AreClose(boundingRect.Width, 0);
                    }
                }

                return isOffscreen;
            }

            default:
                return !Owner.IsVisible;
        }
    }

    private static UIElement GetContainingUIElement(DependencyObject reference)
    {
        UIElement element = null;

        while (reference != null)
        {
            element = reference as UIElement;

            if (element != null) break;

            reference = VisualTreeHelper.GetParent(reference);
        }

        return element;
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
        return AutomationProperties.GetPositionInSet(Owner);
    }

    protected override int GetSizeOfSetCore()
    {
        return AutomationProperties.GetSizeOfSet(Owner);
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

        if (ComputeBoundingRectangle(out var rectScreen))
            pt = new Point(rectScreen.Left + rectScreen.Width * 0.5, rectScreen.Top + rectScreen.Height * 0.5);

        return pt;
    }

    protected override void SetFocusCore()
    {
        if (!Owner.Focus())
            throw new InvalidOperationException(SR.SetFocusFailed);
    }

    internal override Rect GetVisibleBoundingRectCore()
    {
        return GetBoundingRectangle();
    }

    private delegate bool IteratorCallback(AutomationPeer peer);
}