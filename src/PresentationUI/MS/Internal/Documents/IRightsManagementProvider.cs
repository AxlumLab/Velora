// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//    IRightsManagementProvider is interface that defines the DRP's RM API adapter.

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.RightsManagement;
using System.IO;
using System.IO.Packaging;

namespace MS.Internal.Documents
{
    internal interface IRightsManagementProvider
    {

        bool IsProtected
        {
            get;
        }

        RightsManagementLicense CurrentUseLicense
        {
            get;
        }

        PublishLicense CurrentPublishLicense
        {
            get;
            set;
        }

        RightsManagementUser CurrentUser
        {
            get;
        }

        void InitializeEnvironment(EnrollmentAccountType accountType);

        void InitializeEnvironment(RightsManagementUser user);

        bool LoadUseLicense();

        bool AcquireUseLicense();

        void SaveUseLicense(EncryptedPackageEnvelope package);

        void BindUseLicense();

        ReadOnlyCollection<RightsManagementUser> GetAvailableCredentials();

        void RemoveCredentials(RightsManagementUser user);

        RightsManagementUser GetDefaultCredentials();

        void SetDefaultCredentials(RightsManagementUser user);

        IDictionary<RightsManagementUser, RightsManagementLicense> GetAllAccessRights();

        Stream DecryptPackage();

        EncryptedPackageEnvelope EncryptPackage(Stream ciphered);

        void GenerateUnsignedPublishLicense(IList<RightsManagementLicense> licenses);

        void GenerateUnsignedPublishLicense(string template);

        void SignPublishLicense();

        void SaveCurrentLicenses();

        void RevertToSavedLicenses();

        void SetEncryptedPackage(EncryptedPackageEnvelope newPackage, out bool publishLicenseChanged);
    }
}
