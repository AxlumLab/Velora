// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

public class PublishLicense
{
    private readonly string _referralInfoName;
    private readonly Uri _referralInfoUri;

    private readonly string _serializedPublishLicense;

    public PublishLicense(string signedPublishLicense)
    {
        ArgumentNullException.ThrowIfNull(signedPublishLicense);

        _serializedPublishLicense = signedPublishLicense;

        // parse out the Use License acquisition Url 
        UseLicenseAcquisitionUrl =
            ClientSession.GetUseLicenseAcquisitionUriFromPublishLicense(_serializedPublishLicense);

        if (UseLicenseAcquisitionUrl == null)
            throw new RightsManagementException(RightsManagementFailureCode.InvalidLicense);


        // parse out the Content Id GUID 
        var contentIdStr = ClientSession.GetContentIdFromPublishLicense(_serializedPublishLicense);

        if (contentIdStr == null) throw new RightsManagementException(RightsManagementFailureCode.InvalidLicense);

        ContentId = new Guid(contentIdStr);

        // parse out the Referral Info 
        ClientSession.GetReferralInfoFromPublishLicense(
            _serializedPublishLicense,
            out _referralInfoName,
            out _referralInfoUri);
    }


    public string ReferralInfoName => _referralInfoName;

    public Uri ReferralInfoUri => _referralInfoUri;

    public Guid ContentId { get; }

    public Uri UseLicenseAcquisitionUrl { get; }

    public UnsignedPublishLicense DecryptUnsignedPublishLicense(CryptoProvider cryptoProvider)
    {
        ArgumentNullException.ThrowIfNull(cryptoProvider);

        return cryptoProvider.DecryptPublishLicense(_serializedPublishLicense);
    }

    public override string ToString()
    {
        return _serializedPublishLicense;
    }

    public UseLicense AcquireUseLicense(SecureEnvironment secureEnvironment)
    {
        ArgumentNullException.ThrowIfNull(secureEnvironment);

        // The SecureEnvironment constructor makes sure ClientSession cannot be null.
        return secureEnvironment.ClientSession.AcquireUseLicense(_serializedPublishLicense, false);
    }

    public UseLicense AcquireUseLicenseNoUI(SecureEnvironment secureEnvironment)
    {
        ArgumentNullException.ThrowIfNull(secureEnvironment);

        // The SecureEnvironment constructor makes sure ClientSession cannot be null.
        return secureEnvironment.ClientSession.AcquireUseLicense(_serializedPublishLicense, true);
    }
}