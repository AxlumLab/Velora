// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Collections;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Baml2006;
using System.Windows.Controls.Primitives;
using System.Windows.Diagnostics;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Velora;
using System.Xaml;
using MS.Internal;
using MS.Internal.Ink;
using MS.Internal.Interop;
using MS.Utility;
using MS.Win32;
using XamlReader = System.Windows.Markup.XamlReader;
// SafeSecurityHelper

namespace System.Windows;

internal static class SystemResources
{
    internal const string GenericResourceName = "themes/generic";
    internal const string ClassicResourceName = "themes/classic";
    internal const string PresentationFrameworkName = "PresentationFramework";


    [ThreadStatic] private static int _parsing;

    [ThreadStatic] private static readonly List<DpiUtil.HwndDpiInfo> _dpiAwarenessContextAndDpis = null;

    [ThreadStatic] private static Dictionary<DpiUtil.HwndDpiInfo, HwndWrapper> _hwndNotify;
    [ThreadStatic] private static Dictionary<DpiUtil.HwndDpiInfo, HwndWrapperHook> _hwndNotifyHook;

    private static readonly Hashtable _resourceCache = new();

    private static readonly DTypeMap
        _themeStyleCache = new(100); // This is based upon the max DType.ID found in MSN scenario

    private static Dictionary<Assembly, ResourceDictionaries> _dictionaries;

    private static readonly object _specialNull = new();

    private static Assembly _mscorlib;
    private static Assembly _presentationFramework;
    private static Assembly _presentationCore;
    private static Assembly _windowsBase;

    // SystemResourcesHaveChanged indicates to FE that the font properties need to be coerced
    // when creating a new root element
    internal static bool SystemResourcesHaveChanged;

    // SystemResourcesAreChanging is used by FE when coercing the font properties to determine
    // if it should return the current system metric or the value passed to the coerce callback
    [ThreadStatic] internal static bool SystemResourcesAreChanging;


    internal static ReadOnlyCollection<ResourceDictionaryInfo> ThemedResourceDictionaries
    {
        get
        {
            List<ResourceDictionaryInfo> dictionaries = new();

            if (_dictionaries != null)
                lock (ThemeDictionaryLock)
                {
                    if (_dictionaries != null)
                        foreach (var dictionary in _dictionaries)
                        {
                            var info = dictionary.Value.ThemedDictionaryInfo;
                            if (info.ResourceDictionary != null) dictionaries.Add(info);
                        }
                }

            return dictionaries.AsReadOnly();
        }
    }

    internal static ReadOnlyCollection<ResourceDictionaryInfo> GenericResourceDictionaries
    {
        get
        {
            List<ResourceDictionaryInfo> dictionaries = new();

            if (_dictionaries != null)
                lock (ThemeDictionaryLock)
                {
                    if (_dictionaries != null)
                        foreach (var dictionary in _dictionaries)
                        {
                            var info = dictionary.Value.GenericDictionaryInfo;
                            if (info.ResourceDictionary != null) dictionaries.Add(info);
                        }
                }

            return dictionaries.AsReadOnly();
        }
    }

    private static Assembly MsCorLib
    {
        get
        {
            if (_mscorlib == null) _mscorlib = typeof(string).Assembly;

            return _mscorlib;
        }
    }

    private static Assembly PresentationFramework
    {
        get
        {
            if (_presentationFramework == null) _presentationFramework = typeof(FrameworkElement).Assembly;

            return _presentationFramework;
        }
    }

    private static Assembly PresentationCore
    {
        get
        {
            if (_presentationCore == null) _presentationCore = typeof(UIElement).Assembly;

            return _presentationCore;
        }
    }

    private static Assembly WindowsBase
    {
        get
        {
            if (_windowsBase == null) _windowsBase = typeof(DependencyObject).Assembly;

            return _windowsBase;
        }
    }


    // Flag the parser to create DeferredThemeReferences for thread safety
    internal static bool IsSystemResourcesParsing
    {
        get => _parsing > 0;
        set
        {
            if (value)
                _parsing++;
            else
                _parsing--;
        }
    }

    // This is the lock used to protect access to the
    // theme dictionaries and the associated cache.
    internal static object ThemeDictionaryLock => _resourceCache.SyncRoot;

    private static DpiAwarenessContextValue ProcessDpiAwarenessContextValue
    {
        get
        {
#if WPF_XPLAT
            return DpiAwarenessContextValue.PerMonitorAware;
#else
            if (HwndTarget.IsProcessUnaware == true)
            {
                return DpiAwarenessContextValue.Unaware;
            }

            if (HwndTarget.IsProcessSystemAware == true)
            {
                return DpiAwarenessContextValue.SystemAware;
            }

            if (HwndTarget.IsProcessPerMonitorDpiAware == true)
            {
                return DpiAwarenessContextValue.PerMonitorAware;
            }

            // HwndTarget has not been initialized yet - ask the current process
            // directly for its process DPI Awareness context value
            return DpiUtil.GetProcessDpiAwarenessContextValue(IntPtr.Zero);
#endif
        }
    }

    private static bool IsPerMonitorDpiScalingActive =>
        HwndTarget.IsPerMonitorDpiScalingEnabled &&
        (ProcessDpiAwarenessContextValue == DpiAwarenessContextValue.PerMonitorAware ||
         ProcessDpiAwarenessContextValue == DpiAwarenessContextValue.PerMonitorAwareVersion2);

    private static HwndWrapper Hwnd
    {
        get
        {
#if WPF_XPLAT
            return null;
#else
            EnsureResourceChangeListener();

            var hwndDpiInfo =
 _hwndNotify.Keys.FirstOrDefault((hwndDpiContext) => hwndDpiContext.DpiAwarenessContextValue == ProcessDpiAwarenessContextValue);
            Debug.Assert(hwndDpiInfo != null);

            // will throw when a match is not found, which should never happen because we just called Ensure...()
            return _hwndNotify[hwndDpiInfo];
#endif
        }
    }

    //[CodeAnalysis("AptcaMethodsShouldOnlyCallAptcaMethods")] //Tracking Bug: 29647
    internal static object FindThemeStyle(DependencyObjectType key)
    {
        // Find a cached theme style
        var resource = _themeStyleCache[key];
        if (resource != null)
        {
            // Found a cached value
            if (resource == _specialNull)
                // We cached a null, set it to a real null
                return null; // Null resource found

            return resource;
        }

