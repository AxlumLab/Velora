// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#define PRESENTATION_HOST_DLL

// We use this #ifdef to control the usage of the intermediate unmanaged 
// DLL that is used to satisfy requirement of the DRM DK SP1 Lock box. 
// SP1 Lock box requires that certain functions (DRMGetBoundLicenseObject, 
// DRMInitEnvironment, ...) be called from the signed unmanaged DLL. We use 
// PresentationHostDll for that purpose. In future we expect that such 
// requirement might go away and we wouldn't need it. It is also a convenient 
// debugging tool to use MSDRM.dll directly with the DRM SDK shipped msdrm-lcp.dll 
// (This one intended to serve as a proxy to the real msdrm.dll in order to enable 
// debugging of the client applications)


using System.Text;
using MS.Win32;

namespace MS.Internal.Security.RightsManagement;

internal static partial class SafeNativeMethods
{
    private static class UnsafeNativeMethods
    {
#if WPF_XPLAT
        internal static int DRMCreateClientSession(CallbackDelegate pfnCallback, uint uCallbackVersion,
            string GroupIDProviderType, string GroupID, out SafeRightsManagementSessionHandle phSession)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMCreateClientSession");
            phSession = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMCreateClientSession(
                                [In, MarshalAs(UnmanagedType.FunctionPtr)]CallbackDelegate pfnCallback,
                                [In, MarshalAs(UnmanagedType.U4)] uint uCallbackVersion,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string GroupIDProviderType,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string GroupID,
                                [Out] out SafeRightsManagementSessionHandle phSession);
#endif

        // we can not use safe handle in the DrmClose... function
        // as the SafeHandle implementation marks this instance as an invalid by the time 
        // ReleaseHandle is called. After that marshalling code doesn't let the current instance 
        // of the Safe*Handle sub-class to cross managed/unmanaged boundary.
#if WPF_XPLAT
        internal static int DRMCloseSession(uint sessionHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMCloseSession");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMCloseSession(
                                [In, MarshalAs(UnmanagedType.U4)] uint sessionHandle);
#endif


        // we can not use safe handle in the DrmClose... function
        // as the SafeHandle implementation marks this instance as an invalid by the time 
        // ReleaseHandle is called. After that marshalling code doesn't let the current instance 
        // of the Safe*Handle sub-class to cross managed/unmanaged boundary.
#if WPF_XPLAT
        internal static int DRMCloseHandle(uint handle)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMCloseHandle");
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#endif
        internal static extern int DRMCloseHandle(
                                [In, MarshalAs(UnmanagedType.U4)] uint handle);
#endif

        // we can not use safe handle in the DrmClose... function
        // as the SafeHandle implementation marks this instance as an invalid by the time 
        // ReleaseHandle is called. After that marshalling code doesn't let the current instance 
        // of the Safe*Handle sub-class to cross managed/unmanaged boundary.
#if WPF_XPLAT
        internal static int DRMCloseQueryHandle(uint queryHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMCloseQueryHandle");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMCloseQueryHandle(
                                [In, MarshalAs(UnmanagedType.U4)] uint queryHandle);
#endif


