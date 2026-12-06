// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains various journaling related internal enums and classes
//

using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Navigation;

namespace MS.Internal.AppModel;

[Serializable]
internal enum JournalEntryType : byte
{
    Navigable,
    UiLess
}

internal enum JournalReason
{
    NewContentNavigation = 1,
    FragmentNavigation,
    AddBackEntry
}

[Serializable]
internal abstract class CustomJournalStateInternal
{
    internal virtual void PrepareForSerialization()
    {
    }
}

internal interface IJournalState
{
    CustomJournalStateInternal GetJournalState(JournalReason journalReason);
    void RestoreJournalState(CustomJournalStateInternal state);
}

[Serializable]
internal class JournalEntryGroupState
{
    private uint _contentId;
    private JournalEntry _groupExitEntry;
    private DataStreams _journalDataStreams;

    private Guid _navigationServiceId;

    internal JournalEntryGroupState()
    {
    }

    internal JournalEntryGroupState(Guid navSvcId, uint contentId)
    {
        _navigationServiceId = navSvcId;
        _contentId = contentId;
    }

    internal Guid NavigationServiceId
    {
        get => _navigationServiceId;
        set => _navigationServiceId = value;
    }

    internal uint ContentId
    {
        get => _contentId;
        set
        {
            Debug.Assert(_contentId == 0 || _contentId == value,
                "Once set, the ContentId for a JournalEntryGroup should not be changed.");
            _contentId = value;
        }
    }

    internal DataStreams JournalDataStreams
    {
#if DEBUG
        [DebuggerStepThrough]
#endif
        get
        {
            // Do not make this getter create a new DataStreams object. Keep-alive journal entries 
            // don't need it.
            return _journalDataStreams;
        }
        set { _journalDataStreams = value; }
    }

    internal JournalEntry GroupExitEntry
    {
        get => _groupExitEntry;
        set
        {
            Debug.Assert(value.JEGroupState == this);
            Debug.Assert(_groupExitEntry == null || _groupExitEntry.ContentId == value.ContentId);
            _groupExitEntry = value;
        }
    }
}

[Serializable]
internal class JournalEntryUri : JournalEntry, ISerializable
{
    // Ctors


    internal JournalEntryUri(JournalEntryGroupState jeGroupState, Uri uri)
        : base(jeGroupState, uri)
    {
    }

    protected JournalEntryUri(SerializationInfo info, StreamingContext context) : base(info, context)
    {
    }


    // Internal methods


    internal override void SaveState(object contentObject)
    {
        Invariant.Assert(Source != null, "Can't journal by Uri without a Uri.");
        base.SaveState(contentObject); // Save controls state (JournalDataStreams).
    }
}

// Not [Serializable], because keep-alive content should not be serialized into the TravelLog.
internal class JournalEntryKeepAlive : JournalEntry
{
    // Ctors


    internal JournalEntryKeepAlive(JournalEntryGroupState jeGroupState, Uri uri, object keepAliveRoot)
        : base(jeGroupState, uri)
    {
        Invariant.Assert(keepAliveRoot != null);
        KeepAliveRoot = keepAliveRoot;
    }


    // Internal methods


    internal object KeepAliveRoot { get; private set; }

    internal override bool IsAlive()
    {
        return KeepAliveRoot != null;
    }

    internal override void SaveState(object contentObject)
    {
        Debug.Assert(KeepAliveRoot == contentObject); // set by ctor; shouldn't change
        KeepAliveRoot = contentObject;
        // No call to base.SaveState() since it saves controls state, and contentObject is KeepAlive.
    }

    internal override bool Navigate(INavigator navigator, NavigationMode navMode)
    {
        Debug.Assert(navMode is NavigationMode.Back or NavigationMode.Forward);
        Debug.Assert(KeepAliveRoot != null);
        return navigator.Navigate(KeepAliveRoot, new NavigateInfo(Source, navMode, this));
    }
}

[Serializable]
internal abstract class JournalEntryPageFunction : JournalEntry, ISerializable
{
    internal const int _NoParentPage = -1;


