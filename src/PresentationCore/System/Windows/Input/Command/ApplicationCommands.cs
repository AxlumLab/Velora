// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: The ApplicationCommands class defines a standard set of commands that are required in most applications.
//              The goal of these commands is to unify input, programming model and UI for the most common actions in
//              Windows applications thus providing a standard interface for such common commands.
//
//              See spec at : http://avalon/CoreUI/Specs%20%20Eventing%20and%20Commanding/CommandLibrarySpec.mht

using MS.Internal;

namespace System.Windows.Input;

public static class ApplicationCommands
{
    private const string ContextMenuKey = "Shift+F10;Apps";
    private const string CopyKey = "Ctrl+C;Ctrl+Insert";
    private const string CutKey = "Ctrl+X;Shift+Delete";
    private const string DeleteKey = "Del";
    private const string FindKey = "Ctrl+F";
    private const string HelpKey = "F1";
    private const string NewKey = "Ctrl+N";
    private const string OpenKey = "Ctrl+O";
    private const string PasteKey = "Ctrl+V;Shift+Insert";
    private const string PrintKey = "Ctrl+P";
    private const string PrintPreviewKey = "Ctrl+F2";
    private const string PropertiesKey = "F4";
    private const string RedoKey = "Ctrl+Y";
    private const string ReplaceKey = "Ctrl+H";
    private const string SaveKey = "Ctrl+S";
    private const string SelectAllKey = "Ctrl+A";
    private const string StopKey = "Esc";
    private const string UndoKey = "Ctrl+Z";

    private static readonly RoutedUICommand[] _internalCommands = new RoutedUICommand[(int)CommandId.Last];
    public static RoutedUICommand Cut => _EnsureCommand(CommandId.Cut);

    public static RoutedUICommand Copy => _EnsureCommand(CommandId.Copy);

    public static RoutedUICommand Paste => _EnsureCommand(CommandId.Paste);

    public static RoutedUICommand Delete => _EnsureCommand(CommandId.Delete);

    public static RoutedUICommand Undo => _EnsureCommand(CommandId.Undo);

    public static RoutedUICommand Redo => _EnsureCommand(CommandId.Redo);

    public static RoutedUICommand Find => _EnsureCommand(CommandId.Find);

    public static RoutedUICommand Replace => _EnsureCommand(CommandId.Replace);

    public static RoutedUICommand SelectAll => _EnsureCommand(CommandId.SelectAll);

    public static RoutedUICommand Help => _EnsureCommand(CommandId.Help);

    public static RoutedUICommand New => _EnsureCommand(CommandId.New);

    public static RoutedUICommand Open => _EnsureCommand(CommandId.Open);

    public static RoutedUICommand Close => _EnsureCommand(CommandId.Close);


    public static RoutedUICommand Save => _EnsureCommand(CommandId.Save);

    public static RoutedUICommand SaveAs => _EnsureCommand(CommandId.SaveAs);

    public static RoutedUICommand Print => _EnsureCommand(CommandId.Print);

    public static RoutedUICommand CancelPrint => _EnsureCommand(CommandId.CancelPrint);

    public static RoutedUICommand PrintPreview => _EnsureCommand(CommandId.PrintPreview);

    public static RoutedUICommand Properties => _EnsureCommand(CommandId.Properties);

    public static RoutedUICommand ContextMenu => _EnsureCommand(CommandId.ContextMenu);

    public static RoutedUICommand Stop => _EnsureCommand(CommandId.Stop);

    public static RoutedUICommand CorrectionList => _EnsureCommand(CommandId.CorrectionList);

    public static RoutedUICommand NotACommand => _EnsureCommand(CommandId.NotACommand);


