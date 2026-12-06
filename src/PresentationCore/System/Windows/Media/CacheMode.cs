// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media;

public abstract partial class CacheMode
{
    internal CacheMode()
    {
    }

    internal static CacheMode Parse(string value)
    {
        CacheMode cacheMode = null;
        if (value == "BitmapCache")
            cacheMode = new BitmapCache();
        else
            throw new FormatException(SR.Parsers_IllegalToken);

        return cacheMode;
    }

    internal virtual bool CanSerializeToString()
    {
        return false;
    }

    internal virtual string ConvertToString(string format, IFormatProvider provider)
    {
        return base.ToString();
    }
}