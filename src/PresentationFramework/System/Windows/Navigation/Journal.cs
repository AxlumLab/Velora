// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      Implements the Avalon Journal Object
//
//      The WCP application journal enables users to retrace their steps backward 
//      and forward in a linear navigation sequence. Whether a navigation application 
//      is hosted in the browser or in a standalone NavigationWindow, each navigation 
//      is persisted in the journal, and can be revisited in a linear sequence by 
//      using the Forward and Back buttons. An application can have multiple 
//      NavigationWindows. Each NavigationWindow has its own Journal.
//
//      The Windows Client Platform will also provide some value adds over the 
//      current journaling behavior. Developers will be able to add their own journal entries,
//      and to remove entries from the journal (within their own application).
//
//
// 

using System.Runtime.Serialization;
using MS.Internal;
using MS.Win32;

namespace System.Windows.Navigation;

[Serializable]
internal sealed class Journal : ISerializable
{
    [NonSerialized] private EventHandler _backForwardStateChange;

    private JournalEntryBackStack _backStack;


    private JournalEntryFilter _filter;
    private JournalEntryForwardStack _forwardStack;

    // This is where we get the id we assign to all JournalEntries.
    // It will be incremented each time.
    // This is stored in WINDOWDATA structure of the browser's travellog. Trident uses it to 
    // identify frame windows and decide if a frame journal entry is invocable or not. We use it 
    // to identify the JournalEntry which has the NavigationService Guid to identify navigable frame
    // entries in the current context. When the travelentry is invoked we use this id to find
    // the JournalEntry to navigate it to. Since we don't explicitly remove the entry from the browser's
    // travellog when it is removed from the internal Avalon journal, we need to keep this id 
    // unique so we can respond correctly to the CanInvokeEntry calls from the browser. As such 
    // this id needs to be serialized so we can continue to assign unique numbers to each journal entry
    // if we navigate away and back to the avalon app in the journal
    //
    // ISSUE: Multiple browser applications activated in the same browser window (incl. multiple 
    // instances of the same app) need to also use unique ids. Otherwise they can get mixed up.
    // This can also happen when opening a new window from the current one (Ctrl+N). Then the 
    // TravelLog is copied. 
    //   Unfortunately, IE does not distinguish the entries of multiple instances of the same 
    // DocObject when making calls on ITravelLogClient. It gives us only a DWORD for the id 
    // ('dwWindowID'). Attempts to ensure a globally unique instance id across all PresentationHost
    // instances proved impractical due to restricted access rights. The solution here is to use
    // the system tick count as an initial value and keep incrementing it. This should be good 
    // enough in all normal usage scenarios.
    private int _journalEntryId = SafeNativeMethods.GetTickCount();

    private List<JournalEntry> _journalEntryList = new();

    // This index is used to support the case where the back/forward is called multiple times
    // without letting the first navigation finish loading.  For example if the page is at 'C'
    // and the back stack contains 'b','a' and Back() is called twice the user should end up at 
    // 'a'. Navigation to 'b' starts but is canceled before it finishes when navigation to 'a' begins.
    private int _uncommittedCurrentIndex;

    // Incremented everytime a journal entry is added/removed/updated. The enumerator
    // operation will then be invalidated since the list it was enumerating over has now
    // changed. This is the standard implementation used by the .Net ArrayList enumerator too.
    // We could optimize for the case for when the changes happen at an index greater than
    // the enumerator index (enumerator would do this check against a lastDirtyIndex that the
    // journal would maintain). But this will be bad if we decided to implement ICollection later
    // since we would then export the Count which would need to be invalidated as well.
    // Also if the enumerator user maintains some kind of count of entries he is interested in
    // then the index/count would be invalidated.

    internal Journal()
    {
        _Initialize();
    }

    private Journal(SerializationInfo info, StreamingContext context)
    {
        _Initialize();
        _journalEntryList = (List<JournalEntry>)info.GetValue("_journalEntryList", typeof(List<JournalEntry>));
        CurrentIndex = info.GetInt32("_currentEntryIndex");
        _uncommittedCurrentIndex = CurrentIndex;
        _journalEntryId = info.GetInt32("_journalEntryId");
    }