        // we can not use safe handle in the DrmClose... function
        // as the SafeHandle implementation marks this instance as an invalid by the time 
        // ReleaseHandle is called. After that marshalling code doesn't let the current instance 
        // of the Safe*Handle sub-class to cross managed/unmanaged boundary.
#if WPF_XPLAT
        internal static int DRMCloseEnvironmentHandle(uint envHandle)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMCloseEnvironmentHandle");
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMCloseEnvironmentHandle(
                                [In, MarshalAs(UnmanagedType.U4)] uint envHandle);
#endif


#if WPF_XPLAT
        internal static int DRMInitEnvironment(uint eSecurityProviderType, uint eSpecification, string securityProvider,
            string manifestCredentials, string machineCredentials,
            out SafeRightsManagementEnvironmentHandle environmentHandle, out SafeRightsManagementHandle defaultLibrary)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMInitEnvironment");
            environmentHandle = default;
            defaultLibrary = default;
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMInitEnvironment(
                                [In, MarshalAs(UnmanagedType.U4)] uint eSecurityProviderType,
                                [In, MarshalAs(UnmanagedType.U4)] uint eSpecification,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string securityProvider,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string manifestCredentials,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string machineCredentials,
                                [Out] out SafeRightsManagementEnvironmentHandle environmentHandle,
                                [Out] out SafeRightsManagementHandle defaultLibrary);
#endif

#if WPF_XPLAT
        internal static int DRMIsActivated(SafeRightsManagementSessionHandle hSession, uint uFlags,
            ActivationServerInfo activationServerInfo)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMIsActivated");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMIsActivated(
                                [In] SafeRightsManagementSessionHandle hSession,
                                [In, MarshalAs(UnmanagedType.U4)] uint uFlags,
                                [In, MarshalAs(UnmanagedType.LPStruct)] ActivationServerInfo activationServerInfo);
#endif

#if WPF_XPLAT
        internal static int DRMActivate(SafeRightsManagementSessionHandle hSession, uint uFlags, uint uLangID,
            ActivationServerInfo activationServerInfo, IntPtr context, IntPtr parentWindowHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMActivate");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMActivate(
                                [In] SafeRightsManagementSessionHandle hSession,
                                [In, MarshalAs(UnmanagedType.U4)] uint uFlags,
                                [In, MarshalAs(UnmanagedType.U4)]uint uLangID,
                                [In, MarshalAs(UnmanagedType.LPStruct)] ActivationServerInfo activationServerInfo,
                                IntPtr context,  // this is a void* in the unmanaged SDK so IntPtr is the right (platform dependent declaration)
                                IntPtr parentWindowHandle); // this a HWND in the unmanaged SDK so IntPtr is the right (platform dependent declaration)
#endif

#if WPF_XPLAT
        internal static int DRMCreateLicenseStorageSession(SafeRightsManagementEnvironmentHandle envHandle,
            SafeRightsManagementHandle hDefLib, SafeRightsManagementSessionHandle hClientSession, uint uFlags,
            string IssuanceLicense, out SafeRightsManagementSessionHandle phLicenseStorageSession)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMCreateLicenseStorageSession");
            phLicenseStorageSession = default;
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMCreateLicenseStorageSession(
                                [In] SafeRightsManagementEnvironmentHandle envHandle,
                                [In] SafeRightsManagementHandle hDefLib,
                                [In] SafeRightsManagementSessionHandle hClientSession,
                                [In, MarshalAs(UnmanagedType.U4)] uint uFlags,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string IssuanceLicense,
                                [Out] out SafeRightsManagementSessionHandle phLicenseStorageSession);
#endif

#if WPF_XPLAT
        internal static int DRMAcquireLicense(SafeRightsManagementSessionHandle hSession, uint uFlags,
            string GroupIdentityCredential, string RequestedRights, string CustomData, string url, IntPtr context)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMAcquireLicense");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMAcquireLicense(
                                [In] SafeRightsManagementSessionHandle hSession,
                                [In, MarshalAs(UnmanagedType.U4)] uint uFlags,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string GroupIdentityCredential,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string RequestedRights,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string CustomData,
                                [In, MarshalAs(UnmanagedType.LPWStr)] string url,
                                IntPtr context); // this is a void* in the unmanaged SDK so IntPtr is the right (platform dependent declaration)
#endif

#if WPF_XPLAT
        internal static int DRMEnumerateLicense(SafeRightsManagementSessionHandle hSession, uint uFlags, uint uIndex,
            ref bool pfSharedFlag, ref uint puCertDataLen, StringBuilder wszCertificateData)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMEnumerateLicense");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMEnumerateLicense(
                                [In] SafeRightsManagementSessionHandle hSession,
                                [In, MarshalAs(UnmanagedType.U4)] uint uFlags,
                                [In, MarshalAs(UnmanagedType.U4)] uint uIndex,
                                [In, Out, MarshalAs(UnmanagedType.Bool)] ref bool pfSharedFlag,
                                [In, Out, MarshalAs(UnmanagedType.U4)] ref uint puCertDataLen,
                                [MarshalAs(UnmanagedType.LPWStr)] StringBuilder wszCertificateData);
