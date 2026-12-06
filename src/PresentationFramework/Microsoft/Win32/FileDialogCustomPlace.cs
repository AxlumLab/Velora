// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.Win32;

public sealed class FileDialogCustomPlace
{
    public FileDialogCustomPlace(Guid knownFolder)
    {
        KnownFolder = knownFolder;
    }

    public FileDialogCustomPlace(string path)
    {
        Path = path ?? "";
    }

    public Guid KnownFolder { get; private set; }
    public string Path { get; private set; }
}