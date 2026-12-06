// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: The ComponentCommands class defines a standard set of commands that are required in Controls.
//
//              See spec at : http://avalon/CoreUI/Specs%20%20Eventing%20and%20Commanding/CommandLibrarySpec.mht

namespace System.Windows.Input;

public static class ComponentCommands
{
    private const string ExtendSelectionDownKey = "Shift+Down";
    private const string ExtendSelectionLeftKey = "Shift+Left";
    private const string ExtendSelectionRightKey = "Shift+Right";
    private const string ExtendSelectionUpKey = "Shift+Up";
    private const string MoveDownKey = "Down";
    private const string MoveFocusBackKey = "Ctrl+Left";
    private const string MoveFocusDownKey = "Ctrl+Down";
    private const string MoveFocusForwardKey = "Ctrl+Right";
    private const string MoveFocusPageDownKey = "Ctrl+PageDown";
    private const string MoveFocusPageUpKey = "Ctrl+PageUp";
    private const string MoveFocusUpKey = "Ctrl+Up";
    private const string MoveLeftKey = "Left";
    private const string MoveRightKey = "Right";
    private const string MoveToEndKey = "End";
    private const string MoveToHomeKey = "Home";
    private const string MoveToPageDownKey = "PageDown";
    private const string MoveToPageUpKey = "PageUp";
    private const string MoveUpKey = "Up";
    private const string ScrollPageDownKey = "PageDown";
    private const string ScrollPageUpKey = "PageUp";
    private const string SelectToEndKey = "Shift+End";
    private const string SelectToHomeKey = "Shift+Home";
    private const string SelectToPageDownKey = "Shift+PageDown";
    private const string SelectToPageUpKey = "Shift+PageUp";

    private static readonly RoutedUICommand[] _internalCommands = new RoutedUICommand[(int)CommandId.Last];

    public static RoutedUICommand ScrollPageUp => _EnsureCommand(CommandId.ScrollPageUp);

    public static RoutedUICommand ScrollPageDown => _EnsureCommand(CommandId.ScrollPageDown);

    public static RoutedUICommand ScrollPageLeft => _EnsureCommand(CommandId.ScrollPageLeft);

    public static RoutedUICommand ScrollPageRight => _EnsureCommand(CommandId.ScrollPageRight);

    public static RoutedUICommand ScrollByLine => _EnsureCommand(CommandId.ScrollByLine);

    public static RoutedUICommand MoveLeft => _EnsureCommand(CommandId.MoveLeft);

    public static RoutedUICommand MoveRight => _EnsureCommand(CommandId.MoveRight);

    public static RoutedUICommand MoveUp => _EnsureCommand(CommandId.MoveUp);

    public static RoutedUICommand MoveDown => _EnsureCommand(CommandId.MoveDown);

    public static RoutedUICommand MoveToHome => _EnsureCommand(CommandId.MoveToHome);

    public static RoutedUICommand MoveToEnd => _EnsureCommand(CommandId.MoveToEnd);

    public static RoutedUICommand MoveToPageUp => _EnsureCommand(CommandId.MoveToPageUp);

    public static RoutedUICommand MoveToPageDown => _EnsureCommand(CommandId.MoveToPageDown);

    public static RoutedUICommand ExtendSelectionUp => _EnsureCommand(CommandId.ExtendSelectionUp);

    public static RoutedUICommand ExtendSelectionDown => _EnsureCommand(CommandId.ExtendSelectionDown);

    public static RoutedUICommand ExtendSelectionLeft => _EnsureCommand(CommandId.ExtendSelectionLeft);

    public static RoutedUICommand ExtendSelectionRight => _EnsureCommand(CommandId.ExtendSelectionRight);

    public static RoutedUICommand SelectToHome => _EnsureCommand(CommandId.SelectToHome);

    public static RoutedUICommand SelectToEnd => _EnsureCommand(CommandId.SelectToEnd);

    public static RoutedUICommand SelectToPageUp => _EnsureCommand(CommandId.SelectToPageUp);

    public static RoutedUICommand SelectToPageDown => _EnsureCommand(CommandId.SelectToPageDown);

    public static RoutedUICommand MoveFocusUp => _EnsureCommand(CommandId.MoveFocusUp);

    public static RoutedUICommand MoveFocusDown => _EnsureCommand(CommandId.MoveFocusDown);

    public static RoutedUICommand MoveFocusForward => _EnsureCommand(CommandId.MoveFocusForward);

    public static RoutedUICommand MoveFocusBack => _EnsureCommand(CommandId.MoveFocusBack);

    public static RoutedUICommand MoveFocusPageUp => _EnsureCommand(CommandId.MoveFocusPageUp);

    public static RoutedUICommand MoveFocusPageDown => _EnsureCommand(CommandId.MoveFocusPageDown);