#endif

#if WPF_XPLAT
        internal static int DRMGetServiceLocation(SafeRightsManagementSessionHandle clientSessionHandle,
            uint serviceType, uint serviceLocation, string issuanceLicense, ref uint serviceUrlLength,
            StringBuilder serviceUrl)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMGetServiceLocation");
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMGetServiceLocation(
                [In] SafeRightsManagementSessionHandle clientSessionHandle,
                [In, MarshalAs(UnmanagedType.U4)] uint serviceType,
                [In, MarshalAs(UnmanagedType.U4)] uint serviceLocation,
                [In, MarshalAs(UnmanagedType.LPWStr)] string issuanceLicense,
                [In, Out, MarshalAs(UnmanagedType.U4)] ref uint serviceUrlLength,
                [MarshalAs(UnmanagedType.LPWStr)] StringBuilder serviceUrl);
#endif


#if WPF_XPLAT
        internal static int DRMDeconstructCertificateChain(string chain, uint index, ref uint certificateLength,
            StringBuilder certificate)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMDeconstructCertificateChain");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMDeconstructCertificateChain(
            [In, MarshalAs(UnmanagedType.LPWStr)] string chain,
            [In, MarshalAs(UnmanagedType.U4)] uint index,
            [In, Out, MarshalAs(UnmanagedType.U4)] ref uint certificateLength,
            [MarshalAs(UnmanagedType.LPWStr)] StringBuilder certificate);
#endif

