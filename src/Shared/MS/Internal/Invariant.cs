// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;

namespace MS.Internal;

internal static class Invariant
{
    static Invariant()
    {
        Strict = _strictDefaultValue;

#if PRERELEASE && !WPF_XPLAT
        //
        // Let the user override the inital value of the Strict property from the registry.
        //
        RegistryKey key = Registry.LocalMachine.OpenSubKey(RegistryKeys.WPF);

        if (key != null)
        {
            object obj = key.GetValue("InvariantStrict");

            if (obj is int)
            {
                _strict = (int)obj != 0;
            }
        }
#endif // PRERELEASE
    }


    internal static void Assert(bool condition)
    {
        if (!condition) FailFast(null, null);
    }

    internal static void AssertNotNull([NotNull] object value)
    {
        if (value is null) FailFast("Value should not be null", null);
    }

    internal static void Assert(bool condition, string invariantMessage)
    {
        if (!condition) FailFast(invariantMessage, null);
    }

    internal static void Assert(bool condition, string invariantMessage, string detailMessage)
    {
        if (!condition) FailFast(invariantMessage, detailMessage);
    }


    internal static bool Strict { get; set; }


    [DoesNotReturn]
    private static void FailFast(string message, string detailMessage)
    {
        if (IsDialogOverrideEnabled)
            // This is the override for stress and other automation.
            // Automated systems can't handle a popup-dialog, so let
            // them jump straight into the debugger.
            Debugger.Break();

        Debug.Fail($"Invariant failure: {message}", detailMessage);
        Environment.FailFast(SR.InvariantFailure);
    }


    // Returns true if the default assert failure dialog has been disabled
    // on this machine.
    //
    // The dialog may be disabled by
    //   Installing a JIT debugger to the [HKEY_LOCAL_MACHINE\Software\Microsoft\.NETFramework]
    //     DbgJITDebugLaunchSetting and DbgManagedDebugger registry keys.
    private static bool IsDialogOverrideEnabled
    {
        get
        {
#if WPF_XPLAT
            return false;
#else
            RegistryKey key;
            bool enabled;

            enabled = false;

            //extracting all the data under an elevation.
            key = Registry.LocalMachine.OpenSubKey("Software\\Microsoft\\.NETFramework");
            //
            // Check for the enable.
            //
            if (key != null)
            {
                object dbgJITDebugLaunchSettingValue = key.GetValue("DbgJITDebugLaunchSetting");

                //
                // Only count the enable if there's a JIT debugger to launch.
                //
                enabled = (dbgJITDebugLaunchSettingValue is int && ((int)dbgJITDebugLaunchSettingValue & 2) != 0);
                if (enabled)
                {
                    enabled =
 key.GetValue("DbgManagedDebugger") is string dbgManagedDebuggerValue && dbgManagedDebuggerValue.Length > 0;
                }
            }
            return enabled;
#endif
        }
    }


    // Property specifying whether or not the user wants to enable expensive
    // verification diagnostics.

    // Used to initialize the default value of _strict in the static ctor.
    private const bool _strictDefaultValue
#if DEBUG
        = true; // Enable strict asserts by default on CHK builds.
#else
        = false;
#endif
}