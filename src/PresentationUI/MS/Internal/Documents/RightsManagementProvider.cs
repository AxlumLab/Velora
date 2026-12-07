// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Packaging;
using System.Security.RightsManagement;

using MS.Internal.Documents.Application;

using Microsoft.Win32;

using SR = System.Windows.TrustUI.SR;

namespace MS.Internal.Documents
{
    internal class RightsManagementProvider : IRightsManagementProvider, IDisposable
{
    #region Constructors
    //--------------------------------------------------------------------------
    //  Constructors
    //--------------------------------------------------------------------------

    public RightsManagementProvider(EncryptedPackageEnvelope encryptedPackage)
    {
        _encryptedPackageEnvelope = encryptedPackage;
    }

    #endregion Constructors

    #region IRightsManagementProvider
    //--------------------------------------------------------------------------
    // IRightsManagementProvider
    //--------------------------------------------------------------------------

    bool IRightsManagementProvider.IsProtected
    {
        get
        {
            InitializeMembers();

            return (CurrentPublishLicense != null);
        }
    }

    RightsManagementLicense IRightsManagementProvider.CurrentUseLicense
    {
        get { return _rmUseLicense; }
    }

    PublishLicense IRightsManagementProvider.CurrentPublishLicense
    {
        get
        {
            return _currentPublishLicense;
        }

        set
        {
            _currentPublishLicense = value;

            // Invalidate the saved use license and grants
            _useLicense = null;
            _rmUseLicense = null;
        }
    }

    RightsManagementUser IRightsManagementProvider.CurrentUser
    {
        get { return _user; }
    }

    void IRightsManagementProvider.InitializeEnvironment(EnrollmentAccountType accountType)
    {
        InitializeMembers();

        CleanUpSecureEnvironment();

        try
        {
            AuthenticationType authType;
            UserActivationMode userActMode;

            switch (accountType)
            {
                case (EnrollmentAccountType.Network):
                    {
                        authType = AuthenticationType.Windows;
                        userActMode = UserActivationMode.Permanent;
                        break;
                    }
                case (EnrollmentAccountType.Temporary):
                    {
                        authType = AuthenticationType.Windows;
                        userActMode = UserActivationMode.Temporary;
                        break;
                    }
                case (EnrollmentAccountType.NET):
                    {
                        authType = AuthenticationType.Passport;
                        userActMode = UserActivationMode.Permanent;
                        break;
                    }
                default:
                    {
                        throw new NotSupportedException();
                    }
            }

            _secureEnvironment = SecureEnvironment.Create(
                                                                GetApplicationManifest(),
                                                                authType,
                                                                userActMode);
        }
        // If the secure environment initialization fails, or the AccountType is
        // set incorrectly, we need to clean out the SecureEnvironment.
        catch
        {
            CleanUpSecureEnvironment();

            throw;
        }

        Trace.SafeWrite(
            Trace.Rights,
            "SecureEnvironment was initialized as part of enrollment.");

        SetUserFromSecureEnvironment();
    }
    void IRightsManagementProvider.InitializeEnvironment(RightsManagementUser user)
    {
        InitializeMembers();
        CleanUpSecureEnvironment();

        _secureEnvironment = SecureEnvironment.Create(
                                                            GetApplicationManifest(),
                                                            user);

        Trace.SafeWriteIf(
            (_secureEnvironment != null),
            Trace.Rights,
            "SecureEnvironment was initialized for a specific user.");

        SetUserFromSecureEnvironment();
    }

    bool IRightsManagementProvider.LoadUseLicense()
    {
        if (!IsProtected)
        {
            throw new InvalidOperationException(
                SR.RMProviderExceptionNoPackageToDecrypt);
        }

        UseLicense useLicense;

        useLicense = _encryptedPackageEnvelope
                .RightsManagementInformation.LoadUseLicense(_user);

        if (useLicense != null)
        {
            Trace.SafeWrite(Trace.Rights, "Existing use license was found.");
            _useLicense = useLicense;
        }

        return (useLicense != null);
    }

    bool IRightsManagementProvider.AcquireUseLicense()
    {
        if (!IsProtected)
        {
            throw new InvalidOperationException(
                SR.RMProviderExceptionNoPackageToDecrypt);
        }

        UseLicense useLicense = null;
        RightsManagementException rmException = null;

        try
        {
            useLicense = CurrentPublishLicense.AcquireUseLicense(_secureEnvironment);
        }
        catch(RightsManagementException e)
        {
            rmException = e;
        }

        if (useLicense != null)
        {
            Trace.SafeWrite(Trace.Rights, "A new use license was acquired.");

            _useLicense = useLicense;
        }
        else
        {
            Trace.SafeWrite(
                Trace.Rights,
                "New use license acquisition failed: {0}",
                rmException.Message);
        }

        return (useLicense != null);
    }

