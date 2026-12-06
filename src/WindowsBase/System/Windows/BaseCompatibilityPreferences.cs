// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.Configuration;

namespace System.Windows;

public static class BaseCompatibilityPreferences
{
    static BaseCompatibilityPreferences()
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

        if (appSettings != null) SetHandleDispatcherRequestProcessingFailureFromAppSettings(appSettings);

        SetMatchPackageSignatureMethodToPackagePartDigestMethod(appSettings);
    }


    public static bool ReuseDispatcherSynchronizationContextInstance
    {
        get => _reuseDispatcherSynchronizationContextInstance;
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "ReuseDispatcherSynchronizationContextInstance", "BaseCompatibilityPreferences"));

                _reuseDispatcherSynchronizationContextInstance = value;
            }
        }
    }

    internal static bool GetReuseDispatcherSynchronizationContextInstance()
    {
        Seal();

        return ReuseDispatcherSynchronizationContextInstance;
    }

#if NETFX && !NETCOREAPP
    private static bool _reuseDispatcherSynchronizationContextInstance =
 BinaryCompatibility.TargetsAtLeast_Desktop_V4_5 ? false : true;
#elif NETCOREAPP
    private static bool _reuseDispatcherSynchronizationContextInstance;
#else
    private static bool _reuseDispatcherSynchronizationContextInstance = false;
#endif


    public static bool FlowDispatcherSynchronizationContextPriority
    {
        get => _flowDispatcherSynchronizationContextPriority;
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "FlowDispatcherSynchronizationContextPriority", "BaseCompatibilityPreferences"));

                _flowDispatcherSynchronizationContextPriority = value;
            }
        }
    }

    internal static bool GetFlowDispatcherSynchronizationContextPriority()
    {
        Seal();

        return FlowDispatcherSynchronizationContextPriority;
    }

#if NETFX && !NETCOREAPP
    private static bool _flowDispatcherSynchronizationContextPriority =
 BinaryCompatibility.TargetsAtLeast_Desktop_V4_5 ? true : false;
#elif NETCOREAPP
    private static bool _flowDispatcherSynchronizationContextPriority = true;
#else
    private static bool _flowDispatcherSynchronizationContextPriority = true;
#endif


    public static bool InlineDispatcherSynchronizationContextSend
    {
        get => _inlineDispatcherSynchronizationContextSend;
        set
        {
            lock (_lockObject)
            {
                if (_isSealed)
                    throw new InvalidOperationException(SR.Format(SR.CompatibilityPreferencesSealed,
                        "InlineDispatcherSynchronizationContextSend", "BaseCompatibilityPreferences"));

                _inlineDispatcherSynchronizationContextSend = value;
            }
        }
    }

    internal static bool GetInlineDispatcherSynchronizationContextSend()
    {
        Seal();

        return InlineDispatcherSynchronizationContextSend;
    }

#if NETFX && !NETCOREAPP
    private static bool _inlineDispatcherSynchronizationContextSend =
 BinaryCompatibility.TargetsAtLeast_Desktop_V4_5 ? true : false;
#elif NETCOREAPP
    private static bool _inlineDispatcherSynchronizationContextSend = true;
#else
    private static bool _inlineDispatcherSynchronizationContextSend = true;
#endif


    internal static bool MatchPackageSignatureMethodToPackagePartDigestMethod { get; set; } = true;

    private static void SetMatchPackageSignatureMethodToPackagePartDigestMethod(NameValueCollection appSettings)
    {
        if (appSettings == null || !SetMatchPackageSignatureMethodToPackagePartDigestMethodFromAppSettings(appSettings))
            SetMatchPackageSignatureMethodToPackagePartDigestMethodFromRegistry();
    }

    private static bool SetMatchPackageSignatureMethodToPackagePartDigestMethodFromAppSettings(
        NameValueCollection appSettings)
    {
        // user can use config file to opt out of signature method fixes
        var s = appSettings[nameof(MatchPackageSignatureMethodToPackagePartDigestMethod)];

        if (bool.TryParse(s, out var value))
        {
            MatchPackageSignatureMethodToPackagePartDigestMethod = value;
            return true;
        }

        return false;
    }


    private static void SetMatchPackageSignatureMethodToPackagePartDigestMethodFromRegistry()
    {
#if !WPF_XPLAT
        try
        {
            // Query registry for system override
            using (var regKey =
 Registry.CurrentUser.OpenSubKey(WpfPackagingSubKeyPath, RegistryKeyPermissionCheck.ReadSubTree))
            {
                if (regKey != null
                    && regKey.GetValueKind(MatchPackageSignatureMethodToPackagePartDigestMethodValue) == RegistryValueKind.DWord)
                {
                    var regVal = regKey.GetValue(MatchPackageSignatureMethodToPackagePartDigestMethodValue);

                    if (regVal != null)
                    {
                        MatchPackageSignatureMethodToPackagePartDigestMethod = ((int)regVal == 1);
                    }
                }
            }
        }
        catch
        {
            // Do nothing here otherwise.
        }
#endif
    }

    private const string WpfPackagingKey = @"HKEY_CURRENT_USER\" + WpfPackagingSubKeyPath;

    private const string WpfPackagingSubKeyPath = @"Software\Microsoft\Avalon.Packaging\";

    private const string MatchPackageSignatureMethodToPackagePartDigestMethodValue =
        "MatchPackageSignatureMethodToPackagePartDigestMethod";


    public static HandleDispatcherRequestProcessingFailureOptions HandleDispatcherRequestProcessingFailure
    {
        // no need for lock or seal - this value can be changed at any time, and
        // the "last writer wins" behavior is fine if multiple threads are involved.
        get;
        set;
    }

    public enum HandleDispatcherRequestProcessingFailureOptions
    {
        Continue = 0,

        Throw = 1,

        Reset = 2
    }

    private static void SetHandleDispatcherRequestProcessingFailureFromAppSettings(NameValueCollection appSettings)
    {
        // user can use config file to set the property
        var s = appSettings["HandleDispatcherRequestProcessingFailure"];
        if (Enum.TryParse(s, true, out HandleDispatcherRequestProcessingFailureOptions value))
            HandleDispatcherRequestProcessingFailure = value;
    }


    private static void Seal()
    {
        if (!_isSealed)
            lock (_lockObject)
            {
                _isSealed = true;
            }
    }

    private static bool _isSealed;
    private static readonly object _lockObject = new();
}