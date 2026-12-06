// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: TextDecorationCollection class
//
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Media.Animation;

namespace System.Windows;

[TypeConverter(typeof(TextDecorationCollectionConverter))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed partial class TextDecorationCollection : Animatable, IList
{
    internal bool ValueEquals(TextDecorationCollection textDecorations)
    {
        if (textDecorations == null)
            return false; // o is either null or not TextDecorations object

        if (this == textDecorations)
            return true; // Reference equality.

        if (Count != textDecorations.Count)
            return false; // Two counts are different.

        // To be considered equal, TextDecorations should be same in the exact order.
        // Order matters because they imply the Z-order of the text decorations on screen.
        // Same set of text decorations drawn with different orders may have different result.
        for (var i = 0; i < Count; i++)
            if (!this[i].ValueEquals(textDecorations[i]))
                return false;
        return true;
    }

    [CLSCompliant(false)]
    public void Add(IEnumerable<TextDecoration> textDecorations)
    {
        ArgumentNullException.ThrowIfNull(textDecorations);

        foreach (var textDecoration in textDecorations) Add(textDecoration);
    }

    public bool TryRemove(IEnumerable<TextDecoration> textDecorations, out TextDecorationCollection result)
    {
        ArgumentNullException.ThrowIfNull(textDecorations);

        var removed = false;
        result = Clone(); //the current collection might be frozen, so clone it

        foreach (var textDecoration in textDecorations)
            for (var i = result.Count - 1; i >= 0; --i)
                if (result[i].ValueEquals(textDecoration))
                {
                    result.RemoveAt(i);
                    removed = true;
                }

        return removed;
    }
}