#if WPF_XPLAT
        internal static int DRMParseUnboundLicense(string certificate,
            out SafeRightsManagementQueryHandle queryRootHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMParseUnboundLicense");
            queryRootHandle = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMParseUnboundLicense(
            [In, MarshalAs(UnmanagedType.LPWStr)] string certificate,
            [Out] out SafeRightsManagementQueryHandle queryRootHandle);
#endif

#if WPF_XPLAT
        internal static int DRMGetUnboundLicenseObjectCount(SafeRightsManagementQueryHandle queryRootHandle,
            string subObjectType, out uint objectCount)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetUnboundLicenseObjectCount");
            objectCount = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetUnboundLicenseObjectCount(
            [In] SafeRightsManagementQueryHandle queryRootHandle,
            [In, MarshalAs(UnmanagedType.LPWStr)] string subObjectType,
            [Out, MarshalAs(UnmanagedType.U4)] out uint objectCount);
#endif

#if WPF_XPLAT
        internal static int DRMGetBoundLicenseObject(SafeRightsManagementHandle queryRootHandle, string subObjectType,
            uint index, out SafeRightsManagementHandle subQueryHandle)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMGetBoundLicenseObject");
            subQueryHandle = default;
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMGetBoundLicenseObject(
            [In] SafeRightsManagementHandle queryRootHandle,
            [In, MarshalAs(UnmanagedType.LPWStr)] string subObjectType,
            [In, MarshalAs(UnmanagedType.U4)] uint index,
            [Out] out SafeRightsManagementHandle subQueryHandle);
#endif

#if WPF_XPLAT
        internal static int DRMGetUnboundLicenseObject(SafeRightsManagementQueryHandle queryRootHandle,
            string subObjectType, uint index, out SafeRightsManagementQueryHandle subQueryHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetUnboundLicenseObject");
            subQueryHandle = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetUnboundLicenseObject(
            [In] SafeRightsManagementQueryHandle queryRootHandle,
            [In, MarshalAs(UnmanagedType.LPWStr)] string subObjectType,
            [In, MarshalAs(UnmanagedType.U4)] uint index,
            [Out] out SafeRightsManagementQueryHandle subQueryHandle);
#endif

#if WPF_XPLAT
        internal static int DRMGetUnboundLicenseAttribute(SafeRightsManagementQueryHandle queryRootHandle,
            string attributeType, uint index, out uint encodingType, ref uint bufferSize, byte[] buffer)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetUnboundLicenseAttribute");
            encodingType = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetUnboundLicenseAttribute(
            [In] SafeRightsManagementQueryHandle queryRootHandle,
            [In, MarshalAs(UnmanagedType.LPWStr)] string attributeType,
            [In, MarshalAs(UnmanagedType.U4)] uint index,
            [Out, MarshalAs(UnmanagedType.U4)] out uint encodingType,
            [In, Out, MarshalAs(UnmanagedType.U4)] ref uint bufferSize,
            byte[] buffer);
#endif

#if WPF_XPLAT
        internal static int DRMGetBoundLicenseAttribute(SafeRightsManagementHandle queryRootHandle,
            string attributeType, uint index, out uint encodingType, ref uint bufferSize, byte[] buffer)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMGetBoundLicenseAttribute");
            encodingType = default;
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMGetBoundLicenseAttribute(
            [In] SafeRightsManagementHandle queryRootHandle,
            [In, MarshalAs(UnmanagedType.LPWStr)] string attributeType,
            [In, MarshalAs(UnmanagedType.U4)] uint index,
            [Out, MarshalAs(UnmanagedType.U4)] out uint encodingType,
            [In, Out, MarshalAs(UnmanagedType.U4)] ref uint bufferSize,
            byte[] buffer);
#endif

#if WPF_XPLAT
        internal static int DRMCreateIssuanceLicense(SystemTime timeFrom, SystemTime timeUntil, string referralInfoName,
            string referralInfoUrl, SafeRightsManagementPubHandle ownerUserHandle, string issuanceLicense,
            SafeRightsManagementHandle boundLicenseHandle, out SafeRightsManagementPubHandle issuanceLicenseHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMCreateIssuanceLicense");
            issuanceLicenseHandle = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMCreateIssuanceLicense(
                        [In, MarshalAs(UnmanagedType.LPStruct)] SystemTime timeFrom,
                        [In, MarshalAs(UnmanagedType.LPStruct)] SystemTime timeUntil,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string referralInfoName,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string referralInfoUrl,
                        [In] SafeRightsManagementPubHandle ownerUserHandle,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string issuanceLicense,
                        [In] SafeRightsManagementHandle boundLicenseHandle,
                        [Out] out SafeRightsManagementPubHandle issuanceLicenseHandle);
#endif

#if WPF_XPLAT
        internal static int DRMCreateUser(string userName, string userId, string userIdType,
            out SafeRightsManagementPubHandle userHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMCreateUser");
            userHandle = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMCreateUser(
                        [In, MarshalAs(UnmanagedType.LPWStr)] string userName,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string userId,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string userIdType,
                        [Out] out SafeRightsManagementPubHandle userHandle);
#endif

#if WPF_XPLAT
        internal static int DRMGetUsers(SafeRightsManagementPubHandle issuanceLicenseHandle, uint index,
            out SafeRightsManagementPubHandle userHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetUsers");
            userHandle = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetUsers(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, MarshalAs(UnmanagedType.U4)] uint index,
                        [Out] out SafeRightsManagementPubHandle userHandle);
#endif

#if WPF_XPLAT
        internal static int DRMGetUserRights(SafeRightsManagementPubHandle issuanceLicenseHandle,
            SafeRightsManagementPubHandle userHandle, uint index, out SafeRightsManagementPubHandle rightHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetUserRights");
            rightHandle = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetUserRights(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In] SafeRightsManagementPubHandle userHandle,
                        [In, MarshalAs(UnmanagedType.U4)] uint index,
                        [Out] out SafeRightsManagementPubHandle rightHandle);
#endif

#if WPF_XPLAT
        internal static int DRMGetUserInfo(SafeRightsManagementPubHandle userHandle, ref uint userNameLength,
            StringBuilder userName, ref uint userIdLength, StringBuilder userId, ref uint userIdTypeLength,
            StringBuilder userIdType)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetUserInfo");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetUserInfo(
                        [In] SafeRightsManagementPubHandle userHandle,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint userNameLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder userName,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint userIdLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder userId,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint userIdTypeLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder userIdType);
#endif

#if WPF_XPLAT
        internal static int DRMGetRightInfo(SafeRightsManagementPubHandle rightHandle, ref uint rightNameLength,
            StringBuilder rightName, SystemTime timeFrom, SystemTime timeUntil)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetRightInfo");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetRightInfo(
                        [In] SafeRightsManagementPubHandle rightHandle,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint rightNameLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder rightName,
                        [MarshalAs(UnmanagedType.LPStruct)] SystemTime timeFrom,
                        [MarshalAs(UnmanagedType.LPStruct)] SystemTime timeUntil);
#endif

#if WPF_XPLAT
        internal static int DRMCreateRight(string rightName, SystemTime timeFrom, SystemTime timeUntil,
            uint countExtendedInfo, string[] extendedInfoNames, string[] extendedInfoValues,
            out SafeRightsManagementPubHandle rightHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMCreateRight");
            rightHandle = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMCreateRight(
                        [In, MarshalAs(UnmanagedType.LPWStr)] string rightName,
                        [In, MarshalAs(UnmanagedType.LPStruct)] SystemTime timeFrom,
                        [In, MarshalAs(UnmanagedType.LPStruct)] SystemTime timeUntil,
                        [In, MarshalAs(UnmanagedType.U4)] uint countExtendedInfo,
                        [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 4)] string[] extendedInfoNames,
                        [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 4)] string[] extendedInfoValues,
                        [Out] out SafeRightsManagementPubHandle rightHandle);
#endif

#if WPF_XPLAT
        internal static int DRMGetIssuanceLicenseTemplate(SafeRightsManagementPubHandle issuanceLicenseHandle,
            ref uint issuanceLicenseTemplateLength, StringBuilder issuanceLicenseTemplate)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetIssuanceLicenseTemplate");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetIssuanceLicenseTemplate(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint issuanceLicenseTemplateLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder issuanceLicenseTemplate);
#endif

        // we can not use safe handle in the DrmClose... function
        // as the SafeHandle implementation marks this instance as an invalid by the time 
        // ReleaseHandle is called. After that marshalling code doesn't let the current instance 
        // of the Safe*Handle sub-class to cross managed/unmanaged boundary.
#if WPF_XPLAT
        internal static int DRMClosePubHandle(uint pubHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMClosePubHandle");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMClosePubHandle(
                        [In, MarshalAs(UnmanagedType.U4)] uint pubHandle);
#endif

#if WPF_XPLAT
        internal static int DRMAddRightWithUser(SafeRightsManagementPubHandle issuanceLicenseHandle,
            SafeRightsManagementPubHandle rightHandle, SafeRightsManagementPubHandle userHandle)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMAddRightWithUser");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMAddRightWithUser(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In] SafeRightsManagementPubHandle rightHandle,
                        [In] SafeRightsManagementPubHandle userHandle);