    private static string GetPropertyName(CommandId commandId)
    {
        var propertyName = string.Empty;

        switch (commandId)
        {
            case CommandId.Cut: propertyName = "Cut"; break;
            case CommandId.Copy: propertyName = "Copy"; break;
            case CommandId.Paste: propertyName = "Paste"; break;
            case CommandId.Undo: propertyName = "Undo"; break;
            case CommandId.Redo: propertyName = "Redo"; break;
            case CommandId.Delete: propertyName = "Delete"; break;
            case CommandId.Find: propertyName = "Find"; break;
            case CommandId.Replace: propertyName = "Replace"; break;
            case CommandId.Help: propertyName = "Help"; break;
            case CommandId.New: propertyName = "New"; break;
            case CommandId.Open: propertyName = "Open"; break;
            case CommandId.Save: propertyName = "Save"; break;
            case CommandId.SaveAs: propertyName = "SaveAs"; break;
            case CommandId.Close: propertyName = "Close"; break;
            case CommandId.Print: propertyName = "Print"; break;
            case CommandId.CancelPrint: propertyName = "CancelPrint"; break;
            case CommandId.PrintPreview: propertyName = "PrintPreview"; break;
            case CommandId.Properties: propertyName = "Properties"; break;
            case CommandId.ContextMenu: propertyName = "ContextMenu"; break;
            case CommandId.CorrectionList: propertyName = "CorrectionList"; break;
            case CommandId.SelectAll: propertyName = "SelectAll"; break;
            case CommandId.Stop: propertyName = "Stop"; break;
            case CommandId.NotACommand: propertyName = "NotACommand"; break;
        }

        return propertyName;
    }

    internal static string GetUIText(byte commandId)
    {
        var uiText = string.Empty;

        switch ((CommandId)commandId)
        {
            case CommandId.Cut: uiText = SR.CutText; break;
            case CommandId.Copy: uiText = SR.CopyText; break;
            case CommandId.Paste: uiText = SR.PasteText; break;
            case CommandId.Undo: uiText = SR.UndoText; break;
            case CommandId.Redo: uiText = SR.RedoText; break;
            case CommandId.Delete: uiText = SR.DeleteText; break;
            case CommandId.Find: uiText = SR.FindText; break;
            case CommandId.Replace: uiText = SR.ReplaceText; break;
            case CommandId.SelectAll: uiText = SR.SelectAllText; break;
            case CommandId.Help: uiText = SR.HelpText; break;
            case CommandId.New: uiText = SR.NewText; break;
            case CommandId.Open: uiText = SR.OpenText; break;
            case CommandId.Save: uiText = SR.SaveText; break;
            case CommandId.SaveAs: uiText = SR.SaveAsText; break;
            case CommandId.Print: uiText = SR.PrintText; break;
            case CommandId.CancelPrint: uiText = SR.CancelPrintText; break;
            case CommandId.PrintPreview: uiText = SR.PrintPreviewText; break;
            case CommandId.Close: uiText = SR.CloseText; break;
            case CommandId.ContextMenu: uiText = SR.ContextMenuText; break;
            case CommandId.CorrectionList: uiText = SR.CorrectionListText; break;
            case CommandId.Properties: uiText = SR.PropertiesText; break;
            case CommandId.Stop: uiText = SR.StopText; break;
            case CommandId.NotACommand: uiText = SR.NotACommandText; break;
        }

        return uiText;
    }