    void IRightsManagementProvider.SaveUseLicense(EncryptedPackageEnvelope package)
    {
        if (!IsProtected)
        {
            throw new InvalidOperationException(
                SR.RMProviderExceptionNoPackageToDecrypt);
        }

        if (_useLicense == null)
        {
            throw new InvalidOperationException(
                SR.RMProviderExceptionNoUseLicense);
        }

        if (AllowLicenseCaching)
        {
            Trace.SafeWrite(Trace.Rights, "Writing Use License to package.");

            // Attempt to write the acquired license back to the package
            if (package.FileOpenAccess != FileAccess.Read)
            {
                package.RightsManagementInformation.
                    SaveUseLicense(_user, _useLicense);
            }
        }
        else
        {
            Trace.SafeWrite(Trace.Rights, "NOLICCACHE is set, not writing Use License to package.");
        }
    }

    void IRightsManagementProvider.BindUseLicense()
    {
        if (!IsProtected)
        {
            throw new InvalidOperationException(
                SR.RMProviderExceptionNoPackageToDecrypt);
        }

        if (_useLicense == null)
        {
            throw new InvalidOperationException(
                SR.RMProviderExceptionNoUseLicense);
        }

        // If a CryptoProvider is already set in the EncryptedPackageEnvelope,
        // we can't set it again. As a result we should use the existing one if
        // possible.

        CryptoProvider cryptoProvider = null;
        ReadOnlyCollection<ContentGrant> grants = null;

        cryptoProvider =
            _encryptedPackageEnvelope.RightsManagementInformation.CryptoProvider;

        if (cryptoProvider != null)
        {
            grants = cryptoProvider.BoundGrants;
        }

        // If there is no CryptoProvider set in the envelope, we need to create
        // one and associate it with the envelope now

        if (cryptoProvider == null)
        {
            cryptoProvider = GenerateCryptoProvider();

            grants = cryptoProvider.BoundGrants;

            _encryptedPackageEnvelope.RightsManagementInformation.CryptoProvider =
                cryptoProvider;
        }

        // Create our RM license object using the grants retrieved from the
        // CryptoProvider

        Invariant.Assert(
            grants != null,
            "CryptoProvider had no bound grants.");

        _rmUseLicense = ConvertGrantList(_user, grants);

        // If possible use the CryptoProvider to decrypt the publish license

        if (HasPermission(
            _rmUseLicense, RightsManagementPermissions.AllowOwner))
        {
            _unsignedPublishLicense =
                CurrentPublishLicense.DecryptUnsignedPublishLicense(
                    cryptoProvider);

            Trace.SafeWrite(
                Trace.Rights, "Publish license was decrypted.");
        }
    }

    ReadOnlyCollection<RightsManagementUser> IRightsManagementProvider.GetAvailableCredentials()
    {
        ReadOnlyCollection<ContentUser> users;

        users = SecureEnvironment.GetActivatedUsers();

        List<RightsManagementUser> rmUsers =
            new List<RightsManagementUser>(users.Count);

        foreach (ContentUser user in users)
        {
            rmUsers.Add(RightsManagementUser.CreateUser(user));
        }

        return new ReadOnlyCollection<RightsManagementUser>(rmUsers);
    }

    RightsManagementUser IRightsManagementProvider.GetDefaultCredentials()
    {
        RightsManagementUser defaultUser = null;

        string defaultUserName = null;
        int defaultAccountType = -1;  //invalid account

        ReadOnlyCollection<RightsManagementUser> users =
            ((IRightsManagementProvider)this).GetAvailableCredentials();

        using (RegistryKey defaultRMKey = Registry.CurrentUser.OpenSubKey(
            _registryLocationForDefaultUser))
        {
            if (defaultRMKey != null)
            {
                // Get account name and validate it as a string.
                object keyValue = defaultRMKey.GetValue(_registryValueNameForAccountName);
                if ((keyValue != null) &&
                    (defaultRMKey.GetValueKind(_registryValueNameForAccountName) == RegistryValueKind.String))
                {
                    defaultUserName = (string)keyValue;
                }
                // Get account type and validate it as an int.
                keyValue = defaultRMKey.GetValue(_registryValueNameForAccountType);
                if ((keyValue != null) &&
                    (defaultRMKey.GetValueKind(_registryValueNameForAccountType) == RegistryValueKind.DWord))
                {
                    defaultAccountType = (int)keyValue;
                }
            }
        }

        //lets match up the user/type string with an actual avalable user
        if ((users.Count > 0) && (defaultUserName != null))
        {
            RightsManagementUser user = RightsManagementUser.CreateUser(
                defaultUserName,
                (AuthenticationType)defaultAccountType);

            int index = users.IndexOf(user);

            //Did we find the new default user in our Available users?
            if (index != -1)
            {
                defaultUser = users[index];
            }
        }

        if ((defaultUser == null) && (users.Count > 0))
        {
            //If we get here then default doesn't match any available users.
            //Select first user as default.
            defaultUser = users[0];
        }

        return defaultUser;
    }

