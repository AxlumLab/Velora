// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using System.Windows;

namespace MS.Internal;

internal static class CoreAppContextSwitches
{
    internal const string DoNotScaleForDpiChangesSwitchName = "Switch.System.Windows.DoNotScaleForDpiChanges";


    // Switch to disable WPF Stylus and Touch Support
    internal const string DisableStylusAndTouchSupportSwitchName =
        "Switch.System.Windows.Input.Stylus.DisableStylusAndTouchSupport";


    // Switch to enable WPF support for the WM_POINTER based stylus/touch stack
    internal const string EnablePointerSupportSwitchName = "Switch.System.Windows.Input.Stylus.EnablePointerSupport";


    // Switch to enable the correct exception being thrown in ImageSourceConverter.ConvertFrom instead of NullReferenceException
    internal const string OverrideExceptionWithNullReferenceExceptionName =
        "Switch.System.Windows.Media.ImageSourceConverter.OverrideExceptionWithNullReferenceException";


    // Switch to disable diagnostic features
    internal const string DisableDiagnosticsSwitchName = "Switch.System.Windows.Diagnostics.DisableDiagnostics";


    // Switch to allow changes during a VisualTreeChanged event
    internal const string AllowChangesDuringVisualTreeChangedSwitchName =
        "Switch.System.Windows.Diagnostics.AllowChangesDuringVisualTreeChanged";


    // Switch to disable automatic touch keyboard invocation on focus of a control.
    internal const string DisableImplicitTouchKeyboardInvocationSwitchName =
        "Switch.System.Windows.Input.Stylus.DisableImplicitTouchKeyboardInvocation";


    internal const string ShouldRenderEvenWhenNoDisplayDevicesAreAvailableSwitchName =
        "Switch.System.Windows.Media.ShouldRenderEvenWhenNoDisplayDevicesAreAvailable";


    internal const string ShouldNotRenderInNonInteractiveWindowStationSwitchName =
        "Switch.System.Windows.Media.ShouldNotRenderInNonInteractiveWindowStation";


    internal const string DoNotUsePresentationDpiCapabilityTier2OrGreaterSwitchName =
        "Switch.System.Windows.DoNotUsePresentationDpiCapabilityTier2OrGreater";


    internal const string DoNotUsePresentationDpiCapabilityTier3OrGreaterSwitchName =
        "Switch.System.Windows.DoNotUsePresentationDpiCapabilityTier3OrGreater";


    internal const string AllowExternalProcessToBlockAccessToTemporaryFilesSwitchName =
        "Switch.System.Windows.AllowExternalProcessToBlockAccessToTemporaryFiles";


    internal const string DisableDirtyRectanglesSwitchName =
        "Switch.System.Windows.Media.MediaContext.DisableDirtyRectangles";

    internal const string EnableDynamicDirtyRectanglesSwitchName =
        "Switch.System.Windows.Media.MediaContext.EnableDynamicDirtyRectangles";


    internal const string EnableHardwareAccelerationInRdpSwitchName =
        "Switch.System.Windows.Media.EnableHardwareAccelerationInRdp";


    internal const string DisableSpecialCharacterLigatureSwitchName =
        "Switch.System.Windows.DisableSpecialCharacterLigature";


    // Switch to opt out of the URL Security Zone check that gates whether
    // default (NTLM/Kerberos/Negotiate) credentials are attached to outgoing
    // WebRequests created by WpfWebRequestHelper.
    //
    // Default (false): zone check is enforced - default credentials are sent
    // only to Local Machine / Intranet / Trusted zones, preventing default
    // credentials from being sent to Internet-zone or Untrusted-zone hosts.
    //
    // When set to true: restores the previous behavior where every outgoing
    // HttpWebRequest unconditionally has UseDefaultCredentials = true. This
    // exists as a compatibility escape hatch only.
    internal const string DoNotApplyZoneCheckForDefaultCredentialsSwitchName =
        "Switch.System.Windows.Net.DoNotApplyZoneCheckForDefaultCredentials";


