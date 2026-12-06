// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: The NavigationCommands class defines a standard set of commands that act on Content Navigation
//
//              See spec at : http://avalon/CoreUI/Specs%20%20Eventing%20and%20Commanding/CommandLibrarySpec.mht

using MS.Internal;

namespace System.Windows.Input;

public static class NavigationCommands
{
    private const string BrowseBackKey = "Alt+Left;Backspace";
    private const string BrowseForwardKey = "Alt+Right;Shift+Backspace";
    private const string BrowseHomeKey = "Alt+Home;BrowserHome";
    private const string BrowseStopKey = "Alt+Esc;BrowserStop";
    private const string FavoritesKey = "Ctrl+I";
    private const string RefreshKey = "F5";
    private const string SearchKey = "F3";

    private static readonly RoutedUICommand[] _internalCommands = new RoutedUICommand[(int)CommandId.Last];

    public static RoutedUICommand BrowseBack => _EnsureCommand(CommandId.BrowseBack);

    public static RoutedUICommand BrowseForward => _EnsureCommand(CommandId.BrowseForward);

    public static RoutedUICommand BrowseHome => _EnsureCommand(CommandId.BrowseHome);

    public static RoutedUICommand BrowseStop => _EnsureCommand(CommandId.BrowseStop);

    public static RoutedUICommand Refresh => _EnsureCommand(CommandId.Refresh);

    public static RoutedUICommand Favorites => _EnsureCommand(CommandId.Favorites);

    public static RoutedUICommand Search => _EnsureCommand(CommandId.Search);


    public static RoutedUICommand IncreaseZoom => _EnsureCommand(CommandId.IncreaseZoom);

    public static RoutedUICommand DecreaseZoom => _EnsureCommand(CommandId.DecreaseZoom);

    public static RoutedUICommand Zoom => _EnsureCommand(CommandId.Zoom);

    public static RoutedUICommand NextPage => _EnsureCommand(CommandId.NextPage);

    public static RoutedUICommand PreviousPage => _EnsureCommand(CommandId.PreviousPage);

    public static RoutedUICommand FirstPage => _EnsureCommand(CommandId.FirstPage);

    public static RoutedUICommand LastPage => _EnsureCommand(CommandId.LastPage);

    public static RoutedUICommand GoToPage => _EnsureCommand(CommandId.GoToPage);

    public static RoutedUICommand NavigateJournal => _EnsureCommand(CommandId.NavigateJournal);


    private static string GetPropertyName(CommandId commandId)
    {
        var propertyName = string.Empty;

        switch (commandId)
        {
            case CommandId.BrowseBack: propertyName = "BrowseBack"; break;
            case CommandId.BrowseForward: propertyName = "BrowseForward"; break;
            case CommandId.BrowseHome: propertyName = "BrowseHome"; break;
            case CommandId.BrowseStop: propertyName = "BrowseStop"; break;
            case CommandId.Refresh: propertyName = "Refresh"; break;
            case CommandId.Favorites: propertyName = "Favorites"; break;
            case CommandId.Search: propertyName = "Search"; break;
            case CommandId.IncreaseZoom: propertyName = "IncreaseZoom"; break;
            case CommandId.DecreaseZoom: propertyName = "DecreaseZoom"; break;
            case CommandId.Zoom: propertyName = "Zoom"; break;
            case CommandId.NextPage: propertyName = "NextPage"; break;
            case CommandId.PreviousPage: propertyName = "PreviousPage"; break;
            case CommandId.FirstPage: propertyName = "FirstPage"; break;
            case CommandId.LastPage: propertyName = "LastPage"; break;
            case CommandId.GoToPage: propertyName = "GoToPage"; break;
            case CommandId.NavigateJournal: propertyName = "NavigateJournal"; break;
        }

        return propertyName;
    }

