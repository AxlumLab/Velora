// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//              The Application object is a global object that the Avalon platform
//              uses to identify, reference, and communicate with an Avalon application.
//
//              The application object also presents a consistent logical view of an application
//              to an Avalon developer.
//              An Avalon developer uses the application object to listen and respond to application-wide
//              events (like startup, shutdown, and navigation events),
//              to define global properties and maintain state across multiple pages of markup.
//

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Windows.Resources;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.AppModel;
using MS.Internal.Interop;
using MS.Internal.IO.Packaging;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Utility;
using MS.Win32;
using PackUriHelper = System.IO.Packaging.PackUriHelper;
using MS.Internal.Utility;

namespace System.Windows;

public delegate void StartupEventHandler(object sender, StartupEventArgs e);

public delegate void ExitEventHandler(object sender, ExitEventArgs e);

public delegate void SessionEndingCancelEventHandler(object sender, SessionEndingCancelEventArgs e);

public partial class Application : DispatcherObject, IHaveResources, IQueryAmbient
{
    static Application()
    {
        ApplicationInit();
    }

    public Application()
    {
#if DEBUG_CLR_MEM
        if (CLRProfilerControl.ProcessIsUnderCLRProfiler &&
           (CLRProfilerControl.CLRLoggingLevel >= CLRProfilerControl.CLRLogState.Performance))
        {
            CLRProfilerControl.CLRLogWriteLine("Application_Ctor");
        }
#endif // DEBUG_CLR_MEM

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGeneral | EventTrace.Keyword.KeywordPerf,
            EventTrace.Event.WClientAppCtor);

        lock (_globalLock)
        {
            // set the default statics
            // DO NOT move this from the begining of this constructor
            if (!_appCreatedInThisAppDomain)
            {
                Debug.Assert(Current == null, "_appInstance must be null here.");
                Current = this;
                IsShuttingDown = false;
                _appCreatedInThisAppDomain = true;
            }
            else
            {
                //lock will be released, so no worries about throwing an exception inside the lock
                throw new InvalidOperationException(SR.MultiSingleton);
            }
        }


        //
        // (Application not shutting down when calling
        // Application.Current.Shutdown())
        //
        // post item to do startup work
        // posting it here so that this is the first item in the queue. Devs
        // could post items before calling run and then those will be serviced
        // before if we don't post this one here.
        //
        // Also, doing startup (firing OnStartup etc.) once our dispatcher
        // is run ensures that we run before any external code is run in the
        // application's Dispatcher.
        Dispatcher.BeginInvoke(
            DispatcherPriority.Send,
            (DispatcherOperationCallback)delegate
            {
                // Shutdown may be started before the Dispatcher gets to this callback.
                // This can happen in browser-hosted applications.
                if (IsShuttingDown)
                    return null;

                // Event handler exception continuality: if exception occurs in Startup event handler,
                // our state would not be corrupted because it is fired by posting the item in the queue.
                // Please check Event handler exception continuality if the logic changes.
                StartupEventArgs e = new();
                OnStartup(e);

                // PerformDefaultAction is used to cancel the default navigation for the case
                // when the app is being loaded as a result of a history navigation.  In such
                // a case, we don't want to show the startupUri page, rather we show the last
                // page of the app that we in use before navigating away from it.
                if (e.PerformDefaultAction) DoStartup();
                return null;
            },
            null);
    }


    public int Run()
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGeneral | EventTrace.Keyword.KeywordPerf,
            EventTrace.Event.WClientAppRun);
        return Run(null);
    }

    public int Run(Window window)
    {
        VerifyAccess();
        return RunInternal(window);
    }

    public void Shutdown()
    {
        Shutdown(0);
    }

    public void Shutdown(int exitCode)
    {
        CriticalShutdown(exitCode);
    }

    internal void CriticalShutdown(int exitCode)
    {
        VerifyAccess();
        //Already called once??
        if (IsShuttingDown) return;

        ControlsTraceLogger.LogUsedControlsDetails();

        SetExitCode(exitCode);
        IsShuttingDown = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Normal, new DispatcherOperationCallback(ShutdownCallback), null);
    }

    public object FindResource(object resourceKey)
    {
        var resources = _resources;
        object resource = null;

        if (resources != null) resource = resources[resourceKey];

        if (resource == DependencyProperty.UnsetValue || resource == null)
            // This is the top of the tree, try the system resource collection
            // Safe from multithreading issues, SystemResources uses the SyncRoot lock to access the resource
            resource = SystemResources.FindResourceInternal(resourceKey);

        if (resource == null) Helper.ResourceFailureThrow(resourceKey);

        return resource;
    }

    public object TryFindResource(object resourceKey)
    {
        var resources = _resources;
        object resource = null;

        if (resources != null) resource = resources[resourceKey];

        if (resource == DependencyProperty.UnsetValue || resource == null)
            // This is the top of the tree, try the system resource collection
            // Safe from multithreading issues, SystemResources uses the SyncRoot lock to access the resource
            resource = SystemResources.FindResourceInternal(resourceKey);
        return resource;
    }

    //
    // Internal routine only look up in application resources
    //
    internal object FindResourceInternal(object resourceKey)
    {
        // Call Forwarded
        return FindResourceInternal(resourceKey, false /*allowDeferredResourceReference*/,
            false /*mustReturnDeferredResourceReference*/);
    }

    internal object FindResourceInternal(object resourceKey, bool allowDeferredResourceReference,
        bool mustReturnDeferredResourceReference)
    {
        var resources = _resources;

        if (resources == null) return null;

        return resources.FetchResource(resourceKey, allowDeferredResourceReference, mustReturnDeferredResourceReference,
            out var canCache);
    }

    public static void LoadComponent(object component, Uri resourceLocator)
    {
        ArgumentNullException.ThrowIfNull(component);
        ArgumentNullException.ThrowIfNull(resourceLocator);

        if (resourceLocator.OriginalString == null)
            throw new ArgumentException(
                SR.Format(SR.ArgumentPropertyMustNotBeNull, "resourceLocator", "OriginalString"));

        if (resourceLocator.IsAbsoluteUri)
            throw new ArgumentException(SR.AbsoluteUriNotAllowed);

        // Passed a relative Uri here.
        // needs to resolve it to Pack://Application.
        //..\..\ in the relative Uri will get stripped when creating the new Uri and resolving to the
        //PackAppBaseUri, i.e. only relative Uri within the appbase are created here
        Uri currentUri = new(BaseUriHelper.PackAppBaseUri, resourceLocator);

        //
        // Generate the ParserContext from packUri
        //
        ParserContext pc = new()
        {
            BaseUri = currentUri
        };

        var bCloseStream = true; // Whether or not to close the stream after LoadBaml is done.

        Stream stream = null; // stream could be extracted from the manifest resource or cached in the
        // LoadBamlSyncInfo depends on how this method is called.

        //
        // We could be here because of an InitializeCompoenent() call from the ctor of this component.
        // Check if this component was originally being created from the same Uri by the BamlConverter
        // or LoadComponent(uri).
        //
        if (IsComponentBeingLoadedFromOuterLoadBaml(currentUri))
        {
            var nestedBamlLoadInfo = s_NestedBamlLoadInfo.Peek();

            // If so, use the stream already created for this component on this thread by the
            // BamlConverter and seek to origin. This gives better perf by avoiding a duplicate
            // WebRequest.
            stream = nestedBamlLoadInfo.BamlStream;

            stream.Seek(0, SeekOrigin.Begin);

            pc.SkipJournaledProperties = nestedBamlLoadInfo.SkipJournaledProperties;

            // Reset the OuterUri in the top LoadBamlSyncInfo in the stack for the performance optimization.
            nestedBamlLoadInfo.BamlUri = null;

            // Start a new load context for this component to allow it to initialize normally via
            // its InitializeComponent() so that code in the ctor following it can access the content.
            // This call will not close the stream since it is owned by the load context created by
            // the BamlConverter and will be closed from that context after this function returns.

            bCloseStream = false;
        }
        else
        {
            // if not, this is a first time regular load of the component.
            var part = GetResourceOrContentPart(resourceLocator);
            ContentType contentType = new(part.ContentType);
            stream = part.GetSeekableStream();
            bCloseStream = true;

            //
            // The stream must be a BAML stream (or XAML stream under WPF_XPLAT).
            // check the content type.
            //
#if WPF_XPLAT
            if (MimeTypeMapper.XamlMime.AreTypeAndSubTypeEqual(contentType))
            {
                if (component is DependencyObject depObj && NameScope.GetNameScope(depObj) == null)
                {
                    NameScope.SetNameScope(depObj, new NameScope());
                }
                pc.LocalAssembly = component.GetType().Assembly;
                pc.RootObjectInstance = component;
                try
                {
                    XamlReader.Load(stream, pc);
                }
                finally
                {
                    if (bCloseStream) stream.Close();
                }
                return;
            }
#endif
            if (!MimeTypeMapper.BamlMime.AreTypeAndSubTypeEqual(contentType))
                throw new Exception(SR.Format(SR.ContentTypeNotSupported, contentType));
        }


        if (stream is not IStreamInfo bamlStream || bamlStream.Assembly != component.GetType().Assembly)
            throw new Exception(SR.Format(SR.UriNotMatchWithRootType, component.GetType(), resourceLocator));

        XamlReader.LoadBaml(stream, pc, component, bCloseStream);
    }

    public static object LoadComponent(Uri resourceLocator)
    {
        ArgumentNullException.ThrowIfNull(resourceLocator);

        if (resourceLocator.OriginalString == null)
            throw new ArgumentException(
                SR.Format(SR.ArgumentPropertyMustNotBeNull, "resourceLocator", "OriginalString"));

        if (resourceLocator.IsAbsoluteUri)
            throw new ArgumentException(SR.AbsoluteUriNotAllowed);

        return LoadComponent(resourceLocator, false);
    }

    // <summary>
    // Create logic tree from given resource Locator, and return the root of
    // this tree.
    // </summary>
    // <param name="resourceLocator">Resource Locator</param>
    // <param name="bSkipJournaledProperties">SkipJournaledProperties or not</param>
    internal static object LoadComponent(Uri resourceLocator, bool bSkipJournaledProperties)
    {
        //
        // Only the Public LoadComponent(uri) and Journal navigation for PageFunction resume
        // call this method, the caller should have ensure the passed paramaters are valid.
        // So don't need to explicitly do the validation check for the parameters.
        //

        // Passed a relative Uri here.
        // needs to resolve it to Pack://Application.
        //..\..\ in the relative Uri will get stripped when creating the new Uri and resolving to the
        //PackAppBaseUri, i.e. only relative Uri within the appbase are created here
        var packUri = BindUriHelper.GetResolvedUri(BaseUriHelper.PackAppBaseUri, resourceLocator);

        var part = GetResourceOrContentPart(packUri);
        ContentType contentType = new(part.ContentType);
        var stream = part.GetSeekableStream();

        ParserContext pc = new()
        {
            BaseUri = packUri,
            SkipJournaledProperties = bSkipJournaledProperties
        };

        //
        // The stream must be a BAML or XAML stream.
        //
        if (MimeTypeMapper.BamlMime.AreTypeAndSubTypeEqual(contentType)) return LoadBamlStreamWithSyncInfo(stream, pc);

        if (MimeTypeMapper.XamlMime.AreTypeAndSubTypeEqual(contentType))
        {
#if WPF_XPLAT
            if (TryInstantiateXClassFromXamlStream(stream, packUri) is object instance)
            {
                stream.Close();
                return instance;
            }
#endif
            return XamlReader.Load(stream, pc);
        }

        throw new Exception(SR.Format(SR.ContentTypeNotSupported, contentType.ToString()));
    }

