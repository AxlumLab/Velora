// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:  
//      WebBrowser is a wrapper for the webbrowser activex control     

using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Navigation;
using MS.Internal;
using MS.Internal.AppModel;
using MS.Internal.Controls;
using MS.Internal.Telemetry.PresentationFramework;
using MS.Win32;
//PopupRoot
//RootBrowserWindow
//Stream
// thread
using HRESULT = MS.Internal.Interop.HRESULT;
using PackUriHelper = MS.Internal.IO.Packaging.PackUriHelper;
using MS.Internal.Utility;

/* Overview of Keyboard Input Routing for the WebOC

The WebOC receives regular alphanumeric keyboard input via its WndProc. Whoever is running the message loop
calls DispatchMessage() after any preprocessing and special routing, and the message gets to the WndProc of
the window with focus.

"Accelerator" keys need to be passed to the WebOC via IOleInPlaceActiveObject::TranslateAccelerator().
For example, these include the navigation keys and clipboard keys. Depending on how the WebOC is hosted,
input messages flow differently:
 1) In standalone application or
    in an XBAP when IE is not in protected mode => WebOC hosted in the PresentationHost process:
     HwndSource.OnPreprocessMessage() -> InputManager ->(routed event) HwndHost.OnKeyDown() ->
     WebBrowser.IKeyboardInputSink.TranslateAccelerator().
 2) In the browser process (IE 7+, when in protected mode): The WebOC is run on a dedicated thread. There is a
    message loop running for it. Before calling TranslateMessage & DispatchMessage, it calls WebOC's
    IOleInPlaceActiveObject::TranslateAccelerator().

Other accelerator handling APIs:
 - IDocHostUIHandler::TranslateAccelerator(): This appears to be called by the WebOC for everything passed to it
     via IOleInPlaceActiveObject::TranslateAccelerator(), so it's not interesting to us.
 - IOleControlSite::TranslateAccelerator(): The WebOC is passing MSGs it gets via IOleInPlaceActiveObject::
   TranslateAccelerator() and its WndProc but doesn't handle. Our WebBrowserSite takes advantage of this to
   handle tabbing out of the WebOC.
*/

namespace System.Windows.Controls;

public sealed class WebBrowser : ActiveXHost
{
    internal const string AboutBlankUriString = "about:blank";


    // Reference to the native ActiveX control's IWebBrowser2
    // Do not reference this directly. Use the AxIWebBrowser2 property instead since that
    // will cause the object to be instantiated if it is not already created.
    private UnsafeNativeMethods.IWebBrowser2 _axIWebBrowser2;


    internal bool _canGoBack;
    internal bool _canGoForward;

    // To hook up events from the native WebBrowser
    private ConnectionPointCookie _cookie;

    private object _objectForScripting;


    static WebBrowser()
    {
        TurnOnFeatureControlKeys();
        ControlsTraceLogger.AddControl(TelemetryControls.WebBrowser);
    }

    public WebBrowser()
        : base(new Guid(CLSID.WebBrowser), true)
    {
        HostingAdaptor = new WebOCHostingAdaptor(this);
    }


    public Uri Source
    {
        get
        {
            VerifyAccess();

            // Current url, return IWebBrowser2.LocationURL.
            string urlString = AxIWebBrowser2.LocationURL;

            // When source set to null or navigating to stream/string, we navigate to "about:blank"
            // internally. Make sure we return null in those cases. 
            // Note that the current LocationURL may not be 'about:blank' yet.
            // Also, we'll (inconsistently) return 'about:blank' in some cases--see description of 
            // _navigatingToAboutBlank.
            if (NavigatingToAboutBlank) urlString = null;

            return string.IsNullOrEmpty(urlString) ? null : new Uri(urlString);
        }
        set
        {
            VerifyAccess();

            Navigate(value);
        }
    }

    public bool CanGoBack
    {
        get
        {
            VerifyAccess();

            return !IsDisposed && _canGoBack;
        }
    }

    public bool CanGoForward
    {
        get
        {
            VerifyAccess();

            return !IsDisposed && _canGoForward;
        }
    }

    public object ObjectForScripting
    {
        get
        {
            VerifyAccess();

            return _objectForScripting;
        }
        set
        {
            VerifyAccess();

            if (value != null)
            {
                var t = value.GetType();

                if (!Marshal.IsTypeVisibleFromCom(t)) throw new ArgumentException(SR.NeedToBeComVisible);
            }

            _objectForScripting = value;
            HostingAdaptor.ObjectForScripting = value;
        }
    }

