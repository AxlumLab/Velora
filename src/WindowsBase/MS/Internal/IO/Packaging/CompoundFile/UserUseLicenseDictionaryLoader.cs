// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  This class is a helper to load a set of associations between a user and the use license
//  granted to that user.

using System.IO;
using System.IO.Packaging;
using System.Security.RightsManagement;
using System.Text;

namespace MS.Internal.IO.Packaging.CompoundFile;

internal class UserUseLicenseDictionaryLoader
{
    //
    // The object that provides the implementation of the IDictionary methods.
    //

    //
    // Text encoding object used to read or write publish licenses and use licenses.
    //
    private readonly UTF8Encoding _utf8Encoding = new();


    internal UserUseLicenseDictionaryLoader(RightsManagementEncryptionTransform rmet)
    {
        LoadedDictionary = new Dictionary<ContentUser, UseLicense>(ContentUser._contentUserComparer);

        //
        // This constructor is only called from RightsManagementEncryptionTransform
        // .GetEmbeddedUseLicenses. That method passes "this" as the parameter.
        // So it can't possibly be null.
        //
        Invariant.Assert(rmet != null);

        Load(rmet);
    }


    internal Dictionary<ContentUser, UseLicense> LoadedDictionary { get; }


    private void Load(RightsManagementEncryptionTransform rmet)
    {
        rmet.EnumUseLicenseStreams(
            AddUseLicenseFromStreamToDictionary,
            null
        );
    }

    private void
        AddUseLicenseFromStreamToDictionary(
            RightsManagementEncryptionTransform rmet,
            StreamInfo si,
            object param,
            ref bool stop
        )
    {
        using var stream = si.GetStream(FileMode.Open, FileAccess.Read);
        using BinaryReader utf8Reader = new(stream, _utf8Encoding);
        var useLicense = rmet.LoadUseLicenseAndUserFromStream(utf8Reader, out var user);

        LoadedDictionary.Add(user, useLicense);
    }
}