#if WPF_XPLAT
    private static object TryInstantiateXClassFromXamlStream(Stream stream, Uri packUri)
    {
        if (!stream.CanSeek) return null;

        long origin = stream.Position;
        try
        {
            string xClass = null;
            using (var xmlReader = System.Xml.XmlReader.Create(stream, new System.Xml.XmlReaderSettings { CloseInput = false }))
            {
                while (xmlReader.Read())
                {
                    if (xmlReader.NodeType == System.Xml.XmlNodeType.Element)
                    {
                        xClass = xmlReader.GetAttribute("Class", "http://schemas.microsoft.com/winfx/2006/xaml");
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(xClass))
                return null;

            var partUri = System.IO.Packaging.PackUriHelper.GetPartUri(packUri);
            BaseUriHelper.GetAssemblyNameAndPart(partUri, out _, out var asmName, out var asmVer, out var asmKey);
            var asm = !string.IsNullOrEmpty(asmName)
                ? BaseUriHelper.GetLoadedAssembly(asmName, asmVer, asmKey)
                : ResourceAssembly;
            var rootType = asm?.GetType(xClass.Trim()) ?? Type.GetType(xClass.Trim());
            if (rootType == null)
                return null;

            return Activator.CreateInstance(rootType);
        }
        finally
        {
            stream.Position = origin;
        }
    }
#endif


    //
    // A helper method to create a tree from a baml stream.
    //
    // This helper will be called by BamlConverter and LoadComponent(Uri).
    //
    // If root element type in the bamlstream was compiled from a xaml file,
    // and the bamlstream created from the xaml file is exact same as the baml stream
    // passed in this method, we don't want to generate duplicate tree nodes.
    // Navigate(Uri) and LoadComponent(Uri) may hit this situation.
    //
    // The caller should prepare baml stream and appropriate ParserContext.
    //
    internal static object LoadBamlStreamWithSyncInfo(Stream stream, ParserContext pc)
    {
        object rootElement = null;

        // The callers should have already done the parameter validation.
        // So the code here uses assert instead of throwing exception.
        //
        Debug.Assert(stream != null, "stream should not be null.");
        Debug.Assert(pc != null, "pc should not be null.");

        s_NestedBamlLoadInfo ??= new Stack<NestedBamlLoadInfo>();

        // Keep the Uri and Stream which is being handled by LoadBaml in this thread.
        // If the ctor of the root element in this tree calls the InitializeComponent
        // method, the baml loaded in that context will go through and this one will
        // be skipped to completion automatically, since the same stream will be used,
        // essentially making the LoadBaml in this helper a No-OP.
        //
        NestedBamlLoadInfo loadBamlSyncInfo = new(pc.BaseUri, stream, pc.SkipJournaledProperties);

        s_NestedBamlLoadInfo.Push(loadBamlSyncInfo);
        try
        {
            // LoadBaml will close the stream.
            rootElement = XamlReader.LoadBaml(stream, pc, null, true);
        }
        finally
        {
            // Reset the per-thread Uri & Stream setting to indicate that tree generation
            // from the baml stream is done.
            s_NestedBamlLoadInfo.Pop();

            if (s_NestedBamlLoadInfo.Count == 0) s_NestedBamlLoadInfo = null;
        }

        return rootElement;
    }

    public static StreamResourceInfo GetResourceStream(Uri uriResource)
    {
        ArgumentNullException.ThrowIfNull(uriResource);

        if (uriResource.OriginalString == null)
            throw new ArgumentException(SR.Format(SR.ArgumentPropertyMustNotBeNull, "uriResource", "OriginalString"));

        if (uriResource.IsAbsoluteUri && !BaseUriHelper.IsPackApplicationUri(uriResource))
            throw new ArgumentException(SR.NonPackAppAbsoluteUriNotAllowed);

        return GetResourceOrContentPart(uriResource) is not ResourcePart part
            ? null
            : new StreamResourceInfo(part.GetSeekableStream(), part.ContentType);
    }

    public static StreamResourceInfo GetContentStream(Uri uriContent)
    {
        ArgumentNullException.ThrowIfNull(uriContent);

        if (uriContent.OriginalString == null)
            throw new ArgumentException(SR.Format(SR.ArgumentPropertyMustNotBeNull, "uriContent", "OriginalString"));

        if (uriContent.IsAbsoluteUri && !BaseUriHelper.IsPackApplicationUri(uriContent))
            throw new ArgumentException(SR.NonPackAppAbsoluteUriNotAllowed);

        return GetResourceOrContentPart(uriContent) is not ContentFilePart part
            ? null
            : new StreamResourceInfo(part.GetSeekableStream(), part.ContentType);
    }

    public static StreamResourceInfo GetRemoteStream(Uri uriRemote)
    {
        SiteOfOriginPart sooPart = null;

        ArgumentNullException.ThrowIfNull(uriRemote);

        if (uriRemote.OriginalString == null)
            throw new ArgumentException(SR.Format(SR.ArgumentPropertyMustNotBeNull, "uriRemote", "OriginalString"));

        if (uriRemote.IsAbsoluteUri)
            if (!BaseUriHelper.SiteOfOriginBaseUri.IsBaseOf(uriRemote))
                throw new ArgumentException(SR.NonPackSooAbsoluteUriNotAllowed);

        var resolvedUri = BindUriHelper.GetResolvedUri(BaseUriHelper.SiteOfOriginBaseUri, uriRemote);

        var packageUri = PackUriHelper.GetPackageUri(resolvedUri);
        var partUri = PackUriHelper.GetPartUri(resolvedUri);

        //
        // SiteOfOriginContainer must have been added into the package cache, the code should just
        // take use of that SiteOfOriginContainer instance, instead of creating a new instance here.
        //
        var sooContainer = (SiteOfOriginContainer)GetResourcePackage(packageUri);

        // the SiteOfOriginContainer is shared across threads;  synchronize access to it
        // using the same lock object as other uses (PackWebResponse+CachedResponse.GetResponseStream)
        lock (sooContainer)
        {
            sooPart = sooContainer.GetPart(partUri) as SiteOfOriginPart;
        }

        //
        // Verify if the sooPart is for a valid remote file.
        //
        Stream stream = null;

        if (sooPart != null)
            try
            {
                stream = sooPart.GetSeekableStream();

                if (stream == null)
                    //
                    // Cannot get stream from this PackagePart for some unknown reason,
                    // since the code didn't throw WebException.
                    //
                    sooPart = null;
            }
            catch (WebException)
            {
                // A WebException is thrown when the code tried to get stream from the PackagePart.
                // The Uri passed to this method must be a wrong uri.
                // Return null for this case.
                sooPart = null;
                // For all other exceptions such as security exception, etc, let it go to upper frame,
                // and fail eventually if no exception handler wants to catch it.
            }

        // When stream is not null, sooPart cannot be null either
        Debug.Assert(stream == null || sooPart != null, "When stream is not null, sooPart cannot be null either");

        return stream == null ? null : new StreamResourceInfo(stream, sooPart.ContentType);
    }

    public static string GetCookie(Uri uri)
    {
        return CookieHandler.GetCookie(uri, true /*throwIfNoCookie*/);
    }

    public static void SetCookie(Uri uri, string value)
    {
        CookieHandler.SetCookie(uri, value);
    }


    public static Application Current { get; private set; }

    // DO-NOT USE THIS PROPERY IF YOU MEAN TO MODIFY THE UNDERLYING COLLECTION.  USE
    // WindowsInternal PROPERTY FOR MODIFYING THE UNDERLYING DATASTRUCTURE.
    public WindowCollection Windows
    {
        get
        {
            VerifyAccess();
            return WindowsInternal.Clone();
        }
    }

    public Window MainWindow
    {
        get
        {
            VerifyAccess();
            return _mainWindow;
        }

        set
        {
            VerifyAccess();

            if (value != _mainWindow) _mainWindow = value;
        }
    }

    public ShutdownMode ShutdownMode
    {
        get
        {
            VerifyAccess();
            return _shutdownMode;
        }

        set
        {
            VerifyAccess();
            if (!IsValidShutdownMode(value))
                throw new InvalidEnumArgumentException("value", (int)value, typeof(ShutdownMode));
            if (IsShuttingDown || _appIsShutdown) throw new InvalidOperationException(SR.ShutdownModeWhenAppShutdown);

            _shutdownMode = value;
        }
    }

    [Ambient]
    public ResourceDictionary Resources
    {
        //Don't use  VerifyAccess() here since Resources can be set from any thread.
        //We synchronize access using _globalLock

        get
        {
            ResourceDictionary resources;
            var needToAddOwner = false;

            lock (_globalLock)
            {
                if (_resources == null)
                {
                    // Shouldn't return null for property of type collection.
                    // It enables the Mort scenario: application.Resources.Add();
                    _resources = new ResourceDictionary();
                    needToAddOwner = true;
                }

                resources = _resources;
            }

            if (needToAddOwner) resources.AddOwner(this);

            return resources;
        }
        set
        {
            var invalidateResources = false;
            ResourceDictionary oldValue;

            lock (_globalLock)
            {
                oldValue = _resources;
                _resources = value;
            }

            // This app is no longer an owner for the old RD
            oldValue?.RemoveOwner(this);

            if (_reloadFluentDictionary && !_resourcesInitialized)
            {
                if (value != null && ThemeMode != ThemeMode.None)
                    value.MergedDictionaries.Insert(0, ThemeManager.GetThemeDictionary(ThemeMode));
                _reloadFluentDictionary = false;
                invalidateResources = true;
            }

            if (value != null)
                if (!value.ContainsOwner(this))
                    // This app is an owner for the new RD
                    value.AddOwner(this);

            if (oldValue != value) invalidateResources = true;

            if (invalidateResources) InvalidateResourceReferences(new ResourcesChangeInfo(oldValue, value));
        }
    }

    ResourceDictionary IHaveResources.Resources
    {
        get => Resources;
        set => Resources = value;
    }

    [Experimental("WPF0001")]
    [TypeConverter(typeof(ThemeModeConverter))]
    public ThemeMode ThemeMode
    {
        get => _themeMode;
        set
        {
            VerifyAccess();
            if (!ThemeManager.IsValidThemeMode(value))
                throw new ArgumentException(
                    string.Format("ThemeMode value {0} is invalid. Use None, System, Light or Dark", value));

            var oldValue = _themeMode;
            _themeMode = value;

            if (!_resourcesInitialized)
            {
                ThemeManager.OnApplicationThemeChanged(oldValue, value);

                // If the resources are not initializd, fluent dictionary
                // included in this operation will be reset.
                // Hence, we need to reload the fluent dictionary.
                _reloadFluentDictionary = true;

                // OnApplicationThemeChanged will trigger InvalidateResourceReferences
                // which will mark _resourcesInitialized = true, however since 
                // the value earlier was false, it means that Resources may not have been
                // parsed from BAML yet. Hence, we need to reset the value to false.
                _resourcesInitialized = false;

                return;
            }

            ThemeManager.OnApplicationThemeChanged(oldValue, value);
        }
    }

    bool IQueryAmbient.IsAmbientPropertyAvailable(string propertyName)
    {
        // We want to make sure that StaticResource resolution checks the .Resources
        // Ie.  The Ambient search should look at Resources if it is set.
        // Even if it wasn't set from XAML (eg. the Ctor (or derived Ctor) added stuff)
        return propertyName == "Resources" && _resources != null;
    }

    // Says if App.Resources has any implicit styles
    internal bool HasImplicitStylesInResources { get; set; }

    public Uri StartupUri
    {
        get =>
            // Don't call VerifyAccess.  System.Printing can call this from another thread.
            _startupUri;
        set
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(value);

            _startupUri = value;
        }
    }


    public IDictionary Properties
    {
        get
        {
            // change from before; Before we used to return null
            // but that might throw a nullpointer exception if
            // indexers are being used on the Hashtable object
            lock (_globalLock)
            {
                // so we will have 5 entries before we resize
                _htProps ??= new HybridDictionary(5);
                return _htProps;
            }
        }
    }


    public static Assembly ResourceAssembly
    {
        get
        {
            if (_resourceAssembly == null)
                lock (_globalLock)
                {
                    _resourceAssembly = Assembly.GetEntryAssembly();
                }

            return _resourceAssembly;
        }
        set
        {
            lock (_globalLock)
            {
                if (_resourceAssembly != value)
                {
                    if (_resourceAssembly == null && Assembly.GetEntryAssembly() == null)
                    {
                        _resourceAssembly = value;
                        BaseUriHelper.ResourceAssembly = value;
                    }
                    else
                    {
                        throw new InvalidOperationException(SR.Format(SR.PropertyIsImmutable, "ResourceAssembly",
                            "Application"));
                    }
                }
            }
        }
    }


    public event StartupEventHandler Startup
    {
        add
        {
            VerifyAccess();
            Events.AddHandler(EVENT_STARTUP, value);
        }
        remove
        {
            VerifyAccess();
            Events.RemoveHandler(EVENT_STARTUP, value);
        }
    }

    public event ExitEventHandler Exit
    {
        add
        {
            VerifyAccess();
            Events.AddHandler(EVENT_EXIT, value);
        }
        remove
        {
            VerifyAccess();
            Events.RemoveHandler(EVENT_EXIT, value);
        }
    }

    public event EventHandler Activated;

    public event EventHandler Deactivated;

    public event SessionEndingCancelEventHandler SessionEnding
    {
        add
        {
            VerifyAccess();
            Events.AddHandler(EVENT_SESSIONENDING, value);
        }
        remove
        {
            VerifyAccess();
            Events.RemoveHandler(EVENT_SESSIONENDING, value);
        }
    }

    public event DispatcherUnhandledExceptionEventHandler DispatcherUnhandledException
    {
        //Dispatcher.Invoke will call the callback on the dispatcher thread so a VerifyAccess()
        //check is redundant (and wrong) outside the invoke call

        add
        {
            Dispatcher.Invoke(
                DispatcherPriority.Send,
                (DispatcherOperationCallback)delegate
                {
                    Dispatcher.UnhandledException += value;
                    return null;
                },
                null);
        }
        remove
        {
            Dispatcher.Invoke(
                DispatcherPriority.Send,
                (DispatcherOperationCallback)delegate
                {
                    Dispatcher.UnhandledException -= value;
                    return null;
                },
                null);
        }
    }

    public event NavigatingCancelEventHandler Navigating;

    public event NavigatedEventHandler Navigated;

    public event NavigationProgressEventHandler NavigationProgress;

    public event NavigationFailedEventHandler NavigationFailed;

    public event LoadCompletedEventHandler LoadCompleted;

    public event NavigationStoppedEventHandler NavigationStopped;

    public event FragmentNavigationEventHandler FragmentNavigation;


    protected virtual void OnStartup(StartupEventArgs e)
    {
        VerifyAccess();

        var handler = (StartupEventHandler)Events[EVENT_STARTUP];
        if (handler != null) handler(this, e);
    }

    protected virtual void OnExit(ExitEventArgs e)
    {
        VerifyAccess();

        var handler = (ExitEventHandler)Events[EVENT_EXIT];
        if (handler != null) handler(this, e);
    }

    protected virtual void OnActivated(EventArgs e)
    {
        VerifyAccess();
        if (Activated != null) Activated(this, e);
    }

    protected virtual void OnDeactivated(EventArgs e)
    {
        VerifyAccess();
        if (Deactivated != null) Deactivated(this, e);
    }

    protected virtual void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        VerifyAccess();

        var handler = (SessionEndingCancelEventHandler)Events[EVENT_SESSIONENDING];
        if (handler != null) handler(this, e);
    }

    protected virtual void OnNavigating(NavigatingCancelEventArgs e)
    {
        VerifyAccess();
        if (Navigating != null) Navigating(this, e);
    }

    protected virtual void OnNavigated(NavigationEventArgs e)
    {
        VerifyAccess();
        if (Navigated != null) Navigated(this, e);
    }

    protected virtual void OnNavigationProgress(NavigationProgressEventArgs e)
    {
        VerifyAccess();
        if (NavigationProgress != null) NavigationProgress(this, e);
    }

    protected virtual void OnNavigationFailed(NavigationFailedEventArgs e)
    {
        VerifyAccess();
        if (NavigationFailed != null) NavigationFailed(this, e);
    }

    protected virtual void OnLoadCompleted(NavigationEventArgs e)
    {
        VerifyAccess();
        if (LoadCompleted != null) LoadCompleted(this, e);
    }

    protected virtual void OnNavigationStopped(NavigationEventArgs e)
    {
        VerifyAccess();
        if (NavigationStopped != null) NavigationStopped(this, e);
    }


    protected virtual void OnFragmentNavigation(FragmentNavigationEventArgs e)
    {
        VerifyAccess();
        if (FragmentNavigation != null) FragmentNavigation(this, e);
    }


    // It would be nice to make this FamANDAssem (protected and internal) if c# supported it
    internal virtual void PerformNavigationStateChangeTasks(
        bool isNavigationInitiator, bool playNavigatingSound, NavigationStateChange state)
    {
        if (isNavigationInitiator)
            switch (state)
            {
                case NavigationStateChange.Navigating:
                    if (playNavigatingSound) PlaySound(SOUND_NAVIGATING);
                    break;
                case NavigationStateChange.Completed:
                    PlaySound(SOUND_COMPLETE_NAVIGATION);
                    break;
                case NavigationStateChange.Stopped:
                    break;
            }
    }


    internal void DoStartup()
    {
        Debug.Assert(CheckAccess(), "This should only be called on the Application thread");

        if (StartupUri != null)
        {
            if (!StartupUri.IsAbsoluteUri)
                // Resolve it against the ApplicationMarkupBaseUri.
                StartupUri = new Uri(ApplicationMarkupBaseUri, StartupUri);

            // ArrowHead Optimization for StartupUri:
            // When loading app resources (pack://application, we do not need to go through the navigation logic.
            // We can load the stream through ResourceContainer directly. This way we avoid loading the navigation
            // and webrequest code. It is also sync, instead of async if going through navigation code pass.
            // This optimization saves about 3-4% cold startup time for a simple application.
            // However, we need to maintain back compact in the following areas until we can do breaking change.
            // 1. Continue to support other uri and content types (the else statement).
            // 2. Continue to fire Navigating events.
            if (BaseUriHelper.IsPackApplicationUri(StartupUri))
            {
                // BACK COMPAT:
                // We need to fire Navigating event to be back compact with V1.
                // We should drop this when we can do breaking change.
                Uri relativeUri = BindUriHelper.GetUriRelativeToPackAppBase(StartupUri);
                NavigatingCancelEventArgs e = new(relativeUri, null, null, null, NavigationMode.New, null, null, true);
                FireNavigating(e, true);

                // Navigating can be cancelled.
                if (!e.Cancel)
                {
                    var root = LoadComponent(StartupUri, false);

                    // If the root element is not a window, we need to create a window.
                    ConfigAppWindowAndRootElement(root, StartupUri);
                }
            }
            else
            {
                // BACK COMPAT:
                // The following logic is for pack://siteoforign uri syntax and all other uri and content types
                // that the WPF navigation framework supports, including Html.
                //
                // We want to maintain the V1 behavior to continue support loading those content. I suggest reconsidering
                // this support when we can do breaking change. We need to understand what scenarios require
                // the Application StartupUri to load content other than xaml/baml in the app resource or content file.
                // If there are no interesting ones, we should remove this support.
                NavService = new NavigationService(null)
                {
                    AllowWindowNavigation = true
                };
                NavService.PreBPReady += OnPreBPReady;
                NavService.Navigate(StartupUri);
            }
        }
    }

    internal virtual void DoShutdown()
    {
        Debug.Assert(CheckAccess(), "DoShutdown can only be called on the Dispatcer thread");
        // We need to know if we have been shut down already.
        // We cannot check the IsShuttingDown variable because it is set true
        // in the function that calls us.

        // We use a while loop like this because closing a window will modify the windows list.
        while (WindowsInternal.Count > 0)
            if (!WindowsInternal[0].IsDisposed)
                WindowsInternal[0].InternalClose(true, true);
            else
                WindowsInternal.RemoveAt(0);

        WindowsInternal = null;

        ExitEventArgs e = new(_exitCode);

        // Event handler exception continuality: if exception occurs in ShuttingDown event handler,
        // our cleanup action is to finish Shuttingdown.  Since Shuttingdown cannot be cancelled.
        // We don't want user to use throw exception and catch it to cancel Shuttingdown.
        try
        {
            // fire Applicaiton Exit event
            OnExit(e);
        }
        finally
        {
            SetExitCode(e._exitCode);

            // By default statics are shared across appdomains, so need to clear
            lock (_globalLock)
            {
                Current = null;
            }

            _mainWindow = null;
            _htProps = null;
            NonAppWindowsInternal = null;

            // this will always be null in the browser hosted case since we we don't
            // support Activate, Deactivate, and SessionEnding events in the
            // browser scenario and thus we never create this hwndsource.
            _parkingHwnd?.Dispose();

            _events?.Dispose();

            PreloadedPackages.Clear();

            _appIsShutdown = true; // mark app as shutdown
#if WPF_XPLAT
            IsApplicationObjectShuttingDown = false;
#endif
        }
    }

    internal int RunInternal(Window window)
    {
        VerifyAccess();

#if DEBUG_CLR_MEM
        if (CLRProfilerControl.ProcessIsUnderCLRProfiler &&
           (CLRProfilerControl.CLRLoggingLevel >= CLRProfilerControl.CLRLogState.Performance))
        {
            CLRProfilerControl.CLRLogWriteLine("Application_Run");
        }
#endif // DEBUG_CLR_MEM

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGeneral | EventTrace.Keyword.KeywordPerf,
            EventTrace.Event.WClientAppRun);

        //
        // (Can't create app and do run/shutdown followed
        // by run/shutdown)
        //
        // Devs could write the following code
        //
        // Application app = new Application();
        // app.Run();
        // app.Run();
        //
        // In this case, we should throw an exception when Run is called for the second time.
        // When app is shutdown, _appIsShutdown is set to true.  If it is true here, then we
        // throw an exception
        if (_appIsShutdown)
            throw new InvalidOperationException(SR.Format(SR.CannotCallRunMultipleTimes, GetType().FullName));

        if (window != null)
        {
            if (!window.CheckAccess())
                throw new ArgumentException(SR.Format(SR.WindowPassedShouldBeOnApplicationThread,
                    window.GetType().FullName, GetType().FullName));

            if (!WindowsInternal.HasItem(window)) WindowsInternal.Add(window);

            MainWindow ??= window;

            if (window.Visibility != Visibility.Visible)
                Dispatcher.BeginInvoke(
                    DispatcherPriority.Send,
                    (DispatcherOperationCallback)delegate(object obj)
                    {
                        var win = obj as Window;
                        win.Show();
                        return null;
                    },
                    window);
        }

        EnsureHwndSource();

        //Even if the subclass app cancels the event we still want to create and run the dispatcher
        //so that when the app explicitly calls Shutdown, we have a dispatcher to service the posted
        //Shutdown DispatcherOperationCallback

        // Invoke the Dispatcher synchronously if we are not in the browser
        RunDispatcher(null);

        return _exitCode;
    }

    internal void InvalidateResourceReferences(ResourcesChangeInfo info)
    {
        _resourcesInitialized = true;

        // Sync needs to be performed only under the following conditions:
        //  - the resource change event raised is due to a collection change
        //      i.e. it is not a IsIndividualResourceAddOperation
        //  - the event is not raised due to the change in Application.ThemeMode
        //      i.e. SkipAppThemeModeSyncing is set to true
        if (!info.IsIndividualResourceChange
            && !ThemeManager.SkipAppThemeModeSyncing)
            ThemeManager.SyncApplicationThemeMode();

        // Invalidate ResourceReference properties on all the windows.
        // we Clone() the collection b/c if we don't then some other thread can be
        // modifying the collection while we iterate over it
        InvalidateResourceReferenceOnWindowCollection(WindowsInternal.Clone(), info);
        InvalidateResourceReferenceOnWindowCollection(NonAppWindowsInternal.Clone(), info);
    }

    internal static NavigationWindow GetAppWindow()
    {
        NavigationWindow appWin = new();

        // We don't want to show the window before the content is ready, but for compatibility reasons
        // we do want it to have an HWND available.  Not doing this can cause Application's MainWindow
        // to be null when LoadCompleted has happened.
        new WindowInteropHelper(appWin).EnsureHandle();

        return appWin;
    }


    internal void FireNavigating(NavigatingCancelEventArgs e, bool isInitialNavigation)
    {
        PerformNavigationStateChangeTasks(e.IsNavigationInitiator, !isInitialNavigation,
            NavigationStateChange.Navigating);

        OnNavigating(e);
    }

    internal void FireNavigated(NavigationEventArgs e)
    {
        OnNavigated(e);
    }

    internal void FireNavigationProgress(NavigationProgressEventArgs e)
    {
        OnNavigationProgress(e);
    }

    internal void FireNavigationFailed(NavigationFailedEventArgs e)
    {
        // Browser downloading state not reset; case 1.
        PerformNavigationStateChangeTasks(true, false, NavigationStateChange.Stopped);

        OnNavigationFailed(e);
    }

    internal void FireLoadCompleted(NavigationEventArgs e)
    {
        PerformNavigationStateChangeTasks(e.IsNavigationInitiator, false, NavigationStateChange.Completed);

        OnLoadCompleted(e);
    }

    internal void FireNavigationStopped(NavigationEventArgs e)
    {
        PerformNavigationStateChangeTasks(e.IsNavigationInitiator, false, NavigationStateChange.Stopped);

        OnNavigationStopped(e);
    }

    internal void FireFragmentNavigation(FragmentNavigationEventArgs e)
    {
        OnFragmentNavigation(e);
    }


    // The public Windows property returns a copy of the underlying
    // WindowCollection.  This property is used internally to enable
    // modyfying the underlying collection.
    internal WindowCollection WindowsInternal
    {
        get
        {
            lock (_globalLock)
            {
                _appWindowList ??= new WindowCollection();
                return _appWindowList;
            }
        }
        private set
        {
            lock (_globalLock)
            {
                _appWindowList = value;
            }
        }
    }

    internal WindowCollection NonAppWindowsInternal
    {
        get
        {
            lock (_globalLock)
            {
                _nonAppWindowList ??= new WindowCollection();
                return _nonAppWindowList;
            }
        }

        private set
        {
            lock (_globalLock)
            {
                _nonAppWindowList = value;
            }
        }
    }

    // is called by NavigationService to detect TopLevel container
    // We check there to call this only if NavigationService is on
    // the same thread as the Application
    internal NavigationService NavService
    {
        get
        {
            VerifyAccess();
            return _navService;
        }
        set
        {
            VerifyAccess();
            _navService = value;
        }
    }

    internal static bool IsShuttingDown
    {
        get
        {
            // If we are shutting down normally, Application.IsShuttingDown will be true. Be sure to check this first.
            if (IsApplicationObjectShuttingDown) return IsApplicationObjectShuttingDown;

            return false;
        }
        set
        {
            lock (_globalLock)
            {
                IsApplicationObjectShuttingDown = value;
            }
        }
    }

    // This returns the static variable _isShuttingDown.
    internal static bool IsApplicationObjectShuttingDown { get; private set; }

    internal IntPtr ParkingHwnd
    {
        get
        {
            if (_parkingHwnd != null) return _parkingHwnd.Handle;

            return IntPtr.Zero;
        }
    }

    //
    // Keep the BaseUri for the application definition xaml markup stream.
    //
    // If the appdef xaml file is not in the project root directory, the baseUri for this
    // xaml file is not same as PackAppBaseUri.
    //
    // If StartupUri is set to a relative Uri, it should be resolved against this
    // ApplicationMarkupBaseUri before the uri is passed to NavigationService methods.
    //
    internal Uri ApplicationMarkupBaseUri
    {
        get
        {
            if (_applicationMarkupBaseUri == null) _applicationMarkupBaseUri = BaseUriHelper.BaseUri;

            return _applicationMarkupBaseUri;
        }

        set => _applicationMarkupBaseUri = value;
    }


    // <summary>
    // Sets up several things on startup.  If you want to use avalon services without using the
    // Application class you will need to call this method explicitly.  Standard avalon applications
    // will not have to worry about this detail.
    // </summary>
    private static void ApplicationInit()
    {
        _globalLock = new object();

        // Add an instance of the ResourceContainer to PreloadedPackages so that PackWebRequestFactory can find it
        // and mark it as thread-safe so PackWebResponse won't protect returned streams with a synchronizing wrapper
        PreloadedPackages.AddPackage(PackUriHelper.GetPackageUri(BaseUriHelper.PackAppBaseUri), new ResourceContainer(),
            true);


        MimeObjectFactory.RegisterCore(MimeTypeMapper.BamlMime, AppModelKnownContentFactory.BamlConverterCore);

        StreamToObjectFactoryDelegateCore xamlFactoryDelegate = AppModelKnownContentFactory.XamlConverterCore;

        MimeObjectFactory.RegisterCore(MimeTypeMapper.XamlMime, xamlFactoryDelegate);
        MimeObjectFactory.RegisterCore(MimeTypeMapper.FixedDocumentMime, xamlFactoryDelegate);
        MimeObjectFactory.RegisterCore(MimeTypeMapper.FixedDocumentSequenceMime, xamlFactoryDelegate);
        MimeObjectFactory.RegisterCore(MimeTypeMapper.FixedPageMime, xamlFactoryDelegate);
        MimeObjectFactory.RegisterCore(MimeTypeMapper.ResourceDictionaryMime, xamlFactoryDelegate);

        StreamToObjectFactoryDelegateCore htmlxappFactoryDelegate = AppModelKnownContentFactory.HtmlXappConverterCore;
        MimeObjectFactory.RegisterCore(MimeTypeMapper.HtmMime, htmlxappFactoryDelegate);
        MimeObjectFactory.RegisterCore(MimeTypeMapper.HtmlMime, htmlxappFactoryDelegate);
        MimeObjectFactory.RegisterCore(MimeTypeMapper.XbapMime, htmlxappFactoryDelegate);
    }

    // This function returns the resource stream including resource and content file.
    // This is called by GetContentStream and GetResourceStream.
    // NOTE: when we can do breaking change, we should consider uniting GetContentStream
    // with GetResourceStream. Developer should not need to know and be able to get the
    // stream based on the uri (pack application).
    private static PackagePart GetResourceOrContentPart(Uri uri)
    {
        // Caller examines the input parameter.
        // It should be either a relative or pack application uri here.
        Debug.Assert(!uri.IsAbsoluteUri || BaseUriHelper.IsPackApplicationUri(uri));
        var packAppUri = BaseUriHelper.PackAppBaseUri;
        var resolvedUri = BindUriHelper.GetResolvedUri(packAppUri, uri);

        var packageUri = PackUriHelper.GetPackageUri(resolvedUri);
        var partUri = PackUriHelper.GetPartUri(resolvedUri);

        //
        // ResourceContainer must have been added into the package cache, the code should just
        // take use of that ResourceContainer instance, instead of creating a new instance here.
        //
        var resContainer = (ResourceContainer)GetResourcePackage(packageUri);

        // the ResourceContainer is shared across threads;  synchronize access to it
        // using the same lock object as other uses (PackWebResponse+CachedResponse.GetResponseStream)
        PackagePart part = null;
        lock (resContainer)
        {
            part = resContainer.GetPart(partUri);
        }

        return part;
    }

    private static Package GetResourcePackage(Uri packageUri)
    {
        var package = PreloadedPackages.GetPackage(packageUri);
        if (package == null)
        {
            var packUri = PackUriHelper.Create(packageUri);
            Invariant.Assert(packUri == BaseUriHelper.PackAppBaseUri || packUri == BaseUriHelper.SiteOfOriginBaseUri,
                $"Unknown packageUri passed: {packageUri}");

            Invariant.Assert(IsApplicationObjectShuttingDown);
            throw new InvalidOperationException(SR.ApplicationShuttingDown);
        }

        return package;
    }

    private void EnsureHwndSource()
    {
#if WPF_XPLAT
        VeloraEnsureHost();
#else
        if (_parkingHwnd == null)
        {
            // _appFilterHook needs to be member variable otherwise
            // it is GC'ed and we don't get messages from HwndWrapper
            // (HwndWrapper keeps a WeakReference to the hook)

            _appFilterHook = new HwndWrapperHook(AppFilterMessage);
            HwndWrapperHook[] wrapperHooks = {_appFilterHook};

            _parkingHwnd = new HwndWrapper(
                            0,
                            0,
                            0,
                            0,
                            0,
                            0,
                            0,
                            "",
                            IntPtr.Zero,
                            wrapperHooks);
        }
#endif
    }

    private IntPtr AppFilterMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        var retInt = IntPtr.Zero;
        handled = (WindowMessage)msg switch
        {
            WindowMessage.WM_ACTIVATEAPP => WmActivateApp(NativeMethods.IntPtrToInt32(wParam)),
            WindowMessage.WM_QUERYENDSESSION => WmQueryEndSession(lParam, ref retInt),
            _ => false
        };
        return retInt;
    }

    private bool WmActivateApp(int wParam)
    {
        var temp = wParam;
        var isActivated = temp == 0 ? false : true;

        // Event handler exception continuality: if exception occurs in Activate/Deactivate event handlers, our state would not
        // be corrupted because no internal state are affected by Activate/Deactivate. Please check Event handler exception continuality
        // if a state depending on those events is added.
        if (isActivated)
            OnActivated(EventArgs.Empty);
        else
            OnDeactivated(EventArgs.Empty);
        return false;
    }

    private bool WmQueryEndSession(IntPtr lParam, ref IntPtr refInt)
    {
        var reason = NativeMethods.IntPtrToInt32(lParam);
        var retVal = false;

        // Event handler exception continuality: if exception occurs in SessionEnding event handlers, our state would not
        // be corrupted because no internal state are affected by SessionEnding. Please check Event handler exception continuality
        // if a state depending on this event is added.
        SessionEndingCancelEventArgs secEventArgs = new((reason & NativeMethods.ENDSESSION_LOGOFF) != 0
            ? ReasonSessionEnding.Logoff
            : ReasonSessionEnding.Shutdown);
        OnSessionEnding(secEventArgs);

        // shut down the app if not cancelled
        if (!secEventArgs.Cancel)
        {
            Shutdown();
            // return true to the wnd proc to signal that we can terminate properly
            refInt = new IntPtr(1);
            retVal = false;
        }
        else
        {
            refInt = IntPtr.Zero;

            // we have handled the event DefWndProc will not be called for this msg
            retVal = true;
        }

        return retVal;
    }

    private void InvalidateResourceReferenceOnWindowCollection(WindowCollection wc, ResourcesChangeInfo info)
    {
        var hasImplicitStyles = info.IsResourceAddOperation && HasImplicitStylesInResources;

        for (var i = 0; i < wc.Count; i++)
            // calling thread is the same as the wc[i] thread so synchronously invalidate
            // resouces, else, post a dispatcher workitem to invalidate resources.
            if (wc[i].CheckAccess())
            {
                // Set the ShouldLookupImplicitStyles flag on the App's windows
                // to true if App.Resources has implicit styles.
                if (hasImplicitStyles)
                    wc[i].ShouldLookupImplicitStyles = true;

                TreeWalkHelper.InvalidateOnResourcesChange(wc[i], null, info);
            }
            else
            {
                wc[i].Dispatcher.BeginInvoke(
                    DispatcherPriority.Send,
                    (DispatcherOperationCallback)delegate(object obj)
                    {
                        var args = obj as object[];

                        // Set the ShouldLookupImplicitStyles flag on the App's windows
                        // to true if App.Resources has implicit styles.
                        if (hasImplicitStyles)
                            ((FrameworkElement)args[0]).ShouldLookupImplicitStyles = true;

                        TreeWalkHelper.InvalidateOnResourcesChange((FrameworkElement)args[0], null,
                            (ResourcesChangeInfo)args[1]);
                        return null;
                    },
                    new object[] { wc[i], info }
                );
            }
    }

    private void SetExitCode(int exitCode)
    {
        if (_exitCode != exitCode)
        {
            _exitCode = exitCode;
            Environment.ExitCode = exitCode;
        }
    }

    private object ShutdownCallback(object arg)
    {
        ShutdownImpl();
        return null;
    }

    private void ShutdownImpl()
    {
        // Event handler exception continuality: if exception occurs in Exit event handler,
        // our cleanup action is to finish Shutdown since Exit cannot be cancelled. We don't
        // want user to use throw exception and catch it to cancel Shutdown.
        try
        {
            DoShutdown();
        }
        finally
        {
            // Quit the dispatcher if we ran our own.
            if (_ownDispatcherStarted) Dispatcher.CriticalInvokeShutdown();
        }
    }

    private static bool IsValidShutdownMode(ShutdownMode value)
    {
        return value is ShutdownMode.OnExplicitShutdown
            or ShutdownMode.OnLastWindowClose
            or ShutdownMode.OnMainWindowClose;
    }

    private void OnPreBPReady(object sender, BPReadyEventArgs e)
    {
        NavService.PreBPReady -= OnPreBPReady;
        NavService.AllowWindowNavigation = false;

        ConfigAppWindowAndRootElement(e.Content, e.Uri);

        NavService = null;
        e.Cancel = true;
    }

    private void ConfigAppWindowAndRootElement(object root, Uri uri)
    {
        if (root is not Window wnd)
        {
            //Creates and returns a NavigationWindow
            var appWin = GetAppWindow();

            //Since we cancel PreBPReady event here, the other navigation events won't fire twice.
            appWin.Navigate(root, new NavigateInfo(uri));

            // To avoid flash and re-layout, call Window.Show() asynchronously, at Normal priority, which
            // will happen right after navigation to the content completes.
            Dispatcher.BeginInvoke(DispatcherPriority.Normal,
                new SendOrPostCallback(window =>
                {
                    if (!((Window)window).IsDisposed) ((Window)window).Show();
                }), appWin);
        }
        else
        {
            // if Visibility has not been set, we set it to true
            // Also check whether the window is already closed when we get here - applications could close the window
            // in its constructor.
            if (!wnd.IsVisibilitySet && !wnd.IsDisposed) wnd.Visibility = Visibility.Visible;
        }
    }


    private void PlaySound(string soundName)
    {
        var soundFile = GetSystemSound(soundName);

        if (!string.IsNullOrEmpty(soundFile)) UnsafeNativeMethods.PlaySound(soundFile, IntPtr.Zero, PLAYSOUND_FLAGS);
    }

    private string GetSystemSound(string soundName)
    {
#if WPF_XPLAT
        return null;
#else
        string soundFile = null;
        string regPath = $@"AppEvents\Schemes\Apps\Explorer\{soundName}\.current\";
        try
        {
            using (RegistryKey soundKey = Registry.CurrentUser.OpenSubKey(regPath))
            {
                if (soundKey != null)
                {
                    soundFile = (string)(soundKey.GetValue(""));
                }
            }
        }
        // When the value of the register key is empty, the IndexOutofRangeException is thrown.
        // (Application.PlaySourd crash when the registry is broken)
        catch (System.IndexOutOfRangeException)
        {
        }

        return soundFile;
#endif
    }

    private EventHandlerList Events
    {
        get
        {
            _events ??= new EventHandlerList();
            return _events;
        }
    }


    //
    // Check if the current Uri is for the root element in a baml stream which is processed by an
    // outer LoadBaml.  such as it is through Navigate(uri) or LoadComoponent(uri).
    //
    private static bool IsComponentBeingLoadedFromOuterLoadBaml(Uri curComponentUri)
    {
        var isRootElement = false;

        Invariant.Assert(curComponentUri != null, "curComponentUri should not be null");

        if (s_NestedBamlLoadInfo != null && s_NestedBamlLoadInfo.Count > 0)
            //
            // Get the top LoadBamlSynInfo from the stack.
            //
            if (s_NestedBamlLoadInfo.Peek() is NestedBamlLoadInfo loadBamlSyncInfo &&
                loadBamlSyncInfo.BamlUri != null &&
                loadBamlSyncInfo.BamlStream != null &&
                BindUriHelper.DoSchemeAndHostMatch(loadBamlSyncInfo.BamlUri, curComponentUri))
            {
                var fileInBamlConvert = loadBamlSyncInfo.BamlUri.LocalPath;
                var fileCurrent = curComponentUri.LocalPath;

                Invariant.Assert(fileInBamlConvert != null, "fileInBamlConvert should not be null");
                Invariant.Assert(fileCurrent != null, "fileCurrent should not be null");

                if (string.Equals(fileInBamlConvert, fileCurrent, StringComparison.OrdinalIgnoreCase))
                {
                    //
                    // This is the root element of the xaml page which is being loaded to creat a tree
                    // through LoadBaml call by BamlConverter.
                    //
                    isRootElement = true;
                }
                else
                {
                    // We consider Pack://application,,,/page1.xaml refers to the same component as
                    // Pack://application,,,/myapp;Component/page1.xaml.
                    var bamlConvertUriSegments = fileInBamlConvert.Split('/', '\\');
                    var curUriSegments = fileCurrent.Split('/', '\\');

                    var l = bamlConvertUriSegments.Length;
                    var m = curUriSegments.Length;

                    // The length of the segments should be at least 1, because the first one is empty.
                    Invariant.Assert(l >= 2 && m >= 2);

                    var diff = l - m;
                    // The segment length can only be different in one for myapp;Component
                    if (Math.Abs(diff) == 1)
                        // Check whether the file name is the same.
                        if (string.Equals(bamlConvertUriSegments[l - 1], curUriSegments[m - 1],
                                StringComparison.OrdinalIgnoreCase))
                        {
                            var component = diff == 1 ? bamlConvertUriSegments[1] : curUriSegments[1];

                            isRootElement = BaseUriHelper.IsComponentEntryAssembly(component);
                        }
                }
            }

        return isRootElement;
    }


    private object RunDispatcher(object ignore)
    {
        if (_ownDispatcherStarted) throw new InvalidOperationException(SR.ApplicationAlreadyRunning);
        _ownDispatcherStarted = true;
        Dispatcher.Run();
        return null;
    }


    private static object _globalLock;
    private static bool _appCreatedInThisAppDomain;
    private static Assembly _resourceAssembly;

    // Keep LoadBamlSyncInfo stack so that the Outer LoadBaml and Inner LoadBaml( ) for the same
    // Uri share the related information.
    [ThreadStatic] private static Stack<NestedBamlLoadInfo> s_NestedBamlLoadInfo;

    private Uri _startupUri;
    private Uri _applicationMarkupBaseUri;
    private HybridDictionary _htProps;
    private WindowCollection _appWindowList;
    private WindowCollection _nonAppWindowList;
    private Window _mainWindow;
    private ResourceDictionary _resources;

    private bool _ownDispatcherStarted;
    private NavigationService _navService;

    private ThemeMode _themeMode = ThemeMode.None;
    private bool _resourcesInitialized;
    private bool _reloadFluentDictionary;

    private bool _appIsShutdown;
    private int _exitCode;

    private ShutdownMode _shutdownMode = ShutdownMode.OnLastWindowClose;

    private readonly HwndWrapper _parkingHwnd = null;

