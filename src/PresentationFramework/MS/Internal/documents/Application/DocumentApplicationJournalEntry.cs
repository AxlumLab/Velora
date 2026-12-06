// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Attached to custom journal entries created for changes in the DocumentApplication's
//   UI state. 
//

using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Navigation;

namespace MS.Internal.Documents.Application;

[Serializable]
internal sealed class DocumentApplicationJournalEntry : CustomContentState
{
    // The DocumentApplicationState has been weakly-typed to avoid PresentationFramework
    // having a type dependency on PresentationUI.  The perf impact of the weak
    // typed variables in this case was determined to be much less than forcing the load
    // of a new assembly when Assembly.GetTypes was called on PresentationFramework.
    private object _state; // DocumentApplicationState

    public DocumentApplicationJournalEntry(object state, string name)
    {
        Invariant.Assert(state is DocumentApplicationState,
            "state should be of type DocumentApplicationState");

        // Store parameters locally.
        _state = state;
        JournalEntryName = name;
    }

    public DocumentApplicationJournalEntry(object state) :
        this(state, null)
    {
    }

    public override string JournalEntryName { get; }

    public override void Replay(NavigationService navigationService, NavigationMode mode)
    {
        var navigator = (ContentControl)navigationService.INavigatorHost;
        // Find a reference to the DocumentViewer hosted in the NavigationWindow
        // On initial history navigation in the browser, the window's layout may not have been 
        // done yet. ApplyTemplate() causes the viewer to be created.
        navigator.ApplyTemplate();
        var docViewer = navigator.Template.FindName(
                "PUIDocumentApplicationDocumentViewer", navigator)
            as DocumentApplicationDocumentViewer;
        Debug.Assert(docViewer != null, "PUIDocumentApplicationDocumentViewer not found.");
        if (docViewer != null)
        {
            // Set the new state on the DocumentViewer
            if (_state is DocumentApplicationState)
                docViewer.StoredDocumentApplicationState = (DocumentApplicationState)_state;

            // Check that a Document exists.
            if (navigationService.Content != null)
                // If the document has already been paginated (could happen in the
                // case of a fragment navigation), then set the DocumentViewer to the
                // new state that was set.
                if (navigationService.Content is IDocumentPaginatorSource document &&
                    document.DocumentPaginator.IsPageCountValid)
                    docViewer.SetUIToStoredState();
        }
    }
}