        // Find the resource from the system resources collection
        resource = FindResourceInternal(key.SystemType);

#if WPF_XPLAT
        resource ??= DefaultStyles.TryFindThemeStyle(key.SystemType);
#endif

        // The above read operation was lock free. Writing
        // to the cache will need a lock though
        lock (ThemeDictionaryLock)
        {
            if (resource != null)
                // Cache the value
                _themeStyleCache[key] = resource;
            else
                // Record nulls so we don't bother doing lookups for them later
                // Any theme changes will clear these values
                _themeStyleCache[key] = _specialNull;
        }

        return resource;
    }

    //[CodeAnalysis("AptcaMethodsShouldOnlyCallAptcaMethods")] //Tracking Bug: 29647
    internal static object FindResourceInternal(object key)
    {
        // Call Forwarded
        return FindResourceInternal(key, false /*allowDeferredResourceReference*/,
            false /*mustReturnDeferredResourceReference*/);
    }

    internal static object FindResourceInternal(object key, bool allowDeferredResourceReference,
        bool mustReturnDeferredResourceReference)
    {
        // Ensure that resource changes on this thread can be heard and handled
        EnsureResourceChangeListener();

        object resource = null;
        Type typeKey = null;
        ResourceKey resourceKey = null;

        var isTraceEnabled = EventTrace.IsEnabled(EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf,
            EventTrace.Level.Verbose);

        // System resource keys can only be of type Type or of type ResourceKey
        typeKey = key as Type;
        resourceKey = typeKey == null ? key as ResourceKey : null;

        if (isTraceEnabled)
            EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientResourceFindBegin,
                EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf, EventTrace.Level.Verbose,
                key == null ? "null" : key.ToString());


