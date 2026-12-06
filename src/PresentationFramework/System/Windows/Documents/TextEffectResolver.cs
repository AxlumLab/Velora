// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Text Effect Setter
// 

using System.Windows.Media;
using MS.Internal.Text;

namespace System.Windows.Documents;

public static class TextEffectResolver
{
    public static TextEffectTarget[] Resolve(
        TextPointer startPosition,
        TextPointer endPosition,
        TextEffect effect
    )
    {
        ArgumentNullException.ThrowIfNull(effect);

        ValidationHelper.VerifyPositionPair(startPosition, endPosition);
        TextPointer effectStart = new(startPosition);

        // move to the first character symbol at or after Start position
        MoveToFirstCharacterSymbol(effectStart);

        TextEffect effectCopy;
        List<TextEffectTarget> list = new();

        // we will now traverse the TOM and resolve text effects to the immediate parent 
        // of the characters. We are effectively applying the text effect onto 
        // block of continous text.
        while (effectStart.CompareTo(endPosition) < 0)
        {
            // create a copy of the text effect 
            // so that we can set the CharacterIndex and Count
            effectCopy = effect.Clone();

            // create a position
            TextPointer continuousTextEnd = new(effectStart);

            // move the position to the end of the continuous text block
            MoveToFirstNonCharacterSymbol(continuousTextEnd, endPosition);

            // make sure we are not out of the range
            continuousTextEnd = (TextPointer)TextPointerBase.Min(continuousTextEnd, endPosition);

            // set the character index to be the distance from the Start 
            // of this text block to the Start of the text container
            effectCopy.PositionStart = effectStart.TextContainer.Start.GetOffsetToPosition(effectStart);

            // count is the distance from the text block start to end
            effectCopy.PositionCount = effectStart.GetOffsetToPosition(continuousTextEnd);

            list.Add(
                new TextEffectTarget(
                    effectStart.Parent,
                    effectCopy
                )
            );

            // move the effectStart to the beginning of the next text block.
            effectStart = continuousTextEnd;
            MoveToFirstCharacterSymbol(effectStart);
        }

        return [.. list];
    }


    // move to the first character symbol
    private static void MoveToFirstCharacterSymbol(TextPointer navigator)
    {
        while (navigator.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text
               && navigator.MoveToNextContextPosition(LogicalDirection.Forward)) ;
    }

    // move to the first non-character symbol, but not pass beyond the limit
    private static void MoveToFirstNonCharacterSymbol(
        TextPointer navigator, // navigator to move
        TextPointer stopHint // don't move further if we already pass beyond this point
    )
    {
        while (navigator.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text
               && navigator.CompareTo(stopHint) < 0
               && navigator.MoveToNextContextPosition(LogicalDirection.Forward)) ;
    }
}

public class TextEffectTarget
{
    internal TextEffectTarget(
        DependencyObject element,
        TextEffect effect
    )
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(effect);

        Element = element;
        TextEffect = effect;
    }

    public DependencyObject Element { get; }

    public TextEffect TextEffect { get; }

    public bool IsEnabled
    {
        get
        {
            var textEffects = DynamicPropertyReader.GetTextEffects(Element);
            if (textEffects != null)
                for (var i = 0; i < textEffects.Count; i++)
                    if (textEffects[i] == TextEffect)
                        return true;

            return false;
        }
    }

    public void Enable()
    {
        var textEffects = DynamicPropertyReader.GetTextEffects(Element);
        if (textEffects == null)
        {
            textEffects = new TextEffectCollection();

            // use it as reference to avoid creating a copy (Freezable pattern)
            Element.SetValue(TextElement.TextEffectsProperty, textEffects);
        }


        // check whether this instance is already enabled
        for (var i = 0; i < textEffects.Count; i++)
            if (textEffects[i] == TextEffect)
                return; // no-op

        // use this as reference. 
        textEffects.Add(TextEffect);
    }

    public void Disable()
    {
        var textEffects = DynamicPropertyReader.GetTextEffects(Element);

        if (textEffects != null)
            for (var i = 0; i < textEffects.Count; i++)
                if (textEffects[i] == TextEffect)
                {
                    // remove the exact instance of the effect from the collection
                    textEffects.RemoveAt(i);
                    return;
                }
    }
}