// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: CommitManager provides global services for committing dirty bindings.
//

using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace MS.Internal.Data;

internal class CommitManager
{
    private static readonly List<BindingGroup> EmptyBindingGroupList = new();
    private static readonly List<BindingExpressionBase> EmptyBindingList = new();


    private readonly Set<BindingGroup> _bindingGroups = new();
    private readonly Set<BindingExpressionBase> _bindings = new();

    internal bool IsEmpty => _bindings.Count == 0 && _bindingGroups.Count == 0;

    internal void AddBindingGroup(BindingGroup bindingGroup)
    {
        _bindingGroups.Add(bindingGroup);
    }

    internal void RemoveBindingGroup(BindingGroup bindingGroup)
    {
        _bindingGroups.Remove(bindingGroup);
    }

    internal void AddBinding(BindingExpressionBase binding)
    {
        _bindings.Add(binding);
    }

    internal void RemoveBinding(BindingExpressionBase binding)
    {
        _bindings.Remove(binding);
    }

    internal List<BindingGroup> GetBindingGroupsInScope(DependencyObject element)
    {
        // iterate over a copy of the full list - callouts can
        // change the original list
        List<BindingGroup> fullList = [.. _bindingGroups.Keys];
        var list = EmptyBindingGroupList;

        foreach (var bindingGroup in fullList)
        {
            var owner = bindingGroup.Owner;
            if (owner != null && IsInScope(element, owner))
            {
                if (list == EmptyBindingGroupList) list = new List<BindingGroup>();

                list.Add(bindingGroup);
            }
        }

        return list;
    }

    internal List<BindingExpressionBase> GetBindingsInScope(DependencyObject element)
    {
        // iterate over a copy of the full list - calling TargetElement can
        // change the original list
        List<BindingExpressionBase> fullList = [.. _bindings.Keys];
        var list = EmptyBindingList;

        foreach (var binding in fullList)
        {
            var owner = binding.TargetElement;
            if (owner != null &&
                binding.IsEligibleForCommit &&
                IsInScope(element, owner))
            {
                if (list == EmptyBindingList) list = new List<BindingExpressionBase>();

                list.Add(binding);
            }
        }

        return list;
    }

    // remove stale entries
    internal bool Purge()
    {
        var foundDirt = false;

        var count = _bindings.Count;
        if (count > 0)
        {
            List<BindingExpressionBase> list = [.. _bindings.Keys];
            foreach (var binding in list)
            {
                // fetching TargetElement may detach the binding, removing it from _bindings
                var owner = binding.TargetElement;
            }
        }

        foundDirt = foundDirt || _bindings.Count < count;

        count = _bindingGroups.Count;
        if (count > 0)
        {
            List<BindingGroup> list = [.. _bindingGroups.Keys];
            foreach (var bindingGroup in list)
            {
                // fetching Owner may detach the binding group, removing it from _bindingGroups
                var owner = bindingGroup.Owner;
            }
        }

        foundDirt = foundDirt || _bindingGroups.Count < count;

        return foundDirt;
    }


    // return true if element is a descendant of ancestor
    private bool IsInScope(DependencyObject ancestor, DependencyObject element)
    {
        var result = ancestor == null || VisualTreeHelper.IsAncestorOf(ancestor, element);
        return result;
    }


    private class Set<T> : Dictionary<T, object>, IEnumerable<T>
    {
        public Set()
        {
        }

        public Set(IDictionary<T, object> other)
            : base(other)
        {
        }

        public Set(IEqualityComparer<T> comparer)
            : base(comparer)
        {
        }

        IEnumerator<T> IEnumerable<T>.GetEnumerator()
        {
            return Keys.GetEnumerator();
        }

        public void Add(T item)
        {
            if (!ContainsKey(item)) Add(item, null);
        }

        public List<T> ToList()
        {
            return new List<T>(Keys);
        }
    }
}