    private static string GetPropertyName(CommandId commandId)
    {
        var propertyName = string.Empty;

        switch (commandId)
        {
            case CommandId.ScrollPageUp: propertyName = "ScrollPageUp"; break;
            case CommandId.ScrollPageDown: propertyName = "ScrollPageDown"; break;
            case CommandId.ScrollPageLeft: propertyName = "ScrollPageLeft"; break;
            case CommandId.ScrollPageRight: propertyName = "ScrollPageRight"; break;
            case CommandId.ScrollByLine: propertyName = "ScrollByLine"; break;
            case CommandId.MoveLeft: propertyName = "MoveLeft"; break;
            case CommandId.MoveRight: propertyName = "MoveRight"; break;
            case CommandId.MoveUp: propertyName = "MoveUp"; break;
            case CommandId.MoveDown: propertyName = "MoveDown"; break;
            case CommandId.ExtendSelectionUp: propertyName = "ExtendSelectionUp"; break;
            case CommandId.ExtendSelectionDown: propertyName = "ExtendSelectionDown"; break;
            case CommandId.ExtendSelectionLeft: propertyName = "ExtendSelectionLeft"; break;
            case CommandId.ExtendSelectionRight: propertyName = "ExtendSelectionRight"; break;
            case CommandId.MoveToHome: propertyName = "MoveToHome"; break;
            case CommandId.MoveToEnd: propertyName = "MoveToEnd"; break;
            case CommandId.MoveToPageUp: propertyName = "MoveToPageUp"; break;
            case CommandId.MoveToPageDown: propertyName = "MoveToPageDown"; break;
            case CommandId.SelectToHome: propertyName = "SelectToHome"; break;
            case CommandId.SelectToEnd: propertyName = "SelectToEnd"; break;
            case CommandId.SelectToPageDown: propertyName = "SelectToPageDown"; break;
            case CommandId.SelectToPageUp: propertyName = "SelectToPageUp"; break;
            case CommandId.MoveFocusUp: propertyName = "MoveFocusUp"; break;
            case CommandId.MoveFocusDown: propertyName = "MoveFocusDown"; break;
            case CommandId.MoveFocusBack: propertyName = "MoveFocusBack"; break;
            case CommandId.MoveFocusForward: propertyName = "MoveFocusForward"; break;
            case CommandId.MoveFocusPageUp: propertyName = "MoveFocusPageUp"; break;
            case CommandId.MoveFocusPageDown: propertyName = "MoveFocusPageDown"; break;
        }

        return propertyName;
    }


    internal static string GetUIText(byte commandId)
    {
        var uiText = string.Empty;

        switch ((CommandId)commandId)
        {
            case CommandId.ScrollPageUp: uiText = SR.ScrollPageUpText; break;
            case CommandId.ScrollPageDown: uiText = SR.ScrollPageDownText; break;
            case CommandId.ScrollPageLeft: uiText = SR.ScrollPageLeftText; break;
            case CommandId.ScrollPageRight: uiText = SR.ScrollPageRightText; break;
            case CommandId.ScrollByLine: uiText = SR.ScrollByLineText; break;
            case CommandId.MoveLeft: uiText = SR.MoveLeftText; break;
            case CommandId.MoveRight: uiText = SR.MoveRightText; break;
            case CommandId.MoveUp: uiText = SR.MoveUpText; break;
            case CommandId.MoveDown: uiText = SR.MoveDownText; break;
            case CommandId.ExtendSelectionUp: uiText = SR.ExtendSelectionUpText; break;
            case CommandId.ExtendSelectionDown: uiText = SR.ExtendSelectionDownText; break;
            case CommandId.ExtendSelectionLeft: uiText = SR.ExtendSelectionLeftText; break;
            case CommandId.ExtendSelectionRight: uiText = SR.ExtendSelectionRightText; break;
            case CommandId.MoveToHome: uiText = SR.MoveToHomeText; break;
            case CommandId.MoveToEnd: uiText = SR.MoveToEndText; break;
            case CommandId.MoveToPageUp: uiText = SR.MoveToPageUpText; break;
            case CommandId.MoveToPageDown: uiText = SR.MoveToPageDownText; break;
            case CommandId.SelectToHome: uiText = SR.SelectToHomeText; break;
            case CommandId.SelectToEnd: uiText = SR.SelectToEndText; break;
            case CommandId.SelectToPageDown: uiText = SR.SelectToPageDownText; break;
            case CommandId.SelectToPageUp: uiText = SR.SelectToPageUpText; break;
            case CommandId.MoveFocusUp: uiText = SR.MoveFocusUpText; break;
            case CommandId.MoveFocusDown: uiText = SR.MoveFocusDownText; break;
            case CommandId.MoveFocusBack: uiText = SR.MoveFocusBackText; break;
            case CommandId.MoveFocusForward: uiText = SR.MoveFocusForwardText; break;
            case CommandId.MoveFocusPageUp: uiText = SR.MoveFocusPageUpText; break;
            case CommandId.MoveFocusPageDown: uiText = SR.MoveFocusPageDownText; break;
        }

        return uiText;
    }

