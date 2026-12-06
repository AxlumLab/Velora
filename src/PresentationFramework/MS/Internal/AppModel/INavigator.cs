// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description:
//              The INavigator interface exposes all the properties, methods, 
//              and events required for navigation. This interface is implemented 
//              by NavigationWindow and Frame.
//

using System.Collections;
using System.Windows.Media;
using System.Windows.Navigation;

namespace MS.Internal.AppModel;

internal interface IDownloader
{
    NavigationService Downloader { get; }

    // this event is used by NavigationService to listen to its Downloader's 
    // ContentRendered so that it can scroll into view the correct element
    // for fragment navigations
    event EventHandler ContentRendered;
}

internal interface INavigatorBase
{
    Uri Source { get; set; }

    Uri CurrentSource { get; }

    object Content { get; set; }

    bool Navigate(Uri source);

    bool Navigate(Uri source, object extraData);

    bool Navigate(object content);

    bool Navigate(object content, object extraData);

    void StopLoading();

    void Refresh();

    event NavigatingCancelEventHandler Navigating;

    event NavigationProgressEventHandler NavigationProgress;

    event NavigationFailedEventHandler NavigationFailed;

    event NavigatedEventHandler Navigated;

    event LoadCompletedEventHandler LoadCompleted;

    event NavigationStoppedEventHandler NavigationStopped;

    event FragmentNavigationEventHandler FragmentNavigation;
}

internal interface INavigator : INavigatorBase
{
    bool CanGoForward { get; }

    bool CanGoBack { get; }

    IEnumerable BackStack { get; }

    IEnumerable ForwardStack { get; }

    JournalNavigationScope GetJournal(bool create);

    void GoForward();

    void GoBack();

    void AddBackEntry(CustomContentState state);

    JournalEntry RemoveBackEntry();
}

internal interface INavigatorImpl
{
    void OnSourceUpdatedFromNavService(bool journalOrCancel);

    Visual FindRootViewer();
}