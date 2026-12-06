// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//
// This creates and registers a custom ICredentialPolicy that will be used 
// whenever a server sends a 401 UNAUTHORIZED in response to a WebRequest. The 
// .NET framework will call ShouldSendCredential to determine if credentials 
// should be sent. 
//
// Our policy is to go ahead and send whatever credentials there might be, 
// EXCEPT if we are using default credentials and the request is not going to 
// an Intranet, Local Machine or Trusted domain.
//
//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
// IMPORTANT: We are creating an instance of IInternetSecurityManager here. This
// is currently also done in the AppSecurityManager at the Framework level. Any
// modification to either of these classes--especially concerning MapUrlToZone--
// should be considered for both classes.
//!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
//
// An IInternetSecurityManagerSite is not currently needed here, because the
// only method of IInternetSecurityManager that we are calling is MapUrlToZone,
// and that does not prompt the user.
// 

using System.Net;
using System.Runtime.InteropServices;
using MS.Internal.PresentationCore;
using MS.Win32;

namespace MS.Internal.AppModel;

internal class CustomCredentialPolicy : ICredentialPolicy
{
    private static UnsafeNativeMethods.IInternetSecurityManager _securityManager;

    private static readonly object LockObj;
    private static bool _initialized;

    static CustomCredentialPolicy()
    {
        LockObj = new object();
        _initialized = false;
    }


    public bool ShouldSendCredential(Uri challengeUri, WebRequest request, NetworkCredential credential,
        IAuthenticationModule authenticationModule)
    {
        return MapUrlToZone(challengeUri) switch
        {
            // Always send credentials (including default credentials) to these zones
            NativeMethods.URLZONE_INTRANET or NativeMethods.URLZONE_TRUSTED
                or NativeMethods.URLZONE_LOCAL_MACHINE => true,
            // Don't send default credentials to any of these zones
            _ => !IsDefaultCredentials(credential)
        };
    }

    internal static void EnsureCustomCredentialPolicy()
    {
        if (!_initialized)
            lock (LockObj)
            {
                if (!_initialized)
                {
                    // We should allow an application to set its own credential policy, if it has permssion to.
                    // We do not want to overwrite the application's setting. 
                    // Check whether it is already set before setting it. 
                    // The default of this property is null. It demands ControlPolicy permission to be set.
#pragma warning disable SYSLIB0009
                    AuthenticationManager.CredentialPolicy ??= new CustomCredentialPolicy();
#pragma warning restore SYSLIB0009
                    _initialized = true;
                }
            }
    }


    private bool IsDefaultCredentials(NetworkCredential credential)
    {
        return credential == CredentialCache.DefaultCredentials;
    }

    internal static int MapUrlToZone(Uri uri)
    {
        EnsureSecurityManager();

        _securityManager.MapUrlToZone(BindUriHelper.UriToString(uri), out int targetZone, 0);
        return targetZone;
    }

    private static void EnsureSecurityManager()
    {
        // IMPORTANT: See comments in header r.e. IInternetSecurityManager
        if (_securityManager != null) return;
        lock (LockObj)
        {
            _securityManager ??= new InternetSecurityManager() as UnsafeNativeMethods.IInternetSecurityManager;
        }
    }

    [ComImport]
    [ComVisible(false)]
    [Guid("7b8a2d94-0ac9-11d1-896c-00c04Fb6bfc4")]
    private class InternetSecurityManager;
}