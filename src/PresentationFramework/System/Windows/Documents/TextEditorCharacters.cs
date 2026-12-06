// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;
using MS.Internal;
using MS.Internal.Commands;

// CommandHelpers

//
// Description: A component of TextEditor supporting character formatting commands
//

namespace System.Windows.Documents;

internal static class TextEditorCharacters
{
    // Used in IncreaseFontSize and DecreaseFontSize commands
    internal const double OneFontPoint = 72.0 / 96.0;

    // The limiting constant is taken from Word UI - it suggests to choose font size from a range between 1 and 1638.
    //  avalon may have its own limits though
    internal const double MaxFontPoint = 1638.0;


    private const string KeyDecreaseFontSize = "Ctrl+OemOpenBrackets";
    private const string KeyIncreaseFontSize = "Ctrl+OemCloseBrackets";
    private const string KeyResetFormat = "Ctrl+Space";
    private const string KeyToggleBold = "Ctrl+B";
    private const string KeyToggleItalic = "Ctrl+I";
    private const string KeyToggleSubscript = "Ctrl+OemPlus";
    private const string KeyToggleSuperscript = "Ctrl+Shift+OemPlus";
    private const string KeyToggleUnderline = "Ctrl+U";


    // Registers all text editing command handlers for a given control type
    internal static void _RegisterClassHandlers(Type controlType, bool registerEventListeners)
    {
        var onQueryStatusNYI = new CanExecuteRoutedEventHandler(OnQueryStatusNYI);

        // Editing Commands: Character Editing
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ResetFormat, OnResetFormat, onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyResetFormat, nameof(SR.KeyResetFormatDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ToggleBold, OnToggleBold, onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyToggleBold, nameof(SR.KeyToggleBoldDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ToggleItalic, OnToggleItalic,
            onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyToggleItalic, nameof(SR.KeyToggleItalicDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ToggleUnderline, OnToggleUnderline,
            onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyToggleUnderline, nameof(SR.KeyToggleUnderlineDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ToggleSubscript, OnToggleSubscript,
            onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyToggleSubscript, nameof(SR.KeyToggleSubscriptDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ToggleSuperscript, OnToggleSuperscript,
            onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyToggleSuperscript, nameof(SR.KeyToggleSuperscriptDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.IncreaseFontSize, OnIncreaseFontSize,
            onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyIncreaseFontSize, nameof(SR.KeyIncreaseFontSizeDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.DecreaseFontSize, OnDecreaseFontSize,
            onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyDecreaseFontSize, nameof(SR.KeyDecreaseFontSizeDisplayString)));

        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyFontSize, OnApplyFontSize,
            onQueryStatusNYI, nameof(SR.KeyApplyFontSize), nameof(SR.KeyApplyFontSizeDisplayString));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyFontFamily, OnApplyFontFamily,
            onQueryStatusNYI, nameof(SR.KeyApplyFontFamily), nameof(SR.KeyApplyFontFamilyDisplayString));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyForeground, OnApplyForeground,
            onQueryStatusNYI, nameof(SR.KeyApplyForeground), nameof(SR.KeyApplyForegroundDisplayString));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyBackground, OnApplyBackground,
            onQueryStatusNYI, nameof(SR.KeyApplyBackground), nameof(SR.KeyApplyBackgroundDisplayString));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ToggleSpellCheck, OnToggleSpellCheck,
            onQueryStatusNYI, nameof(SR.KeyToggleSpellCheck), nameof(SR.KeyToggleSpellCheckDisplayString));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyInlineFlowDirectionRTL,
            OnApplyInlineFlowDirectionRTL, OnQueryStatusNYI);
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyInlineFlowDirectionLTR,
            OnApplyInlineFlowDirectionLTR, OnQueryStatusNYI);
    }

    // A common method for all formatting commands.
    // Applies a property to current selection.
    // Takes care of toggling operations (like bold/italic).
    // Creates undo unit for this action.
    internal static void _OnApplyProperty(TextEditor This, DependencyProperty formattingProperty, object propertyValue)
    {
        _OnApplyProperty(This, formattingProperty, propertyValue, /*applyToParagraphs*/false,
            PropertyValueAction.SetValue);
    }

    internal static void _OnApplyProperty(TextEditor This, DependencyProperty formattingProperty, object propertyValue,
        bool applyToParagraphs)
    {
        _OnApplyProperty(This, formattingProperty, propertyValue, applyToParagraphs, PropertyValueAction.SetValue);
    }

    internal static void _OnApplyProperty(TextEditor This, DependencyProperty formattingProperty, object propertyValue,
        bool applyToParagraphs, PropertyValueAction propertyValueAction)
    {
        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection is not TextSelection) return;

        // Check whether the property is known
        if (!TextSchema.IsParagraphProperty(formattingProperty) && !TextSchema.IsCharacterProperty(formattingProperty))
        {
            Invariant.Assert(false, $"The property '{formattingProperty.Name}' is unknown to TextEditor");
            return;
        }

        var selection = (TextSelection)This.Selection;

        if (TextSchema.IsStructuralCharacterProperty(formattingProperty) &&
            !TextRangeEdit.CanApplyStructuralInlineProperty(selection.Start, selection.End))
            // Ignore structural commands fires in inappropriate context.
            return;

        TextEditorTyping._FlushPendingInputItems(This);

        // Forget previously suggested horizontal position
        TextEditorSelection._ClearSuggestedX(This);

        // Break merged typing sequence
        TextEditorTyping._BreakTypingSequence(This);

        // Apply property
        selection.ApplyPropertyValue(formattingProperty, propertyValue, applyToParagraphs, propertyValueAction);
    }


    // ................................................................
    //
    // Editing Commands: Character Editing
    //
    // ................................................................

    private static void OnResetFormat(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection.Start is not TextPointer) return;

        TextEditorTyping._FlushPendingInputItems(This);

        using (This.Selection.DeclareChangeBlock())
        {
            // Positions to clear all inline formatting properties
            var startResetFormatPosition = (TextPointer)This.Selection.Start;
            var endResetFormatPosition = (TextPointer)This.Selection.End;

            if (This.Selection.IsEmpty)
            {
                var autoWordRange = TextRangeBase.GetAutoWord(This.Selection);
                if (autoWordRange.IsNull)
                {
                    // Clear springloaded formatting
                    ((TextSelection)This.Selection).ClearSpringloadFormatting();
                    return;
                }

                // If we have a word, apply reset format to it
                startResetFormatPosition = (TextPointer)autoWordRange.Start;
                endResetFormatPosition = (TextPointer)autoWordRange.End;
            }

            // Forget previously suggested horizontal position
            TextEditorSelection._ClearSuggestedX(This);

            // Clear all inline formattings
            TextRangeEdit.CharacterResetFormatting(startResetFormatPosition, endResetFormatPosition);
        }
    }

    private static void OnToggleBold(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection is not TextSelection) return;

        TextEditorTyping._FlushPendingInputItems(This);

        var propertyValue = ((TextSelection)This.Selection).GetCurrentValue(TextElement.FontWeightProperty);
        var fontWeight = propertyValue != DependencyProperty.UnsetValue && (FontWeight)propertyValue == FontWeights.Bold
            ? FontWeights.Normal
            : FontWeights.Bold;

        _OnApplyProperty(This, TextElement.FontWeightProperty, fontWeight);
    }

    private static void OnToggleItalic(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection is not TextSelection) return;

        TextEditorTyping._FlushPendingInputItems(This);

        var propertyValue = ((TextSelection)This.Selection).GetCurrentValue(TextElement.FontStyleProperty);
        var fontStyle = propertyValue != DependencyProperty.UnsetValue && (FontStyle)propertyValue == FontStyles.Italic
            ? FontStyles.Normal
            : FontStyles.Italic;

        _OnApplyProperty(This, TextElement.FontStyleProperty, fontStyle);

        // Update the caret to show it as italic or normal caret.
        This.Selection.RefreshCaret();
    }

    private static void OnToggleUnderline(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection is not TextSelection) return;

        TextEditorTyping._FlushPendingInputItems(This);

        var propertyValue = ((TextSelection)This.Selection).GetCurrentValue(Inline.TextDecorationsProperty);
        var textDecorations = propertyValue != DependencyProperty.UnsetValue
            ? (TextDecorationCollection)propertyValue
            : null;

        TextDecorationCollection toggledTextDecorations;
        if (!TextSchema.HasTextDecorations(textDecorations))
            toggledTextDecorations = TextDecorations.Underline;
        else if (!textDecorations.TryRemove(TextDecorations.Underline, out toggledTextDecorations))
            // TextDecorations.Underline was not present, so add it 
            toggledTextDecorations.Add(TextDecorations.Underline);

        _OnApplyProperty(This, Inline.TextDecorationsProperty, toggledTextDecorations);
    }

    // Command handler for Ctrl+"+" key (non-numpad)
    private static void OnToggleSubscript(object sender, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(sender);

        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection is not TextSelection) return;

        TextEditorTyping._FlushPendingInputItems(This);

        var fontVariants = (FontVariants)((TextSelection)This.Selection).GetCurrentValue(Typography.VariantsProperty);

        fontVariants = fontVariants == FontVariants.Subscript ? FontVariants.Normal : FontVariants.Subscript;

        _OnApplyProperty(This, Typography.VariantsProperty, fontVariants);
    }

    // Command handler fro Ctrl+Shift+"+" (non-numpad)
    private static void OnToggleSuperscript(object sender, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(sender);

        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection is not TextSelection) return;

        TextEditorTyping._FlushPendingInputItems(This);

        var fontVariants = (FontVariants)((TextSelection)This.Selection).GetCurrentValue(Typography.VariantsProperty);

        fontVariants = fontVariants == FontVariants.Superscript ? FontVariants.Normal : FontVariants.Superscript;

        _OnApplyProperty(This, Typography.VariantsProperty, fontVariants);
    }

    private static void OnIncreaseFontSize(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection is not TextSelection) return;

        TextEditorTyping._FlushPendingInputItems(This);

        if (This.Selection.IsEmpty)
        {
            // Springload an increased font size
            var fontSize = (double)((TextSelection)This.Selection).GetCurrentValue(TextElement.FontSizeProperty);
            if (fontSize == 0.0) return; // no characters available for font operation

            if (fontSize < MaxFontPoint)
            {
                fontSize += OneFontPoint;
                if (fontSize > MaxFontPoint) fontSize = MaxFontPoint;

                // The limiting constant is taken from Word UI - it suggests to choose font size from a range between 1 and 1638.
                _OnApplyProperty(This, TextElement.FontSizeProperty, fontSize);
            }
        }
        else
        {
            // Apply font size in incremental mode to a nonempty selection
            _OnApplyProperty(This, TextElement.FontSizeProperty, OneFontPoint, /*applyToParagraphs:*/false,
                PropertyValueAction.IncreaseByAbsoluteValue);
        }
    }

    private static void OnDecreaseFontSize(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection is not TextSelection) return;

        TextEditorTyping._FlushPendingInputItems(This);

        if (This.Selection.IsEmpty)
        {
            // Springload a decreased font size
            var fontSize = (double)((TextSelection)This.Selection).GetCurrentValue(TextElement.FontSizeProperty);
            if (fontSize == 0.0) return; // no characters available for font operation

            if (fontSize > OneFontPoint)
            {
                fontSize -= OneFontPoint;
                if (fontSize < OneFontPoint) fontSize = OneFontPoint;

                _OnApplyProperty(This, TextElement.FontSizeProperty, fontSize);
            }
        }
        else
        {
            // Apply font size in decremental mode to a nonempty selection
            _OnApplyProperty(This, TextElement.FontSizeProperty, OneFontPoint, /*applyToParagraphs:*/false,
                PropertyValueAction.DecreaseByAbsoluteValue);
        }
    }

    private static void OnApplyFontSize(object target, ExecutedRoutedEventArgs args)
    {
        if (args.Parameter == null) return; // Ignore the command if no argument provided
        var This = TextEditor._GetTextEditor(target);
        _OnApplyProperty(This, TextElement.FontSizeProperty, args.Parameter);
    }

    private static void OnApplyFontFamily(object target, ExecutedRoutedEventArgs args)
    {
        if (args.Parameter == null) return; // Ignore the command if no argument provided
        var This = TextEditor._GetTextEditor(target);
        _OnApplyProperty(This, TextElement.FontFamilyProperty, args.Parameter);
    }

    private static void OnApplyForeground(object target, ExecutedRoutedEventArgs args)
    {
        if (args.Parameter == null) return; // Ignore the command if no argument provided
        var This = TextEditor._GetTextEditor(target);
        _OnApplyProperty(This, TextElement.ForegroundProperty, args.Parameter);
    }

    private static void OnApplyBackground(object target, ExecutedRoutedEventArgs args)
    {
        if (args.Parameter == null) return; // Ignore the command if no argument provided
        var This = TextEditor._GetTextEditor(target);
        _OnApplyProperty(This, TextElement.BackgroundProperty, args.Parameter);
    }

    private static void OnToggleSpellCheck(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null || !This._IsEnabled || This.IsReadOnly) return;

        This.IsSpellCheckEnabled = !This.IsSpellCheckEnabled;
    }

    private static void OnApplyInlineFlowDirectionRTL(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);
        _OnApplyProperty(This, Inline.FlowDirectionProperty, FlowDirection.RightToLeft);
    }

    private static void OnApplyInlineFlowDirectionLTR(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);
        _OnApplyProperty(This, Inline.FlowDirectionProperty, FlowDirection.LeftToRight);
    }


    private static void OnQueryStatusNYI(object target, CanExecuteRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null) return;

        args.CanExecute = true;
    }
}