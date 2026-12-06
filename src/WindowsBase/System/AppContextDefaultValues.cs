// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using MS.Internal;

namespace System;

internal static partial class AppContextDefaultValues
{
    static partial void PopulateDefaultValuesPartial(string platformIdentifier, string profile,
        int targetFrameworkVersion)
    {
        LocalAppContext.DefineSwitchDefault(BaseAppContextSwitches.SwitchDoNotUseCulturePreservingDispatcherOperations,
            false);
        LocalAppContext.DefineSwitchDefault(
            BaseAppContextSwitches.SwitchUseSha1AsDefaultHashAlgorithmForDigitalSignatures, false);

        LocalAppContext.DefineSwitchDefault(BaseAppContextSwitches.SwitchDoNotInvokeInWeakEventTableShutdownListener,
            false);
        LocalAppContext.DefineSwitchDefault(BaseAppContextSwitches.SwitchEnableCleanupSchedulingImprovements, false);
        LocalAppContext.DefineSwitchDefault(BaseAppContextSwitches.SwitchEnableWeakEventMemoryImprovements, false);

        // Ensure we set all the accessibility switch defaults
        AccessibilitySwitches.SetSwitchDefaults(platformIdentifier, targetFrameworkVersion);
    }
}