// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.Xaml.MS.Impl;

internal static class XamlAppContextSwitches
{
    internal const string DisableMarkupExtensionDepthGuardSwitchName =
        "Switch.System.Xaml.DisableMarkupExtensionDepthGuard";


    internal const string DisableXamlNestingDepthGuardSwitchName =
        "Switch.System.Xaml.DisableXamlNestingDepthGuard";

    private static int _disableMarkupExtensionDepthGuard; // 0 = not read, 1 = true, -1 = false

    private static int _disableXamlNestingDepthGuard; // 0 = not read, 1 = true, -1 = false

    internal static bool DisableMarkupExtensionDepthGuard
    {
        get
        {
            if (_disableMarkupExtensionDepthGuard == 0)
            {
                var switchValue = false;
                try
                {
                    AppContext.TryGetSwitch(DisableMarkupExtensionDepthGuardSwitchName, out switchValue);
                }
                catch (Exception)
                {
                    // If AppContext is not available, default to the protected behavior.
                }

                _disableMarkupExtensionDepthGuard = switchValue ? 1 : -1;
            }

            return _disableMarkupExtensionDepthGuard > 0;
        }
    }

    internal static bool DisableXamlNestingDepthGuard
    {
        get
        {
            if (_disableXamlNestingDepthGuard == 0)
            {
                var switchValue = false;
                try
                {
                    AppContext.TryGetSwitch(DisableXamlNestingDepthGuardSwitchName, out switchValue);
                }
                catch (Exception)
                {
                    // If AppContext is not available, default to the protected behavior.
                }

                _disableXamlNestingDepthGuard = switchValue ? 1 : -1;
            }

            return _disableXamlNestingDepthGuard > 0;
        }
    }
}