#endif


#if WPF_XPLAT
        internal static int DRMSetMetaData(SafeRightsManagementPubHandle issuanceLicenseHandle, string contentId,
            string contentIdType, string SkuId, string SkuIdType, string contentType, string contentName)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMSetMetaData");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMSetMetaData(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string contentId,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string contentIdType,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string SkuId,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string SkuIdType,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string contentType,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string contentName);
#endif

#if WPF_XPLAT
        internal static int DRMGetIssuanceLicenseInfo(SafeRightsManagementPubHandle issuanceLicenseHandle,
            SystemTime timeFrom, SystemTime timeUntil, uint flags, ref uint distributionPointNameLength,
            StringBuilder DistributionPointName, ref uint distributionPointUriLength,
            StringBuilder DistributionPointUri, out SafeRightsManagementPubHandle ownerHandle, out bool officialFlag)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetIssuanceLicenseInfo");
            ownerHandle = default;
            officialFlag = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetIssuanceLicenseInfo(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [MarshalAs(UnmanagedType.LPStruct)] SystemTime timeFrom,
                        [MarshalAs(UnmanagedType.LPStruct)] SystemTime timeUntil,
                        [In, MarshalAs(UnmanagedType.U4)] uint flags,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint distributionPointNameLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder DistributionPointName,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint distributionPointUriLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder DistributionPointUri,
                        [Out] out SafeRightsManagementPubHandle ownerHandle,
                        [Out, MarshalAs(UnmanagedType.Bool)] out bool officialFlag);
