// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;

// Command

//
// Description: Command definitions for Rich Text Editing.
//

namespace System.Windows.Documents;

public static class EditingCommands
{
    private static readonly object _synchronize = new();

    // Input commands
    private static RoutedUICommand _ToggleInsert;
    private static RoutedUICommand _Delete;
    private static RoutedUICommand _Clear;
    private static RoutedUICommand _Backspace;
    private static RoutedUICommand _DeleteNextWord;
    private static RoutedUICommand _DeletePreviousWord;
    private static RoutedUICommand _EnterParagraphBreak;
    private static RoutedUICommand _EnterLineBreak;
    private static RoutedUICommand _TabForward;
    private static RoutedUICommand _TabBackward;
    private static RoutedUICommand _Space;
    private static RoutedUICommand _ShiftSpace;

    // Caret navigation commands
    private static RoutedUICommand _MoveRightByCharacter;
    private static RoutedUICommand _MoveLeftByCharacter;
    private static RoutedUICommand _MoveRightByWord;
    private static RoutedUICommand _MoveLeftByWord;
    private static RoutedUICommand _MoveDownByLine;
    private static RoutedUICommand _MoveUpByLine;
    private static RoutedUICommand _MoveDownByParagraph;
    private static RoutedUICommand _MoveUpByParagraph;
    private static RoutedUICommand _MoveDownByPage;
    private static RoutedUICommand _MoveUpByPage;
    private static RoutedUICommand _MoveToLineStart;
    private static RoutedUICommand _MoveToLineEnd;
    private static RoutedUICommand _MoveToColumnStart;
    private static RoutedUICommand _MoveToColumnEnd;
    private static RoutedUICommand _MoveToWindowTop;
    private static RoutedUICommand _MoveToWindowBottom;
    private static RoutedUICommand _MoveToDocumentStart;
    private static RoutedUICommand _MoveToDocumentEnd;

    // Selection extension commands
    private static RoutedUICommand _SelectRightByCharacter;
    private static RoutedUICommand _SelectLeftByCharacter;
    private static RoutedUICommand _SelectRightByWord;
    private static RoutedUICommand _SelectLeftByWord;
    private static RoutedUICommand _SelectDownByLine;
    private static RoutedUICommand _SelectUpByLine;
    private static RoutedUICommand _SelectDownByParagraph;
    private static RoutedUICommand _SelectUpByParagraph;
    private static RoutedUICommand _SelectDownByPage;
    private static RoutedUICommand _SelectUpByPage;
    private static RoutedUICommand _SelectToLineStart;
    private static RoutedUICommand _SelectToLineEnd;
    private static RoutedUICommand _SelectToColumnStart;
    private static RoutedUICommand _SelectToColumnEnd;
    private static RoutedUICommand _SelectToWindowTop;
    private static RoutedUICommand _SelectToWindowBottom;
    private static RoutedUICommand _SelectToDocumentStart;
    private static RoutedUICommand _SelectToDocumentEnd;

    // Character editing commands
    private static RoutedUICommand _CopyFormat;
    private static RoutedUICommand _PasteFormat;
    private static RoutedUICommand _ResetFormat;
    private static RoutedUICommand _ToggleBold;
    private static RoutedUICommand _ToggleItalic;
    private static RoutedUICommand _ToggleUnderline;
    private static RoutedUICommand _ToggleSubscript;
    private static RoutedUICommand _ToggleSuperscript;
    private static RoutedUICommand _IncreaseFontSize;
    private static RoutedUICommand _DecreaseFontSize;
    private static RoutedUICommand _ApplyFontSize;
    private static RoutedUICommand _ApplyFontFamily;
    private static RoutedUICommand _ApplyForeground;
    private static RoutedUICommand _ApplyBackground;
    private static RoutedUICommand _ToggleSpellCheck;
    private static RoutedUICommand _ApplyInlineFlowDirectionRTL;
    private static RoutedUICommand _ApplyInlineFlowDirectionLTR;

    // Paragraph editing commands
    private static RoutedUICommand _AlignLeft;
    private static RoutedUICommand _AlignCenter;
    private static RoutedUICommand _AlignRight;
    private static RoutedUICommand _AlignJustify;
    private static RoutedUICommand _ApplySingleSpace;
    private static RoutedUICommand _ApplyOneAndAHalfSpace;
    private static RoutedUICommand _ApplyDoubleSpace;
    private static RoutedUICommand _IncreaseIndentation;
    private static RoutedUICommand _DecreaseIndentation;
    private static RoutedUICommand _ApplyParagraphFlowDirectionRTL;
    private static RoutedUICommand _ApplyParagraphFlowDirectionLTR;

