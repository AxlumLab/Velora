// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
// implements the Avalon Journal Entry Object
//
//
//
//

using System.IO.Packaging;
using System.Runtime.Serialization;
using MS.Internal;
using MS.Internal.AppModel;
using MS.Internal.Utility;

namespace System.Windows.Navigation;

[Serializable]
public abstract class CustomContentState
{
    public virtual string JournalEntryName => null;

    public abstract void Replay(NavigationService navigationService, NavigationMode mode);
}

public interface IProvideCustomContentState
{
    CustomContentState GetContentState();
}

[Serializable]
public class JournalEntry : DependencyObject, ISerializable
{
    public static readonly DependencyProperty NameProperty =
        DependencyProperty.RegisterAttached("Name", typeof(string), typeof(JournalEntry),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty KeepAliveProperty =
        DependencyProperty.RegisterAttached("KeepAlive", typeof(bool), typeof(JournalEntry),
            new PropertyMetadata(false));

    private CustomContentState _customContentState;
    private JournalEntryType _entryType = JournalEntryType.Navigable;


    // Private fields
    //
    // If you add any fields here, check if it needs to be serialized.
    // If yes, then add it to the ISerializable implementation and make
    // corresponding changes in the Serialization constructor.
    //

    private int _id;
    private JournalEntryGroupState _jeGroupState;
    private CustomJournalStateInternal _rootViewerState;

    private Uri _source;
    // Ctors


    internal JournalEntry(JournalEntryGroupState jeGroupState, Uri uri)
    {
        _jeGroupState = jeGroupState;
        // Seems convenient to always do this here.
        jeGroupState?.GroupExitEntry = this;
        Source = uri;
    }

    protected JournalEntry(SerializationInfo info, StreamingContext context)
    {
        _id = info.GetInt32("_id");
        _source = (Uri)info.GetValue("_source", typeof(Uri));
        _entryType = (JournalEntryType)info.GetValue("_entryType", typeof(JournalEntryType));
        _jeGroupState = (JournalEntryGroupState)info.GetValue("_jeGroupState", typeof(JournalEntryGroupState));
        _customContentState = (CustomContentState)info.GetValue("_customContentState", typeof(CustomContentState));
        _rootViewerState =
            (CustomJournalStateInternal)info.GetValue("_rootViewerState", typeof(CustomJournalStateInternal));
        Name = info.GetString("Name");
    }

    // Public properties

    public Uri Source
    {
        get => _source;
        set => _source = BindUriHelper.GetUriRelativeToPackAppBase(value);
    }

    public CustomContentState CustomContentState
    {
        get => _customContentState;
        internal set => _customContentState = value;
    }

    public string Name
    {
        get => (string)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    // Internal properties


    internal JournalEntryGroupState JEGroupState
    {
#if DEBUG
        [DebuggerStepThrough]
#endif
        get { return _jeGroupState; }
        set { _jeGroupState = value; }
    }

    internal int Id
    {
        get => _id;
        set => _id = value;
    }

    internal Guid NavigationServiceId => _jeGroupState.NavigationServiceId;

    internal JournalEntryType EntryType
    {
#if DEBUG
        [DebuggerStepThrough]
#endif
        get { return _entryType; }
        set { _entryType = value; }
    }

    internal uint ContentId => _jeGroupState.ContentId;

    internal CustomJournalStateInternal RootViewerState
    {
        get => _rootViewerState;
        set => _rootViewerState = value;
    }

    public virtual void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        ArgumentNullException.ThrowIfNull(info);

        info.AddValue("_id", _id);
        info.AddValue("_source", _source);
        info.AddValue("_entryType", _entryType);
        // All these have to be written even if they are null. Othewise info.GetValue() would throw
        // in the serialization ctor.
        info.AddValue("_jeGroupState", _jeGroupState);
        info.AddValue("_customContentState", _customContentState);
        info.AddValue("_rootViewerState", _rootViewerState);
        info.AddValue("Name", Name); // see Remarks on class declaration
    }

    // Public methods


    public static string GetName(DependencyObject dependencyObject)
    {
        // not verifying Context on static method

        return dependencyObject != null ? (string)dependencyObject.GetValue(NameProperty) : null;
    }

    public static void SetName(DependencyObject dependencyObject, string name)
    {
        // not verifying Context on static method

        ArgumentNullException.ThrowIfNull(dependencyObject);

        dependencyObject.SetValue(NameProperty, name);
    }

    public static bool GetKeepAlive(DependencyObject dependencyObject)
    {
        // not verifying Context on static method
        ArgumentNullException.ThrowIfNull(dependencyObject);

        return (bool)dependencyObject.GetValue(KeepAliveProperty);
    }

    public static void SetKeepAlive(DependencyObject dependencyObject, bool keepAlive)
    {
        // not verifying Context on static method

        ArgumentNullException.ThrowIfNull(dependencyObject);

        dependencyObject.SetValue(KeepAliveProperty, keepAlive);
    }


    // Internal methods


    internal virtual bool IsPageFunction()
    {
        return false;
    }

    internal virtual bool IsAlive()
    {
        return false;
    }

    internal virtual void SaveState(object contentObject)
    {
        ArgumentNullException.ThrowIfNull(contentObject);
        if (!IsAlive())
        {
            if (_jeGroupState.JournalDataStreams != null)
                Debug.Assert(!_jeGroupState.JournalDataStreams.HasAnyData,
                    "JournalDataSreams should have been emptied by the last RestoreState() call.");
            else
                _jeGroupState.JournalDataStreams = new DataStreams();
            _jeGroupState.JournalDataStreams.Save(contentObject);
        }
    }

    internal virtual void RestoreState(object contentObject)
    {
        ArgumentNullException.ThrowIfNull(contentObject);
        if (IsAlive())
        {
            Debug.Assert(_jeGroupState.JournalDataStreams == null);
        }
        else
        {
            var jds = _jeGroupState.JournalDataStreams;
            if (jds != null)
            {
                jds.Load(contentObject);
                // DataStreams not needed anymore. Clear for fresh saving when the next navigation
                // occurs.
                jds.Clear();
            }
        }
    }

    internal virtual bool Navigate(INavigator navigator, NavigationMode navMode)
    {
        Debug.Assert(navMode is NavigationMode.Back or NavigationMode.Forward);

        // This is fallback functionality if somebody creates a JournalEntry and gives it a URI.
        if (Source != null) return navigator.Navigate(Source, new NavigateInfo(Source, navMode, this));

        Invariant.Assert(false, "Cannot navigate to a journal entry that does not have a Source.");
        return false;
    }

    internal static string GetDisplayName(Uri uri, Uri siteOfOrigin)
    {
        // In case this is a fragment navigation in a tree that was not navigated to by URI...
        if (!uri.IsAbsoluteUri) return uri.ToString();

        string displayName;
        if (string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            var relative = BaseUriHelper.MakeRelativeToSiteOfOriginIfPossible(uri);
            if (!relative.IsAbsoluteUri)
            {
                displayName = new Uri(siteOfOrigin, relative).ToString();
            }
            else
            {
                var relativeUri = uri.AbsolutePath + uri.Query + uri.Fragment;
                BaseUriHelper.GetAssemblyNameAndPart(new Uri(relativeUri, UriKind.Relative), out var part, out var assy,
                    out var assyVers, out var assyKey);
                if (!string.IsNullOrEmpty(assy))
                    displayName = part;
                else
                    displayName = relativeUri;
            }
        }
        else
        {
            displayName = uri.ToString();
        }

        if (!string.IsNullOrEmpty(displayName) && displayName[0] == '/') displayName = displayName[1..];

        return displayName;
    }

    internal bool IsNavigable()
    {
        return _entryType == JournalEntryType.Navigable;
    }
}

//**
//** All derived classes are in MS.Internal.AppModel.