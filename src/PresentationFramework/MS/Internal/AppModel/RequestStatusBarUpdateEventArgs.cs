// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Documents;
using MS.Internal.Utility;

namespace MS.Internal.AppModel;

internal sealed class RequestSetStatusBarEventArgs : RoutedEventArgs
{
    internal RequestSetStatusBarEventArgs(string text)
    {
        Text = text;
        RoutedEvent = Hyperlink.RequestSetStatusBarEvent;
    }

    internal RequestSetStatusBarEventArgs(Uri targetUri)
    {
        if (targetUri == null)
            Text = string.Empty;
        else
            Text = BindUriHelper.UriToString(targetUri);

        RoutedEvent = Hyperlink.RequestSetStatusBarEvent;
    }

    internal string Text { get; }

    internal static RequestSetStatusBarEventArgs Clear => new(string.Empty);
}