    // List editing commands
    private static RoutedUICommand _RemoveListMarkers;
    private static RoutedUICommand _ToggleBullets;
    private static RoutedUICommand _ToggleNumbering;

    // Table editing commands
    private static RoutedUICommand _InsertTable;
    private static RoutedUICommand _InsertRows;
    private static RoutedUICommand _InsertColumns;
    private static RoutedUICommand _DeleteRows;
    private static RoutedUICommand _DeleteColumns;
    private static RoutedUICommand _MergeCells;
    private static RoutedUICommand _SplitCell;

    // Spelling Commands
    private static RoutedUICommand _CorrectSpellingError;
    private static RoutedUICommand _IgnoreSpellingError;


    // Typing Commands
    public static RoutedUICommand ToggleInsert => EnsureCommand(ref _ToggleInsert, "ToggleInsert");

    public static RoutedUICommand Delete => EnsureCommand(ref _Delete, "Delete");

    internal static RoutedUICommand Clear => EnsureCommand(ref _Clear, "Clear");

    public static RoutedUICommand Backspace => EnsureCommand(ref _Backspace, "Backspace");

    public static RoutedUICommand DeleteNextWord => EnsureCommand(ref _DeleteNextWord, "DeleteNextWord");

    public static RoutedUICommand DeletePreviousWord => EnsureCommand(ref _DeletePreviousWord, "DeletePreviousWord");

    public static RoutedUICommand EnterParagraphBreak => EnsureCommand(ref _EnterParagraphBreak, "EnterParagraphBreak");

    public static RoutedUICommand EnterLineBreak => EnsureCommand(ref _EnterLineBreak, "EnterLineBreak");

    public static RoutedUICommand TabForward => EnsureCommand(ref _TabForward, "TabForward");

    public static RoutedUICommand TabBackward => EnsureCommand(ref _TabBackward, "TabBackward");

    // Caret navigation commands
    public static RoutedUICommand MoveRightByCharacter =>
        EnsureCommand(ref _MoveRightByCharacter, "MoveRightByCharacter");

    public static RoutedUICommand MoveLeftByCharacter => EnsureCommand(ref _MoveLeftByCharacter, "MoveLeftByCharacter");

    public static RoutedUICommand MoveRightByWord => EnsureCommand(ref _MoveRightByWord, "MoveRightByWord");

    public static RoutedUICommand MoveLeftByWord => EnsureCommand(ref _MoveLeftByWord, "MoveLeftByWord");

    public static RoutedUICommand MoveDownByLine => EnsureCommand(ref _MoveDownByLine, "MoveDownByLine");

    public static RoutedUICommand MoveUpByLine => EnsureCommand(ref _MoveUpByLine, "MoveUpByLine");

    public static RoutedUICommand MoveDownByParagraph => EnsureCommand(ref _MoveDownByParagraph, "MoveDownByParagraph");

    public static RoutedUICommand MoveUpByParagraph => EnsureCommand(ref _MoveUpByParagraph, "MoveUpByParagraph");

    public static RoutedUICommand MoveDownByPage => EnsureCommand(ref _MoveDownByPage, "MoveDownByPage");

    public static RoutedUICommand MoveUpByPage => EnsureCommand(ref _MoveUpByPage, "MoveUpByPage");

    public static RoutedUICommand MoveToLineStart => EnsureCommand(ref _MoveToLineStart, "MoveToLineStart");

    public static RoutedUICommand MoveToLineEnd => EnsureCommand(ref _MoveToLineEnd, "MoveToLineEnd");

    public static RoutedUICommand MoveToDocumentStart => EnsureCommand(ref _MoveToDocumentStart, "MoveToDocumentStart");

    public static RoutedUICommand MoveToDocumentEnd => EnsureCommand(ref _MoveToDocumentEnd, "MoveToDocumentEnd");

    // Selection extension commands

    public static RoutedUICommand SelectRightByCharacter =>
        EnsureCommand(ref _SelectRightByCharacter, "SelectRightByCharacter");

    public static RoutedUICommand SelectLeftByCharacter =>
        EnsureCommand(ref _SelectLeftByCharacter, "SelectLeftByCharacter");

    public static RoutedUICommand SelectRightByWord => EnsureCommand(ref _SelectRightByWord, "SelectRightByWord");

    public static RoutedUICommand SelectLeftByWord => EnsureCommand(ref _SelectLeftByWord, "SelectLeftByWord");

    public static RoutedUICommand SelectDownByLine => EnsureCommand(ref _SelectDownByLine, "SelectDownByLine");

