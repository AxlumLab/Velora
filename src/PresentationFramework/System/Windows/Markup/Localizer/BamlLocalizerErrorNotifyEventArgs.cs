// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Markup.Localizer;

public class BamlLocalizerErrorNotifyEventArgs : EventArgs
{
    internal BamlLocalizerErrorNotifyEventArgs(BamlLocalizableResourceKey key, BamlLocalizerError error)
    {
        Key = key;

        Error = error;
    }

    public BamlLocalizableResourceKey Key { get; }

    public BamlLocalizerError Error { get; }
}