#endif


#if WPF_XPLAT
        internal static int DRMGetSecurityProvider(uint flags, ref uint typeLength, StringBuilder type,
            ref uint pathLength, StringBuilder path)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetSecurityProvider");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetSecurityProvider(
                        [In, MarshalAs(UnmanagedType.U4)] uint flags,  // currently not used by the DRM SDK      
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint typeLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder type,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint pathLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder path);
#endif

#if WPF_XPLAT
        internal static int DRMDeleteLicense(SafeRightsManagementSessionHandle hSession, string wszLicenseId)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMDeleteLicense");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMDeleteLicense(
                        [In] SafeRightsManagementSessionHandle hSession,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string wszLicenseId);
#endif

#if WPF_XPLAT
        internal static int DRMSetNameAndDescription(SafeRightsManagementPubHandle issuanceLicenseHandle,
            bool flagDelete, uint localeId, string name, string description)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMSetNameAndDescription");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMSetNameAndDescription(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, MarshalAs(UnmanagedType.Bool)] bool flagDelete,
                        [In, MarshalAs(UnmanagedType.U4)] uint localeId,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string name,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string description);
#endif

#if WPF_XPLAT
        internal static int DRMGetNameAndDescription(SafeRightsManagementPubHandle issuanceLicenseHandle, uint uIndex,
            out uint localeId, ref uint nameLength, StringBuilder name, ref uint descriptionLength,
            StringBuilder description)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetNameAndDescription");
            localeId = default;
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetNameAndDescription(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, MarshalAs(UnmanagedType.U4)] uint uIndex,
                        [Out, MarshalAs(UnmanagedType.U4)] out uint localeId,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint nameLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder name,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint descriptionLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder description);
#endif

#if WPF_XPLAT
        internal static int DRMGetSignedIssuanceLicense(SafeRightsManagementEnvironmentHandle environmentHandle,
            SafeRightsManagementPubHandle issuanceLicenseHandle, uint flags, byte[] symmetricKey,
            uint symmetricKeyByteCount, string symmetricKeyType, string clientLicensorCertificate,
            CallbackDelegate pfnCallback, string url, uint context)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMGetSignedIssuanceLicense");
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMGetSignedIssuanceLicense(
                        [In] SafeRightsManagementEnvironmentHandle environmentHandle,
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, MarshalAs(UnmanagedType.U4)] uint flags,
                        [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 4)] byte[] symmetricKey,
                        [In, MarshalAs(UnmanagedType.U4)] uint symmetricKeyByteCount,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string symmetricKeyType,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string clientLicensorCertificate,
                        [In, MarshalAs(UnmanagedType.FunctionPtr)]CallbackDelegate pfnCallback,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string url,
                        [In, MarshalAs(UnmanagedType.U4)] uint context);
#endif


#if WPF_XPLAT
        internal static int DRMGetOwnerLicense(SafeRightsManagementPubHandle issuanceLicenseHandle,
            ref uint ownerLicenseLength, StringBuilder ownerLicense)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetOwnerLicense");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetOwnerLicense(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint ownerLicenseLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder ownerLicense);
#endif

