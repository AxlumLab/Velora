// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows;

public static class ContentOperations
{
    public static DependencyObject GetParent(ContentElement reference)
    {
        ArgumentNullException.ThrowIfNull(reference);

        return reference._parent;
    }

    public static void SetParent(ContentElement reference, DependencyObject parent)
    {
        ArgumentNullException.ThrowIfNull(reference);

        var oldParent = reference._parent;
        reference._parent = parent;

        // Raise content parent changed notification
        reference.OnContentParentChanged(oldParent);
    }
}