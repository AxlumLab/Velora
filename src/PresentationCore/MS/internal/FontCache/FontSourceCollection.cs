// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description: The FontSourceCollection class represents a collection of font files.
//
//

using System.Collections;
using System.IO;
using MS.Internal.Text.TextInterface;

namespace MS.Internal.FontCache;

internal class FontSourceCollectionFactory : IFontSourceCollectionFactory
{
    public IFontSourceCollection Create(string uriString)
    {
        return new FontSourceCollection(new Uri(uriString));
    }
}

internal class FontSourceCollection : IFontSourceCollection
{
    private volatile IList<IFontSource> _fontSources;

    // _isFileSystemFolder flag makes sense only when _uri.IsFile is set to true.
    private bool _isFileSystemFolder;

    // Flag to indicate that only composite fonts in the provided URI location should be retrieved.        
    private bool _tryGetCompositeFontsOnly;


    private Uri _uri;

    public FontSourceCollection(Uri folderUri)
    {
        Initialize(folderUri, false);
    }

    public FontSourceCollection(Uri folderUri, bool tryGetCompositeFontsOnly)
    {
        Initialize(folderUri, tryGetCompositeFontsOnly);
    }


    IEnumerator<IFontSource> IEnumerable<IFontSource>.GetEnumerator()
    {
        SetFontSources();
        return _fontSources.GetEnumerator();
    }


    IEnumerator IEnumerable.GetEnumerator()
    {
        SetFontSources();
        return _fontSources.GetEnumerator();
    }

    private void Initialize(Uri folderUri, bool tryGetCompositeFontsOnly)
    {
        _uri = folderUri;
        _tryGetCompositeFontsOnly = tryGetCompositeFontsOnly;


        // Check whether the given uri is a font file. In some cases we will construct a DWrite Font Collection by passing
        // a file path and not a directory path. In this case we need to construct a FontCollection that only holds this
        // file.
        var isSingleSupportedFile = Util.IsSupportedFontExtension(Util.GetUriExtension(_uri), out var isComposite);
        if (isSingleSupportedFile || !Util.IsEnumerableFontUriScheme(_uri))
        {
            _fontSources = new List<IFontSource>(1);
            _fontSources.Add(new FontSource(_uri, isComposite));
        }
        else
        {
            InitializeDirectoryProperties();
        }
    }

    private void InitializeDirectoryProperties()
    {
        _isFileSystemFolder = false;

        if (_uri.IsFile)
        {
            // Get the local path
            var localPath = _uri.LocalPath;

            // Decide if it's a file or folder based on syntax, not contents of file system
            _isFileSystemFolder = localPath[^1] == Path.DirectorySeparatorChar;
        }
    }

    private void SetFontSources()
    {
        if (_fontSources != null)
            return;

        lock (this)
        {
            List<IFontSource> fontSources;
            if (_uri.IsFile)
            {
                ICollection<string> files;
                var isOnlyCompositeFontFiles = false;
                if (_isFileSystemFolder)
                {
                    if (_tryGetCompositeFontsOnly)
                    {
                        files = Directory.GetFiles(_uri.LocalPath, "*" + Util.CompositeFontExtension);
                        isOnlyCompositeFontFiles = true;
                    }
                    else
                    {
                        files = Directory.GetFiles(_uri.LocalPath);
                    }
                }
                else
                {
                    files = new string[1] { _uri.LocalPath };
                }

                fontSources = new List<IFontSource>(files.Count);
                if (isOnlyCompositeFontFiles)
                    foreach (var file in files)
                        fontSources.Add(new FontSource(new Uri(file, UriKind.Absolute), true));
                else
                    foreach (var file in files)
                        if (Util.IsSupportedFontExtension(Path.GetExtension(file), out var isComposite))
                            fontSources.Add(new FontSource(new Uri(file, UriKind.Absolute), isComposite));
            }
            else
            {
                var resourceEntries = FontResourceCache.LookupFolder(_uri);

                if (resourceEntries == null)
                {
                    fontSources = new List<IFontSource>(0);
                }
                else
                {
                    var isComposite = false;

                    // Enumerate application resources, content files and container structure.
                    fontSources = new List<IFontSource>(resourceEntries.Count);

                    foreach (var resourceName in resourceEntries)
                        // If resourceName is an empty string, this means that the _uri is a full file name;
                        // otherwise resourceName is a file name within a folder.
                        if (string.IsNullOrEmpty(resourceName))
                        {
                            isComposite = Util.IsCompositeFont(Path.GetExtension(_uri.AbsoluteUri));
                            fontSources.Add(new FontSource(_uri, isComposite));
                        }
                        else
                        {
                            isComposite = Util.IsCompositeFont(Path.GetExtension(resourceName));
                            fontSources.Add(new FontSource(new Uri(_uri, resourceName), isComposite));
                        }
                }
            }

            _fontSources = fontSources;
        }
    }
}