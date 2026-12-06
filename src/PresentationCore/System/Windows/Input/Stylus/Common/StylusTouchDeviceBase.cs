// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Windows.Media;

namespace System.Windows.Input;

internal abstract class StylusTouchDeviceBase : TouchDevice
{
    internal const double CentimetersPerInch = 2.54d;


    private readonly StylusPointDescription _stylusPointDescription =
        new(
            new[]
            {
                StylusPointPropertyInfoDefaults.X,
                StylusPointPropertyInfoDefaults.Y,
                StylusPointPropertyInfoDefaults.NormalPressure,
                StylusPointPropertyInfoDefaults.Width,
                StylusPointPropertyInfoDefaults.Height
            });

    private TouchAction _lastAction = TouchAction.Move;

    internal StylusTouchDeviceBase(StylusDeviceBase stylusDevice)
        : base(stylusDevice.Id)
    {
        StylusDevice = stylusDevice;

        // DevDiv:652804
        // This used to be statically defined, but this gave rise to issues with 
        // calling GetIntermediateTouchPoints as the properties were likely to not
        // match the hardware.  Now, we set this from the actual tablet queried
        // description so we can be assured they match save for when there is an
        // actual erroneous situation.
        _stylusPointDescription = StylusDevice?.TabletDevice?.TabletDeviceImpl?.StylusPointDescription ??
                                  _stylusPointDescription;

        PromotingToOther = true;
    }


    public bool PromotingToOther { get; protected set; }

    internal bool DownHandled { get; private set; }

    internal StylusDeviceBase StylusDevice { get; }

    internal bool IsPrimary { get; private set; }

    [field: ThreadStatic] internal static int ActiveDeviceCount { get; private set; }

    public override TouchPoint GetTouchPoint(IInputElement relativeTo)
    {
        var position = StylusDevice.GetPosition(relativeTo);

        var rectBounds = GetBounds(StylusDevice.RawStylusPoint, position, relativeTo);

        return new TouchPoint(this, position, rectBounds, _lastAction);
    }

    private Rect GetBounds(StylusPoint stylusPoint, Point position, IInputElement relativeTo)
    {
        GetRootTransforms(relativeTo, out var elementToRoot, out var rootToElement);
        return GetBounds(stylusPoint, position, relativeTo, elementToRoot, rootToElement);
    }

    private Rect GetBounds(StylusPoint stylusPoint,
        Point position,
        IInputElement relativeTo,
        GeneralTransform elementToRoot,
        GeneralTransform rootToElement)
    {
        // Get width and heith in pixel value
        var width = GetStylusPointWidthOrHeight(stylusPoint, true);
        var height = GetStylusPointWidthOrHeight(stylusPoint, false);

        // Get the position with respect to root
        if (elementToRoot == null ||
            !elementToRoot.TryTransform(position, out var rootPoint))
            rootPoint = position;

        // Create a Rect with respect to root and transform it to element coordinate space
        Rect rectBounds = new(rootPoint.X - width * 0.5, rootPoint.Y - height * 0.5, width, height);
        if (rootToElement != null) rectBounds = rootToElement.TransformBounds(rectBounds);
        return rectBounds;
    }

    protected abstract double GetStylusPointWidthOrHeight(StylusPoint stylusPoint, bool isWidth);

    public override TouchPointCollection GetIntermediateTouchPoints(IInputElement relativeTo)
    {
        // Retrieve the stylus points
        var stylusPoints = StylusDevice.GetStylusPoints(relativeTo, _stylusPointDescription);
        var count = stylusPoints.Count;
        TouchPointCollection touchPoints = new();

        GetRootTransforms(relativeTo, out var elementToRoot, out var rootToElement);

        // Convert the stylus points into touch points
        for (var i = 0; i < count; i++)
        {
            var stylusPoint = stylusPoints[i];
            Point position = new(stylusPoint.X, stylusPoint.Y);
            var rectBounds = GetBounds(stylusPoint, position, relativeTo, elementToRoot, rootToElement);

            TouchPoint touchPoint = new(this, position, rectBounds, _lastAction);
            touchPoints.Add(touchPoint);
        }

        return touchPoints;
    }

    private void GetRootTransforms(IInputElement relativeTo, out GeneralTransform elementToRoot,
        out GeneralTransform rootToElement)
    {
        elementToRoot = rootToElement = null;

        var containingVisual = InputElement.GetContainingVisual(relativeTo as DependencyObject);
        if (containingVisual != null)
        {
            var relativePresentationSource = PresentationSource.CriticalFromVisual(containingVisual);
            var rootVisual = relativePresentationSource?.RootVisual;
            var containingVisual2D = VisualTreeHelper.GetContainingVisual2D(containingVisual);
            if (rootVisual != null && containingVisual2D != null)
            {
                elementToRoot = containingVisual2D.TransformToAncestor(rootVisual);
                rootToElement = rootVisual.TransformToDescendant(containingVisual2D);
            }
        }
    }


    internal void ChangeActiveSource(PresentationSource activeSource)
    {
        SetActiveSource(activeSource);
    }

    internal void OnActivate()
    {
        Activate();

        ActiveDeviceCount++;

        if (ActiveDeviceCount == 1)
        {
            IsPrimary = true;
            OnActivateImpl();
        }

        PromotingToOther = true;
    }

    protected abstract void OnActivateImpl();

    internal void OnDeactivate()
    {
        Deactivate();

        PromotingToOther = true;
        DownHandled = false;

        ActiveDeviceCount--;

        OnDeactivateImpl();

        IsPrimary = false;
    }

    protected abstract void OnDeactivateImpl();

    internal bool OnDown()
    {
        _lastAction = TouchAction.Down;
        DownHandled = ReportDown();
        return DownHandled;
    }

    internal bool OnMove()
    {
        _lastAction = TouchAction.Move;
        return ReportMove();
    }

    internal bool OnUp()
    {
        _lastAction = TouchAction.Up;
        return ReportUp();
    }
}