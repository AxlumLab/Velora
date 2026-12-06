// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Threading;

namespace System.Windows;

internal static class AccessibilitySwitches
{
    private const int EventId = 1023;

    private const string EventSource = ".NET Runtime";


    internal const string UseLegacyAccessibilityFeaturesSwitchName = "Switch.UseLegacyAccessibilityFeatures";


    internal const string UseLegacyAccessibilityFeatures2SwitchName = "Switch.UseLegacyAccessibilityFeatures.2";


    internal const string UseLegacyAccessibilityFeatures3SwitchName = "Switch.UseLegacyAccessibilityFeatures.3";


    internal const string UseLegacyToolTipDisplaySwitchName = "Switch.UseLegacyToolTipDisplay";


    internal const string ItemsControlDoesNotSupportAutomationSwitchName =
        "Switch.System.Windows.Controls.ItemsControlDoesNotSupportAutomation";


    private static bool s_switchesVerified;
    private static int _useLegacyAccessibilityFeatures;
    private static int _useLegacyAccessibilityFeatures2;
    private static int _useLegacyAccessibilityFeatures3;
    private static int _UseLegacyToolTipDisplay;
    private static int _ItemsControlDoesNotSupportAutomation;

    public static bool UseNetFx47CompatibleAccessibilityFeatures
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(UseLegacyAccessibilityFeaturesSwitchName,
            ref _useLegacyAccessibilityFeatures);
    }

    public static bool UseNetFx471CompatibleAccessibilityFeatures
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(UseLegacyAccessibilityFeatures2SwitchName,
            ref _useLegacyAccessibilityFeatures2);
    }

    public static bool UseNetFx472CompatibleAccessibilityFeatures
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(UseLegacyAccessibilityFeatures3SwitchName,
            ref _useLegacyAccessibilityFeatures3);
    }

    public static bool UseLegacyToolTipDisplay
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(UseLegacyToolTipDisplaySwitchName, ref _UseLegacyToolTipDisplay);
    }

    public static bool ItemsControlDoesNotSupportAutomation
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(ItemsControlDoesNotSupportAutomationSwitchName,
            ref _ItemsControlDoesNotSupportAutomation);
    }


    internal static void SetSwitchDefaults(string platformIdentifier, int targetFrameworkVersion)
    {
        LocalAppContext.DefineSwitchDefault(UseLegacyAccessibilityFeaturesSwitchName, false);
        LocalAppContext.DefineSwitchDefault(UseLegacyAccessibilityFeatures2SwitchName, false);
        LocalAppContext.DefineSwitchDefault(UseLegacyAccessibilityFeatures3SwitchName, false);
        LocalAppContext.DefineSwitchDefault(UseLegacyToolTipDisplaySwitchName, false);
        LocalAppContext.DefineSwitchDefault(ItemsControlDoesNotSupportAutomationSwitchName, false);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void VerifySwitches(Dispatcher dispatcher)
    {
        if (!Interlocked.CompareExchange(ref s_switchesVerified, true, false))
        {
            var netFx47 = UseNetFx47CompatibleAccessibilityFeatures;
            var netFx471 = UseNetFx471CompatibleAccessibilityFeatures;
            var netFx472 = UseNetFx472CompatibleAccessibilityFeatures;

            // If a flag is set to false, we also must ensure the prior accessibility switches are also false.
            // Otherwise we should inform the developer, via an exception, to enable all the flags.
            if (!((!netFx47 && !netFx471 && !netFx472) ||
                  (!netFx47 && !netFx471 && netFx472) ||
                  (!netFx47 && netFx471 && netFx472) ||
                  (netFx47 && netFx471 && netFx472)))
                // Dispatch an EventLog and error throw so we get loaded UI, then the crash.
                // This ensures the WER dialog shows.
                DispatchOnError(dispatcher, SR.CombinationOfAccessibilitySwitchesNotSupported);

            VerifyDependencies(dispatcher);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void VerifyDependencies(Dispatcher dispatcher)
    {
        if (!UseLegacyToolTipDisplay && UseNetFx472CompatibleAccessibilityFeatures)
            DispatchOnError(dispatcher,
                string.Format(SR.AccessibilitySwitchDependencyNotSatisfied, UseLegacyToolTipDisplaySwitchName,
                    UseLegacyAccessibilityFeatures3SwitchName, 3));
        if (!ItemsControlDoesNotSupportAutomation && UseNetFx472CompatibleAccessibilityFeatures)
            DispatchOnError(dispatcher,
                string.Format(SR.AccessibilitySwitchDependencyNotSatisfied,
                    ItemsControlDoesNotSupportAutomationSwitchName, UseLegacyAccessibilityFeatures3SwitchName, 3));
    }


    private static void DispatchOnError(Dispatcher dispatcher, string message)
    {
        dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => WriteEventAndThrow(message)));
    }

    private static void WriteEventAndThrow(string message)
    {
        var exception = new NotSupportedException(message);

#if !WPF_XPLAT
        if (EventLog.SourceExists(EventSource))
        {
            EventLog.WriteEntry(EventSource,
                $"{Process.GetCurrentProcess().ProcessName}{Environment.NewLine}{exception.ToString()}",
                EventLogEntryType.Error, EventId);
        }
#endif

        throw exception;
    }
}