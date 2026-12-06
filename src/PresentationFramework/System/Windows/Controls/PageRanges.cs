// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*
        This file contains the implementation of the PageRange class
        and the PageRangeSelection enum for page range support in the
        dialog.
*/

using System.Globalization;

namespace System.Windows.Controls;

public enum PageRangeSelection
{
    AllPages,
    UserPages,
    CurrentPage,
    SelectedPages
}

public struct PageRange
{
    public
        PageRange(
            int page
        )
    {
        PageFrom = page;
        PageTo = page;
    }

    public
        PageRange(
            int pageFrom,
            int pageTo
        )
    {
        PageFrom = pageFrom;
        PageTo = pageTo;
    }


    public int PageFrom { get; set; }

    public int PageTo { get; set; }


    public
        override
        string
        ToString(
        )
    {
        string rangeText;

        if (PageTo != PageFrom)
            rangeText = string.Format(CultureInfo.InvariantCulture, SR.PrintDialogPageRange, PageFrom, PageTo);
        else
            rangeText = PageFrom.ToString(CultureInfo.InvariantCulture);

        return rangeText;
    }

    public
        override
        bool
        Equals(
            object obj
        )
    {
        if (obj == null || obj.GetType() != typeof(PageRange)) return false;

        return Equals((PageRange)obj);
    }

    public
        bool
        Equals(
            PageRange pageRange
        )
    {
        return pageRange.PageFrom == PageFrom && pageRange.PageTo == PageTo;
    }

    public
        override
        int
        GetHashCode()
    {
        return base.GetHashCode();
    }

    public
        static
        bool
        operator ==(
            PageRange pr1,
            PageRange pr2
        )
    {
        return pr1.Equals(pr2);
    }

    public
        static
        bool
        operator !=(
            PageRange pr1,
            PageRange pr2
        )
    {
        return !pr1.Equals(pr2);
    }
}