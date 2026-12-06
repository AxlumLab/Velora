// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


// Primary root namespace for TabletPC/Ink/Handwriting/Recognition in .NET

namespace MS.Internal.Ink.InkSerializedFormat;

internal class StrokeDescriptor
{
    public uint Size { get; set; }

    public List<KnownTagCache.KnownTagIndex> Template { get; } = new();

    public bool IsEqual(StrokeDescriptor strd)
    {
        // If the no of templates in them are different return false
        if (Template.Count != strd.Template.Count)
            return false;

        // Compare each tag in the template. If any one of them is different, return false;
        for (var i = 0; i < Template.Count; i++)
            if (Template[i] != strd.Template[i])
                return false;
        return true;
    }
}