    // CONSIDER: Do we want to make this public or limit access to only entries which are navigable?
    // If we want to expose an index, then we should also implement ICollection so they can get 
    // the count and Copy the Journal list as well (safe to do so since they have a separate copy
    // that is pretty much read-only list of entries like the main one we hold onto, any changes in 
    // the copy won't be reflected here anyway). For now my vote is no, since they may end up 
    // iterating over a stale copy of the JournalEntry list whereas the Enumerator will always ensure
    // they are looking at the current list
    internal JournalEntry this[int index] => _journalEntryList[index];

    // Total number of entries in the journal including non-navigable entries
    internal int TotalCount => _journalEntryList.Count;

    internal int CurrentIndex { get; private set; }

    internal JournalEntry CurrentEntry
    {
        get
        {
            if (CurrentIndex >= 0 && CurrentIndex < TotalCount) return _journalEntryList[CurrentIndex];

            return null;
        }
    }

    internal bool HasUncommittedNavigation => _uncommittedCurrentIndex != CurrentIndex;

    internal JournalEntryStack BackStack => _backStack;

    internal JournalEntryStack ForwardStack => _forwardStack;

    internal bool CanGoBack => GetGoBackEntry() != null;

    internal bool CanGoForward
    {
        get
        {
            GetGoForwardEntryIndex(out var index);
            return index != -1;
        }
    }

    internal int Version { get; private set; }

    internal JournalEntryFilter Filter
    {
        get => _filter;
        set
        {
            _filter = value;
            BackStack.Filter = _filter;
            ForwardStack.Filter = _filter;
        }
    }

