// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media;

internal class AncestorChangedEventArgs
{
    public AncestorChangedEventArgs(DependencyObject subRoot, DependencyObject oldParent)
    {
        Ancestor = subRoot;
        OldParent = oldParent;
    }

    public DependencyObject Ancestor { get; }

    public DependencyObject OldParent { get; }
}