    internal const string DisableDirectWriteForwarderBoundsCheckProtectionSwitchName =
        "Switch.MS.Internal.TtfDelta.DisableDirectWriteForwarderBoundsCheckProtection";


    internal const string DisableCmapAndSbitOverflowProtectionSwitchName =
        "Switch.MS.Internal.TtfDelta.DisableCmapAndSbitOverflowProtection";


    internal const string DisableFontSecurityProtectionSwitchName =
        "Switch.MS.Internal.TtfDelta.DisableFontSecurityProtection";


    internal const string DisablePenImcBoundsCheckProtectionSwitchName =
        "Switch.MS.Internal.PenImc.DisablePenImcBoundsCheckProtection";


    internal const string DisableWpfGfxBoundsCheckProtectionSwitchName =
        "Switch.MS.Internal.WpfGfx.DisableWpfGfxBoundsCheckProtection";


    internal const string DisableXpsPackageBoundaryRestrictionSwitchName =
        "Switch.System.Windows.DisableXpsPackageBoundaryRestriction";

    private static int _doNotScaleForDpiChanges;
    private static int _disableStylusAndTouchSupport;
    private static int _enablePointerSupport;
    private static int _overrideExceptionWithNullReferenceException;
    private static int _disableDiagnostics;
    private static int _allowChangesDuringVisualTreeChanged;
    private static int _disableImplicitTouchKeyboardInvocation;
    private static int _shouldRenderEvenWhenNoDisplayDevicesAreAvailable;
    private static int _shouldNotRenderInNonInteractiveWindowStation;
    private static int _doNotUsePresentationDpiCapabilityTier2OrGreater;
    private static int _doNotUsePresentationDpiCapabilityTier3OrGreater;
    private static int _allowExternalProcessToBlockAccessToTemporaryFiles;
    private static int _DisableDirtyRectangles;
    private static int _EnableDynamicDirtyRectangles;
    private static int _enableHardwareAccelerationInRdp;
    private static int _disableSpecialCharacterLigature;
    private static int _doNotApplyZoneCheckForDefaultCredentials;
    private static int _disableDirectWriteForwarderBoundsCheckProtection;
    private static int _disableCmapAndSbitOverflowProtection;
    private static int _disableFontSecurityProtection;
    private static int _disablePenImcBoundsCheckProtection;
    private static int _disableWpfGfxBoundsCheckProtection;
    private static int _disableXpsPackageBoundaryRestriction;