    // Private fields
    //
    // If you add any fields here, check if it needs to be serialized.
    // If yes, then add it to the ISerializable implementation and make
    // corresponding changes in the Serialization constructor.
    //

    private Guid _pageFunctionId;

    private Guid _parentPageFunctionId;
    // Ctors


    internal JournalEntryPageFunction(JournalEntryGroupState jeGroupState, PageFunctionBase pageFunction)
        : base(jeGroupState, null)
    {
        PageFunctionId = pageFunction.PageFunctionId;
        ParentPageFunctionId = pageFunction.ParentPageFunctionId;
    }

    protected JournalEntryPageFunction(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
        _pageFunctionId = (Guid)info.GetValue("_pageFunctionId", typeof(Guid));
        _parentPageFunctionId = (Guid)info.GetValue("_parentPageFunctionId", typeof(Guid));
    }


    // Internal Properties

    internal Guid PageFunctionId
    {
        get => _pageFunctionId;
        set => _pageFunctionId = value;
    }

    internal Guid ParentPageFunctionId
    {
        get => _parentPageFunctionId;
        set => _parentPageFunctionId = value;
    }

    //
    //  ISerializable implementation
    //
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue("_pageFunctionId", _pageFunctionId);
        info.AddValue("_parentPageFunctionId", _parentPageFunctionId);
    }

    // Internal methods


    internal override bool IsPageFunction()
    {
        return true;
    }

    internal override bool IsAlive()
    {
        return false;
    }

    internal abstract PageFunctionBase ResumePageFunction();


    //
    // This method is to get the journal entry index in the Journal List for the parent page 
    // of this PageFunction.
    //
    // The parent page could be a PageFunction or a Non-PageFunction.
    // For the non PageFunction case, it could have a Uri or could not have a Uri.
    //
    // Case 1: The ParentPageFunction has been set, so just go back and look for it.
    // Case 2: The ParentPageFunction has NOT been set, so the parent must be most recent non-PF entry.
    //
    internal static int GetParentPageJournalIndex(NavigationService NavigationService, Journal journal,
        PageFunctionBase endingPF)
    {
        JournalEntryPageFunction pageFunctionEntry;
        JournalEntry journalEntry;

        for (var index = journal.CurrentIndex - 1; index >= 0; --index)
        {
            journalEntry = journal[index];

            // Be sure that the navigation containers match
            if (journalEntry.NavigationServiceId != NavigationService.GuidId)
                continue;

            pageFunctionEntry = journalEntry as JournalEntryPageFunction;

            if (endingPF.ParentPageFunctionId == Guid.Empty)
            {
                // We are looking for a non-PageFunction
                if (pageFunctionEntry == null) return index; // found!
            }
            else
            {
                // we are looking for a PageFunction
                if (pageFunctionEntry != null && pageFunctionEntry.PageFunctionId == endingPF.ParentPageFunctionId)
                    return index; // found!
            }
        }

        Debug.Assert(endingPF.ParentPageFunctionId == Guid.Empty,
            "Should have been able to find the parent if the ParentPageFunctionId was set. Are they in different NavigationServices? They shouldn't be.");

        return _NoParentPage;
    }
}

// Not [Serializable], because keep-alive content should not be serialized into the TravelLog.
internal class JournalEntryPageFunctionKeepAlive : JournalEntryPageFunction
{
    // Ctors


    internal JournalEntryPageFunctionKeepAlive(JournalEntryGroupState jeGroupState, PageFunctionBase pageFunction)
        : base(jeGroupState, pageFunction)
    {
        Debug.Assert(pageFunction != null && pageFunction.KeepAlive);
        KeepAlivePageFunction = pageFunction;
    }

    internal PageFunctionBase KeepAlivePageFunction { get; }


    // Internal methods


    internal override bool IsPageFunction()
    {
        return true;
    }

    internal override bool IsAlive()
    {
        return KeepAlivePageFunction != null;
    }

    internal override PageFunctionBase ResumePageFunction()
    {
        var pageFunction = KeepAlivePageFunction;
        pageFunction._Resume = true;
        return pageFunction;
    }