    public static RoutedUICommand SelectUpByLine => EnsureCommand(ref _SelectUpByLine, "SelectUpByLine");

    public static RoutedUICommand SelectDownByParagraph =>
        EnsureCommand(ref _SelectDownByParagraph, "SelectDownByParagraph");

    public static RoutedUICommand SelectUpByParagraph => EnsureCommand(ref _SelectUpByParagraph, "SelectUpByParagraph");

    public static RoutedUICommand SelectDownByPage => EnsureCommand(ref _SelectDownByPage, "SelectDownByPage");

    public static RoutedUICommand SelectUpByPage => EnsureCommand(ref _SelectUpByPage, "SelectUpByPage");

    public static RoutedUICommand SelectToLineStart => EnsureCommand(ref _SelectToLineStart, "SelectToLineStart");

    public static RoutedUICommand SelectToLineEnd => EnsureCommand(ref _SelectToLineEnd, "SelectToLineEnd");

    public static RoutedUICommand SelectToDocumentStart =>
        EnsureCommand(ref _SelectToDocumentStart, "SelectToDocumentStart");

    public static RoutedUICommand SelectToDocumentEnd => EnsureCommand(ref _SelectToDocumentEnd, "SelectToDocumentEnd");

    // Character editing commands

    public static RoutedUICommand ToggleBold => EnsureCommand(ref _ToggleBold, "ToggleBold");

    public static RoutedUICommand ToggleItalic => EnsureCommand(ref _ToggleItalic, "ToggleItalic");

    public static RoutedUICommand ToggleUnderline => EnsureCommand(ref _ToggleUnderline, "ToggleUnderline");

    public static RoutedUICommand ToggleSubscript => EnsureCommand(ref _ToggleSubscript, "ToggleSubscript");

    public static RoutedUICommand ToggleSuperscript => EnsureCommand(ref _ToggleSuperscript, "ToggleSuperscript");

    public static RoutedUICommand IncreaseFontSize => EnsureCommand(ref _IncreaseFontSize, "IncreaseFontSize");

    public static RoutedUICommand DecreaseFontSize => EnsureCommand(ref _DecreaseFontSize, "DecreaseFontSize");

    // Paragraph editing commands

    public static RoutedUICommand AlignLeft => EnsureCommand(ref _AlignLeft, "AlignLeft");

    public static RoutedUICommand AlignCenter => EnsureCommand(ref _AlignCenter, "AlignCenter");

    public static RoutedUICommand AlignRight => EnsureCommand(ref _AlignRight, "AlignRight");

    public static RoutedUICommand AlignJustify => EnsureCommand(ref _AlignJustify, "AlignJustify");

    // List editing commands

    public static RoutedUICommand ToggleBullets => EnsureCommand(ref _ToggleBullets, "ToggleBullets");

    public static RoutedUICommand ToggleNumbering => EnsureCommand(ref _ToggleNumbering, "ToggleNumbering");

    public static RoutedUICommand IncreaseIndentation => EnsureCommand(ref _IncreaseIndentation, "IncreaseIndentation");

    public static RoutedUICommand DecreaseIndentation => EnsureCommand(ref _DecreaseIndentation, "DecreaseIndentation");

    // Spelling commands

    public static RoutedUICommand CorrectSpellingError =>
        EnsureCommand(ref _CorrectSpellingError, "CorrectSpellingError");

    public static RoutedUICommand IgnoreSpellingError => EnsureCommand(ref _IgnoreSpellingError, "IgnoreSpellingError");


    // NOTE: The following pieces of code must be maintained consistently
    //      f) Re-expose via reflection in Lexicon

    // Typing commands
    internal static RoutedUICommand Space => EnsureCommand(ref _Space, "Space");
    internal static RoutedUICommand ShiftSpace => EnsureCommand(ref _ShiftSpace, "ShiftSpace");

    // Caret navigation commands
    internal static RoutedUICommand MoveToColumnStart => EnsureCommand(ref _MoveToColumnStart, "MoveToColumnStart");
    internal static RoutedUICommand MoveToColumnEnd => EnsureCommand(ref _MoveToColumnEnd, "MoveToColumnEnd");
    internal static RoutedUICommand MoveToWindowTop => EnsureCommand(ref _MoveToWindowTop, "MoveToWindowTop");
    internal static RoutedUICommand MoveToWindowBottom => EnsureCommand(ref _MoveToWindowBottom, "MoveToWindowBottom");

    // Selection extension commands
    internal static RoutedUICommand SelectToColumnStart =>
        EnsureCommand(ref _SelectToColumnStart, "SelectToColumnStart");

