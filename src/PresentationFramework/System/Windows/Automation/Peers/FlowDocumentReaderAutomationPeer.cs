// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: AutomationPeer associated with FlowDocumentReader.
//

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using MS.Internal;
// IMultipleViewProvider
// FlowDocumentReader
// FlowDocument

// Invariant

namespace System.Windows.Automation.Peers;

public class FlowDocumentReaderAutomationPeer : FrameworkElementAutomationPeer, IMultipleViewProvider
{
    private DocumentAutomationPeer _documentPeer;

    public FlowDocumentReaderAutomationPeer(FlowDocumentReader owner)
        : base(owner)
    {
    }

    private FlowDocumentReader FlowDocumentReader => (FlowDocumentReader)Owner;


    string IMultipleViewProvider.GetViewName(int viewId)
    {
        var name = string.Empty;
        if (viewId is >= 0 and <= 2)
        {
            var mode = ConvertViewIdToMode(viewId);
            if (mode == FlowDocumentReaderViewingMode.Page)
                name = SR.FlowDocumentReader_MultipleViewProvider_PageViewName;
            else if (mode == FlowDocumentReaderViewingMode.TwoPage)
                name = SR.FlowDocumentReader_MultipleViewProvider_TwoPageViewName;
            else if (mode == FlowDocumentReaderViewingMode.Scroll)
                name = SR.FlowDocumentReader_MultipleViewProvider_ScrollViewName;
        }

        return name;
    }

    void IMultipleViewProvider.SetCurrentView(int viewId)
    {
        if (viewId is >= 0 and <= 2) FlowDocumentReader.ViewingMode = ConvertViewIdToMode(viewId);
    }

    int IMultipleViewProvider.CurrentView => ConvertModeToViewId(FlowDocumentReader.ViewingMode);

    int[] IMultipleViewProvider.GetSupportedViews()
    {
        return GetSupportedViews(
            FlowDocumentReader.IsPageViewEnabled,
            FlowDocumentReader.IsTwoPageViewEnabled,
            FlowDocumentReader.IsScrollViewEnabled);
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        object returnValue = null;
        if (patternInterface == PatternInterface.MultipleView)
            returnValue = this;
        else
            returnValue = base.GetPattern(patternInterface);
        return returnValue;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Get children for all elements in the style.
        var children = base.GetChildrenCore();

        // Add AutomationPeer associated with the document.
        // Make it the first child of the collection.
        var document = ((FlowDocumentReader)Owner).Document;
        if (document != null)
        {
            var documentPeer = ContentElementAutomationPeer.CreatePeerForElement(document);
            if (_documentPeer != documentPeer)
            {
                _documentPeer?.OnDisconnected();
                _documentPeer = documentPeer as DocumentAutomationPeer;
            }

            if (documentPeer != null)
            {
                children ??= new List<AutomationPeer>();
                children.Add(documentPeer);
            }
        }

        return children;
    }

    protected override string GetClassNameCore()
    {
        return "FlowDocumentReader";
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseCurrentViewChangedEvent(FlowDocumentReaderViewingMode newMode,
        FlowDocumentReaderViewingMode oldMode)
    {
        if (newMode != oldMode)
            RaisePropertyChangedEvent(MultipleViewPatternIdentifiers.CurrentViewProperty,
                ConvertModeToViewId(newMode), ConvertModeToViewId(oldMode));
    }

    // BUG 1555137: Never inline, as we don't want to unnecessarily link the automation DLL
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void RaiseSupportedViewsChangedEvent(DependencyPropertyChangedEventArgs e)
    {
        bool newSingle, oldSingle, newFacing, oldFacing, newScroll, oldScroll;
        if (e.Property == FlowDocumentReader.IsPageViewEnabledProperty)
        {
            newSingle = (bool)e.NewValue;
            oldSingle = (bool)e.OldValue;
            newFacing = oldFacing = FlowDocumentReader.IsTwoPageViewEnabled;
            newScroll = oldScroll = FlowDocumentReader.IsScrollViewEnabled;
        }
        else if (e.Property == FlowDocumentReader.IsTwoPageViewEnabledProperty)
        {
            newSingle = oldSingle = FlowDocumentReader.IsPageViewEnabled;
            newFacing = (bool)e.NewValue;
            oldFacing = (bool)e.OldValue;
            newScroll = oldScroll = FlowDocumentReader.IsScrollViewEnabled;
        }
        else // if (e.Property == FlowDocumentReader.IsScrollViewEnabledProperty)
        {
            newSingle = oldSingle = FlowDocumentReader.IsPageViewEnabled;
            newFacing = oldFacing = FlowDocumentReader.IsTwoPageViewEnabled;
            newScroll = (bool)e.NewValue;
            oldScroll = (bool)e.OldValue;
        }

        if (newSingle != oldSingle || newFacing != oldFacing || newScroll != oldScroll)
        {
            var newViews = GetSupportedViews(newSingle, newFacing, newScroll);
            var oldViews = GetSupportedViews(oldSingle, oldFacing, oldScroll);
            RaisePropertyChangedEvent(MultipleViewPatternIdentifiers.SupportedViewsProperty, newViews, oldViews);
        }
    }


    private int[] GetSupportedViews(bool single, bool facing, bool scroll)
    {
        var count = 0;
        if (single) count++;
        if (facing) count++;
        if (scroll) count++;
        var views = count > 0 ? new int[count] : null;
        count = 0;
        if (single) views[count++] = ConvertModeToViewId(FlowDocumentReaderViewingMode.Page);
        if (facing) views[count++] = ConvertModeToViewId(FlowDocumentReaderViewingMode.TwoPage);
        if (scroll) views[count++] = ConvertModeToViewId(FlowDocumentReaderViewingMode.Scroll);
        return views;
    }

    private int ConvertModeToViewId(FlowDocumentReaderViewingMode mode)
    {
        return (int)mode;
    }

    private FlowDocumentReaderViewingMode ConvertViewIdToMode(int viewId)
    {
        Invariant.Assert(viewId is >= 0 and <= 2);
        return (FlowDocumentReaderViewingMode)viewId;
    }
}