    internal override void SaveState(object contentObject)
    {
        Invariant.Assert(KeepAlivePageFunction == contentObject); // set by ctor
        // No call to base.SaveState() since it saves controls state, and this PF is KeepAlive.
    }

    internal override bool Navigate(INavigator navigator, NavigationMode navMode)
    {
        Debug.Assert(navMode is NavigationMode.Back or NavigationMode.Forward);
        // When doing fragment navigation within the PF, it should not be marked as Resumed;
        // otherwise, its Start() override may not be called.
        var pf = navigator.Content == KeepAlivePageFunction ? KeepAlivePageFunction : ResumePageFunction();
        Debug.Assert(pf != null);
        return navigator.Navigate(pf, new NavigateInfo(Source, navMode, this));
    }
}

[Serializable]
internal abstract class JournalEntryPageFunctionSaver : JournalEntryPageFunction, ISerializable
{
    // Internal properties


    // private methods

    // Private fields
    //
    // If you add any fields here, check if it needs to be serialized.
    // If yes, then add it to the ISerializable implementation and make
    // corresponding changes in the Serialization constructor.
    //


    private ReturnEventSaver _returnEventSaver;
    // Ctors


    //
    // Ctor of JournalEntryPageFunctionSaver
    //
    internal JournalEntryPageFunctionSaver(JournalEntryGroupState jeGroupState, PageFunctionBase pageFunction)
        : base(jeGroupState, pageFunction)
    {
        Debug.Assert(!pageFunction.KeepAlive);
    }


    protected JournalEntryPageFunctionSaver(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
        _returnEventSaver = (ReturnEventSaver)info.GetValue("_returnEventSaver", typeof(ReturnEventSaver));
    }

    //
    //  ISerializable implementation
    //
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue("_returnEventSaver", _returnEventSaver);
    }


    // Internal methods


    internal override void SaveState(object contentObject)
    {
        var pageFunction = (PageFunctionBase)contentObject;
        _returnEventSaver = pageFunction._Saver;
        base.SaveState(contentObject); // Save controls state (JournalDataStreams).
    }

    //
    // Take the PageFunction specific setting, then call the RestoreState in base class
    // to store previous state in a journal navigation.
    //
    internal override void RestoreState(object contentObject)
    {
        ArgumentNullException.ThrowIfNull(contentObject);

        var pageFunction = (PageFunctionBase)contentObject;

        if (pageFunction == null) throw new Exception(SR.Format(SR.InvalidPageFunctionType, contentObject.GetType()));

        pageFunction.ParentPageFunctionId = ParentPageFunctionId;
        pageFunction.PageFunctionId = PageFunctionId;
        pageFunction._Saver = _returnEventSaver; // saved Return event delegate from the *parent* of this PF
        pageFunction._Resume = true;

        base.RestoreState(pageFunction);
    }

    internal override bool Navigate(INavigator navigator, NavigationMode navMode)
    {
        Debug.Assert(navMode is NavigationMode.Back or NavigationMode.Forward);

        // Resume the PF and navigate to it.
        // Special case: doing fragment navigation or CustomContentState navigation
        // within a PF. Then don't create a new PF object!
        var idl = navigator as IDownloader;
        var ns = idl?.Downloader;
        Debug.Assert(ns != null,
            "Fragment navigation won't work when the INavigator doesn't have a NavigationService.");

        var pageFunction =
            ns != null && ns.ContentId == ContentId ? (PageFunctionBase)ns.Content : ResumePageFunction();

        Debug.Assert(pageFunction != null);

        return navigator.Navigate(pageFunction, new NavigateInfo(Source, navMode, this));
    }
}

//
// When the PageFunction is implemented in a pure code file without Xaml file involved, 
// and the instance of such PageFunction was passed to Navigiation method, JournalEntryPageFunctionType
// would be created to save journal data information.
//
[Serializable]
internal class JournalEntryPageFunctionType : JournalEntryPageFunctionSaver, ISerializable
{
    // private methods

    // Private fields
    //
    // If you add any fields here, check if it needs to be serialized.
    // If yes, then add it to the ISerializable implementation and make
    // corresponding changes in the Serialization constructor.
    //


    private string _typeName;
    // Ctors