    void IRightsManagementProvider.SetDefaultCredentials(RightsManagementUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        //Get AvailableCreds list so we can match new default user.
        ReadOnlyCollection<RightsManagementUser> users =
            ((IRightsManagementProvider)this).GetAvailableCredentials();

        int index = users.IndexOf(user);

        //Did we find the new default user in our Available users?
        //If not, doesn't save to registry.
        if (index != -1)
        {
            string defaultUserName = users[index].Name;
            int defaultAccountType = (int)users[index].AuthenticationType;

            using (RegistryKey defaultRMKey = Registry.CurrentUser.CreateSubKey(
                _registryLocationForDefaultUser))
            {
                if (defaultRMKey != null)
                {
                    defaultRMKey.SetValue(
                        _registryValueNameForAccountName, defaultUserName);
                    defaultRMKey.SetValue(
                        _registryValueNameForAccountType, defaultAccountType);
                }
            }
        }
    }

    void IRightsManagementProvider.RemoveCredentials(RightsManagementUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        SecureEnvironment.RemoveActivatedUser(user);
    }

    IDictionary<RightsManagementUser, RightsManagementLicense>
    IRightsManagementProvider.GetAllAccessRights()
    {
        if (IsProtected &&
            _rightsDictionary == null &&
            _rmUseLicense != null &&
            _rmUseLicense.HasPermission(RightsManagementPermissions.AllowOwner) &&
            _unsignedPublishLicense != null)
        {
            UnsignedPublishLicense unsignedLicense = _unsignedPublishLicense;

            IDictionary<RightsManagementUser, IList<ContentGrant>> grantDictionary =
                new Dictionary<RightsManagementUser, IList<ContentGrant>>();

            // Add all the grants from the unsigned license to the dictionary
            foreach (ContentGrant grant in GetGrantsFromUnsignedLicense(unsignedLicense))
            {
                ContentUser contentUser = null;

                contentUser = grant.User;

                RightsManagementUser user =
                    RightsManagementUser.CreateUser(contentUser);

                if (!grantDictionary.ContainsKey(user))
                {
                    grantDictionary[user] = new List<ContentGrant>();
                }

                grantDictionary[user].Add(grant);
            }

            ContentUser contentUserOwner = null;

            contentUserOwner = unsignedLicense.Owner;

            RightsManagementUser owner =
                RightsManagementUser.CreateUser(contentUserOwner);

            // Add a grant for the owner of the document to the dictionary
            if (!grantDictionary.ContainsKey(owner))
            {
                grantDictionary[owner] = new List<ContentGrant>(1);
            }

            ContentGrant ownerGrant =
                CreateGrant(
                    owner,
                    ContentRight.Owner,
                    DateTime.MinValue,
                    DateTime.MaxValue);

            grantDictionary[owner].Add(ownerGrant);

            // Convert the grant dictionary to a dictionary of licenses
            IDictionary<RightsManagementUser, RightsManagementLicense> dictionary =
                new Dictionary<RightsManagementUser, RightsManagementLicense>(
                    grantDictionary.Count);

            foreach (RightsManagementUser user in grantDictionary.Keys)
            {
                RightsManagementLicense currentLicense =
                    ConvertGrantList(user, grantDictionary[user]);

                dictionary[user] = currentLicense;
            }

            _rightsDictionary =
                (IDictionary<RightsManagementUser, RightsManagementLicense>)dictionary;
        }

        return _rightsDictionary;
    }

    Stream IRightsManagementProvider.DecryptPackage()
    {
        if (_encryptedPackageEnvelope == null)
        {
            throw new InvalidOperationException(
                SR.RMProviderExceptionNoPackageToDecrypt);
        }

        Stream result;

        Trace.SafeWrite(Trace.Rights, "Decrypting the document.");

        result = _encryptedPackageEnvelope.GetPackageStream();

        return result;
    }

