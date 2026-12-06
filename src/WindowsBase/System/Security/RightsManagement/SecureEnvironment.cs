// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using MS.Internal;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

public class SecureEnvironment : IDisposable
{
    private readonly string _applicationManifest;

    private readonly ContentUser _user;
    private ClientSession _clientSession; // if null we are disposed

    private SecureEnvironment(string applicationManifest,
        ContentUser user,
        ClientSession clientSession)
    {
        Invariant.Assert(applicationManifest != null);
        Invariant.Assert(user != null);
        Invariant.Assert(clientSession != null);

        _user = user;
        _applicationManifest = applicationManifest;
        _clientSession = clientSession;
    }

    public ContentUser User
    {
        get
        {
            CheckDisposed();
            return _user;
        }
    }

    public string ApplicationManifest
    {
        get
        {
            CheckDisposed();
            return _applicationManifest;
        }
    }

    internal ClientSession ClientSession
    {
        get
        {
            Invariant.Assert(_clientSession != null);

            return _clientSession;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    public static SecureEnvironment Create(string applicationManifest,
        ContentUser user)
    {
        return CriticalCreate(applicationManifest, user);
    }


    public static SecureEnvironment Create(string applicationManifest,
        AuthenticationType authentication,
        UserActivationMode userActivationMode)
    {
        return CriticalCreate(applicationManifest,
            authentication,
            userActivationMode);
    }

    public static bool IsUserActivated(ContentUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        // we only let specifically identified users to be used here  
        if (user.AuthenticationType is not AuthenticationType.Windows and
            not AuthenticationType.Passport)
            throw new ArgumentOutOfRangeException(nameof(user), SR.OnlyPassportOrWindowsAuthenticatedUsersAreAllowed);

        using ClientSession userClientSession = new(user);
        // if machine activation is not present we can return false right away             
        return userClientSession.IsMachineActivated() && userClientSession.IsUserActivated();
    }

    public static void RemoveActivatedUser(ContentUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        // we only let specifically identifyed users to be used here  
        if (user.AuthenticationType is not AuthenticationType.Windows and
            not AuthenticationType.Passport)
            throw new ArgumentOutOfRangeException(nameof(user), SR.OnlyPassportOrWindowsAuthenticatedUsersAreAllowed);

        // Generic client session to enumerate user certificates 
        using ClientSession userClientSession = new(user);
        // Remove Licensor certificastes first 
        var userClientLicensorCertificateIds =
            userClientSession.EnumerateUsersCertificateIds(user, EnumerateLicenseFlags.ClientLicensor);

        // and now we can remove certificates that have been enumerated 
        foreach (var licenseId in userClientLicensorCertificateIds) userClientSession.DeleteLicense(licenseId);

        // Remove User's identity certificastes second 
        var userGroupIdentityCertificateIds =
            userClientSession.EnumerateUsersCertificateIds(user, EnumerateLicenseFlags.GroupIdentity);

        // and now we can remove certificates that have been enumerated 
        foreach (var licenseId in userGroupIdentityCertificateIds) userClientSession.DeleteLicense(licenseId);
    }

    public static ReadOnlyCollection<ContentUser> GetActivatedUsers()
    {
        //build user with the default authentication type and a default name 
        // neither name not authentication type is important in this case 
        //ContentUser tempUser = new ContentUser(_defaultUserName, AuthenticationType.Windows);

        // Generic client session to enumerate user certificates 
        using var genericClientSession =
            ClientSession.DefaultUserClientSession(AuthenticationType.Windows);
        List<ContentUser> userList = new();

        // if machine activation is not present we can return empty list right away             
        if (genericClientSession.IsMachineActivated())
        {
            var index = 0;
            while (true)
            {
                // we get a string which can be parsed to get the ID and type 
                var userCertificate = genericClientSession.EnumerateLicense(EnumerateLicenseFlags.GroupIdentity, index);

                if (userCertificate == null)
                    break;

                // we need to parse the information out of the string 
                var user = ClientSession.ExtractUserFromCertificateChain(userCertificate);

                // User specific client session to check it's status 
                using (ClientSession userClientSession = new(user))
                {
                    if (userClientSession.IsUserActivated()) userList.Add(user);
                }

                index++;
            }
        }

        return new ReadOnlyCollection<ContentUser>(userList);
    }

    protected virtual void Dispose(bool disposing)
    {
        try
        {
            if (disposing && _clientSession != null) _clientSession.Dispose();
        }
        finally
        {
            _clientSession = null;
        }
    }

    private static SecureEnvironment CriticalCreate(string applicationManifest, ContentUser user)
    {
        ArgumentNullException.ThrowIfNull(applicationManifest);
        ArgumentNullException.ThrowIfNull(user);

        // we only let specifically identifyed users to be used here  
        if (user.AuthenticationType is not AuthenticationType.Windows and
            not AuthenticationType.Passport)
            throw new ArgumentOutOfRangeException(nameof(user));

        if (!IsUserActivated(user))
            throw new RightsManagementException(RightsManagementFailureCode.NeedsGroupIdentityActivation);

        ClientSession clientSession = new(user);

        try
        {
            clientSession.BuildSecureEnvironment(applicationManifest);

            return new SecureEnvironment(applicationManifest, user, clientSession);
        }
        catch
        {
            clientSession.Dispose();
            throw;
        }
    }

    private static SecureEnvironment CriticalCreate(
        string applicationManifest,
        AuthenticationType authentication,
        UserActivationMode userActivationMode)
    {
        ArgumentNullException.ThrowIfNull(applicationManifest);

        if (authentication is not AuthenticationType.Windows and
            not AuthenticationType.Passport)
            throw new ArgumentOutOfRangeException(nameof(authentication));

        if (userActivationMode is not UserActivationMode.Permanent and
            not UserActivationMode.Temporary)
            throw new ArgumentOutOfRangeException(nameof(userActivationMode));

        //build user with the given authnetication type and a default name 
        // only authentication type is critical in this case 
        ContentUser user;

        using (var tempClientSession =
               ClientSession.DefaultUserClientSession(authentication))
        {
            //Activate Machine if neccessary
            if (!tempClientSession.IsMachineActivated())
                // activate Machine
                tempClientSession.ActivateMachine(authentication);

            //Activate User (we will force start activation at this point)
            // at this point we should have a real user name 
            user = tempClientSession.ActivateUser(authentication, userActivationMode);
        }

        Debug.Assert(IsUserActivated(user));

        ClientSession clientSession = new(user, userActivationMode);

        try
        {
            try
            {
                // make sure we have a Client Licensor Certificate 
                clientSession.AcquireClientLicensorCertificate();
            }
            catch (RightsManagementException)
            {
                // In case of the RightsMnaagement exception we are willing to proceed
                // as ClientLicensorCertificate only required for publishing not for consumption 
                // and therefore it is optional to have one.
            }

            clientSession.BuildSecureEnvironment(applicationManifest);

            return new SecureEnvironment(applicationManifest, user, clientSession);
        }
        catch
        {
            clientSession.Dispose();
            throw;
        }
    }

    private void CheckDisposed()
    {
        ObjectDisposedException.ThrowIf(_clientSession == null, typeof(SecureEnvironment));
    }
}