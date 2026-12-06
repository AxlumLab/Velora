// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MS.Internal;

namespace System.Windows.Automation.Peers;

public class StatusBarAutomationPeer : FrameworkElementAutomationPeer
{
    public StatusBarAutomationPeer(StatusBar owner) : base(owner)
    {
    }

    protected override string GetClassNameCore()
    {
        return "StatusBar";
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.StatusBar;
    }

    protected override List<AutomationPeer> GetChildrenCore()
    {
        List<AutomationPeer> list = new();
        if (Owner is ItemsControl itemscontrol)
            foreach (var obj in itemscontrol.Items)
                if (obj is Separator)
                {
                    var separator = obj as Separator;
                    list.Add(CreatePeerForElement(separator));
                }
                else
                {
                    if (itemscontrol.ItemContainerGenerator.ContainerFromItem(obj) is StatusBarItem item)
                    {
                        //If the item is a string or TextBlock or StatusBarItem
                        //StatusBarItemAutomationPeer will be created to show the text
                        //Or we'll use the control's automation peer
                        if (obj is string || obj is TextBlock
                                          || (obj is StatusBarItem && ((StatusBarItem)obj).Content is string))
                        {
                            list.Add(CreatePeerForElement(item));
                        }
                        else
                        {
                            var childList = GetChildrenAutomationPeer(item);
                            if (childList != null)
                                foreach (var ap in childList)
                                    list.Add(ap);
                        }
                    }
                }

        return list;
    }


    private List<AutomationPeer> GetChildrenAutomationPeer(Visual parent)
    {
        Invariant.Assert(parent != null);

        List<AutomationPeer> children = null;

        iterate(parent,
            delegate(AutomationPeer peer)
            {
                children ??= new List<AutomationPeer>();

                children.Add(peer);
                return false;
            });

        return children;
    }

    //
    private static bool iterate(Visual parent, IteratorCallback callback)
    {
        var done = false;

        AutomationPeer peer = null;

        var count = parent.InternalVisualChildrenCount;
        for (var i = 0; i < count && !done; i++)
        {
            var child = parent.InternalGetVisualChild(i);
            if (child != null
                && child.CheckFlagsAnd(VisualFlags.IsUIElement)
                && (peer = CreatePeerForElement((UIElement)child)) != null)
                done = callback(peer);
            else
                done = iterate(child, callback);
        }

        return done;
    }

    private delegate bool IteratorCallback(AutomationPeer peer);
}