    EncryptedPackageEnvelope IRightsManagementProvider.EncryptPackage(Stream ciphered)
    {
        // If the publish license is to not encrypt, return null
        if (CurrentPublishLicense == null)
        {
            return null;
        }

        // If the user doesn't have rights to encrypt data, we also should not
        // attempt to create an EncryptedPackageEnvelope, since we could never
        // write to it

        RightsManagementLicense currentUseLicense =
            ((IRightsManagementProvider)this).CurrentUseLicense;
        if (currentUseLicense != null &&
            !HasPermission(currentUseLicense, RightsManagementPermissions.AllowEdit))
        {
            return null;
        }

        CryptoProvider cp = GenerateCryptoProvider();
        EncryptedPackageEnvelope result = null;

        result = EncryptedPackageEnvelope.Create(
            ciphered,
            CurrentPublishLicense,
            cp);

        // Always save the use license back into any new RM protected document
        if (result != null)
        {
            ((IRightsManagementProvider)this).SaveUseLicense(result);
        }

        return result;
    }

    void IRightsManagementProvider.GenerateUnsignedPublishLicense(
        IList<RightsManagementLicense> licenses)
    {
        ArgumentNullException.ThrowIfNull(licenses);

        // If the document is already protected, only owners can republish it
        // with different permissions
        if (IsProtected && !HasPermission(
            _rmUseLicense, RightsManagementPermissions.AllowOwner))
        {
            throw new InvalidOperationException(
                SR.RMProviderExceptionNotOwnerOfDocument);
        }

        Trace.SafeWrite(
            Trace.Rights, "Creating a publish license for the document.");

        //
        // Create the unsigned publish license
        //

        UnsignedPublishLicense unsignedPublishLicense = null;

        unsignedPublishLicense = new UnsignedPublishLicense();

        ICollection<ContentGrant> licenseGrants =
            GetGrantsFromUnsignedLicense(unsignedPublishLicense);

        //
        // Retrieve the referral information from the first license
        //

        string referralInfoName = string.Empty;
        Uri referralInfoUri = null;

        if (licenses.Count > 0)
        {
            referralInfoName = licenses[0].ReferralInfoName;
            referralInfoUri = licenses[0].ReferralInfoUri;
        }

        //
        // Generate grants from the licenses passed in
        //

        Dictionary<RightsManagementUser, RightsManagementLicense> rights =
            new Dictionary<RightsManagementUser, RightsManagementLicense>();

        // Look through each license passed in and generate grants from it
        foreach (RightsManagementLicense rmLicense in licenses)
        {
            // If the user has not already been granted rights, add the grants
            // given to the user to the grants dictionary and the grant list
            if (!rights.ContainsKey(rmLicense.LicensedUser))
            {
                rights[rmLicense.LicensedUser] = rmLicense;

                IList<ContentGrant> grantList = GetGrantsFromLicense(rmLicense);

                foreach (ContentGrant grant in grantList)
                {
                    licenseGrants.Add(grant);
                }
            }
        }

        // If the current user was not specified as an owner, add the user to
        // the rights dictionary and grant the user admin privileges forever
        if (!rights.ContainsKey(_user))
        {
            ContentGrant ownerGrant =
                CreateGrant(
                    _user,
                    ContentRight.Owner,
                    DateTime.MinValue,
                    DateTime.MaxValue);

            // Add the grant to the unsigned publish license
            licenseGrants.Add(ownerGrant);

            // Add the grant to the rights dictionary
            IList<ContentGrant> grantList = new List<ContentGrant>();
            grantList.Add(ownerGrant);
            rights[_user] = ConvertGrantList(_user, grantList);
        }

        //
        // Set up remaining properties of the unsigned publish license
        //

        unsignedPublishLicense.Owner = _user;

        unsignedPublishLicense.ReferralInfoName = referralInfoName;
        unsignedPublishLicense.ReferralInfoUri = referralInfoUri;

        //
        // Save temporary unsigned license and rights dictionary for signing
        //

        _temporaryRightsDictionary = rights;
        _temporaryUnsignedPublishLicense = unsignedPublishLicense;
    }