#if !WPF_XPLAT
    private HwndWrapperHook             _appFilterHook;
#endif

    private EventHandlerList _events;

    private static readonly object EVENT_STARTUP = new();
    private static readonly object EVENT_EXIT = new();
    private static readonly object EVENT_SESSIONENDING = new();

    private const SafeNativeMethods.PlaySoundFlags PLAYSOUND_FLAGS = SafeNativeMethods.PlaySoundFlags.SND_FILENAME |
                                                                     SafeNativeMethods.PlaySoundFlags.SND_NODEFAULT |
                                                                     SafeNativeMethods.PlaySoundFlags.SND_ASYNC |
                                                                     SafeNativeMethods.PlaySoundFlags.SND_NOSTOP;

    private const string SYSTEM_SOUNDS_REGISTRY_BASE = @"HKEY_CURRENT_USER\AppEvents\Schemes\Apps\Explorer\";
    private const string SOUND_NAVIGATING = "Navigating";
    private const string SOUND_COMPLETE_NAVIGATION = "ActivatingDocument";


    internal enum NavigationStateChange : byte
    {
        Navigating,
        Completed,
        Stopped
    }
}

//
// In Navigation(uri) and LoadComponent(uri), below scenarios might occur:
//
//   After a baml stream  is passed into LoadBaml( ) call, when instance
//   of the root element is created, it would call the generated InitializeComponent( )
//   which then calls LoadBaml( ) with the baml stream created from the same uri again.
//
// The LoadBaml( ) triggered by Navigation or LoadComponent(uri) is named as Outer LoadBaml.
// The LoadBaml( ) called by IC in ctor of root Element is named as Inner LoadBaml.
//
// To prevent the baml stream created from the same Uri from being loaded twice, we need
// a way to detect whether the Outer LoadBaml and Inner LoadBaml share the same share the
// same stream and the same parser context.
//
internal class NestedBamlLoadInfo
{
    // Keep the stream which is being handled by Outer LoadBaml for above Uri in this thread.

    // Whether or not SkipJournalProperty when a baml stream is handled in Outer LoadBaml.


    // Keep Uri which is being handled by Outer LoadBaml in this thread.

    //
    // ctor of NestedBamlLoadInfo
    //
    internal NestedBamlLoadInfo(Uri uri, Stream stream, bool bSkipJournalProperty)
    {
        BamlUri = uri;
        BamlStream = stream;
        SkipJournaledProperties = bSkipJournalProperty;
    }


    //
    // OuterBamlUri property
    //
    internal Uri BamlUri
    {
        get;
        set;
        // Code could reset the OuterBamlUri for performance optimization.
    }

    //
    // OuterBamlStream property
    //
    internal Stream BamlStream { get; }

    //
    // OuterSkipJournaledProperties
    //
    internal bool SkipJournaledProperties { get; }
}

public enum ShutdownMode : byte
{
    OnLastWindowClose = 0,

    OnMainWindowClose = 1,

    OnExplicitShutdown

    // NOTE: if you add or remove any values in this enum, be sure to update Application.IsValidShutdownMode()
}

public enum ReasonSessionEnding : byte
{
    Logoff = 0,
    Shutdown
}