    internal static InputGestureCollection LoadDefaultGestureFromResource(byte commandId)
    {
        InputGestureCollection gestures = new();

        //Standard Commands
        switch ((CommandId)commandId)
        {
            case CommandId.ScrollPageUp:
                KeyGesture.AddGesturesFromResourceStrings(
                    ScrollPageUpKey,
                    SR.ScrollPageUpKeyDisplayString,
                    gestures);
                break;
            case CommandId.ScrollPageDown:
                KeyGesture.AddGesturesFromResourceStrings(
                    ScrollPageDownKey,
                    SR.ScrollPageDownKeyDisplayString,
                    gestures);
                break;
            case CommandId.ScrollPageLeft:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.ScrollPageLeftKey,
                    SR.ScrollPageLeftKeyDisplayString,
                    gestures);
                break;
            case CommandId.ScrollPageRight:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.ScrollPageRightKey,
                    SR.ScrollPageRightKeyDisplayString,
                    gestures);
                break;
            case CommandId.ScrollByLine:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.ScrollByLineKey,
                    SR.ScrollByLineKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveLeft:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveLeftKey,
                    SR.MoveLeftKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveRight:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveRightKey,
                    SR.MoveRightKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveUp:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveUpKey,
                    SR.MoveUpKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveDown:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveDownKey,
                    SR.MoveDownKeyDisplayString,
                    gestures);
                break;
            case CommandId.ExtendSelectionUp:
                KeyGesture.AddGesturesFromResourceStrings(
                    ExtendSelectionUpKey,
                    SR.ExtendSelectionUpKeyDisplayString,
                    gestures);
                break;
            case CommandId.ExtendSelectionDown:
                KeyGesture.AddGesturesFromResourceStrings(
                    ExtendSelectionDownKey,
                    SR.ExtendSelectionDownKeyDisplayString,
                    gestures);
                break;
            case CommandId.ExtendSelectionLeft:
                KeyGesture.AddGesturesFromResourceStrings(
                    ExtendSelectionLeftKey,
                    SR.ExtendSelectionLeftKeyDisplayString,
                    gestures);
                break;
            case CommandId.ExtendSelectionRight:
                KeyGesture.AddGesturesFromResourceStrings(
                    ExtendSelectionRightKey,
                    SR.ExtendSelectionRightKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveToHome:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveToHomeKey,
                    SR.MoveToHomeKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveToEnd:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveToEndKey,
                    SR.MoveToEndKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveToPageUp:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveToPageUpKey,
                    SR.MoveToPageUpKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveToPageDown:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveToPageDownKey,
                    SR.MoveToPageDownKeyDisplayString,
                    gestures);
                break;
            case CommandId.SelectToHome:
                KeyGesture.AddGesturesFromResourceStrings(
                    SelectToHomeKey,
                    SR.SelectToHomeKeyDisplayString,
                    gestures);
                break;
            case CommandId.SelectToEnd:
                KeyGesture.AddGesturesFromResourceStrings(
                    SelectToEndKey,
                    SR.SelectToEndKeyDisplayString,
                    gestures);
                break;
            case CommandId.SelectToPageDown:
                KeyGesture.AddGesturesFromResourceStrings(
                    SelectToPageDownKey,
                    SR.SelectToPageDownKeyDisplayString,
                    gestures);
                break;
            case CommandId.SelectToPageUp:
                KeyGesture.AddGesturesFromResourceStrings(
                    SelectToPageUpKey,
                    SR.SelectToPageUpKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveFocusUp:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveFocusUpKey,
                    SR.MoveFocusUpKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveFocusDown:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveFocusDownKey,
                    SR.MoveFocusDownKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveFocusBack:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveFocusBackKey,
                    SR.MoveFocusBackKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveFocusForward:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveFocusForwardKey,
                    SR.MoveFocusForwardKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveFocusPageUp:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveFocusPageUpKey,
                    SR.MoveFocusPageUpKeyDisplayString,
                    gestures);
                break;
            case CommandId.MoveFocusPageDown:
                KeyGesture.AddGesturesFromResourceStrings(
                    MoveFocusPageDownKey,
                    SR.MoveFocusPageDownKeyDisplayString,
                    gestures);
                break;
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
                    RoutedUICommand newCommand =
                        new(GetPropertyName(idCommand), typeof(ComponentCommands), (byte)idCommand)
                        {
                            AreInputGesturesDelayLoaded = true
                        };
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
        // Formatting
        ScrollPageUp = 1,
        ScrollPageDown = 2,
        ScrollPageLeft = 3,
        ScrollPageRight = 4,
        ScrollByLine = 5,
        MoveLeft = 6,
        MoveRight = 7,
        MoveUp = 8,
        MoveDown = 9,
        MoveToHome = 10,
        MoveToEnd = 11,
        MoveToPageUp = 12,
        MoveToPageDown = 13,
        SelectToHome = 14,
        SelectToEnd = 15,
        SelectToPageUp = 16,
        SelectToPageDown = 17,
        MoveFocusUp = 18,
        MoveFocusDown = 19,
        MoveFocusForward = 20,
        MoveFocusBack = 21,
        MoveFocusPageUp = 22,
        MoveFocusPageDown = 23,
        ExtendSelectionLeft = 24,
        ExtendSelectionRight = 25,
        ExtendSelectionUp = 26,
        ExtendSelectionDown = 27,

        // Last
        Last = 28
    }
}