    void IRightsManagementProvider.GenerateUnsignedPublishLicense(string template)
    {
        if (string.IsNullOrEmpty(template))
        {
            throw new NullReferenceException("template");
        }

        UnsignedPublishLicense unsignedPublishLicense = null;
        // Create the license from the template.
        unsignedPublishLicense = new UnsignedPublishLicense(template);

        // Get who is currently listed as the owner of the document in the
        // publish license
        ContentUser currentOwnerFromLicense = null;
        currentOwnerFromLicense = unsignedPublishLicense.Owner;

        RightsManagementUser currentOwner = null;

        if (currentOwnerFromLicense != null)
        {
            currentOwner = RightsManagementUser.CreateUser(
                currentOwnerFromLicense);
        }

        // If the listed owner is not the current user, change the listed owner
        // and ensure that the old owner still maintains owner rights on the
        // document
        if (!_user.Equals(currentOwner))
        {
            ContentGrant currentOwnerGrant = null;

            if (currentOwner != null)
            {
                currentOwnerGrant = CreateGrant(
                    currentOwner,
                    ContentRight.Owner,
                    DateTime.MinValue,
                    DateTime.MaxValue);
            }

            unsignedPublishLicense.Owner = _user;

            if (currentOwnerGrant != null)
            {
                unsignedPublishLicense.Grants.Add(currentOwnerGrant);
            }
        }

        // Assign the new publish license.
        _temporaryRightsDictionary = null;
        _temporaryUnsignedPublishLicense = unsignedPublishLicense;
    }

    void IRightsManagementProvider.SignPublishLicense()
    {
        // If the document is already protected, only owners can republish it
        if (IsProtected &&
            !HasPermission(_rmUseLicense,
                           RightsManagementPermissions.AllowOwner))
        {
            throw new InvalidOperationException(
                SR.RMProviderExceptionNotOwnerOfDocument);
        }

        UseLicense useLicense;

        Trace.SafeWrite(
            Trace.Rights, "Signing the publish license for the document.");

        CurrentPublishLicense =
            _temporaryUnsignedPublishLicense.Sign(
                _secureEnvironment, out useLicense);

        _useLicense = useLicense;

        // Copy and clear temporary values
        _unsignedPublishLicense = _temporaryUnsignedPublishLicense;
        _rightsDictionary = _temporaryRightsDictionary;
        _temporaryUnsignedPublishLicense = null;
        _temporaryRightsDictionary = null;

        // If the RightsDictionary exists then set use license.
        if (_rightsDictionary != null)
        {
            _rmUseLicense = _rightsDictionary[_user];
        }
        else
        {
            // Since the RightsDictionary doesn't exist (most likely because we're using
            // a template), generate the owner data.
            List<ContentGrant> grantList = new List<ContentGrant>();
            grantList.Add(CreateGrant(_user, ContentRight.Owner, DateTime.MinValue, DateTime.MaxValue));
            _rmUseLicense = ConvertGrantList(_user, grantList);
        }
    }

    void IRightsManagementProvider.SaveCurrentLicenses()
    {
        // Save the current publish license and use licenses for rollback
        _lastSavedPublishLicense = _currentPublishLicense;
        _lastSavedRMUseLicense = _rmUseLicense;
        _lastSavedUseLicense = _useLicense;
        _lastSavedRightsDictionary = _rightsDictionary;
    }

    void IRightsManagementProvider.RevertToSavedLicenses()
    {
        CurrentPublishLicense = _lastSavedPublishLicense;
        _useLicense = _lastSavedUseLicense;
        _rmUseLicense = _lastSavedRMUseLicense;
        _rightsDictionary = _lastSavedRightsDictionary;

        _lastSavedPublishLicense = null;
        _lastSavedUseLicense = null;
        _lastSavedRMUseLicense = null;
        _lastSavedRightsDictionary = null;
    }

