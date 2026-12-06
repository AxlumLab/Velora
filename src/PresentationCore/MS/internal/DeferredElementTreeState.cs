// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MS.Internal;

internal class DeferredElementTreeState
{
    private readonly Dictionary<DependencyObject, DependencyObject> _oldCoreParents = new();
    private readonly Dictionary<DependencyObject, DependencyObject> _oldLogicalParents = new();

    public bool IsEmpty => _oldCoreParents.Count == 0 && _oldLogicalParents.Count == 0;

    public void SetCoreParent(DependencyObject element, DependencyObject parent)
    {
        if (!_oldCoreParents.ContainsKey(element)) _oldCoreParents[element] = parent;
    }

    public static DependencyObject GetCoreParent(DependencyObject element, DeferredElementTreeState treeState)
    {
        DependencyObject parent = null;

        if (treeState != null && treeState._oldCoreParents.ContainsKey(element))
        {
            parent = treeState._oldCoreParents[element];
        }
        else
        {
            if (element is Visual v)
            {
                parent = VisualTreeHelper.GetParent(v);
            }
            else
            {
                if (element is ContentElement ce)
                {
                    parent = ContentOperations.GetParent(ce);
                }
                else
                {
                    if (element is Visual3D v3D) parent = VisualTreeHelper.GetParent(v3D);
                }
            }
        }

        return parent;
    }

    public static DependencyObject GetInputElementParent(DependencyObject element, DeferredElementTreeState treeState)
    {
        var parent = element;

        while (true)
        {
            parent = GetCoreParent(parent, treeState);

            if (parent == null || InputElement.IsValid(parent)) break;
        }

        return parent;
    }

    public void SetLogicalParent(DependencyObject element, DependencyObject parent)
    {
        if (!_oldLogicalParents.ContainsKey(element)) _oldLogicalParents[element] = parent;
    }

    public static DependencyObject GetLogicalParent(DependencyObject element, DeferredElementTreeState treeState)
    {
        DependencyObject parent = null;

        if (treeState != null && treeState._oldLogicalParents.ContainsKey(element))
        {
            parent = treeState._oldLogicalParents[element];
        }
        else
        {
            if (element is UIElement e) parent = e.GetUIParentCore(); // Overriden by FrameworkElement.

            if (element is ContentElement ce) parent = ce.GetUIParentCore(); // Overriden by FrameworkContentElement.
        }

        return parent;
    }

    public void Clear()
    {
        _oldCoreParents.Clear();
        _oldLogicalParents.Clear();
    }
}