#if WPF_XPLAT
        internal static int DRMCreateBoundLicense(SafeRightsManagementEnvironmentHandle environmentHandle,
            BoundLicenseParams boundLicenseParams, string licenseChain,
            out SafeRightsManagementHandle boundLicenseHandle, out uint errorLogHandle)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMCreateBoundLicense");
            boundLicenseHandle = default;
            errorLogHandle = default;
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMCreateBoundLicense(
                        [In] SafeRightsManagementEnvironmentHandle environmentHandle,
                        [In, MarshalAs(UnmanagedType.LPStruct)] BoundLicenseParams boundLicenseParams,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string licenseChain,
                        [Out] out SafeRightsManagementHandle boundLicenseHandle,
                        [Out, MarshalAs(UnmanagedType.U4)] out uint errorLogHandle);
#endif


#if WPF_XPLAT
        internal static int DRMCreateEnablingBitsDecryptor(SafeRightsManagementHandle boundLicenseHandle, string right,
            uint auxLibrary, string auxPlugin, out SafeRightsManagementHandle decryptorHandle)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMCreateEnablingBitsDecryptor");
            decryptorHandle = default;
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMCreateEnablingBitsDecryptor(
            [In] SafeRightsManagementHandle boundLicenseHandle,
            [In, MarshalAs(UnmanagedType.LPWStr)] string right,
            [In, MarshalAs(UnmanagedType.U4)] uint auxLibrary,
            [In, MarshalAs(UnmanagedType.LPWStr)] string auxPlugin,
            [Out] out SafeRightsManagementHandle decryptorHandle);
#endif

#if WPF_XPLAT
        internal static int DRMCreateEnablingBitsEncryptor(SafeRightsManagementHandle boundLicenseHandle, string right,
            uint auxLibrary, string auxPlugin, out SafeRightsManagementHandle encryptorHandle)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMCreateEnablingBitsEncryptor");
            encryptorHandle = default;
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMCreateEnablingBitsEncryptor(
            [In] SafeRightsManagementHandle boundLicenseHandle,
            [In, MarshalAs(UnmanagedType.LPWStr)] string right,
            [In, MarshalAs(UnmanagedType.U4)] uint auxLibrary,
            [In, MarshalAs(UnmanagedType.LPWStr)] string auxPlugin,
            [Out] out SafeRightsManagementHandle encryptorHandle);
#endif

#if WPF_XPLAT
        internal static int DRMDecrypt(SafeRightsManagementHandle cryptoProvHandle, uint position, uint inputByteCount,
            byte[] inputBuffer, ref uint outputByteCount, byte[] outputBuffer)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMDecrypt");
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMDecrypt(
            [In] SafeRightsManagementHandle cryptoProvHandle,
            [In, MarshalAs(UnmanagedType.U4)] uint position,
            [In, MarshalAs(UnmanagedType.U4)] uint inputByteCount,
            byte[] inputBuffer,
            [In, Out, MarshalAs(UnmanagedType.U4)] ref uint outputByteCount,
            byte[] outputBuffer);
#endif

#if WPF_XPLAT
        internal static int DRMEncrypt(SafeRightsManagementHandle cryptoProvHandle, uint position, uint inputByteCount,
            byte[] inputBuffer, ref uint outputByteCount, byte[] outputBuffer)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMEncrypt");
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMEncrypt(
            [In] SafeRightsManagementHandle cryptoProvHandle,
            [In, MarshalAs(UnmanagedType.U4)] uint position,
            [In, MarshalAs(UnmanagedType.U4)] uint inputByteCount,
            byte[] inputBuffer,
            [In, Out, MarshalAs(UnmanagedType.U4)] ref uint outputByteCount,
            byte[] outputBuffer);
#endif

#if WPF_XPLAT
        internal static int DRMGetInfo(SafeRightsManagementHandle handle, string attributeType, out uint encodingType,
            ref uint outputByteCount, byte[] outputBuffer)
        {
            VeloraWin32Trace.LogUnimplemented("presentationhostdll!DRMGetInfo");
            encodingType = default;
            return default;
        }