        if (typeKey == null && resourceKey == null)
        {
            // Not a valid key
            if (isTraceEnabled)
                EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientResourceFindEnd,
                    EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf, EventTrace.Level.Verbose);
            return null;
        }

        // Check if the value was already cached
        if (!FindCachedResource(key, ref resource, mustReturnDeferredResourceReference))
        {
            // Cache miss, do a lookup
            if (isTraceEnabled)
                EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientResourceCacheMiss,
                    EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf, EventTrace.Level.Verbose);

            lock (ThemeDictionaryLock)
            {
                var canCache = true;
                var sysKey = resourceKey != null ? resourceKey as SystemResourceKey : null;
                if (sysKey != null)
                {
                    // Check the list of system metrics
                    if (!mustReturnDeferredResourceReference)
                        resource = sysKey.Resource;
                    else
                        resource = new DeferredResourceReferenceHolder(sysKey, sysKey.Resource);
                    if (isTraceEnabled)
                        EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientResourceStock,
                            EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf,
                            EventTrace.Level.Verbose, sysKey.ToString());
                }
                else
                {
                    // Do a dictionary lookup
                    resource = FindDictionaryResource(key, typeKey, resourceKey, isTraceEnabled,
                        allowDeferredResourceReference, mustReturnDeferredResourceReference, out canCache);
                }

                if ((canCache && !allowDeferredResourceReference) || resource == null)
                    // Cache the resource
                    CacheResource(key, resource, isTraceEnabled);
            }
        }

        if (isTraceEnabled)
            EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientResourceFindEnd,
                EventTrace.Keyword.KeywordXamlBaml | EventTrace.Keyword.KeywordPerf, EventTrace.Level.Verbose);

        return resource;
    }


    //[CodeAnalysis("AptcaMethodsShouldOnlyCallAptcaMethods")] //Tracking Bug: 29647
    internal static void CacheResource(object key, object resource, bool isTraceEnabled)
    {
        // Thread safety handled by FindResourceInternal. Be sure to have locked _resourceCache.SyncRoot.

        if (resource != null)
        {
            // Cache the value
            _resourceCache[key] = resource;

            if (isTraceEnabled)
                EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientResourceCacheValue,
                    EventTrace.Keyword.KeywordXamlBaml, EventTrace.Level.Verbose);
        }
        else
        {
            // Record nulls so we don't bother doing lookups for them later
            // Any theme changes will clear these values
            _resourceCache[key] = _specialNull;

            if (isTraceEnabled)
                EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientResourceCacheNull,
                    EventTrace.Keyword.KeywordXamlBaml, EventTrace.Level.Verbose);
        }
    }


    private static bool FindCachedResource(object key, ref object resource, bool mustReturnDeferredResourceReference)
    {
        // reading the cache is lock free

        resource = _resourceCache[key];
        var found = resource != null;

        if (resource == _specialNull)
        {
            // We cached a null, set it to a real null
            resource = null;
        }
        else
        {
            var dispatcherObject = resource as DispatcherObject;
            // The current thread may not have access to this object.
            dispatcherObject?.VerifyAccess();
        }

        if (found && mustReturnDeferredResourceReference) resource = new DeferredResourceReferenceHolder(key, resource);

        return found;
    }

    private static object FindDictionaryResource(
        object key,
        Type typeKey,
        ResourceKey resourceKey,
        bool isTraceEnabled,
        bool allowDeferredResourceReference,
        bool mustReturnDeferredResourceReference,
        out bool canCache)
    {
        // Thread safety handled by FindResourceInternal. Be sure to have locked _resourceCache.SyncRoot.

        Debug.Assert(typeKey != null || resourceKey != null, "typeKey or resourceKey should be non-null");

        canCache = true;
        object resource = null;
        var assembly = typeKey != null ? typeKey.Assembly : resourceKey.Assembly;

        if (assembly == null || IgnoreAssembly(assembly))
            // Without an assembly, we can't figure out which dictionary to look at.
            // Also, ignore some common assemblies we know to not contain resources.
            return null;

        var dictionaries = EnsureDictionarySlot(assembly);
        var dictionary = dictionaries.LoadThemedDictionary(isTraceEnabled);
        if (dictionary != null)
            resource = LookupResourceInDictionary(dictionary, key, allowDeferredResourceReference,
                mustReturnDeferredResourceReference, out canCache);

        if (resource == null)
        {
            dictionary = dictionaries.LoadGenericDictionary(isTraceEnabled);
            if (dictionary != null)
                resource = LookupResourceInDictionary(dictionary, key, allowDeferredResourceReference,
                    mustReturnDeferredResourceReference, out canCache);
        }

        if (resource != null)
            // Resources coming out of the dictionary may need to be frozen
            Freeze(resource);

        return resource;
    }

    private static object LookupResourceInDictionary(
        ResourceDictionary dictionary,
        object key,
        bool allowDeferredResourceReference,
        bool mustReturnDeferredResourceReference,
        out bool canCache)
    {
        object resource = null;
        IsSystemResourcesParsing = true;

        try
        {
            resource = dictionary.FetchResource(key, allowDeferredResourceReference,
                mustReturnDeferredResourceReference, out canCache);
        }
        finally
        {
            IsSystemResourcesParsing = false;
        }

        return resource;
    }

    private static void Freeze(object resource)
    {
        if (resource is Freezable freezable && !freezable.IsFrozen) freezable.Freeze();
    }


    private static ResourceDictionaries EnsureDictionarySlot(Assembly assembly)
    {
        ResourceDictionaries dictionaries = null;
        if (_dictionaries != null)
            _dictionaries.TryGetValue(assembly, out dictionaries);
        else
            // We will be caching data, create the cache
            _dictionaries = new Dictionary<Assembly, ResourceDictionaries>(1);

        if (dictionaries == null)
        {
            // Ensure the cache slot is created
            dictionaries = new ResourceDictionaries(assembly);
            _dictionaries.Add(assembly, dictionaries);
        }

        return dictionaries;
    }

    private static bool IgnoreAssembly(Assembly assembly)
    {
        return assembly == MsCorLib || assembly == PresentationCore || assembly == WindowsBase;
    }


    private static void EnsureResourceChangeListener()
    {
#if WPF_XPLAT
#else
        // Create a new notify window if we haven't already created any corresponding to ProcessDpiAwarenessContextValue for this thread.
        if (_hwndNotify == null ||
            _hwndNotifyHook == null ||
            _hwndNotify.Count == 0 ||
            _hwndNotify.Keys.FirstOrDefault((hwndDpiContext) => hwndDpiContext.DpiAwarenessContextValue == ProcessDpiAwarenessContextValue) == null)
        {
            _hwndNotify = new Dictionary<DpiUtil.HwndDpiInfo, HwndWrapper>();
            _hwndNotifyHook = new Dictionary<DpiUtil.HwndDpiInfo, HwndWrapperHook>();
            _dpiAwarenessContextAndDpis = new List<DpiUtil.HwndDpiInfo>();

            var hwndDpiInfo = CreateResourceChangeListenerWindow(ProcessDpiAwarenessContextValue);
            _dpiAwarenessContextAndDpis.Add(hwndDpiInfo);
        }
#endif
    }

    private static bool EnsureResourceChangeListener(DpiUtil.HwndDpiInfo hwndDpiInfo)
    {
#if WPF_XPLAT
        return false;
#else
        EnsureResourceChangeListener();

        // It's meaningless to ensure RCL for Invalid DACV
        if (hwndDpiInfo.DpiAwarenessContextValue == DpiAwarenessContextValue.Invalid)
        {
            return false;
        }

        if (!_hwndNotify.ContainsKey(hwndDpiInfo))
        {
            var hwndDpiInfoKey =
                CreateResourceChangeListenerWindow(
                    hwndDpiInfo.DpiAwarenessContextValue,
                    hwndDpiInfo.ContainingMonitorScreenRect.left,
                    hwndDpiInfo.ContainingMonitorScreenRect.top);

            if (hwndDpiInfoKey == hwndDpiInfo &&                        // If hwndDpiInfoKey != hwndDpiInfo, something is wrong, abort.
                !_dpiAwarenessContextAndDpis.Contains(hwndDpiInfo))
            {
                _dpiAwarenessContextAndDpis.Add(hwndDpiInfo);
            }
        }

        return _hwndNotify.ContainsKey(hwndDpiInfo);
#endif
    }

    private static DpiUtil.HwndDpiInfo CreateResourceChangeListenerWindow(DpiAwarenessContextValue dpiContextValue,
        int x = 0, int y = 0, [CallerMemberName] string callerName = "")
    {
        Debug.Assert(_hwndNotify != null);
        Debug.Assert(_hwndNotifyHook != null);
        Debug.Assert(callerName.Equals(nameof(EnsureResourceChangeListener), StringComparison.InvariantCulture));

        using (DpiUtil.WithDpiAwarenessContext(dpiContextValue))
        {
            // Create a top-level, invisible window so we can get the WM_THEMECHANGE notification
            // and for HwndHost to park non-visible HwndHosts.
            var hwndNotify =
                new HwndWrapper(
                    0,
                    NativeMethods.WS_POPUP | NativeMethods.WS_DISABLED,
                    0,
                    x,
                    y,
                    0,
                    0,
                    "SystemResourceNotifyWindow",
                    IntPtr.Zero,
                    null);

            // Do not call into DpiUtil.GetExtendedDpiInfoForWindow()
            // unless IsPerMonitorDpiscalingActive == true. DpiUtil.GetExtendedDpiInfoForWindow()
            // in turn calls into methods that are only supported on platforms with high DPI
            // support (for e.g., not supported on Windows 7).
            var hwndDpiInfo =
                IsPerMonitorDpiScalingActive
                    ? DpiUtil.GetExtendedDpiInfoForWindow(hwndNotify.Handle)
                    : new DpiUtil.HwndDpiInfo(dpiContextValue,
                        GetDpiScaleForUnawareOrSystemAwareContext(dpiContextValue));

            Debug.Assert(!_hwndNotify.ContainsKey(hwndDpiInfo));
            Debug.Assert(hwndDpiInfo.DpiAwarenessContextValue == dpiContextValue);

            _hwndNotify[hwndDpiInfo] = hwndNotify;
            _hwndNotify[hwndDpiInfo].Dispatcher.ShutdownFinished += OnShutdownFinished;
            _hwndNotifyHook[hwndDpiInfo] = SystemThemeFilterMessage;
            _hwndNotify[hwndDpiInfo].AddHook(_hwndNotifyHook[hwndDpiInfo]);

            return hwndDpiInfo;
        }
    }

    private static void OnShutdownFinished(object sender, EventArgs args)
    {
        if (_hwndNotify != null && _hwndNotify.Count != 0)
            foreach (var hwndDpiInfo in _dpiAwarenessContextAndDpis)
            {
                _hwndNotify[hwndDpiInfo].Dispose();
                _hwndNotifyHook[hwndDpiInfo] = null;
            }

        _hwndNotify?.Clear();
        _hwndNotify = null;

        _hwndNotifyHook?.Clear();
        _hwndNotifyHook = null;
    }

    private static DpiScale2 GetDpiScaleForUnawareOrSystemAwareContext(DpiAwarenessContextValue dpiContextValue)
    {
        Debug.Assert(dpiContextValue is DpiAwarenessContextValue.Unaware or DpiAwarenessContextValue.SystemAware);

        DpiScale2 dpiScale = null;
        dpiScale = dpiContextValue switch
        {
            DpiAwarenessContextValue.Unaware => DpiScale2.FromPixelsPerInch(DpiUtil.DefaultPixelsPerInch,
                DpiUtil.DefaultPixelsPerInch),
            _ => DpiUtil.GetSystemDpi()
        };
        return dpiScale;
    }

    private static void OnThemeChanged()
    {
        ResourceDictionaries.OnThemeChanged();
        UxThemeWrapper.OnThemeChanged();
        ThemeDictionaryExtension.OnThemeChanged();

        lock (ThemeDictionaryLock)
        {
            // Clear the resource cache
            _resourceCache.Clear();

            // Clear the themeStyleCache
            _themeStyleCache.Clear();

            // Clear the themed dictionaries
            if (_dictionaries != null)
                foreach (var dictionaries in _dictionaries.Values)
                    dictionaries.ClearThemedDictionary();
        }
    }

    private static void OnSystemValueChanged()
    {
        lock (ThemeDictionaryLock)
        {
            // Collect the list of keys for the values that will need to be removed
            // Note: We don't immediately remove them because the Key list is not
            // static.

            List<SystemResourceKey> keys = new();

            foreach (var key in _resourceCache.Keys)
                if (key is SystemResourceKey resKey)
                    keys.Add(resKey);

            // Remove the values

            var count = keys.Count;
            for (var i = 0; i < count; i++) _resourceCache.Remove(keys[i]);
        }
    }

    private static object InvalidateTreeResources(object args)
    {
        var argsArray = (object[])args;
        var source = (PresentationSource)argsArray[0];
        if (!source.IsDisposed)
            if (source.RootVisual is FrameworkElement fe)
            {
                var isSysColorsOrSettingsChange = (bool)argsArray[1];
                if (isSysColorsOrSettingsChange)
                    TreeWalkHelper.InvalidateOnResourcesChange(fe, null,
                        ResourcesChangeInfo.SysColorsOrSettingsChangeInfo);
                else
                    TreeWalkHelper.InvalidateOnResourcesChange(fe, null, ResourcesChangeInfo.ThemeChangeInfo);

                KeyboardNavigation.AlwaysShowFocusVisual = SystemParameters.KeyboardCues;
                fe.CoerceValue(KeyboardNavigation.ShowKeyboardCuesProperty);

                SystemResourcesAreChanging = true;
                // Update FontFamily properties on root elements
                fe.CoerceValue(TextElement.FontFamilyProperty);
                fe.CoerceValue(TextElement.FontSizeProperty);
                fe.CoerceValue(TextElement.FontStyleProperty);
                fe.CoerceValue(TextElement.FontWeightProperty);
                SystemResourcesAreChanging = false;

                if (fe is PopupRoot popupRoot && popupRoot.Parent != null)
                    popupRoot.Parent.CoerceValue(Popup.HasDropShadowProperty);
            }

        return null;
    }

    private static void InvalidateTabletDevices(WindowMessage msg, IntPtr wParam, IntPtr lParam)
    {
        // Don't forward messages to tablets if the stack is turned off.

        // If the StylusLogic for this thread has not been instantiated, do not attempt to forward
        // tablet messages.  This stops potential instantiations of Dispatcher during process
        // shutdown.  StylusLogic should be instantiated by <see cref="HwndSource.Initialize">.
        if (StylusLogic.IsStylusAndTouchSupportEnabled
            && StylusLogic.IsInstantiated
            && _hwndNotify != null
            && _hwndNotify.Count != 0)
        {
            var dispatcher = Hwnd.Dispatcher;
            if (dispatcher?.InputManager != null)
                // Switch to using CurrentStylusLogic mechanism and guard against the stack
                // not being enabled.
                StylusLogic.CurrentStylusLogic.HandleMessage(msg, wParam, lParam);
        }
    }

    private static void InvalidateResources(bool isSysColorsOrSettingsChange)
    {
        SystemResourcesHaveChanged = true;

        var dispatcher = isSysColorsOrSettingsChange ? null : Dispatcher.FromThread(Thread.CurrentThread);
        if (dispatcher != null || isSysColorsOrSettingsChange)
            foreach (PresentationSource source in PresentationSource.CriticalCurrentSources)
                if (!source.IsDisposed && (isSysColorsOrSettingsChange || source.Dispatcher == dispatcher))
                    source.Dispatcher.BeginInvoke(DispatcherPriority.Normal,
                        new DispatcherOperationCallback(InvalidateTreeResources),
                        new object[] { source, isSysColorsOrSettingsChange });
    }

    private static IntPtr SystemThemeFilterMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        var message = (WindowMessage)msg;
        switch (message)
        {
            case WindowMessage.WM_DEVICECHANGE:
                InvalidateTabletDevices(message, wParam, lParam);

                // If there was an invalidation made to a Mouse metric,
                // then resource references need to be invalidated.
                if (SystemParameters.InvalidateDeviceDependentCache())
                {
                    OnSystemValueChanged();
                    InvalidateResources(true); // Invalidate all resource since this should happen only once
                }

                break;

            case WindowMessage.WM_DISPLAYCHANGE:
                InvalidateTabletDevices(message, wParam, lParam);

                // If there was an invalidation made to a Display metric,
                // then resource references need to be invalidated.
                if (SystemParameters.InvalidateDisplayDependentCache())
                {
                    OnSystemValueChanged();
                    InvalidateResources(true); // Invalidate all resource since this should happen only once
                }

                break;

            case WindowMessage.WM_POWERBROADCAST:
                // If there was an invalidation made to a Power Setting,
                // then resource references need to be invalidated.
                if (NativeMethods.IntPtrToInt32(wParam) == NativeMethods.PBT_APMPOWERSTATUSCHANGE &&
                    SystemParameters.InvalidatePowerDependentCache())
                {
                    OnSystemValueChanged();
                    InvalidateResources(true); // Invalidate all resource since this should happen only once
                }

                break;

            case WindowMessage.WM_THEMECHANGED:
                SystemColors.InvalidateCache();
                SystemParameters.InvalidateCache();
                SystemParameters.InvalidateDerivedThemeRelatedProperties();
                OnThemeChanged();
                InvalidateResources(false); // Only invalidate this thread's resources, other threads will get a chance
                break;


            case WindowMessage.WM_SYSCOLORCHANGE:
                // If there was an invalidation made to a system color or brush,
                // then resource references need to be invalidated.
                if (SystemColors.InvalidateCache())
                {
                    OnSystemValueChanged();
                    InvalidateResources(true); // Invalidate all resource since this should happen only once
                }

                break;

            case WindowMessage.WM_SETTINGCHANGE:
                InvalidateTabletDevices(message, wParam, lParam); // Update tablet device settings

                // If there was an invalidation made to a system param or metric,
                // then resource references need to be invalidated.
                if (SystemParameters.InvalidateCache((int)wParam))
                {
                    OnSystemValueChanged();
                    InvalidateResources(true); // Invalidate all resource since this should happen only once

                    // NOTICE-2005/06/17-WAYNEZEN,
                    // We have to invoke the below method after InvalidateResources.
                    // So the tablet ink HighContrastHelper can pick up the correct HighContrast setting.
                    HighContrastHelper.OnSettingChanged();
                }

                SystemParameters.InvalidateWindowFrameThicknessProperties();

                if (ThemeManager.IsFluentThemeEnabled || ThemeManager.FluentEnabledWindows.Count > 0)
                    ThemeManager.OnSystemThemeChanged();
                break;

            case WindowMessage.WM_TABLET_ADDED:
                InvalidateTabletDevices(message, wParam, lParam);
                break;

            case WindowMessage.WM_TABLET_DELETED:
                InvalidateTabletDevices(message, wParam, lParam);
                break;

            case WindowMessage.WM_DWMNCRENDERINGCHANGED:
            case WindowMessage.WM_DWMCOMPOSITIONCHANGED:
                SystemParameters.InvalidateIsGlassEnabled();
                break;

            case WindowMessage.WM_DWMCOLORIZATIONCOLORCHANGED:
                SystemParameters.InvalidateWindowGlassColorizationProperties();

                if (SystemColors.InvalidateCache())
                {
                    OnSystemValueChanged();
                    InvalidateResources(true);
                }

                break;
        }

        return IntPtr.Zero;
    }

    internal static bool ClearBitArray(BitArray cacheValid)
    {
        var changed = false;

        for (var i = 0; i < cacheValid.Count; i++)
            if (ClearSlot(cacheValid, i))
                changed = true;

        return changed;
    }

    internal static bool ClearSlot(BitArray cacheValid, int slot)
    {
        if (cacheValid[slot])
        {
            cacheValid[slot] = false;
            return true;
        }

        return false;
    }

    internal static HwndWrapper GetDpiAwarenessCompatibleNotificationWindow(HandleRef hwnd)
    {
        var processDpiAwarenessContextValue = ProcessDpiAwarenessContextValue;

        // Do not call into DpiUtil.GetExtendedDpiInfoForWindow(), DpiUtil.GetWindowDpi etc.
        // unless IsPerMonitorDpiscalingActive == true. DpiUtil.GetExtendedDpiInfoForWindow(),
        // DpiUtil.GetWindowDpi() etc.in turn call into methods that are only supported on platforms
        // with high DPI support (for e.g., not supported on Windows 7).
        var hwndDpiInfo =
            IsPerMonitorDpiScalingActive
                ? DpiUtil.GetExtendedDpiInfoForWindow(hwnd.Handle, true)
                : new DpiUtil.HwndDpiInfo(processDpiAwarenessContextValue,
                    GetDpiScaleForUnawareOrSystemAwareContext(processDpiAwarenessContextValue));

        if (EnsureResourceChangeListener(hwndDpiInfo)) return _hwndNotify[hwndDpiInfo];

        return null;
    }

    internal static void DelayHwndShutdown()
    {
        if (_hwndNotify != null && _hwndNotify.Count != 0)
        {
            var d = Dispatcher.CurrentDispatcher;
            d.ShutdownFinished -= OnShutdownFinished;
            d.ShutdownFinished += OnShutdownFinished;
        }
    }

    // Events supporting ResourceDictionaryDiagnostics
    internal static event EventHandler<ResourceDictionaryLoadedEventArgs> ThemedDictionaryLoaded;
    internal static event EventHandler<ResourceDictionaryUnloadedEventArgs> ThemedDictionaryUnloaded;
    internal static event EventHandler<ResourceDictionaryLoadedEventArgs> GenericDictionaryLoaded;

    internal class ResourceDictionaries
    {
        private static string _themedResourceName;
        private readonly Assembly _assembly;
        private readonly string _assemblyName;

        private ResourceDictionary _genericDictionary;
        private Assembly _genericDictionaryAssembly;
        private Uri _genericDictionarySourceUri;
        private bool _genericLoaded;
        private ResourceDictionaryLocation _genericLocation;
        private bool _locationsLoaded;
        private bool _preventReEnter;
        private ResourceDictionary _themedDictionary;

        // Used for ResourceDictionaryDiagnostics support
        private Assembly _themedDictionaryAssembly;
        private Uri _themedDictionarySourceUri;
        private bool _themedLoaded;
        private ResourceDictionaryLocation _themedLocation;

        internal ResourceDictionaries(Assembly assembly)
        {
            _assembly = assembly;

            // No themed or generic dictionary is loaded yet.
            _themedDictionaryAssembly = null;
            _themedDictionarySourceUri = null;
            _genericDictionaryAssembly = null;
            _genericDictionarySourceUri = null;

            if (assembly == PresentationFramework)
            {
                // Since we know all the information about PresentationFramework in advance,
                // we can pre-initialize that data.
                _assemblyName = PresentationFrameworkName;

                // There is no generic dictionary
                _genericDictionary = null;
                _genericLoaded = true;
                _genericLocation = ResourceDictionaryLocation.None;

                // Themed dictionaries are all external
                _themedLocation = ResourceDictionaryLocation.ExternalAssembly;
                _locationsLoaded = true;
            }
            else
            {
                _assemblyName = ReflectionUtils.GetAssemblyPartialName(assembly).ToString();
            }
        }

        internal static string ThemedResourceName
        {
            get
            {
                // the race conditions described in UxThemeWrapper apply
                // here as well, and are solved with the same techniques
                var themedResourceName = _themedResourceName;

                while (themedResourceName == null)
                {
                    themedResourceName = UxThemeWrapper.ThemedResourceName; // guaranteed not null

                    // try to update the shared member
                    var currentName = Interlocked.CompareExchange(ref _themedResourceName, themedResourceName, null);

                    if (currentName != null && currentName != themedResourceName)
                    {
                        // another thread updated with a different value, which might
                        // be stale.  To be safe, retry as if a fresh ThemeChange occurred
                        _themedResourceName = null;
                        themedResourceName = null;
                    }
                }

                return themedResourceName;
            }
        }

        internal ResourceDictionaryInfo GenericDictionaryInfo => new(_assembly, _genericDictionaryAssembly,
            _genericDictionary, _genericDictionarySourceUri);

        internal ResourceDictionaryInfo ThemedDictionaryInfo => new(_assembly, _themedDictionaryAssembly,
            _themedDictionary, _themedDictionarySourceUri);

        internal void ClearThemedDictionary()
        {
            var info = ThemedDictionaryInfo;

            _themedLoaded = false;
            _themedDictionary = null;
            _themedDictionaryAssembly = null;
            _themedDictionarySourceUri = null;

            if (info.ResourceDictionary != null)
                ThemedDictionaryUnloaded?.Invoke(null, new ResourceDictionaryUnloadedEventArgs(info));
        }

        internal ResourceDictionary LoadThemedDictionary(bool isTraceEnabled)
        {
            if (!_themedLoaded)
            {
                LoadDictionaryLocations();

                if (_preventReEnter || _themedLocation == ResourceDictionaryLocation.None)
                    // We are already in the middle of parsing this resource dictionary, avoid infinite loops.
                    // OR, there are no themed resources.
                    return null;

                IsSystemResourcesParsing = true;
                _preventReEnter = true;
                try
                {
                    ResourceDictionary dictionary = null;

                    // Get the assembly to look inside for resources.
                    string dictionaryAssemblyName;
                    var external = _themedLocation == ResourceDictionaryLocation.ExternalAssembly;
                    if (external)
                    {
                        LoadExternalAssembly(false /* classic */, false /* generic */, out _themedDictionaryAssembly,
                            out dictionaryAssemblyName);
                    }
                    else
                    {
                        _themedDictionaryAssembly = _assembly;
                        dictionaryAssemblyName = _assemblyName;
                    }

                    if (_themedDictionaryAssembly != null)
                    {
                        dictionary = LoadDictionary(_themedDictionaryAssembly, dictionaryAssemblyName,
                            ThemedResourceName, isTraceEnabled, out _themedDictionarySourceUri);
                        if (dictionary == null && !external)
                        {
                            // Themed resources should have been inside the source assembly, but failed to load.
                            // Try falling back to external in case this is a theme that shipped later.
                            LoadExternalAssembly(false /* classic */, false /* generic */,
                                out _themedDictionaryAssembly, out dictionaryAssemblyName);
                            if (_themedDictionaryAssembly != null)
                                dictionary = LoadDictionary(_themedDictionaryAssembly, dictionaryAssemblyName,
                                    ThemedResourceName, isTraceEnabled, out _themedDictionarySourceUri);
                        }
                    }

                    if (dictionary == null && UxThemeWrapper.IsActive)
                    {
                        // If a non-classic dictionary failed to load, then try to load classic.
                        if (external)
                        {
                            LoadExternalAssembly(true /* classic */, false /* generic */, out _themedDictionaryAssembly,
                                out dictionaryAssemblyName);
                        }
                        else
                        {
                            _themedDictionaryAssembly = _assembly;
                            dictionaryAssemblyName = _assemblyName;
                        }

                        if (_themedDictionaryAssembly != null)
                            dictionary = LoadDictionary(_themedDictionaryAssembly, dictionaryAssemblyName,
                                ClassicResourceName, isTraceEnabled, out _themedDictionarySourceUri);
                    }

                    _themedDictionary = dictionary;
                    _themedLoaded = true;

                    if (_themedDictionary != null)
                        ThemedDictionaryLoaded?.Invoke(null,
                            new ResourceDictionaryLoadedEventArgs(ThemedDictionaryInfo));
                }
                finally
                {
                    _preventReEnter = false;
                    IsSystemResourcesParsing = false;
                }
            }

            return _themedDictionary;
        }

        internal ResourceDictionary LoadGenericDictionary(bool isTraceEnabled)
        {
            if (!_genericLoaded)
            {
                LoadDictionaryLocations();

                if (_preventReEnter || _genericLocation == ResourceDictionaryLocation.None)
                    // We are already in the middle of parsing this resource dictionary, avoid infinite loops.
                    return null;

                IsSystemResourcesParsing = true;
                _preventReEnter = true;
                try
                {
                    ResourceDictionary dictionary = null;

                    // Get the assembly to look inside
                    string dictionaryAssemblyName;
                    if (_genericLocation == ResourceDictionaryLocation.ExternalAssembly)
                    {
                        LoadExternalAssembly(false /* classic */, true /* generic */, out _genericDictionaryAssembly,
                            out dictionaryAssemblyName);
                    }
                    else
                    {
                        _genericDictionaryAssembly = _assembly;
                        dictionaryAssemblyName = _assemblyName;
                    }

                    if (_genericDictionaryAssembly != null)
                        dictionary = LoadDictionary(_genericDictionaryAssembly, dictionaryAssemblyName,
                            GenericResourceName, isTraceEnabled, out _genericDictionarySourceUri);

                    _genericDictionary = dictionary;
                    _genericLoaded = true;

                    if (_genericDictionary != null)
                        GenericDictionaryLoaded?.Invoke(null,
                            new ResourceDictionaryLoadedEventArgs(GenericDictionaryInfo));
                }
                finally
                {
                    _preventReEnter = false;
                    IsSystemResourcesParsing = false;
                }
            }

            return _genericDictionary;
        }

        private void LoadDictionaryLocations()
        {
            if (!_locationsLoaded)
            {
                var locations = ThemeInfoAttribute.FromAssembly(_assembly);
                if (locations != null)
                {
                    _themedLocation = locations.ThemeDictionaryLocation;
                    _genericLocation = locations.GenericDictionaryLocation;
                }
                else
                {
                    _themedLocation = ResourceDictionaryLocation.None;
                    _genericLocation = ResourceDictionaryLocation.None;
                }

                _locationsLoaded = true;
            }
        }

        private void LoadExternalAssembly(bool classic, bool generic, out Assembly assembly, out string assemblyName)
        {
            StringBuilder sb = new(_assemblyName.Length + 10);

            sb.Append(_assemblyName);
            sb.Append('.');

            if (generic)
                sb.Append("generic");
            else if (classic)
                sb.Append("classic");
            else
                sb.Append(UxThemeWrapper.ThemeName);

            assemblyName = sb.ToString();
            var fullName = ReflectionUtils.GetFullAssemblyNameFromPartialName(_assembly, assemblyName);

            assembly = null;
            try
            {
                assembly = Assembly.Load(fullName);
            }
            // There is no Assembly.Exists API to determine if an Assembly exists.
            // There is also no way to determine if an Assembly's format is good prior to loading it.
            // So, the exception must be caught. assembly will continue to be null and returned.
            catch (FileNotFoundException)
            {
            }
            catch (BadImageFormatException)
            {
            }

            // Wires themes KnownTypeHelper
            if (_assemblyName == PresentationFrameworkName && assembly != null)
            {
                var knownTypeHelper = assembly.GetType("Microsoft.Windows.Themes.KnownTypeHelper");
                if (knownTypeHelper != null) RuntimeHelpers.RunClassConstructor(knownTypeHelper.TypeHandle);
            }
        }

        private ResourceDictionary LoadDictionary(Assembly assembly, string assemblyName, string resourceName,
            bool isTraceEnabled, out Uri dictionarySourceUri)
        {
            ResourceDictionary dictionary = null;
            dictionarySourceUri = null;

            // Create the resource manager that will load the byte array
            ResourceManager rm = new($"{assemblyName}.g", assembly);

            var bamlResourceName = $"{resourceName}.baml";
            // Load the resource stream
            Stream stream = null;
            try
            {
                stream = rm.GetStream(bamlResourceName, CultureInfo.CurrentUICulture);
            }
            // There is no ResourceManager.HasManifest in order to detect this case before an exception is thrown.
            // Likewise, there is no way to know if loading a resource will fail prior to loading it.
            // So, the exceptions must be caught. stream will continue to be null and handled accordingly later.
            catch (MissingManifestResourceException)
            {
                // No usable resources in the assembly
            }
            catch (MissingSatelliteAssemblyException)
            {
                // No usable resources in the assembly
            }
#if !DEBUG
            catch (InvalidOperationException)
            {
                // Object not stored correctly
            }
#endif

            if (stream != null)
            {
                Baml2006ReaderSettings settings = new()
                {
                    OwnsStream = true,
                    LocalAssembly = assembly
                };

                // For system themes, we don't seem to be passing the BAML Uri to the Baml2006Reader
                Baml2006Reader bamlReader = new Baml2006ReaderInternal(stream,
                    new Baml2006SchemaContext(settings.LocalAssembly), settings);

                var owSettings = XamlReader.CreateObjectWriterSettingsForBaml();
                if (assembly != null)
                {
#if !WPF_XPLAT
                    owSettings.AccessLevel = XamlAccessLevel.AssemblyAccessTo(assembly);
#endif

                    AssemblyName asemblyName = new(assembly.FullName);
                    var packUri =
                        $"pack://application:,,,/{asemblyName.Name};v{asemblyName.Version.ToString()};component/{bamlResourceName}";
                    if (Uri.TryCreate(packUri, UriKind.Absolute, out var streamUri))
                    {
                        if (XamlSourceInfoHelper.IsXamlSourceInfoEnabled) owSettings.SourceBamlUri = streamUri;

                        dictionarySourceUri = streamUri;
                    }
                }

                XamlObjectWriter writer = new(bamlReader.SchemaContext, owSettings);

                XamlServices.Transform(bamlReader, writer);

                dictionary = (ResourceDictionary)writer.Result;

                if (isTraceEnabled && dictionary != null)
                    EventTrace.EventProvider.TraceEvent(EventTrace.Event.WClientResourceBamlAssembly,
                        EventTrace.Keyword.KeywordXamlBaml, EventTrace.Level.Verbose,
                        assemblyName);
            }
#if WPF_XPLAT
            else if (assembly != null)
            {
                var xamlResourceName = $"{resourceName}.xaml";
                Stream xamlStream = null;
                try
                {
                    xamlStream = rm.GetStream(xamlResourceName, CultureInfo.CurrentUICulture);
                }
                catch (SystemException e) when (e is MissingManifestResourceException or MissingSatelliteAssemblyException or InvalidOperationException)
                {
                }

                xamlStream ??= MS.Internal.Resources.ResourceManagerWrapper.GetEmbeddedManifestResourceStream(assembly, xamlResourceName);
                if (xamlStream != null)
                {
                    using (xamlStream)
                    {
                        AssemblyName an = new(assembly.FullName);
                        var packUri =
                            $"pack://application:,,,/{an.Name};v{an.Version};component/{xamlResourceName}";
                        Uri.TryCreate(packUri, UriKind.Absolute, out var streamUri);
                        dictionarySourceUri = streamUri;

                        System.Windows.Markup.ParserContext pc = new()
                        {
                            BaseUri = streamUri,
                            LocalAssembly = assembly
                        };

                        dictionary = XamlReader.Load(xamlStream, pc) as ResourceDictionary;
                    }
                }
            }
#endif

            return dictionary;
        }

        internal static void OnThemeChanged()
        {
            _themedResourceName = null;
        }
    }
}