    internal JournalEntryPageFunctionType(JournalEntryGroupState jeGroupState, PageFunctionBase pageFunction)
        : base(jeGroupState, pageFunction)
    {
        var typeName = pageFunction.GetType().AssemblyQualifiedName;
        _typeName = typeName;
    }


    protected JournalEntryPageFunctionType(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
        _typeName = info.GetString("_typeName");
    }

    //
    //  ISerializable implementation
    //
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue("_typeName", _typeName);
    }

    // Internal methods


    internal override void SaveState(object contentObject)
    {
        Debug.Assert(contentObject.GetType().AssemblyQualifiedName == _typeName,
            "The type of a PageFunction a journal entry is associated with cannot change.");
        base.SaveState(contentObject); // Save controls state (JournalDataStreams).
    }

    //
    // Reconstitutes the PageFunction associated with this journal entry so that it can be
    // re-navigated to. Happens when returning from a child PF or doing journal navigation.
    //
    // The PageFunction should be implemented in pure code file without xaml file involved.
    //
    internal override PageFunctionBase ResumePageFunction()
    {
        PageFunctionBase pageFunction;

        Invariant.Assert(_typeName != null,
            "JournalEntry does not contain the Type for the PageFunction to be created");

        //First try Type.GetType from the saved typename, then try Activator.CreateInstanceFrom
        //Type.GetType - Since the typename is fullyqualified
        //we will end up using the default binding mechanism to locate and bind to the assembly.
        //If the assembly was not a strongly named one nor is present in the APPBASE, this will
        //fail.

        var pfType = Type.GetType(_typeName);
        try
        {
            pageFunction = (PageFunctionBase)Activator.CreateInstance(pfType);
        }
        catch (Exception ex)
        {
            throw new Exception(SR.Format(SR.FailedResumePageFunction, _typeName), ex);
        }

        InitializeComponent(pageFunction);

        RestoreState(pageFunction);

        return pageFunction;
    }


    private void InitializeComponent(PageFunctionBase pageFunction)
    {
        // Need to explicitly add a call to InitializeComponent() for Page
        var iComponentConnector = pageFunction as IComponentConnector;
        iComponentConnector?.InitializeComponent();
    }
}

//
// When the PageFunction is implemented in a xaml file, or it was navigated from a Uri, 
// JournalEntryPageFunctionUri would be created to save journal data information.
//
[Serializable]
internal class JournalEntryPageFunctionUri : JournalEntryPageFunctionSaver, ISerializable
{
    // Private field


    // 
    // Keep the Uri that is associated with current PageFunction page.
    // It could be Navigator.Source or the Uri of Baml resource for the PageFunction type.
    //
    // Notes: We don't mix this with JournalEntry.Source, since NavigationService has some special usage 
    // for JE.Source, JE.Source could affect the Navigator.Source in some scenario.
    //
    private Uri _markupUri;
    // Ctors


    internal JournalEntryPageFunctionUri(JournalEntryGroupState jeGroupState, PageFunctionBase pageFunction,
        Uri markupUri)
        : base(jeGroupState, pageFunction)
    {
        _markupUri = markupUri;
    }


    protected JournalEntryPageFunctionUri(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
        _markupUri = (Uri)info.GetValue("_markupUri", typeof(Uri));
    }

    //
    //  ISerializable implementation
    //
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue("_markupUri", _markupUri);
    }

    // Internal methods


    //
    // Create an instance of PageFunction for Resume purpose. this PageFunction should be created
    // from a Uri.
    //
    internal override PageFunctionBase ResumePageFunction()
    {
        PageFunctionBase pageFunction;

        //
        // The page function was compiled from a xaml file.
        //

        // We should pay more attention on this scenario. The instance of PageFunction is created from
        // the baml stream, but it should ignore the value setting for all the Journal-able properties 
        // and elements while the tree is created from the original baml stream.
        //

        Debug.Assert(_markupUri != null, "_markupUri in JournalEntryPageFunctionUri should be set.");

        pageFunction = Application.LoadComponent(_markupUri, true) as PageFunctionBase;

        RestoreState(pageFunction);

        return pageFunction;
    }
}