    void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context)
    {
        info.AddValue("_journalEntryList", _journalEntryList);
        info.AddValue("_currentEntryIndex", CurrentIndex);
        info.AddValue("_journalEntryId", _journalEntryId);
    }


    internal event EventHandler BackForwardStateChange
    {
        add => _backForwardStateChange += value;
        remove => _backForwardStateChange -= value;
    }


    // Not a true "remove" 
    internal JournalEntry RemoveBackEntry()
    {
        Debug.Assert(ValidateIndexes());
        var index = CurrentIndex; // start from current but do not change it
        do
        {
            if (--index < 0) return null;
        } while (!IsNavigable(_journalEntryList[index]));

        var removedEntry = RemoveEntryInternal(index);
        Debug.Assert(ValidateIndexes());
        UpdateView();
        return removedEntry;
    }

    internal void UpdateCurrentEntry(JournalEntry journalEntry)
    {
        ArgumentNullException.ThrowIfNull(journalEntry);
        Debug.Assert(journalEntry.ContentId != 0);
        Debug.Assert(!(journalEntry.IsAlive() && journalEntry.JEGroupState.JournalDataStreams != null),
            "Keep-alive content state should not be serialized.");

        if (CurrentIndex > -1 && CurrentIndex < TotalCount)
        {
            // update existing entry using the old entry's index.
            // Note: the new entry can be for a different NavigationService.
            var oldEntry = _journalEntryList[CurrentIndex];
            journalEntry.Id = oldEntry.Id;
            _journalEntryList[CurrentIndex] = journalEntry;
        }
        else
        {
            // add new entry to the front
            journalEntry.Id = ++_journalEntryId;
            _journalEntryList.Add(journalEntry);
        }

        Version++;

        // If the next navigation is not #fragment or CustomContentState, this entry should be
        // remembered as the "exit" entry for the group, so when navigating back to the same
        // page, it will be shown. (It is not necessarily the last one in the group.)
        // Journal filtering will hide all other entries while at another page (different
        // NavigationService.Content object).
        journalEntry.JEGroupState.GroupExitEntry = journalEntry;
    }

    internal void RecordNewNavigation()
    {
        Invariant.Assert(ValidateIndexes());
        Debug.Assert(_uncommittedCurrentIndex == CurrentIndex,
            "This method should be called only in steady state.");

        // moves _currentEntryIndex forward
        // clear forward entries if necessary

        CurrentIndex++;
        _uncommittedCurrentIndex = CurrentIndex;

        if (!ClearForwardStack())
            // If ClearForwardStack() didn't change the journal, UpdateView() needs to be
            // called here to enable the Back button.
            UpdateView();
    }

    internal bool ClearForwardStack()
    {
        Debug.Assert(ValidateIndexes());

        if (CurrentIndex >= TotalCount)
            return false; // nothing to do

        if (_uncommittedCurrentIndex > CurrentIndex)
            throw new InvalidOperationException(SR.InvalidOperation_CannotClearFwdStack);

        _journalEntryList.RemoveRange(CurrentIndex, _journalEntryList.Count - CurrentIndex);
        UpdateView();
        return true;
    }

    internal void CommitJournalNavigation(JournalEntry navigated)
    {
        NavigateTo(navigated);
    }

    internal void AbortJournalNavigation()
    {
        _uncommittedCurrentIndex = CurrentIndex;
        UpdateView();
    }

    internal JournalEntry BeginBackNavigation()
    {
        Invariant.Assert(ValidateIndexes());

        var journalEntry = GetGoBackEntry(out var index);
        if (journalEntry == null)
            throw new InvalidOperationException(SR.NoBackEntry);
        _uncommittedCurrentIndex = index;
        UpdateView();
        if (_uncommittedCurrentIndex == CurrentIndex)
            return null; // See BeginForwardNavigation() for explanation of this special case.
        return journalEntry;
    }

    internal JournalEntry BeginForwardNavigation()
    {
        Invariant.Assert(ValidateIndexes());


        GetGoForwardEntryIndex(out var fwdEntryIndex);
        if (fwdEntryIndex == -1)
            throw new InvalidOperationException(SR.NoForwardEntry);

        _uncommittedCurrentIndex = fwdEntryIndex;
        UpdateView();

        if (fwdEntryIndex == CurrentIndex)
            // this is a special case where the user BeginBackNavigation() was called but not allowed to finish
            // before BeginForwardNavigation() was called.  
            // Note that _uncommittedCurrentIndex may be less than _currentEntryIndex-1 at this
            // point. That's because there might be non-navigable entries between the two indexes...
            // Returning null indicates to the caller that it should stop any current navigation
            // and remain at the current page. If reloading of the current page were allowed,
            // its controls' state would be lost.
            return null;

        return _journalEntryList[fwdEntryIndex];
    }

    internal NavigationMode GetNavigationMode(JournalEntry entry)
    {
        var index = _journalEntryList.IndexOf(entry);

        if (index <= CurrentIndex)
            // If index = _currentEntryIndex it means the application is being navigated back to
            // in the browser.  The browser has just loaded the journal and is restoring the 
            // current page.  This would also work if we chose "forward" but it must be one of the
            // two so that NavigationService will complete the navigation with CommitJournalNavigation()
            return NavigationMode.Back;

        return NavigationMode.Forward;
    }

    internal void NavigateTo(JournalEntry target)
    {
        Debug.Assert(IsNavigable(target), "target must be navigable");
        Debug.Assert(ValidateIndexes());

        var index = _journalEntryList.IndexOf(target);

        // When navigating back to a page which contains a previously navigated frame a 
        // saved journal entry is replayed to restore the frame's location, in many cases 
        // this entry is not in the journal.
        if (index > -1)
        {
            CurrentIndex = index;
            _uncommittedCurrentIndex = CurrentIndex;
            UpdateView();
        }
    }

    internal int FindIndexForEntryWithId(int id)
    {
        // Search the list
        for (var i = 0; i < TotalCount; i++)
            if (this[i].Id == id)
                return i;

        // Didn't find it
        return -1;
    }

    // This is only called from ApplicationProxyInternal.GetSaveHistoryBytes when
    // we are persisting the entire journal; we only do that when we're quitting.
    // [new] Also when navigating a Frame that has its own journal.
    //  What happens to a bunch of PageFunctions, some of which are KeepAlive
    // and some of which are not? We'll get "holes" in the "call stack" when we go
    // back.