[DebuggerDisplay("{Key}")]
internal class DeferredResourceReference : DeferredReference
{
    private WeakReferenceList _inflatedList;
    protected object _key;
    protected object _value;

    internal DeferredResourceReference(ResourceDictionary dictionary, object key)
    {
        Dictionary = dictionary;
        _key = key;
        _value = key;
    }


    internal object Key => _key;

    internal ResourceDictionary Dictionary { get; set; }

    internal object Value => _value;

    internal bool IsInflated => Dictionary == null;


    internal override object GetValue(BaseValueSourceInternal valueSource)
    {
        // If the _value cache is invalid fetch the value from
        // the dictionary else just retun the cached value
        if (Dictionary != null)
        {
            var value = Dictionary.GetValue(_key, out var canCache);
            if (canCache)
            {
                _value = value;
                RemoveFromDictionary();
            }

            // Freeze if this value originated from a style or template
            var freezeIfPossible =
                valueSource is BaseValueSourceInternal.ThemeStyle or
                    BaseValueSourceInternal.ThemeStyleTrigger or
                    BaseValueSourceInternal.Style or
                    BaseValueSourceInternal.TemplateTrigger or
                    BaseValueSourceInternal.StyleTrigger or
                    BaseValueSourceInternal.ParentTemplate or
                    BaseValueSourceInternal.ParentTemplateTrigger;

            // This is to freeze values produced by deferred
            // references within styles and templates
            if (freezeIfPossible) StyleHelper.SealIfSealable(value);

            // tell any listeners (e.g. ResourceReferenceExpressions)
            // that the value has been inflated
            OnInflated();

            return value;
        }

        return _value;
    }

