// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

public class UseLicense
{
    private readonly string _serializedUseLicense;

    public UseLicense(string useLicense)
    {
        ArgumentNullException.ThrowIfNull(useLicense);
        _serializedUseLicense = useLicense;


        // parse out the Content Id GUID
        ClientSession.GetContentIdFromLicense(_serializedUseLicense, out var contentId, out var contentIdType);

        if (contentId == null) throw new RightsManagementException(RightsManagementFailureCode.InvalidLicense);

        ContentId = new Guid(contentId);

        // Get Owner information from the license
        Owner = ClientSession.ExtractUserFromCertificateChain(_serializedUseLicense);

        // Get ApplicationSpecific Data Dictionary
        ApplicationData = new ReadOnlyDictionary<string, string>
            (ClientSession.ExtractApplicationSpecificDataFromLicense(_serializedUseLicense));
    }

    public ContentUser Owner { get; }

    public Guid ContentId { get; }

    public IDictionary<string, string> ApplicationData { get; }

    public override string ToString()
    {
        return _serializedUseLicense;
    }


    public CryptoProvider Bind(SecureEnvironment secureEnvironment)
    {
        ArgumentNullException.ThrowIfNull(secureEnvironment);

        // The SecureEnvironment constructor makes sure ClientSession cannot be null.
        return secureEnvironment.ClientSession.TryBindUseLicenseToAllIdentites(_serializedUseLicense);
    }

    public override bool Equals(object x)
    {
        if (x == null)
            return false; // Standard behavior.

        if (x.GetType() != GetType())
            return false; // Not the same type.

        // Note that because of the GetType() checking above, the casting must be valid.
        var obj = (UseLicense)x;
        return string.Equals(_serializedUseLicense, obj._serializedUseLicense, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        return _serializedUseLicense.GetHashCode();
    }
}