    void IRightsManagementProvider.SetEncryptedPackage(EncryptedPackageEnvelope newPackage, out bool publishLicenseChanged)
    {
        PublishLicense savedPublishLicense = null;
        UseLicense savedUseLicense = null;
        RightsManagementLicense savedRMLicense = null;

        // Save the current set of licenses. In case the publish license in the
        // new encrypted package envelope is the same, these will be restored.
        if (_publishLicenseFromEnvelope != null)
        {
            savedPublishLicense = _publishLicenseFromEnvelope;
            savedUseLicense = _useLicense;
            savedRMLicense = _rmUseLicense;
        }

        _encryptedPackageEnvelope = newPackage;
        _publishLicenseFromEnvelope = null;
        CurrentPublishLicense = null;

        InitializeMembers();

        publishLicenseChanged = true;

        // If both publish licenses are non-null, compare them
        if (savedPublishLicense != null &&
            _publishLicenseFromEnvelope != null)
        {
            string serializedSavedPublishLicense = string.Empty;
            string serializedNewPublishLicense = string.Empty;

            serializedSavedPublishLicense = savedPublishLicense.ToString();
            serializedNewPublishLicense = _publishLicenseFromEnvelope.ToString();

            publishLicenseChanged = !string.Equals(
                serializedSavedPublishLicense,
                serializedNewPublishLicense,
                StringComparison.Ordinal);
        }
        // If both publish licenses are null, that means the document wasn't
        // protected before and still isn't protected, so the publish license
        // hasn't changed.
        else if (savedPublishLicense == null &&
                 _publishLicenseFromEnvelope == null)
        {
            publishLicenseChanged = false;
        }

        if (IsProtected && !publishLicenseChanged)
        {
            // If the publish license hasn't changed, restore the saved use
            // license and generate a new CryptoProvider from it.

            _useLicense = savedUseLicense;
            _rmUseLicense = savedRMLicense;

            CryptoProvider cryptoProvider = GenerateCryptoProvider();

            _encryptedPackageEnvelope.RightsManagementInformation.CryptoProvider =
                cryptoProvider;
        }

        // Since the encrypted package envelope has been changed, the last saved
        // licenses aren't applicable any more.
        _lastSavedPublishLicense = null;
        _lastSavedUseLicense = null;
        _lastSavedRMUseLicense = null;
        _lastSavedRightsDictionary = null;

        Trace.SafeWrite(
            Trace.Rights,
            "SetEncryptedPackage called. publishLicenseChanged: {0}",
            publishLicenseChanged);
    }

    #endregion IRightsManagementProvider

    #region IDisposable Members
    //--------------------------------------------------------------------------
    // IDisposable Members
    //--------------------------------------------------------------------------

    public void Dispose()
    {
        if (_cryptoProviders != null)
        {
            foreach (CryptoProvider cryptoProvider in _cryptoProviders)
            {
                cryptoProvider.Dispose();
            }

            _cryptoProviders = null;
        }

        CleanUpSecureEnvironment();

        GC.SuppressFinalize(this);
    }

    #endregion IDisposable Members

    #region Private Methods
    //--------------------------------------------------------------------------
    // Private Methods
    //--------------------------------------------------------------------------

    ~RightsManagementProvider()
    {
        Dispose();
    }

    private CryptoProvider GenerateCryptoProvider()
    {
        CryptoProvider cryptoProvider = null;

        cryptoProvider = _useLicense.Bind(_secureEnvironment);

        Trace.SafeWrite(
            Trace.Rights, "The CryptoProvider was initialized.");

        // Add a reference to the CryptoProvider to the list of CryptoProviders
        // for disposal
        if (cryptoProvider != null)
        {
            if (_cryptoProviders == null)
            {
                IList<CryptoProvider> cryptoProviders = new List<CryptoProvider>();
                _cryptoProviders = cryptoProviders;
            }

            _cryptoProviders.Add(cryptoProvider);
        }

        return cryptoProvider;
    }

    private static bool HasPermission(
        RightsManagementLicense license, RightsManagementPermissions permission)
    {
        return license.HasPermission(permission);
    }

    private void AddReferralInfo(RightsManagementLicense rmLicense)
    {
        // If there is no publish license yet there is no information to add
        if (CurrentPublishLicense == null)
        {
            return;
        }

        rmLicense.ReferralInfoName = CurrentPublishLicense.ReferralInfoName;
        rmLicense.ReferralInfoUri = CurrentPublishLicense.ReferralInfoUri;
    }