    internal static RoutedUICommand SelectToColumnEnd => EnsureCommand(ref _SelectToColumnEnd, "SelectToColumnEnd");
    internal static RoutedUICommand SelectToWindowTop => EnsureCommand(ref _SelectToWindowTop, "SelectToWindowTop");

    internal static RoutedUICommand SelectToWindowBottom =>
        EnsureCommand(ref _SelectToWindowBottom, "SelectToWindowBottom");

    // Character editing commands
    internal static RoutedUICommand ResetFormat => EnsureCommand(ref _ResetFormat, "ResetFormat");
    internal static RoutedUICommand ToggleSpellCheck => EnsureCommand(ref _ToggleSpellCheck, "ToggleSpellCheck");

    // BEGIN Application Compatibility Note
    // The following commands are internal, but they are exposed publicly
    // from our command converter.  We cannot change this behavior
    // because it is well documented.  For example, in the
    // "WPF XAML Vocabulary Specification 2006" found here:
    // http://msdn.microsoft.com/en-us/library/dd361848(PROT.10).aspx
    internal static RoutedUICommand ApplyFontSize => EnsureCommand(ref _ApplyFontSize, "ApplyFontSize");
    internal static RoutedUICommand ApplyFontFamily => EnsureCommand(ref _ApplyFontFamily, "ApplyFontFamily");
    internal static RoutedUICommand ApplyForeground => EnsureCommand(ref _ApplyForeground, "ApplyForeground");

    internal static RoutedUICommand ApplyBackground => EnsureCommand(ref _ApplyBackground, "ApplyBackground");
    // END Application Compatibility Note

    internal static RoutedUICommand ApplyInlineFlowDirectionRTL =>
        EnsureCommand(ref _ApplyInlineFlowDirectionRTL, "ApplyInlineFlowDirectionRTL");

    internal static RoutedUICommand ApplyInlineFlowDirectionLTR =>
        EnsureCommand(ref _ApplyInlineFlowDirectionLTR, "ApplyInlineFlowDirectionLTR");

    // Paragraph editing commands
    internal static RoutedUICommand ApplySingleSpace => EnsureCommand(ref _ApplySingleSpace, "ApplySingleSpace");

    internal static RoutedUICommand ApplyOneAndAHalfSpace =>
        EnsureCommand(ref _ApplyOneAndAHalfSpace, "ApplyOneAndAHalfSpace");

    internal static RoutedUICommand ApplyDoubleSpace => EnsureCommand(ref _ApplyDoubleSpace, "ApplyDoubleSpace");

    internal static RoutedUICommand ApplyParagraphFlowDirectionRTL =>
        EnsureCommand(ref _ApplyParagraphFlowDirectionRTL, "ApplyParagraphFlowDirectionRTL");

    internal static RoutedUICommand ApplyParagraphFlowDirectionLTR =>
        EnsureCommand(ref _ApplyParagraphFlowDirectionLTR, "ApplyParagraphFlowDirectionLTR");

    // CopyPaste Commands
    internal static RoutedUICommand CopyFormat => EnsureCommand(ref _CopyFormat, "CopyFormat");
    internal static RoutedUICommand PasteFormat => EnsureCommand(ref _PasteFormat, "PasteFormat");

    // List editing commands
    internal static RoutedUICommand RemoveListMarkers => EnsureCommand(ref _RemoveListMarkers, "RemoveListMarkers");

    // Table editing commands
    internal static RoutedUICommand InsertTable => EnsureCommand(ref _InsertTable, "InsertTable");
    internal static RoutedUICommand InsertRows => EnsureCommand(ref _InsertRows, "InsertRows");
    internal static RoutedUICommand InsertColumns => EnsureCommand(ref _InsertColumns, "InsertColumns");
    internal static RoutedUICommand DeleteRows => EnsureCommand(ref _DeleteRows, "DeleteRows");
    internal static RoutedUICommand DeleteColumns => EnsureCommand(ref _DeleteColumns, "DeleteColumns");
    internal static RoutedUICommand MergeCells => EnsureCommand(ref _MergeCells, "MergeCells");
    internal static RoutedUICommand SplitCell => EnsureCommand(ref _SplitCell, "SplitCell");


    // Initializes a static command definition - by demand
    private static RoutedUICommand EnsureCommand(ref RoutedUICommand command, string commandPropertyName)
    {
        lock (_synchronize)
        {
            // The first parameter should be localized
            command ??= new RoutedUICommand(commandPropertyName, commandPropertyName, typeof(EditingCommands));
        }

        return command;
    }
}