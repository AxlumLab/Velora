// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using MS.Internal;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

public class UnsignedPublishLicense
{
    private IDictionary<string, string> _applicationSpecificDataDictionary;

    private IDictionary<int, LocalizedNameDescriptionPair> _localizedNameDescriptionDictionary;

    public UnsignedPublishLicense()
    {
        Grants = new Collection<ContentGrant>();
        ContentId = Guid.NewGuid();
    }

    public UnsignedPublishLicense(string publishLicenseTemplate) : this()
    {
        ArgumentNullException.ThrowIfNull(publishLicenseTemplate);

        using IssuanceLicense issuanceLicense = new(
            DateTime.MinValue, // validFrom, - default 
            DateTime.MaxValue, // validUntil, - default 
            null, // referralInfoName,
            null, //  referralInfoUrl,
            null, // owner,
            publishLicenseTemplate,
            SafeRightsManagementHandle.InvalidHandle, // boundLicenseHandle,
            ContentId, //  contentId,
            null, //  grantCollection
            null, //  Localized Name Description pairs collection 
            null, //  Application Specific Data Dictionary
            0, // validity interval days 
            null); // revocation point info 
        // update our instance data based on the parsed information 
        issuanceLicense.UpdateUnsignedPublishLicense(this);
    }

    internal UnsignedPublishLicense(SafeRightsManagementHandle boundLicenseHandle, string publishLicenseTemplate)
        : this()
    {
        Invariant.Assert(!boundLicenseHandle.IsInvalid);
        Invariant.Assert(publishLicenseTemplate != null);

        using IssuanceLicense issuanceLicense = new(
            DateTime.MinValue, // validFrom, - default 
            DateTime.MaxValue, // validUntil, - default 
            null, // referralInfoName,
            null, //  referralInfoUrl,
            null, // owner,
            publishLicenseTemplate,
            boundLicenseHandle, // boundLicenseHandle,
            ContentId, //  contentId,
            null, //  grantCollection
            null, //  Localized Name Description pairs collection 
            null, //  Application Specific Data Dictionary                                        
            0, // validity interval days 
            null); // revocation point info 
        // update our instance data based on the parsed information 
        issuanceLicense.UpdateUnsignedPublishLicense(this);
    }

    public ContentUser Owner { get; set; }

    public string ReferralInfoName { get; set; }

    public Uri ReferralInfoUri { get; set; }


    public Guid ContentId { get; set; }

    public ICollection<ContentGrant> Grants { get; }

    public IDictionary<int, LocalizedNameDescriptionPair> LocalizedNameDescriptionDictionary
    {
        get
        {
            _localizedNameDescriptionDictionary ??= new Dictionary<int, LocalizedNameDescriptionPair>(10);

            return _localizedNameDescriptionDictionary;
        }
    }

    internal int RightValidityIntervalDays { get; set; }

    internal IDictionary<string, string> ApplicationSpecificDataDictionary
    {
        get
        {
            _applicationSpecificDataDictionary ??= new Dictionary<string, string>(5);

            return _applicationSpecificDataDictionary;
        }
    }

    internal RevocationPoint RevocationPoint { get; set; }

    public PublishLicense Sign(SecureEnvironment secureEnvironment, out UseLicense authorUseLicense)
    {
        ArgumentNullException.ThrowIfNull(secureEnvironment);

        // in case owner wasn't specified we can just assume default owner 
        // based on the user identity that was used to build the secure environment
        ContentUser contentOwner;

        if (Owner != null)
            contentOwner = Owner;
        else
            contentOwner = secureEnvironment.User;

        using IssuanceLicense issuanceLicense = new(
            DateTime.MinValue, // validFrom, - default 
            DateTime.MaxValue, // validUntil, - default 
            ReferralInfoName,
            ReferralInfoUri,
            contentOwner,
            null,
            SafeRightsManagementHandle.InvalidHandle, // boundLicenseHandle,
            ContentId,
            Grants,
            LocalizedNameDescriptionDictionary,
            ApplicationSpecificDataDictionary,
            RightValidityIntervalDays,
            RevocationPoint);
        // The SecureEnvironment constructor makes sure ClientSession cannot be null.
        return secureEnvironment.ClientSession.SignIssuanceLicense(issuanceLicense, out authorUseLicense);
    }


    public override string ToString()
    {
        using IssuanceLicense issuanceLicense = new(
            DateTime.MinValue,
            DateTime.MaxValue,
            ReferralInfoName,
            ReferralInfoUri,
            Owner,
            null,
            SafeRightsManagementHandle.InvalidHandle, // boundLicenseHandle,
            ContentId,
            Grants,
            LocalizedNameDescriptionDictionary,
            ApplicationSpecificDataDictionary,
            RightValidityIntervalDays,
            RevocationPoint);
        return issuanceLicense.ToString();
    }
}