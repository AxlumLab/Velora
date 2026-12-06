// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: The DWriteFactory class represents a shared DWrite factory 
//              object.
//
//

using System.IO;
using MS.Internal.Text.TextInterface;

namespace MS.Internal.FontCache;

internal static class DWriteFactory
{
    private static FontCollection _systemFontCollection;
    private static readonly object _systemFontCollectionLock = new();

    static DWriteFactory()
    {
        Instance = Factory.Create(
            FactoryType.Shared,
            new FontSourceCollectionFactory(),
            new FontSourceFactory());

        LocalizedErrorMsgs.EnumeratorNotStarted = SR.Enumerator_NotStarted;
        LocalizedErrorMsgs.EnumeratorReachedEnd = SR.Enumerator_ReachedEnd;
    }

    internal static Factory Instance { get; }

    internal static FontCollection SystemFontCollection
    {
        get
        {
            if (_systemFontCollection == null)
                lock (_systemFontCollectionLock)
                {
                    _systemFontCollection ??= Instance.GetSystemFontCollection();
                }

            return _systemFontCollection;
        }
    }

    private static FontCollection GetFontCollectionFromFileOrFolder(Uri fontCollectionUri, bool isFolder)
    {
        if (Factory.IsLocalUri(fontCollectionUri))
        {
            string localPath;
            if (!isFolder)
                // get the parent directory of the file.
                localPath = Directory.GetParent(fontCollectionUri.LocalPath).FullName + Path.DirectorySeparatorChar;
            else
                localPath = fontCollectionUri.LocalPath;

            // If the directory specifed is the windows fonts directory then no need to reenumerate system fonts.
            if (string.Equals(
                    localPath.Length > 0 && localPath[^1] != Path.DirectorySeparatorChar
                        ? localPath + Path.DirectorySeparatorChar
                        : localPath, Util.WindowsFontsUriObject.LocalPath, StringComparison.OrdinalIgnoreCase))
                return SystemFontCollection;
            // Perf Descision:
            // Create a new FontCollection that has all the fonts in the directory.
            // The user will most likely use other fonts in a custom fonts directory.
            // A typical scenario is that a user will store all the fonts his/her App needs 
            // in one directory. If we were not to follow this approach then we would create
            // a FontCollection for every font the user demands which may hurt performance.
            return Instance.GetFontCollection(new Uri(localPath));
        }

        // This isn't a local path so we create a FontCollection that only holds the desired font.
        // We follow a different approach here, as opposed to local files, where we only load the file
        // requested since file download and network latency cost becomes higher and loading all fonts 
        // in a network path might hurt perf instead.
        return Instance.GetFontCollection(fontCollectionUri);
    }

    internal static FontCollection GetFontCollectionFromFolder(Uri fontCollectionUri)
    {
        return GetFontCollectionFromFileOrFolder(fontCollectionUri, true);
    }

    internal static FontCollection GetFontCollectionFromFile(Uri fontCollectionUri)
    {
        return GetFontCollectionFromFileOrFolder(fontCollectionUri, false);
    }
}