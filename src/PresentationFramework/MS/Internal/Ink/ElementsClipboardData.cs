// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      A base class which can convert the clipboard data from/to FrameworkElement array
//
// Features:
//


using System.Windows;

namespace MS.Internal.Ink;

internal abstract class ElementsClipboardData : ClipboardData
{
    // The default constructor
    internal ElementsClipboardData()
    {
    }

    // The constructor which takes a FrameworkElement array.
    internal ElementsClipboardData(UIElement[] elements)
    {
        if (elements != null) ElementList = new List<UIElement>(elements);
    }


    // Gets the element array.
    internal List<UIElement> Elements
    {
        get
        {
            if (ElementList != null) return ElementList;

            return new List<UIElement>();
        }
    }


    // Sets/Gets the internal array list
    protected List<UIElement> ElementList { get; set; }
}