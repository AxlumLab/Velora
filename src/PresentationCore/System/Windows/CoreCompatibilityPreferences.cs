// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.Configuration;
// NameValueCollection
// ConfigurationManager

namespace System.Windows;

public static class CoreCompatibilityPreferences
{
    // We decided NOT to opt-in this feature by default.
    private static bool _isAltKeyRequiredInAccessKeyDefaultScope;


    // GlyphRun.ComputeInkBoundingBox is supposed to return a box that contains
    // all the ink in the GlyphRun, but in some circumstances it computes a
    // box that is too small.  This was "fixed" in 4.5 by inflating the box
    // slightly.  Apps that depend on the old non-inflated result can opt out
    // of the fix by adding an entry to the <appSettings> section of the
    // app config file:
    //          <add key="IncludeAllInkInBoundingBox" value="false"/>
    // By doing so, the app loses the fix - certain strings may not render
    // or hit-test correctly.  (See GlyphRun.ComputeInkBoundingBox for more.)

    private static bool _includeAllInkInBoundingBox = true;


    private static bool? _enableMultiMonitorDisplayClipping;

    private static bool _isSealed;
    private static readonly object _lockObject = new();

    static CoreCompatibilityPreferences()
    {
        // user can use config file to set preferences
        NameValueCollection appSettings = null;
        try
        {
            appSettings = ConfigurationManager.AppSettings;
        }
        catch (ConfigurationErrorsException)
        {
        }

        if (appSettings != null)
        {
            SetIncludeAllInkInBoundingBoxFromAppSettings(appSettings);
            SetEnableMultiMonitorDisplayClippingFromAppSettings(appSettings);
        }
    }


    internal static bool TargetsAtLeast_Desktop_V4_5
    {
        get
        {
#if NETFX && !NETCOREAPP
            return BinaryCompatibility.TargetsAtLeast_Desktop_V4_5;
#elif NETCOREAPP
            return true;
#else
            return true;
#endif
        }
    }

    public static bool IsAltKeyRequiredInAccessKeyDefaultScope
    {
        get => _isAltKeyRequiredInAccessKeyDefaultScope;
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "IsAltKeyRequiredInAccessKeyDefaultScope", "CoreCompatibilityPreferences"));

                _isAltKeyRequiredInAccessKeyDefaultScope = value;
            }
        }
    }

    internal static bool IncludeAllInkInBoundingBox
    {
        get => _includeAllInkInBoundingBox;
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "IncludeAllInkInBoundingBox", "CoreCompatibilityPreferences"));

                _includeAllInkInBoundingBox = value;
            }
        }
    }

    public static bool? EnableMultiMonitorDisplayClipping
    {
        get => GetEnableMultiMonitorDisplayClipping();
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "DisableMultimonDisplayClipping", "CoreCompatibilityPreferences"));

                _enableMultiMonitorDisplayClipping = value;
            }
        }
    }

    internal static bool GetIsAltKeyRequiredInAccessKeyDefaultScope()
    {
        Seal();

        return IsAltKeyRequiredInAccessKeyDefaultScope;
    }

    internal static bool GetIncludeAllInkInBoundingBox()
    {
        Seal();

        return IncludeAllInkInBoundingBox;
    }

    private static void SetIncludeAllInkInBoundingBoxFromAppSettings(NameValueCollection appSettings)
    {
        // user can use config file to opt out of GlyphRun.ComputeInkBoundingBox fixes
        var s = appSettings["IncludeAllInkInBoundingBox"];
        if (bool.TryParse(s, out var value)) IncludeAllInkInBoundingBox = value;
    }

    internal static bool? GetEnableMultiMonitorDisplayClipping()
    {
        Seal();

        return _enableMultiMonitorDisplayClipping;
    }

    private static void SetEnableMultiMonitorDisplayClippingFromAppSettings(NameValueCollection appSettings)
    {
        var s = appSettings["EnableMultiMonitorDisplayClipping"];
        if (bool.TryParse(s, out var value)) EnableMultiMonitorDisplayClipping = value;
    }


    private static void Seal()
    {
        if (!_isSealed)
            lock (_lockObject)
            {
                _isSealed = true;
            }
    }
}