    // Tell the listeners that we're inflated.
    private void OnInflated()
    {
        if (_inflatedList != null)
            foreach (ResourceReferenceExpression listener in _inflatedList)
                listener.OnDeferredResourceInflated(this);
    }

    // Gets the type of the value it represents
    internal override Type GetValueType()
    {
        if (Dictionary != null)
            // Take a peek at the element type of the ElementStartRecord
            // within the ResourceDictionary's deferred content.
            return Dictionary.GetValueType(_value, out var _);

        return _value?.GetType();
    }

    // remove this DeferredResourceReference from its ResourceDictionary
    internal virtual void RemoveFromDictionary()
    {
        Dictionary?.RemoveDeferredResourceReference(this);
        Dictionary = null;
    }

    internal void AddInflatedListener(ResourceReferenceExpression listener)
    {
        _inflatedList ??= new WeakReferenceList(this);
        _inflatedList.Add(listener);
    }

    internal void RemoveInflatedListener(ResourceReferenceExpression listener)
    {
        Debug.Assert(_inflatedList != null);

        _inflatedList?.Remove(listener);
    }
}

internal sealed class DeferredAppResourceReference : DeferredResourceReference
{
    internal DeferredAppResourceReference(ResourceDictionary dictionary, object resourceKey)
        : base(dictionary, resourceKey)
    {
    }