    public static bool DoNotScaleForDpiChanges
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DoNotScaleForDpiChangesSwitchName, ref _doNotScaleForDpiChanges);
    }

    public static bool DisableStylusAndTouchSupport
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableStylusAndTouchSupportSwitchName,
            ref _disableStylusAndTouchSupport);
    }

    public static bool EnablePointerSupport
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(EnablePointerSupportSwitchName, ref _enablePointerSupport);
    }

    public static bool OverrideExceptionWithNullReferenceException
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(OverrideExceptionWithNullReferenceExceptionName,
            ref _overrideExceptionWithNullReferenceException);
    }

    public static bool DisableDiagnostics
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableDiagnosticsSwitchName, ref _disableDiagnostics);
    }

    public static bool AllowChangesDuringVisualTreeChanged
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(AllowChangesDuringVisualTreeChangedSwitchName,
            ref _allowChangesDuringVisualTreeChanged);
    }

    public static bool DisableImplicitTouchKeyboardInvocation
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableImplicitTouchKeyboardInvocationSwitchName,
            ref _disableImplicitTouchKeyboardInvocation);
    }


    // Note that these switches merely forward to the AccessibilitySwitches class in WindowsBase.


    public static bool UseNetFx47CompatibleAccessibilityFeatures
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => AccessibilitySwitches.UseNetFx47CompatibleAccessibilityFeatures;
    }


    public static bool UseNetFx471CompatibleAccessibilityFeatures
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => AccessibilitySwitches.UseNetFx471CompatibleAccessibilityFeatures;
    }


    public static bool UseNetFx472CompatibleAccessibilityFeatures
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => AccessibilitySwitches.UseNetFx472CompatibleAccessibilityFeatures;
    }

    public static bool ShouldRenderEvenWhenNoDisplayDevicesAreAvailable
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(ShouldRenderEvenWhenNoDisplayDevicesAreAvailableSwitchName,
            ref _shouldRenderEvenWhenNoDisplayDevicesAreAvailable);
    }

    public static bool ShouldNotRenderInNonInteractiveWindowStation => LocalAppContext.GetCachedSwitchValue(
        ShouldNotRenderInNonInteractiveWindowStationSwitchName, ref _shouldNotRenderInNonInteractiveWindowStation);

    public static bool DoNotUsePresentationDpiCapabilityTier2OrGreater
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DoNotUsePresentationDpiCapabilityTier2OrGreaterSwitchName,
            ref _doNotUsePresentationDpiCapabilityTier2OrGreater);
    }

    public static bool DoNotUsePresentationDpiCapabilityTier3OrGreater
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DoNotUsePresentationDpiCapabilityTier3OrGreaterSwitchName,
            ref _doNotUsePresentationDpiCapabilityTier3OrGreater);
    }

    public static bool AllowExternalProcessToBlockAccessToTemporaryFiles
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(AllowExternalProcessToBlockAccessToTemporaryFilesSwitchName,
            ref _allowExternalProcessToBlockAccessToTemporaryFiles);
    }

    public static bool DisableDirtyRectangles
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if (EnableDynamicDirtyRectangles)
            {
                AppContext.TryGetSwitch(DisableDirtyRectanglesSwitchName, out var disableDirtyRectangles);
                return disableDirtyRectangles;
            }

            return LocalAppContext.GetCachedSwitchValue(DisableDirtyRectanglesSwitchName, ref _DisableDirtyRectangles);
        }
    }

    public static bool EnableDynamicDirtyRectangles
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(EnableDynamicDirtyRectanglesSwitchName,
            ref _EnableDynamicDirtyRectangles);
    }

    public static bool EnableHardwareAccelerationInRdp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(EnableHardwareAccelerationInRdpSwitchName,
            ref _enableHardwareAccelerationInRdp);
    }

    public static bool DisableSpecialCharacterLigature
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableSpecialCharacterLigatureSwitchName,
            ref _disableSpecialCharacterLigature);
    }

    public static bool DoNotApplyZoneCheckForDefaultCredentials
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DoNotApplyZoneCheckForDefaultCredentialsSwitchName,
            ref _doNotApplyZoneCheckForDefaultCredentials);
    }

    public static bool DisableDirectWriteForwarderBoundsCheckProtection
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableDirectWriteForwarderBoundsCheckProtectionSwitchName,
            ref _disableDirectWriteForwarderBoundsCheckProtection);
    }

    public static bool DisableCmapAndSbitOverflowProtection
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableCmapAndSbitOverflowProtectionSwitchName,
            ref _disableCmapAndSbitOverflowProtection);
    }

    public static bool DisableFontSecurityProtection
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableFontSecurityProtectionSwitchName,
            ref _disableFontSecurityProtection);
    }

    public static bool DisablePenImcBoundsCheckProtection
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisablePenImcBoundsCheckProtectionSwitchName,
            ref _disablePenImcBoundsCheckProtection);
    }

    public static bool DisableWpfGfxBoundsCheckProtection
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableWpfGfxBoundsCheckProtectionSwitchName,
            ref _disableWpfGfxBoundsCheckProtection);
    }

    public static bool DisableXpsPackageBoundaryRestriction
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableXpsPackageBoundaryRestrictionSwitchName,
            ref _disableXpsPackageBoundaryRestriction);
    }
}