#pragma warning disable SYSLIB0050
    internal void PruneKeepAliveEntries()
    {
        for (var i = TotalCount - 1; i >= 0; --i)
        {
            var je = _journalEntryList[i];
            if (je.IsAlive())
            {
                RemoveEntryInternal(i);
            }
            else
            {
                Debug.Assert(je.GetType().IsSerializable);
                // There can be keep-alive JEs creates for child frames.
                var jds = je.JEGroupState.JournalDataStreams;
                jds?.PrepareForSerialization();

                je.RootViewerState?.PrepareForSerialization();
            }
        }
    }
#pragma warning restore SYSLIB0050

    internal JournalEntry RemoveEntryInternal(int index)
    {
        Debug.Assert(index < TotalCount && index >= 0, "Invalid index passed to RemoveEntryInternal");
        Debug.Assert(_uncommittedCurrentIndex == CurrentIndex,
            "This method should be called only in steady state.");

        var theEntry = _journalEntryList[index];
        Debug.Assert(theEntry != null, "Journal list state is messed up");

        // Increase version always, see note above the data member declaration
        Version++;

        _journalEntryList.RemoveAt(index);
        if (CurrentIndex > index) CurrentIndex--;
        if (_uncommittedCurrentIndex > index) _uncommittedCurrentIndex--;

        return theEntry;
    }

    internal void RemoveEntries(Guid navSvcId)
    {
        for (var i = TotalCount - 1; i >= 0; i--)
            // The entry at _currentEntryIndex is just a placeholder. It should not be deleted.
            // Otherwise, the following entry (first one in the "forward stack") will get overwritten 
            // if a Back navigation occurs next.
            if (i != CurrentIndex)
            {
                var entry = _journalEntryList[i];
                if (entry.NavigationServiceId == navSvcId) RemoveEntryInternal(i);
            }

        UpdateView();
    }

    //[IsKeepAlive() moved to NavigationService.IsContentKeepAlive()]

    internal void UpdateView()
    {
        BackStack.OnCollectionChanged();
        ForwardStack.OnCollectionChanged();
        if (_backForwardStateChange != null) _backForwardStateChange(this, EventArgs.Empty);
    }

    internal JournalEntry GetGoBackEntry(out int index)
    {
        for (index = _uncommittedCurrentIndex - 1; index >= 0; index--)
        {
            var je = _journalEntryList[index];
            if (IsNavigable(je)) return je;
        }

        return null; // and index=-1
    }

    internal JournalEntry GetGoBackEntry()
    {
        return GetGoBackEntry(out var unused);
    }

    internal void GetGoForwardEntryIndex(out int index)
    {
        Debug.Assert(ValidateIndexes());

        // Special case: _uncommittedCurrentIndex=_currentEntryIndex=TotalCount-1.
        // Then we can't go fwd. But if _currentEntryIndex=TotalCount, we can. 
        // See also the special case in BeginForwardNavigation().
        index = _uncommittedCurrentIndex;
        do
        {
            index++;
            if (index == CurrentIndex) return;
            if (index >= TotalCount)
            {
                index = -1;
                return;
            }
        } while (!IsNavigable(_journalEntryList[index]));
    }


    private bool ValidateIndexes()
    {
        return CurrentIndex >= 0 && CurrentIndex <= TotalCount
                                 && _uncommittedCurrentIndex >= 0 && _uncommittedCurrentIndex <= TotalCount;
    }

    private void _Initialize()
    {
        _backStack = new JournalEntryBackStack(this);
        _forwardStack = new JournalEntryForwardStack(this);
    }

    internal bool IsNavigable(JournalEntry entry)
    {
        if (entry == null)
            return false;
        // Fallback to entry.IsNavigable if the Filter hasn't been specified
        return Filter != null ? Filter(entry) : entry.IsNavigable();
    }
}

internal delegate bool JournalEntryFilter(JournalEntry entry);