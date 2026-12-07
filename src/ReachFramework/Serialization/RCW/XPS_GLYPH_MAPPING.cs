// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Xps.Serialization.RCW
{

    internal struct XPS_GLYPH_MAPPING
    {
        internal uint unicodeStringStart;

        internal ushort unicodeStringLength;

        internal uint glyphIndicesStart;

        internal ushort glyphIndicesLength;
    }
}