    public object Document
    {
        get
        {
            VerifyAccess();


            return AxIWebBrowser2.Document;
        }
    }


    internal UnsafeNativeMethods.IHTMLDocument2 NativeHTMLDocument
    {
        get
        {
            object objDoc = AxIWebBrowser2.Document;
            return objDoc as UnsafeNativeMethods.IHTMLDocument2;
            // Demand WebPermission NetworkAccess.Connect if we expose this publicly
        }
    }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal UnsafeNativeMethods.IWebBrowser2 AxIWebBrowser2
    {
        get
        {
            if (_axIWebBrowser2 == null)
            {
                ObjectDisposedException.ThrowIf(IsDisposed, this);

                //This should call AttachInterfaces which will set this member variable
                //We don't want to force the state to InPlaceActive yet since we don't
                //have the parent handle yet.
                TransitionUpTo(ActiveXHelper.ActiveXState.Running);
            }

            // We still don't have _axIWebBrowser2. Throw an exception.
            if (_axIWebBrowser2 == null) throw new InvalidOperationException(SR.WebBrowserNoCastToIWebBrowser2);
            return _axIWebBrowser2;
        }
    }

    internal WebOCHostingAdaptor HostingAdaptor { get; }

    internal Stream DocumentStream { get; set; }

    // This property indicates whether we are navigating to "about:blank" internally
    // because Source is set to null or navigating to stream.
    internal bool NavigatingToAboutBlank { get; set; }

    internal Guid LastNavigation { get; set; }


    public void Navigate(Uri source)
    {
        Navigate(source, null, null, null);
    }

    [SuppressMessage("Microsoft.Design", "CA1057:StringUriOverloadsCallSystemUriOverloads",
        Justification = "See comment in DoNavigate for rationale of having this overload.")]
    public void Navigate(string source)
    {
        // See comment in DoNavigate for rationale of having this overload.
        Navigate(source, null, null, null);
    }

    public void Navigate(Uri source, string targetFrameName, byte[] postData, string additionalHeaders)
    {
        var objTargetFrameName = (object)targetFrameName;
        var objPostData = (object)postData;
        var objHeaders = (object)additionalHeaders;

        DoNavigate(source, ref objTargetFrameName, ref objPostData, ref objHeaders);
    }

    [SuppressMessage("Microsoft.Design", "CA1057:StringUriOverloadsCallSystemUriOverloads",
        Justification = "See comment in DoNavigate for rationale of having this overload.")]
    public void Navigate(string source, string targetFrameName, byte[] postData, string additionalHeaders)
    {
        // See comment in DoNavigate for rationale of having this overload.             
        var objTargetFrameName = (object)targetFrameName;
        var objPostData = (object)postData;
        var objHeaders = (object)additionalHeaders;

        Uri uri = new(source);
        DoNavigate(uri, ref objTargetFrameName, ref objPostData, ref objHeaders, true /* ignoreEscaping */);
    }

