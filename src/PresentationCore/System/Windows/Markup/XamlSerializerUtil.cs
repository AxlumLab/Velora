// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//   Static Helper methods used for Serialization.
//
//

namespace System.Windows.Markup;

internal static class XamlCoreSerializerUtil
{
    static XamlCoreSerializerUtil()
    {
        //
        // Dummy code to keep IAddChildInternal from being optimized out of
        // PresentationCore. PLEASE REMOVE WHEN IAddChildInternal DISAPPEARS.
        //
        ThrowIfIAddChildInternal("not IAddChildInternal");
    }


    internal static void ThrowIfIAddChildInternal(object o)
    {
        //
        // Dummy code to keep IAddChildInternal from being optimized out of
        // PresentationCore. PLEASE REMOVE WHEN IAddChildInternal DISAPPEARS.
        //
        if (o is IAddChildInternal) throw new InvalidOperationException();
    }

    internal static void ThrowIfNonWhiteSpaceInAddText(string s)
    {
        if (s != null)
            for (var i = 0; i < s.Length; i++)
                if (!char.IsWhiteSpace(s[i]))
                    throw new ArgumentException(SR.Format(SR.NonWhiteSpaceInAddText, s));
    }
}