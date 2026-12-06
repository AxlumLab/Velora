// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Specialized;
using System.Windows.Automation.Peers;
using MS.Internal.Telemetry.PresentationFramework;
// OnCreateAutomationPeer


namespace System.Windows.Controls;


#if OLD_AUTOMATION
[Automation(AccessibilityControlType = "List")]
#endif
[StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(ListViewItem))]
public class ListView : ListBox
{
    public static readonly DependencyProperty ViewProperty =
        DependencyProperty.Register(
            "View",
            typeof(ViewBase),
            typeof(ListView),
            new PropertyMetadata(
                OnViewChanged)
        );


    private ViewBase _previousView;


    static ListView()
    {
        SelectionModeProperty.OverrideMetadata(typeof(ListView), new FrameworkPropertyMetadata(SelectionMode.Extended));

        ControlsTraceLogger.AddControl(TelemetryControls.ListView);
    }

    public ViewBase View
    {
        get => (ViewBase)GetValue(ViewProperty);
        set => SetValue(ViewProperty, value);
    }

    private static void OnViewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var listView = (ListView)d;

        var oldView = (ViewBase)e.OldValue;
        var newView = (ViewBase)e.NewValue;
        if (newView != null)
        {
            if (newView.IsUsed) throw new InvalidOperationException(SR.ListView_ViewCannotBeShared);
            newView.IsUsed = true;
        }

        // In ApplyNewView ListView.ClearContainerForItemOverride will be called for each item.
        // Should use old view to do clear item.
        listView._previousView = oldView;
        listView.ApplyNewView();
        // After ApplyNewView, if item is removed, ListView.ClearContainerForItemOverride will be called.
        // Then should use new view to do clear item.
        listView._previousView = newView;

        //Switch ViewAutomationPeer in ListViewAutomationPeer
        if (UIElementAutomationPeer.FromElement(listView) is ListViewAutomationPeer lvPeer)
        {
            lvPeer.ViewAutomationPeer?.ViewDetached();

            if (newView != null)
                lvPeer.ViewAutomationPeer = newView.GetAutomationPeer(listView);
            else
                lvPeer.ViewAutomationPeer = null;
            //Invalidate the ListView automation tree because the view has been changed
            lvPeer.InvalidatePeer();
        }

        oldView?.IsUsed = false;
    }


    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        if (element is ListViewItem lvi)
        {
            var view = View;
            if (view != null)
            {
                // update default style key
                lvi.SetDefaultStyleKey(view.ItemContainerDefaultStyleKey);
                view.PrepareItem(lvi);
            }
            else
            {
                lvi.ClearDefaultStyleKey();
            }
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        // This method no longer does the work it used to (bug 1445288).
        // It is called when a container is removed from the tree;  such a
        // container will be GC'd soon, so there's no point in changing
        // its properties.

        base.ClearContainerForItemOverride(element, item);
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is ListViewItem;
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new ListViewItem();
    }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);

        if (UIElementAutomationPeer.FromElement(this) is ListViewAutomationPeer lvPeer &&
            lvPeer.ViewAutomationPeer != null) lvPeer.ViewAutomationPeer.ItemsChanged(e);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        ListViewAutomationPeer lvPeer = new(this);
        if (lvPeer != null && View != null) lvPeer.ViewAutomationPeer = View.GetAutomationPeer(this);

        return lvPeer;
    }


    // apply styles described in View.
    private void ApplyNewView()
    {
        var newView = View;

        if (newView != null)
            // update default style key of ListView
            DefaultStyleKey = newView.DefaultStyleKey;
        else
            ClearValue(DefaultStyleKeyProperty);

        // Encounter a new view after loaded means user is switching view.
        // Force to regenerate all containers.
        if (IsLoaded) ItemContainerGenerator.Refresh();
    }

    // Invalidate resources on the view header if the header isn't
    // reachable via the visual/logical tree
    internal override void OnThemeChanged()
    {
        // If the ListView does not have a template generated tree then its
        // View.Header is not reachable via a tree walk.
        if (!HasTemplateGeneratedSubTree && View != null) View.OnThemeChanged();
    }
}