    internal static InputGestureCollection LoadDefaultGestureFromResource(byte commandId)
    {
        InputGestureCollection gestures = new();

        //Standard Commands
        switch ((CommandId)commandId)
        {
            case CommandId.Cut:
                KeyGesture.AddGesturesFromResourceStrings(
                    CutKey,
                    SR.CutKeyDisplayString,
                    gestures);
                break;
            case CommandId.Copy:
                KeyGesture.AddGesturesFromResourceStrings(
                    CopyKey,
                    SR.CopyKeyDisplayString,
                    gestures);
                break;
            case CommandId.Paste:
                KeyGesture.AddGesturesFromResourceStrings(
                    PasteKey,
                    SR.PasteKeyDisplayString,
                    gestures);
                break;
            case CommandId.Undo:
                KeyGesture.AddGesturesFromResourceStrings(
                    UndoKey,
                    SR.UndoKeyDisplayString,
                    gestures);
                break;
            case CommandId.Redo:
                KeyGesture.AddGesturesFromResourceStrings(
                    RedoKey,
                    SR.RedoKeyDisplayString,
                    gestures);
                break;
            case CommandId.Delete:
                KeyGesture.AddGesturesFromResourceStrings(
                    DeleteKey,
                    SR.DeleteKeyDisplayString,
                    gestures);
                break;
            case CommandId.Find:
                KeyGesture.AddGesturesFromResourceStrings(
                    FindKey,
                    SR.FindKeyDisplayString,
                    gestures);
                break;
            case CommandId.Replace:
                KeyGesture.AddGesturesFromResourceStrings(
                    ReplaceKey,
                    SR.ReplaceKeyDisplayString,
                    gestures);
                break;
            case CommandId.SelectAll:
                KeyGesture.AddGesturesFromResourceStrings(
                    SelectAllKey,
                    SR.SelectAllKeyDisplayString,
                    gestures);
                break;
            case CommandId.Help:
                KeyGesture.AddGesturesFromResourceStrings(
                    HelpKey,
                    SR.HelpKeyDisplayString,
                    gestures);
                break;
            case CommandId.New:
                KeyGesture.AddGesturesFromResourceStrings(
                    NewKey,
                    SR.NewKeyDisplayString,
                    gestures);
                break;
            case CommandId.Open:
                KeyGesture.AddGesturesFromResourceStrings(
                    OpenKey,
                    SR.OpenKeyDisplayString,
                    gestures);
                break;
            case CommandId.Save:
                KeyGesture.AddGesturesFromResourceStrings(
                    SaveKey,
                    SR.SaveKeyDisplayString,
                    gestures);
                break;
            case CommandId.SaveAs:
                break; // there are no default bindings for  CommandId.SaveAs
            case CommandId.Print:
                KeyGesture.AddGesturesFromResourceStrings(
                    PrintKey,
                    SR.PrintKeyDisplayString,
                    gestures);
                break;
            case CommandId.CancelPrint:
                break; // there are no default bindings for  CommandId.CancelPrint
            case CommandId.PrintPreview:
                KeyGesture.AddGesturesFromResourceStrings(
                    PrintPreviewKey,
                    SR.PrintPreviewKeyDisplayString,
                    gestures);
                break;
            case CommandId.Close:
                break; // there are no default bindings for  CommandId.Close
            case CommandId.ContextMenu:
                KeyGesture.AddGesturesFromResourceStrings(
                    ContextMenuKey,
                    SR.ContextMenuKeyDisplayString,
                    gestures);
                break;
            case CommandId.CorrectionList:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.CorrectionListKey,
                    SR.CorrectionListKeyDisplayString,
                    gestures);
                break;
            case CommandId.Properties:
                KeyGesture.AddGesturesFromResourceStrings(
                    PropertiesKey,
                    SR.PropertiesKeyDisplayString,
                    gestures);
                break;
            case CommandId.Stop:
                KeyGesture.AddGesturesFromResourceStrings(
                    StopKey,
                    SR.StopKeyDisplayString,
                    gestures);
                break;
            case CommandId.NotACommand:
                break; // there are no default bindings for  CommandId.NotACommand
        }

        return gestures;
    }


    private static RoutedUICommand _EnsureCommand(CommandId idCommand)
    {
        if (idCommand is >= 0 and < CommandId.Last)
        {
            lock (_internalCommands.SyncRoot)
            {
                if (_internalCommands[(int)idCommand] == null)
                {
                    var newCommand = CommandLibraryHelper.CreateUICommand(
                        GetPropertyName(idCommand),
                        typeof(ApplicationCommands), (byte)idCommand);

                    _internalCommands[(int)idCommand] = newCommand;
                }
            }

            return _internalCommands[(int)idCommand];
        }

        return null;
    }

    // these constants will go away in future, its just to index into the right one.
    private enum CommandId : byte
    {
        Cut = 0,
        Copy = 1,
        Paste = 2,
        Undo = 3,
        Redo = 4,
        Delete = 5,
        Find = 6,
        Replace = 7,
        Help = 8,
        SelectAll = 9,
        New = 10,
        Open = 11,
        Save = 12,
        SaveAs = 13,
        Print = 14,
        CancelPrint = 15,
        PrintPreview = 16,
        Close = 17,
        Properties = 18,
        ContextMenu = 19,
        CorrectionList = 20,
        Stop = 21,
        NotACommand = 22,

        // Last
        Last = 23
    }
}