    private RightsManagementLicense ConvertGrantList(
        RightsManagementUser user,
        IList<ContentGrant> grantList)
    {
            RightsManagementLicense rmLicense = new RightsManagementLicense
            {
                LicensedUser = user,
                LicensePermissions = RightsManagementPermissions.AllowNothing,
                ValidFrom = DateTime.MinValue,
                ValidUntil = DateTime.MaxValue
            };

            AddReferralInfo(rmLicense);

        if (grantList != null)
        {
            bool canSign = false;

            DateTime validFrom = DateTime.MinValue;
            DateTime validUntil = DateTime.MaxValue;

            foreach (ContentGrant grant in grantList)
            {
                ContentRight right;

                right = grant.Right;

                if (grant.ValidFrom > validFrom)
                {
                    validFrom = grant.ValidFrom;
                }

                if (grant.ValidUntil < validUntil)
                {
                    validUntil = grant.ValidUntil;
                }

                switch (right)
                {
                    // Translate each grant into a Mongoose permission

                    case ContentRight.View:
                        rmLicense.AddPermission(
                            RightsManagementPermissions.AllowView);
                        break;

                    case ContentRight.Print:
                        rmLicense.AddPermission(
                            RightsManagementPermissions.AllowPrint);
                        break;

                    case ContentRight.Extract:
                        rmLicense.AddPermission(
                            RightsManagementPermissions.AllowCopy);
                        break;

                    case ContentRight.Owner:
                        rmLicense.AddPermission(
                            RightsManagementPermissions.AllowOwner);
                        break;

                    // The Edit grant can mean two things:
                    //
                    //  1) Without any other grants, it means basically nothing
                    //     since Mongoose doesn't support editing documents.
                    //  2) In conjunction with the Sign grant, it means that
                    //     the user can sign the document.
                    //
                    // As a result we have to keep track of the edit and sign
                    // grants separately and determine later whether both were
                    // granted before we can allow the user to sign.

                    case ContentRight.Edit:
                        rmLicense.AddPermission(
                           RightsManagementPermissions.AllowEdit);
                        break;

                    case ContentRight.Sign:
                        canSign = true;
                        break;

                    case ContentRight.DocumentEdit:
                        // DocumentEdit is a custom right, that when applied with
                        // Edit, we want to treat as our custom right, Sign.
                        canSign = true;
                        break;
                }
            }

            if (rmLicense.HasPermission(RightsManagementPermissions.AllowEdit) &&
                canSign)
            {
                rmLicense.AddPermission(
                    RightsManagementPermissions.AllowSign);
            }

            rmLicense.ValidFrom = validFrom;
            rmLicense.ValidUntil = validUntil;
        }

        return rmLicense;
    }

    private IList<ContentGrant> GetGrantsFromLicense(
        RightsManagementLicense rmLicense)
    {
        RightsManagementUser user = rmLicense.LicensedUser;

        List<ContentGrant> grants = new List<ContentGrant>();

        // Translate each Mongoose permission into a grant

        if (HasPermission(rmLicense, RightsManagementPermissions.AllowView))
        {
            grants.Add(
                CreateGrant(
                    user,
                    ContentRight.View,
                    rmLicense.ValidFrom,
                    rmLicense.ValidUntil));
        }

        if (HasPermission(rmLicense, RightsManagementPermissions.AllowPrint))
        {
            grants.Add(
                CreateGrant(
                    user,
                    ContentRight.Print,
                    rmLicense.ValidFrom,
                    rmLicense.ValidUntil));
        }

        if (HasPermission(rmLicense, RightsManagementPermissions.AllowCopy))
        {
            grants.Add(
                CreateGrant(
                    user,
                    ContentRight.Extract,
                    rmLicense.ValidFrom,
                    rmLicense.ValidUntil));
        }

        bool editRightGranted = false;

        if (HasPermission(rmLicense, RightsManagementPermissions.AllowEdit))
        {
            grants.Add(
                CreateGrant(
                    user,
                    ContentRight.Edit,
                    rmLicense.ValidFrom,
                    rmLicense.ValidUntil));

            editRightGranted = true;
        }

        if (HasPermission(rmLicense, RightsManagementPermissions.AllowSign))
        {
            // The sign permission translates to the combination of the Edit
            // and Sign grants.  If the user was already granted Edit, there is
            // no need to grant it again.

            if (!editRightGranted)
            {
                grants.Add(
                    CreateGrant(
                        user,
                        ContentRight.Edit,
                        rmLicense.ValidFrom,
                        rmLicense.ValidUntil));
            }

            grants.Add(
                CreateGrant(
                    user,
                    ContentRight.Sign,
                    rmLicense.ValidFrom,
                    rmLicense.ValidUntil));
        }

        if (HasPermission(rmLicense, RightsManagementPermissions.AllowOwner))
        {
            grants.Add(
                CreateGrant(
                    user,
                    ContentRight.Owner,
                    rmLicense.ValidFrom,
                    rmLicense.ValidUntil));
        }

        return grants;
    }

    private void InitializeMembers()
    {
        if (_encryptedPackageEnvelope != null &&
            _publishLicenseFromEnvelope == null)
        {
            RightsManagementInformation rmInfo =
                _encryptedPackageEnvelope.RightsManagementInformation;
            PublishLicense publishLicense = null;

            publishLicense = rmInfo.LoadPublishLicense();

            if (publishLicense == null)
            {
                throw new FileFormatException(
                    SR.RMProviderExceptionNoPublishLicense);
            }

            _publishLicenseFromEnvelope = publishLicense;
            CurrentPublishLicense = publishLicense;
        }
    }

