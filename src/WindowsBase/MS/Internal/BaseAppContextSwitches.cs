// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;

namespace MS.Internal;

internal static class BaseAppContextSwitches
{
    internal const string SwitchDoNotUseCulturePreservingDispatcherOperations =
        "Switch.MS.Internal.DoNotUseCulturePreservingDispatcherOperations";


    internal const string SwitchUseSha1AsDefaultHashAlgorithmForDigitalSignatures =
        "Switch.MS.Internal.UseSha1AsDefaultHashAlgorithmForDigitalSignatures";


    internal const string SwitchDoNotInvokeInWeakEventTableShutdownListener =
        "Switch.MS.Internal.DoNotInvokeInWeakEventTableShutdownListener";


    internal const string SwitchEnableWeakEventMemoryImprovements =
        "Switch.MS.Internal.EnableWeakEventMemoryImprovements";


    internal const string SwitchEnableCleanupSchedulingImprovements =
        "Switch.MS.Internal.EnableCleanupSchedulingImprovements";

    private static int _doNotUseCulturePreservingDispatcherOperations;
    private static int _useSha1AsDefaultHashAlgorithmForDigitalSignatures;
    private static int _doNotInvokeInWeakEventTableShutdownListener;
    private static int _enableWeakEventMemoryImprovements;
    private static int _enableCleanupSchedulingImprovements;

    public static bool DoNotUseCulturePreservingDispatcherOperations
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(SwitchDoNotUseCulturePreservingDispatcherOperations,
            ref _doNotUseCulturePreservingDispatcherOperations);
    }

    public static bool UseSha1AsDefaultHashAlgorithmForDigitalSignatures
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(SwitchUseSha1AsDefaultHashAlgorithmForDigitalSignatures,
            ref _useSha1AsDefaultHashAlgorithmForDigitalSignatures);
    }

    public static bool DoNotInvokeInWeakEventTableShutdownListener
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(SwitchDoNotInvokeInWeakEventTableShutdownListener,
            ref _doNotInvokeInWeakEventTableShutdownListener);
    }

    public static bool EnableWeakEventMemoryImprovements
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(SwitchEnableWeakEventMemoryImprovements,
            ref _enableWeakEventMemoryImprovements);
    }

    public static bool EnableCleanupSchedulingImprovements
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(SwitchEnableCleanupSchedulingImprovements,
            ref _enableCleanupSchedulingImprovements);
    }
}