#else
#if PRESENTATION_HOST_DLL
        [DllImport(ExternDll.PresentationHostDll, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
#else
        [DllImport(ExternDll.MsDrm,SetLastError = false,CharSet = CharSet.Unicode,CallingConvention =
CallingConvention.StdCall)]
#endif
        internal static extern int DRMGetInfo(
            [In] SafeRightsManagementHandle handle,
            [In, MarshalAs(UnmanagedType.LPWStr)] string attributeType,
            [Out, MarshalAs(UnmanagedType.U4)] out uint encodingType,
            [In, Out, MarshalAs(UnmanagedType.U4)] ref uint outputByteCount,
            byte[] outputBuffer);
#endif

#if WPF_XPLAT
        internal static int DRMGetApplicationSpecificData(SafeRightsManagementPubHandle issuanceLicenseHandle,
            uint index, ref uint nameLength, StringBuilder name, ref uint valueLength, StringBuilder value)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetApplicationSpecificData");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetApplicationSpecificData(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, MarshalAs(UnmanagedType.U4)] uint index,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint nameLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder name,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint valueLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder value);
#endif

#if WPF_XPLAT
        internal static int DRMSetApplicationSpecificData(SafeRightsManagementPubHandle issuanceLicenseHandle,
            bool flagDelete, string name, string value)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMSetApplicationSpecificData");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMSetApplicationSpecificData(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, MarshalAs(UnmanagedType.Bool)] bool flagDelete,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string name,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string value);
#endif


#if WPF_XPLAT
        internal static int DRMGetIntervalTime(SafeRightsManagementPubHandle issuanceLicenseHandle, ref uint days)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetIntervalTime");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetIntervalTime(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint days);
#endif

#if WPF_XPLAT
        internal static int DRMSetIntervalTime(SafeRightsManagementPubHandle issuanceLicenseHandle, uint days)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMSetIntervalTime");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMSetIntervalTime(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, MarshalAs(UnmanagedType.U4)] uint days);
#endif


#if WPF_XPLAT
        internal static int DRMGetRevocationPoint(SafeRightsManagementPubHandle issuanceLicenseHandle,
            ref uint idLength, StringBuilder id, ref uint idTypeLength, StringBuilder idType, ref uint urlLength,
            StringBuilder url, SystemTime frequency, ref uint nameLength, StringBuilder name, ref uint publicKeyLength,
            StringBuilder publicKey)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMGetRevocationPoint");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMGetRevocationPoint(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint idLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder id,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint idTypeLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder idType,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint urlLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder url,
                        [MarshalAs(UnmanagedType.LPStruct)] SystemTime frequency,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint nameLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder name,
                        [In, Out, MarshalAs(UnmanagedType.U4)] ref uint publicKeyLength,
                        [MarshalAs(UnmanagedType.LPWStr)] StringBuilder publicKey);
#endif

#if WPF_XPLAT
        internal static int DRMSetRevocationPoint(SafeRightsManagementPubHandle issuanceLicenseHandle, bool flagDelete,
            string id, string idType, string url, SystemTime frequency, string name, string publicKey)
        {
            VeloraWin32Trace.LogUnimplemented("msdrm!DRMSetRevocationPoint");
            return default;
        }
#else
        [DllImport(ExternDll.MsDrm, SetLastError = false, CharSet = CharSet.Unicode, CallingConvention =
 CallingConvention.StdCall)]
        internal static extern int DRMSetRevocationPoint(
                        [In] SafeRightsManagementPubHandle issuanceLicenseHandle,
                        [In, MarshalAs(UnmanagedType.Bool)] bool flagDelete,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string id,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string idType,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string url,
                        [In, MarshalAs(UnmanagedType.LPStruct)] SystemTime frequency,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string name,
                        [In, MarshalAs(UnmanagedType.LPWStr)] string publicKey);
#endif
    }
}