// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;
using MS.Internal.Commands;

// CommandHelpers

//
// Description: A Component of TextEditor supporting Table editing commands
//

namespace System.Windows.Documents;

internal static class TextEditorTables
{
    private const string KeyDeleteColumns = "Alt+Ctrl+Shift+D";
    private const string KeyInsertColumns = "Alt+Ctrl+Shift+C";
    private const string KeyInsertRows = "Alt+Ctrl+Shift+R";
    private const string KeyInsertTable = "Alt+Ctrl+Shift+T";
    private const string KeyMergeCells = "Alt+Ctrl+Shift+M";
    private const string KeySplitCell = "Alt+Ctrl+Shift+S";


    // Registers all text editing command handlers for a given control type
    internal static void _RegisterClassHandlers(Type controlType, bool registerEventListeners)
    {
        var onTableCommand = new ExecutedRoutedEventHandler(OnTableCommand);
        var onQueryStatusNYI = new CanExecuteRoutedEventHandler(OnQueryStatusNYI);

        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.InsertTable, onTableCommand,
            onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyInsertTable, nameof(SR.KeyInsertTableDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.InsertRows, onTableCommand, onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyInsertRows, nameof(SR.KeyInsertRowsDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.InsertColumns, onTableCommand,
            onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyInsertColumns, nameof(SR.KeyInsertColumnsDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.DeleteRows, onTableCommand, onQueryStatusNYI,
            nameof(SR.KeyDeleteRows), nameof(SR.KeyDeleteRowsDisplayString));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.DeleteColumns, onTableCommand,
            onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyDeleteColumns, nameof(SR.KeyDeleteColumnsDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.MergeCells, onTableCommand, onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeyMergeCells, nameof(SR.KeyMergeCellsDisplayString)));
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.SplitCell, onTableCommand, onQueryStatusNYI,
            KeyGesture.CreateFromResourceStrings(KeySplitCell, nameof(SR.KeySplitCellDisplayString)));
    }


    private static void OnTableCommand(object target, ExecutedRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null || !This._IsEnabled || This.IsReadOnly || !This.AcceptsRichContent ||
            This.Selection is not TextSelection) return;

        TextEditorTyping._FlushPendingInputItems(This);

        // Forget previously suggested horizontal position
        TextEditorSelection._ClearSuggestedX(This);

        // Execute the command
        if (args.Command == EditingCommands.InsertTable)
            ((TextSelection)This.Selection).InsertTable( /*rowCount:*/4, /*columnCount:*/ 4);
        else if (args.Command == EditingCommands.InsertRows)
            ((TextSelection)This.Selection).InsertRows(+1);
        else if (args.Command == EditingCommands.InsertColumns)
            ((TextSelection)This.Selection).InsertColumns(+1);
        else if (args.Command == EditingCommands.DeleteRows)
            ((TextSelection)This.Selection).DeleteRows();
        else if (args.Command == EditingCommands.DeleteColumns)
            ((TextSelection)This.Selection).DeleteColumns();
        else if (args.Command == EditingCommands.MergeCells)
            ((TextSelection)This.Selection).MergeCells();
        else if (args.Command == EditingCommands.SplitCell)
            ((TextSelection)This.Selection).SplitCell(1000, 1000); // Split all ways to possible maximum
    }


    private static void OnQueryStatusNYI(object target, CanExecuteRoutedEventArgs args)
    {
        var This = TextEditor._GetTextEditor(target);

        if (This == null) return;

        args.CanExecute = true;
    }
}