    private void CleanUpSecureEnvironment()
    {
        _secureEnvironment?.Dispose();
        _secureEnvironment = null;
    }

    private void SetUserFromSecureEnvironment()
    {
        _user =
            RightsManagementUser.CreateUser(_secureEnvironment.User);
    }

    private ContentGrant CreateGrant(RightsManagementUser user, ContentRight right, DateTime validFrom, DateTime validUntil)
    {
        return new ContentGrant(user, right, validFrom, validUntil);
    }

    private ICollection<ContentGrant> GetGrantsFromUnsignedLicense(
        UnsignedPublishLicense unsignedLicense)
    {
        ICollection<ContentGrant> grants = null;

        if (unsignedLicense != null)
        {
            grants = unsignedLicense.Grants;
        }

        return grants;
    }

    private string GetApplicationManifest()
    {
        //Get the current Process and MainModule.
        System.Diagnostics.Process currentProcess = System.Diagnostics.Process.GetCurrentProcess();
        //Content of the RM application Manifest
        System.Diagnostics.ProcessModule processModule = currentProcess.MainModule;

        Invariant.Assert(
            processModule != null,
            "Failed to get Process Module");

        string fileName = processModule.FileName;
        string applicationManifest = null;

        //Using exe module path, create path to application manifest file (XPSViewerManifest.xml)
        string applicationManifestFileLocation = Path.Combine(  Path.GetDirectoryName(fileName),
                                                                _applicationManifestFileName);

        // Create an instance of StreamReader to read from a file.
        // The using statement also closes the StreamReader.
        using (StreamReader sr = new StreamReader(applicationManifestFileLocation))
        {
            applicationManifest = sr.ReadToEnd();
        }

        return applicationManifest;
    }

    #endregion Private Methods

    #region Private Properties
    //--------------------------------------------------------------------------
    // Private Properties
    //--------------------------------------------------------------------------

    private bool IsProtected
    {
        get
        {
            return ((IRightsManagementProvider)this).IsProtected;
        }
    }

    private PublishLicense CurrentPublishLicense
    {
        get
        {
            return ((IRightsManagementProvider)this).CurrentPublishLicense;
        }

        set
        {
            ((IRightsManagementProvider)this).CurrentPublishLicense = value;
        }
    }

    private bool AllowLicenseCaching
    {
        get
        {
            bool result = false;

            // If the key pair "NOLICCACHE","1" (in _noLicCacheKeyValuePair) is present
            // in the Use License's ApplicationData, this signifies that license
            // caching should be disabled (and thus we will return false here)
            result =
                !(_useLicense != null &&
                _useLicense.ApplicationData != null &&
                _useLicense.ApplicationData.Contains(_noLicCacheKeyValuePair));

            return result;
        }
    }

        #endregion Private Properties

        #region Private Fields
        //--------------------------------------------------------------------------
        // Private Fields
        //--------------------------------------------------------------------------

        private EncryptedPackageEnvelope _encryptedPackageEnvelope;

        private SecureEnvironment _secureEnvironment;

        private UseLicense _useLicense;

        private UseLicense _lastSavedUseLicense;

        private UnsignedPublishLicense _unsignedPublishLicense;

        private UnsignedPublishLicense _temporaryUnsignedPublishLicense;

        private PublishLicense _publishLicenseFromEnvelope;

        private PublishLicense _currentPublishLicense;

        private PublishLicense _lastSavedPublishLicense;

        private RightsManagementLicense _rmUseLicense;

        private RightsManagementLicense _lastSavedRMUseLicense;

        private RightsManagementUser _user;

        private IDictionary<RightsManagementUser, RightsManagementLicense> _rightsDictionary;

        private IDictionary<RightsManagementUser, RightsManagementLicense> _lastSavedRightsDictionary;

        private IDictionary<RightsManagementUser, RightsManagementLicense> _temporaryRightsDictionary;

        private IList<CryptoProvider> _cryptoProviders;

    //Name of the RM application manifest.
    private const string _applicationManifestFileName = "XPSViewerManifest.xml";

    private const string _registryLocationForDefaultUser =
        @"Software\Microsoft\XPSViewer\";

    private const string _registryBaseForXpsViewer =
        @"HKEY_CURRENT_USER\Software\Microsoft\XPSViewer\";

    private const string _registryValueNameForAccountName = "AccountName";

    private const string _registryValueNameForAccountType = "AccountType";

    private readonly KeyValuePair<string, string> _noLicCacheKeyValuePair =
        new KeyValuePair<string, string>("NOLICCACHE", "1");

    #endregion Private Fields
}
}
