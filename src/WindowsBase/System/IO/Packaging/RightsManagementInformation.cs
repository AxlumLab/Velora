// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Security.RightsManagement;
using MS.Internal.IO.Packaging.CompoundFile;

namespace System.IO.Packaging;

public class RightsManagementInformation
{
    private readonly RightsManagementEncryptionTransform _rmet;

    internal
        RightsManagementInformation(
            RightsManagementEncryptionTransform rmet
        )
    {
        _rmet = rmet;
    }

    public CryptoProvider CryptoProvider
    {
        get => _rmet.CryptoProvider;

        set => _rmet.CryptoProvider = value;
    }

    public PublishLicense LoadPublishLicense()
    {
        return _rmet.LoadPublishLicense();
    }

    public void SavePublishLicense(PublishLicense publishLicense)
    {
        _rmet.SavePublishLicense(publishLicense);
    }

    public UseLicense LoadUseLicense(ContentUser userKey)
    {
        return _rmet.LoadUseLicense(userKey);
    }

    public void SaveUseLicense(ContentUser userKey, UseLicense useLicense)
    {
        _rmet.SaveUseLicense(userKey, useLicense);
    }

    public void DeleteUseLicense(ContentUser userKey)
    {
        _rmet.DeleteUseLicense(userKey);
    }

    public IDictionary<ContentUser, UseLicense> GetEmbeddedUseLicenses()
    {
        return _rmet.GetEmbeddedUseLicenses();
    }
}