    internal static string GetUIText(byte commandId)
    {
        var uiText = string.Empty;

        switch ((CommandId)commandId)
        {
            case CommandId.BrowseBack: uiText = SR.BrowseBackText; break;
            case CommandId.BrowseForward: uiText = SR.BrowseForwardText; break;
            case CommandId.BrowseHome: uiText = SR.BrowseHomeText; break;
            case CommandId.BrowseStop: uiText = SR.BrowseStopText; break;
            case CommandId.Refresh: uiText = SR.RefreshText; break;
            case CommandId.Favorites: uiText = SR.FavoritesText; break;
            case CommandId.Search: uiText = SR.SearchText; break;
            case CommandId.IncreaseZoom: uiText = SR.IncreaseZoomText; break;
            case CommandId.DecreaseZoom: uiText = SR.DecreaseZoomText; break;
            case CommandId.Zoom: uiText = SR.ZoomText; break;
            case CommandId.NextPage: uiText = SR.NextPageText; break;
            case CommandId.PreviousPage: uiText = SR.PreviousPageText; break;
            case CommandId.FirstPage: uiText = SR.FirstPageText; break;
            case CommandId.LastPage: uiText = SR.LastPageText; break;
            case CommandId.GoToPage: uiText = SR.GoToPageText; break;
            case CommandId.NavigateJournal: uiText = SR.NavigateJournalText; break;
        }

        return uiText;
    }

    internal static InputGestureCollection LoadDefaultGestureFromResource(byte commandId)
    {
        InputGestureCollection gestures = new();

        //Standard Commands
        switch ((CommandId)commandId)
        {
            case CommandId.BrowseBack:
                KeyGesture.AddGesturesFromResourceStrings(
                    BrowseBackKey,
                    SR.BrowseBackKeyDisplayString,
                    gestures);
                break;
            case CommandId.BrowseForward:
                KeyGesture.AddGesturesFromResourceStrings(
                    BrowseForwardKey,
                    SR.BrowseForwardKeyDisplayString,
                    gestures);
                break;
            case CommandId.BrowseHome:
                KeyGesture.AddGesturesFromResourceStrings(
                    BrowseHomeKey,
                    SR.BrowseHomeKeyDisplayString,
                    gestures);
                break;
            case CommandId.BrowseStop:
                KeyGesture.AddGesturesFromResourceStrings(
                    BrowseStopKey,
                    SR.BrowseStopKeyDisplayString,
                    gestures);
                break;
            case CommandId.Refresh:
                KeyGesture.AddGesturesFromResourceStrings(
                    RefreshKey,
                    SR.RefreshKeyDisplayString,
                    gestures);
                break;
            case CommandId.Favorites:
                KeyGesture.AddGesturesFromResourceStrings(
                    FavoritesKey,
                    SR.FavoritesKeyDisplayString,
                    gestures);
                break;
            case CommandId.Search:
                KeyGesture.AddGesturesFromResourceStrings(
                    SearchKey,
                    SR.SearchKeyDisplayString,
                    gestures);
                break;
            case CommandId.IncreaseZoom:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.IncreaseZoomKey,
                    SR.IncreaseZoomKeyDisplayString,
                    gestures);
                break;
            case CommandId.DecreaseZoom:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.DecreaseZoomKey,
                    SR.DecreaseZoomKeyDisplayString,
                    gestures);
                break;
            case CommandId.Zoom:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.ZoomKey,
                    SR.ZoomKeyDisplayString,
                    gestures);
                break;
            case CommandId.NextPage:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.NextPageKey,
                    SR.NextPageKeyDisplayString,
                    gestures);
                break;
            case CommandId.PreviousPage:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.PreviousPageKey,
                    SR.PreviousPageKeyDisplayString,
                    gestures);
                break;
            case CommandId.FirstPage:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.FirstPageKey,
                    SR.FirstPageKeyDisplayString,
                    gestures);
                break;
            case CommandId.LastPage:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.LastPageKey,
                    SR.LastPageKeyDisplayString,
                    gestures);
                break;
            case CommandId.GoToPage:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.GoToPageKey,
                    SR.GoToPageKeyDisplayString,
                    gestures);
                break;
            case CommandId.NavigateJournal:
                KeyGesture.AddGesturesFromResourceStrings(
                    SR.NavigateJournalKey,
                    SR.NavigateJournalKeyDisplayString,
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
                    var newCommand = CommandLibraryHelper.CreateUICommand(
                        GetPropertyName(idCommand),
                        typeof(NavigationCommands), (byte)idCommand);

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
        BrowseBack = 1,
        BrowseForward = 2,
        BrowseHome = 3,
        BrowseStop = 4,
        Refresh = 5,
        Favorites = 6,
        Search = 7,
        IncreaseZoom = 8,
        DecreaseZoom = 9,
        Zoom = 10,
        NextPage = 11,
        PreviousPage = 12,
        FirstPage = 13,
        LastPage = 14,
        GoToPage = 15,
        NavigateJournal = 16,

        // Last
        Last = 17
    }
}