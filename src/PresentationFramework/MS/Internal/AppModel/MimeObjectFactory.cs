// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
// Provides a set of static methods for transforming pairs of
// mime type + stream into objects.
//

using System.IO;
using System.Windows.Markup;

namespace MS.Internal.AppModel;

internal delegate object StreamToObjectFactoryDelegate(Stream s, Uri baseUri, bool canUseTopLevelBrowser,
    bool sandboxExternalContent, bool allowAsync, bool isJournalNavigation, out XamlReader asyncObjectConverter);

internal delegate object StreamToObjectFactoryDelegateCore(Stream s, Uri baseUri, bool canUseTopLevelBrowser,
    bool sandboxExternalContent, bool allowAsync, bool isJournalNavigation, out XamlReader asyncObjectConverter,
    bool isUnsafe);

internal static class MimeObjectFactory
{
    private static readonly Dictionary<ContentType, StreamToObjectFactoryDelegate> _objectConverters =
        new(9, new ContentType.WeakComparer());

    private static readonly Dictionary<ContentType, StreamToObjectFactoryDelegateCore> _objectConvertersCore =
        new(9, new ContentType.WeakComparer());


    // The delegate that we are calling is responsible for closing the stream
    internal static object GetObjectAndCloseStream(Stream s, ContentType contentType, Uri baseUri,
        bool canUseTopLevelBrowser, bool sandboxExternalContent, bool allowAsync, bool isJournalNavigation,
        out XamlReader asyncObjectConverter)
    {
        return GetObjectAndCloseStreamCore(s, contentType, baseUri, canUseTopLevelBrowser, sandboxExternalContent,
            allowAsync, isJournalNavigation, out asyncObjectConverter, false);
    }

    internal static object GetObjectAndCloseStreamCore(Stream s, ContentType contentType, Uri baseUri,
        bool canUseTopLevelBrowser, bool sandboxExternalContent, bool allowAsync, bool isJournalNavigation,
        out XamlReader asyncObjectConverter, bool isUnsafe)
    {
        object objToReturn = null;
        asyncObjectConverter = null;

        if (contentType != null)
            if (_objectConvertersCore.TryGetValue(contentType, out var d))
                objToReturn = d(s, baseUri, canUseTopLevelBrowser, sandboxExternalContent, allowAsync,
                    isJournalNavigation, out asyncObjectConverter, isUnsafe);

        return objToReturn;
    }

    // The delegate registered here will be responsible for closing the stream passed to it.
    internal static void RegisterCore(ContentType contentType, StreamToObjectFactoryDelegateCore method)
    {
        _objectConvertersCore[contentType] = method;
    }

    // The delegate registered here will be responsible for closing the stream passed to it.
    internal static void Register(ContentType contentType, StreamToObjectFactoryDelegate method)
    {
        StreamToObjectFactoryDelegateCore methodCore =
        (s, baseUri, canUseTopLevelBrowser, sandboxExternalContent, allowAsync, isJournalNavigation,
            out asyncObjectConverter, isUnsafe) => method(s, baseUri, canUseTopLevelBrowser, sandboxExternalContent,
            allowAsync, isJournalNavigation, out asyncObjectConverter);
        RegisterCore(contentType, methodCore);
    }
}