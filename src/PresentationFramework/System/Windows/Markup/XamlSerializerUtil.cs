// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   Static Helper methods used for building NamespaceTables
//   and during actual Serialization.
//

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal static class XamlSerializerUtil
{
    internal static void ThrowIfNonWhiteSpaceInAddText(string s, object parent)
    {
        if (s != null)
            for (var i = 0; i < s.Length; i++)
                if (!char.IsWhiteSpace(s[i]))
                    throw new ArgumentException(SR.Format(SR.NonWhiteSpaceInAddText, s));
    }
}