    internal override object GetValue(BaseValueSourceInternal valueSource)
    {
        lock (((ICollection)Application.Current.Resources).SyncRoot)
        {
            return base.GetValue(valueSource);
        }
    }

    // Gets the type of the value it represents
    internal override Type GetValueType()
    {
        lock (((ICollection)Application.Current.Resources).SyncRoot)
        {
            return base.GetValueType();
        }
    }
}

internal sealed class DeferredThemeResourceReference : DeferredResourceReference
{
    private readonly bool _canCacheAsThemeResource;

    internal DeferredThemeResourceReference(ResourceDictionary dictionary, object resourceKey,
        bool canCacheAsThemeResource)
        : base(dictionary, resourceKey)
    {
        _canCacheAsThemeResource = canCacheAsThemeResource;
    }


    internal override object GetValue(BaseValueSourceInternal valueSource)
    {
        lock (SystemResources.ThemeDictionaryLock)
        {
            // If the value cache is invalid fetch the value from
            // the dictionary else just retun the cached value
            if (Dictionary != null)
            {
                bool canCache;
                var key = Key;
                object value;

                SystemResources.IsSystemResourcesParsing = true;

                try
                {
                    value = Dictionary.GetValue(key, out canCache);
                    if (canCache)
                    {
                        // Note that we are replacing the _keyorValue field
                        // with the value and deleting the _dictionary field.
                        _value = value;
                        Dictionary = null;
                    }
                }
                finally
                {
                    SystemResources.IsSystemResourcesParsing = false;
                }

                // Only cache keys that would be located by FindResourceInternal
                if ((key is Type || key is ResourceKey) && _canCacheAsThemeResource && canCache)
                    SystemResources.CacheResource(key, value, false /*isTraceEnabled*/);

                return value;
            }

            return Value;
        }
    }

    // Gets the type of the value it represents
    internal override Type GetValueType()
    {
        lock (SystemResources.ThemeDictionaryLock)
        {
            return base.GetValueType();
        }
    }

    // remove this DeferredResourceReference from its ResourceDictionary
    internal override void RemoveFromDictionary()
    {
        // DeferredThemeResourceReferences are never added to the dictionary's
        // list of deferred references, so they don't need to be removed.
    }
}

internal sealed class DeferredResourceReferenceHolder : DeferredResourceReference
{
    internal DeferredResourceReferenceHolder(object resourceKey, object value)
        : base(null, null)
    {
        _key = resourceKey;
        _value = value;
    }


    internal override object GetValue(BaseValueSourceInternal valueSource)
    {
        return Value;
    }
}