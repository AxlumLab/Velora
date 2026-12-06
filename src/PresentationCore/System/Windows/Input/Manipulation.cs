// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;
using System.Windows.Input.Manipulations;
using System.Windows.Media;

namespace System.Windows.Input;

public static class Manipulation
{
    internal static readonly RoutedEvent ManipulationStartingEvent =
        EventManager.RegisterRoutedEvent("ManipulationStarting", RoutingStrategy.Bubble,
            typeof(EventHandler<ManipulationStartingEventArgs>), typeof(ManipulationDevice));

    internal static readonly RoutedEvent ManipulationStartedEvent =
        EventManager.RegisterRoutedEvent("ManipulationStarted", RoutingStrategy.Bubble,
            typeof(EventHandler<ManipulationStartedEventArgs>), typeof(ManipulationDevice));

    internal static readonly RoutedEvent ManipulationDeltaEvent = EventManager.RegisterRoutedEvent("ManipulationDelta",
        RoutingStrategy.Bubble, typeof(EventHandler<ManipulationDeltaEventArgs>), typeof(ManipulationDevice));

    internal static readonly RoutedEvent ManipulationInertiaStartingEvent =
        EventManager.RegisterRoutedEvent("ManipulationInertiaStarting", RoutingStrategy.Bubble,
            typeof(EventHandler<ManipulationInertiaStartingEventArgs>), typeof(ManipulationDevice));

    internal static readonly RoutedEvent ManipulationBoundaryFeedbackEvent =
        EventManager.RegisterRoutedEvent("ManipulationBoundaryFeedback", RoutingStrategy.Bubble,
            typeof(EventHandler<ManipulationBoundaryFeedbackEventArgs>), typeof(ManipulationDevice));

    internal static readonly RoutedEvent ManipulationCompletedEvent =
        EventManager.RegisterRoutedEvent("ManipulationCompleted", RoutingStrategy.Bubble,
            typeof(EventHandler<ManipulationCompletedEventArgs>), typeof(ManipulationDevice));

    public static bool IsManipulationActive(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return GetActiveManipulationDevice(element) != null;
    }

    private static ManipulationDevice GetActiveManipulationDevice(UIElement element)
    {
        Debug.Assert(element != null, "element should be non-null.");

        var device = ManipulationDevice.GetManipulationDevice(element);
        if (device != null && device.IsManipulationActive) return device;

        return null;
    }

    public static void StartInertia(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        var device = ManipulationDevice.GetManipulationDevice(element);
        device?.CompleteManipulation(true);
    }

    public static void CompleteManipulation(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!TryCompleteManipulation(element))
            throw new InvalidOperationException(SR.Manipulation_ManipulationNotActive);
    }

    internal static bool TryCompleteManipulation(UIElement element)
    {
        var device = ManipulationDevice.GetManipulationDevice(element);
        if (device != null)
        {
            device.CompleteManipulation(false);
            return true;
        }

        return false;
    }

    public static void SetManipulationMode(UIElement element, ManipulationModes mode)
    {
        ArgumentNullException.ThrowIfNull(element);

        var device = GetActiveManipulationDevice(element);
        if (device != null)
            device.ManipulationMode = mode;
        else
            throw new InvalidOperationException(SR.Manipulation_ManipulationNotActive);
    }

    public static ManipulationModes GetManipulationMode(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        var device = ManipulationDevice.GetManipulationDevice(element);
        if (device != null) return device.ManipulationMode;

        return ManipulationModes.None;
    }

    public static void SetManipulationContainer(UIElement element, IInputElement container)
    {
        ArgumentNullException.ThrowIfNull(element);

        var device = GetActiveManipulationDevice(element);
        if (device != null)
            device.ManipulationContainer = container;
        else
            throw new InvalidOperationException(SR.Manipulation_ManipulationNotActive);
    }

    public static IInputElement GetManipulationContainer(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        var device = ManipulationDevice.GetManipulationDevice(element);
        if (device != null) return device.ManipulationContainer;

        return null;
    }

    public static void SetManipulationPivot(UIElement element, ManipulationPivot pivot)
    {
        ArgumentNullException.ThrowIfNull(element);

        var device = GetActiveManipulationDevice(element);
        if (device != null)
            device.ManipulationPivot = pivot;
        else
            throw new InvalidOperationException(SR.Manipulation_ManipulationNotActive);
    }

    public static ManipulationPivot GetManipulationPivot(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        var device = ManipulationDevice.GetManipulationDevice(element);
        if (device != null) return device.ManipulationPivot;

        return null;
    }

    public static void AddManipulator(UIElement element, IManipulator manipulator)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(manipulator);
        if (!element.IsManipulationEnabled) throw new InvalidOperationException(SR.Manipulation_ManipulationNotEnabled);

        var device = ManipulationDevice.AddManipulationDevice(element);
        device.AddManipulator(manipulator);
    }

    public static void RemoveManipulator(UIElement element, IManipulator manipulator)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(manipulator);

        if (!TryRemoveManipulator(element, manipulator))
            throw new InvalidOperationException(SR.Manipulation_ManipulationNotActive);
    }

    internal static bool TryRemoveManipulator(UIElement element, IManipulator manipulator)
    {
        var device = ManipulationDevice.GetManipulationDevice(element);
        if (device != null)
        {
            device.RemoveManipulator(manipulator);
            return true;
        }

        return false;
    }

    [Browsable(false)]
    public static void SetManipulationParameter(UIElement element, ManipulationParameters2D parameter)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(parameter);

        var device = GetActiveManipulationDevice(element);
        if (device != null)
            device.SetManipulationParameters(parameter);
        else
            throw new InvalidOperationException(SR.Manipulation_ManipulationNotActive);
    }

    internal static UIElement FindManipulationParent(Visual visual)
    {
        while (visual != null)
        {
            if (visual is UIElement element && element.IsManipulationEnabled) return element;

            visual = VisualTreeHelper.GetParent(visual) as Visual;
        }

        return null;
    }
}