    public void NavigateToStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        DocumentStream = stream;
        // We navigate to "about:blank" when Source is set to null. 
        // When we get NavigateComplete event, we load the stream via the IPersistStreamInit interface.
        Source = null;
    }

    public void NavigateToString(string text)
    {
        if (string.IsNullOrEmpty(text)) throw new ArgumentNullException(nameof(text));

        MemoryStream ms = new(text.Length);
        StreamWriter sw = new(ms);
        sw.Write(text);
        sw.Flush();
        ms.Position = 0;

        NavigateToStream(ms);
    }

    public void GoBack()
    {
        VerifyAccess();

        AxIWebBrowser2.GoBack();
    }

    public void GoForward()
    {
        VerifyAccess();

        AxIWebBrowser2.GoForward();
    }


    public void Refresh()
    {
        VerifyAccess();

        AxIWebBrowser2.Refresh();
    }

    public void Refresh(bool noCache)
    {
        VerifyAccess();

        // Out of the three options of RefreshConstants, we only expose two: REFRESH_NORMAL and REFRESH_COMPLETELY,
        // because the thrid option, RefreshConstants.REFRESH_IFEXPIRED, is not implemented by IWebBrowser2.Refresh.
        // And those two options cover the common scenarios.
        //
        // enum RefreshConstants{
        //      REFRESH_NORMAL = 0,
        //      REFRESH_IFEXPIRED = 1 /* Not supported by IWebBrowser2*/, 
        //      REFRESH_COMPLETELY = 3
        // }
        var refreshOption = noCache ? 3 : 0;
        var refreshOptionObject = (object)refreshOption;
        AxIWebBrowser2.Refresh2(ref refreshOptionObject);
    }

    public object InvokeScript(string scriptName)
    {
        return InvokeScript(scriptName, null);
    }

    public object InvokeScript(string scriptName, params object[] args)
    {
        VerifyAccess();

        if (string.IsNullOrEmpty(scriptName)) throw new ArgumentNullException(nameof(scriptName));

        UnsafeNativeMethods.IDispatchEx scriptObjectEx = null;
        UnsafeNativeMethods.IHTMLDocument2 htmlDocument = NativeHTMLDocument;
        if (htmlDocument != null) scriptObjectEx = htmlDocument.GetScript() as UnsafeNativeMethods.IDispatchEx;

        // Protect against the cross domain scripting attacks. 
        // We rely on the site locking feature in gerneral. But in IE 6 server side redirect is not blocked.
        // (In IE 7 it is blocked by turning on the DOCHOSTUIFLAG.ENABLE_REDIRECT_NOTIFICATION flag so that  
        // the additional BeforeNavigate2 event is fired for server side redirect.)

        object retVal = null;
        if (scriptObjectEx != null)
        {
            NativeMethods.DISPPARAMS dp = new()
            {
                rgvarg = IntPtr.Zero
            };
            try
            {
                // If we use reflection to call script code, we need to Assert for the UnmanagedCode permission. 
                // But it will be a security issue when the WPF app makes a framework object available to the 
                // hosted script via ObjectForScripting or as paramter of InvokeScript, and calls the framework
                // API that demands the UnmanagedCode permission. We do not want the demand to succeed. However, 
                // The stack walk will igore the native frames and keeps going until it reaches the Assert. 
                // That is why we switch to invoking the script via IDispatch with SUCS on the methods.
                var guid = Guid.Empty;
                string[] names = [scriptName];
                int[] dispids = [NativeMethods.DISPID_UNKNOWN];

                HRESULT hr = scriptObjectEx.GetIDsOfNames(ref guid, names, 1, Thread.CurrentThread.CurrentCulture.LCID,
                    dispids);
                hr.ThrowIfFailed();

                if (args != null)
                    // Reverse the arg order so that parms read naturally after IDispatch. (WinForms bug 187662)
                    Array.Reverse(args);
                dp.rgvarg = args == null
                    ? IntPtr.Zero
                    : UnsafeNativeMethods.ArrayToVARIANTHelper.ArrayToVARIANTVector(args);
                dp.cArgs = (uint)(args == null ? 0 : args.Length);
                dp.rgdispidNamedArgs = IntPtr.Zero;
                dp.cNamedArgs = 0;

                // It's important to use IDispatchEx::InvokeEx here rather than the non-Ex versions for security reasons.
                // This version allows us to pass the IServiceProvider for security context.
                //
                // Calling window.open from within WPF WebBrowser control results in Access Denied script error
                // Providing a service provider to InvokeEx only makes sense when nesting occurs (for e.g., when WPF calls
                // a script which calls back into WPF which in turn calls the script again) and there is a need to maintain 
                // the service provider chain. When the execution is from a root occurance, then there is no valid service 
                // provider that will have all of the information from the stack. 
                // 
                // Until recently, IE was ignoring bad service providers -so our passing (IServiceProvider)htmlDocument to InvokeEx
                // worked. IE has recently taken a security fix to ensure that it doesn't fall back to the last IOleCommandTarget
                // in the chain it found - so now we simply pass null to indicate that this is the root call site. 

                hr = scriptObjectEx.InvokeEx(
                    dispids[0],
                    Thread.CurrentThread.CurrentCulture.LCID,
                    NativeMethods.DISPATCH_METHOD,
                    dp,
                    out retVal,
                    new NativeMethods.EXCEPINFO(),
                    null);
                hr.ThrowIfFailed();
            }
            finally
            {
                if (dp.rgvarg != IntPtr.Zero)
                    UnsafeNativeMethods.ArrayToVARIANTHelper.FreeVARIANTVector(dp.rgvarg, args.Length);
            }
        }
        else
        {
            throw new InvalidOperationException(SR.CannotInvokeScript);
        }

        return retVal;
    }


    public event NavigatingCancelEventHandler Navigating;

    public event NavigatedEventHandler Navigated;

    public event LoadCompletedEventHandler LoadCompleted;


    internal void OnNavigating(NavigatingCancelEventArgs e)
    {
        VerifyAccess();

        if (Navigating != null) Navigating(this, e);
    }

    internal void OnNavigated(NavigationEventArgs e)
    {
        VerifyAccess();

        if (Navigated != null) Navigated(this, e);
    }

    internal void OnLoadCompleted(NavigationEventArgs e)
    {
        VerifyAccess();

        if (LoadCompleted != null) LoadCompleted(this, e);
    }


    internal override object CreateActiveXObject(Guid clsid)
    {
        Debug.Assert(clsid.ToString("D") == CLSID.WebBrowser);
        return HostingAdaptor.CreateWebOC();
    }

    internal override void AttachInterfaces(object nativeActiveXObject)
    {
        //cache the interface
        _axIWebBrowser2 = (UnsafeNativeMethods.IWebBrowser2)nativeActiveXObject;

        //
        //Initializations
        //
        //By default _axIWebBrowser2.RegisterAsDropTarget and _axIWebBrowser2.RegisterAsBrowser
        //are set to false. Since we control navigations through webbrowser events, we can set these
        //to true if needed to allow drag n drop of documents on to the control and 
        //allow frame targetting respectively. Think its better to lock it down until this is spec-ed out

        //Set Silent property to true to suppress error dialogs (or demand permission for it here and
        //set it accordingly)            
    }

    internal override void DetachInterfaces()
    {
        //clear the interface. Base will release the COMObject
        _axIWebBrowser2 = null;
    }

    internal override void CreateSink()
    {
        Debug.Assert(_axIWebBrowser2 != null);
        _cookie = new ConnectionPointCookie(_axIWebBrowser2,
            HostingAdaptor.CreateEventSink(),
            typeof(UnsafeNativeMethods.DWebBrowserEvents2));
    }

    internal override void DetachSink()
    {
        //If we have a cookie get rid of it
        _cookie?.Disconnect();
        _cookie = null;
    }

    internal override ActiveXSite CreateActiveXSite()
    {
        return new WebBrowserSite(this);
    }

    internal override DrawingGroup GetDrawing()
    {
        return base.GetDrawing();
    }

    internal void CleanInternalState()
    {
        NavigatingToAboutBlank = false;
        DocumentStream = null;
    }


    private void LoadedHandler(object sender, RoutedEventArgs args)
    {
        var pSource = PresentationSource.CriticalFromVisual(this);

        // Note that we cannot assert this condition here. The reason is that this element might have 
        // been disconnected from the tree through one of its parents even while it waited for the 
        // pending Loaded event to fire. More details for this scenario can be found in the 
        // Windows OS Bug#1981485.
        // Invariant.Assert(pSource != null, "Loaded has fired. PresentationSource shouldn't be null");

        if (pSource != null && pSource.RootVisual is PopupRoot)
            throw new InvalidOperationException(SR.CannotBeInsidePopup);
    }


    // Turn on all the WebOC Feature Control Keys implementing various security mitigations. 
    // Whenever possible, we do it programmatically instead of adding reg-keys so that these are on on all WPF apps. 
    // Unfortunately, some FCKs, especially newer ones, work only through the registry.
    [SuppressMessage("Microsoft.Usage", "CA1806:DoNotIgnoreMethodResults",
        MessageId =
            "MS.Win32.UnsafeNativeMethods.CoInternetSetFeatureEnabled(System.Int32,System.Int32,System.Boolean)",
        Justification =
            "CoInternetSetFeatureEnabled() returns error for an unknown FCK. We expect this to happen with older versions of IE.")]
    private static void TurnOnFeatureControlKeys()
    {
        var osver = Environment.OSVersion.Version;
        if (osver.Major == 5 && osver.Minor == 2 && osver.MajorRevision == 0)
            // XPSP2 mitigations - not available on Server 2003 before SP1. 
            return;

        // NOTE: If the WebOC is hosted in the browser's process, the flags we set here will have no 
        // effect on it. This is somewhat unfortunate because we may get differences in behavior, but it
        // shouldn't be much of a security issue because we host the WebOC in the browser's process when
        // it is running at low integrity level (IE 'protected mode'), so the WebOC is in a stronger 
        // sandbox there.

        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_OBJECT_CACHING,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_ZONE_ELEVATION,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_MIME_HANDLING,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_MIME_SNIFFING,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_WINDOW_RESTRICTIONS,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_WEBOC_POPUPMANAGEMENT,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_BEHAVIORS,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_DISABLE_MK_PROTOCOL,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_LOCALMACHINE_LOCKDOWN,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_SECURITYBAND,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_RESTRICT_ACTIVEXINSTALL,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_VALIDATE_NAVIGATE_URL,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_RESTRICT_FILEDOWNLOAD,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_ADDON_MANAGEMENT,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_PROTOCOL_LOCKDOWN,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_HTTP_USERNAME_PASSWORD_DISABLE,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_SAFE_BINDTOOBJECT,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_UNC_SAVEDFILECHECK,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_GET_URL_DOM_FILEPATH_UNENCODED,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);

        // Note: For PresentationHost.exe WebOC hosting scenarios, the FEATURE_LOCALMACHINE_LOCKDOWN
        //       flag is set through the registry, as there's a known limitation of not being able
        //       to set this one programmatically.

        // IE7 and higher. Those keys are both set programmatically and through the registry, so that
        // they also can take effect to downlevel configuration; i.e. when .NET 4.0 get uninstalled
        // but PresentationHost.exe is left behind for the 3.x layer, those mitagations still take
        // effect.
        //
        // Rationale for IE7 flags set here:
        // - FEATURE_SSLUX                      - Turns on the IE7 SSL user experience, producing a full-page
        //                                        experience (you know, with scary red background and such)
        //                                        rather than the WinInet certificate error dialog.
        // - FEATURE_DISABLE_LEGACY_COMPRESSION - This forces the use of WinInet's compression support which
        //                                        is better than the UrlMon's one. No reason not to have this
        //                                        according to IE people.
        // - FEATURE_DISABLE_TELNET_PROTOCOL    - Telnet should only be used by malicious sites; there should
        //                                        be no valid use for it that's justifiable in the light of
        //                                        security.
        // - FEATURE_FORCE_ADDR_AND_STATUS      - Displays address bar and status bar in windows spawn by the
        //                                        browser, so the user always sees the address being navigated
        //                                        to, preventing spoofing.
        //
        // Rationale for IE7 flags not set here:
        // - FEATURE_TABBED_BROWSING            - Our control doesn't support tabbed browsing, so no need to
        //                                        enable shortcuts or notifications for the feature.
        // - FEATURE_DISABLE_NAVIGATION_SOUNDS  - Not a security setting.
        // - FEATURE_XMLHTTP                    - Don't want to block AJAX-style of applications.
        // - FEATURE_FEEDS                      - Keeping the old RSS display behavior; we don't have a "feed"
        //                                        detected notification mechanism.
        // - FEATURE_BLOCK_INPUT_PROMPTS        - Strictly speaking a security setting, but the spoofing threat
        //                                        is rather minimal according to IE people; we don't want to
        //                                        break existing applications relying on a JS prompt call.
        //
        // Special case:
        // - FEATURE_RESTRICT_ABOUT_PROTOCOL_IE7: Important but supposedly works only when applied through the
        //                                      resistry. We have it set for PresentationHost ().
        //                                      Standalone WebBrowser hosts will have to apply it on their own.
        //                                      (Similar problem with FEATURE_LOCALMACHINE_LOCKDOWN.)

        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_SSLUX,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_DISABLE_LEGACY_COMPRESSION,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
        UnsafeNativeMethods.CoInternetSetFeatureEnabled(NativeMethods.FEATURE_DISABLE_TELNET_PROTOCOL,
            NativeMethods.SET_FEATURE_ON_PROCESS, true);
    }

    private void DoNavigate(Uri source, ref object targetFrameName, ref object postData, ref object headers,
        bool ignoreEscaping = false)
    {
        VerifyAccess();

        // TFS  - Calling Navigate and NavigateToStream subsequently causes internal state
        // of the WebBrowser control to become invalid. By cancelling outstanding navigations in the
        // browser, we make sure not to get a NavigationCompleted2 event for the original request while
        // we've already overwritten internal state (more specifically the NavigatingToAboutBlank and
        // DocumentStream properties), therefore avoiding the Invariant.Assert over there to fail.
        // Notice we're passing showCancelPage = false as the input parameter. This keeps the browser
        // from navigating to res://ieframe.dll/navcancl.htm because of the cancellation (which would
        // by itself cause navigation events to occur). See inetcore/ieframe/shdocvw/shvocx.cpp.
        var cmdTarget = (NativeMethods.IOleCommandTarget)AxIWebBrowser2;
        object showCancelPage = false;
        cmdTarget.Exec(
            null /* default command group */,
            (int)UnsafeNativeMethods.OLECMDID.OLECMDID_STOP,
            (int)UnsafeNativeMethods.OLECMDEXECOPT.OLECMDEXECOPT_DODEFAULT,
            [showCancelPage], /* don't navigate to res://ieframe.dll/navcancl.htm */
            0
        );

        // TFS  - Launching a navigation from the Navigating event handler causes reentrancy.
        // For more info, see WebBrowser.LastNavigation. Here we generate a new navigation identifier which
        // is used to detect reentrant calls during handling of the Navigating event.
        LastNavigation = Guid.NewGuid();

        // When source set to null or navigating to stream/string, we navigate to "about:blank" internally.
        if (source == null)
        {
            NavigatingToAboutBlank = true;
            source = new Uri(AboutBlankUriString);
        }
        else
        {
            CleanInternalState();
        }

        if (!source.IsAbsoluteUri) throw new ArgumentException(SR.AbsoluteUriOnly, nameof(source));

        // Resolve Pack://siteoforigin.
        if (PackUriHelper.IsPackUri(source))
            source = BaseUriHelper.ConvertPackUriToAbsoluteExternallyVisibleUri(source);

        // figure out why BrowserNavConstants.NewWindowsManaged does not work.
        var flags = (object)null; // UnsafeNativeMethods.BrowserNavConstants.NewWindowsManaged;

        // Fix for inability to navigate to a URI containing invalid UTF-8 sequences
        // BindUriHelper.UriToString does use Uri.GetComponents with the UriFormat.SafeUnescaped flag passed in,
        // causing invalid UTF-8 sequences to get dropped, resulting in a strictly speaking valid URI but for
        // some websites this causes breakage. Therefore we allow ignoring this treatment by means of string-
        // based overloads for the public Navigate methods, creating a Uri internally and using AbsoluteUri
        // to get back the URI string to feed in to the WebOC in its original form. WinForms has a similar
        // set of overloads to enable this scenario.
        object sourceString = ignoreEscaping ? source.AbsoluteUri : BindUriHelper.UriToString(source);

        try
        {
            AxIWebBrowser2.Navigate2(ref sourceString, ref flags, ref targetFrameName, ref postData, ref headers);
        }
        catch (COMException ce)
        {
            // Clear internal state if Navigation fails.
            CleanInternalState();

            // "the operation was canceled by the user" - navigation failed
            // ignore this error, IE has already alerted the user. 
            if ((uint)unchecked(ce.ErrorCode) != unchecked(0x800704c7)) throw;
        }
    }

    private void SyncUIActiveState()
    {
        if (ActiveXState != ActiveXHelper.ActiveXState.UIActive && HasFocusWithinCore())
        {
            Invariant.Assert(ActiveXState == ActiveXHelper.ActiveXState.InPlaceActive);
            ActiveXState = ActiveXHelper.ActiveXState.UIActive;
        }
    }

    protected override bool TranslateAcceleratorCore(ref MSG msg, ModifierKeys modifiers)
    {
        SyncUIActiveState();
        Invariant.Assert(ActiveXState >= ActiveXHelper.ActiveXState.UIActive,
            "Should be at least UIActive when we are processing accelerator keys");

        return ActiveXInPlaceActiveObject.TranslateAccelerator(ref msg) == 0;
    }

    protected override bool TabIntoCore(TraversalRequest request)
    {
        Invariant.Assert(ActiveXState >= ActiveXHelper.ActiveXState.InPlaceActive,
            "Should be at least InPlaceActive when tabbed into");

        var activated = DoVerb(NativeMethods.OLEIVERB_UIACTIVATE);

        if (activated) ActiveXState = ActiveXHelper.ActiveXState.UIActive;

        return activated;
    }


    internal class WebOCHostingAdaptor
    {
        protected WebBrowser _webBrowser;

        internal WebOCHostingAdaptor(WebBrowser webBrowser)
        {
            _webBrowser = webBrowser;
        }

        internal virtual object ObjectForScripting
        {
            get => _webBrowser.ObjectForScripting;
            set { }
        }

        internal virtual object CreateWebOC()
        {
#if WPF_XPLAT
            throw new PlatformNotSupportedException();
#else
            return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(CLSID.WebBrowser)));
#endif
        }

        internal virtual object CreateEventSink()
        {
            return new WebBrowserEvent(_webBrowser);
        }
    }
}