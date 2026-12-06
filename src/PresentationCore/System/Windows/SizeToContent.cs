// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public enum SizeToContent
{
    Manual = 0,
    Width = 1,
    Height = 2,

    WidthAndHeight = 3
    // Please update IsValidSizeToContent if there are name changes.
}