// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Text;
using System.Xaml;
using System.Xaml.MS.Impl;

namespace MS.Internal.Xaml.Context;

// Graph of unresolved forward references, and the objects that depend on them.
// The nodes are objects and names. The edges (NameFixupTokens) are dependencies from an object to
// a set of unresolved names, or from an object to another object that has unresolved dependencies.
internal class NameFixupGraph
{
    // Node -> in-edge (other object that is dependent on this child)
    private readonly Dictionary<object, NameFixupToken> _dependenciesByChildObject;

    // Node -> in-edges (other objects that are dependent on this name)
    private readonly Dictionary<string, FrugalObjectList<NameFixupToken>> _dependenciesByName;

    // Node -> out-edges (other objects the parent is dependent on)
    private readonly Dictionary<object, FrugalObjectList<NameFixupToken>> _dependenciesByParentObject;

    // Queue of tokens whose dependencies have been resolved, and are awaiting processing
    private readonly Queue<NameFixupToken> _resolvedTokensPendingProcessing;

    // At the end of the parse, we start running reparses on partially initialized objects,
    // and remove those dependencies. But we still want to be able to inform MEs/TCs that
    // the named objects they're getting aren't actually fully initialized. So we save this list
    // of incompletely initialized objects at the point we start completing references.
    private readonly HashSet<object> _uninitializedObjectsAtParseEnd;

    // Token for a pending call to ProvideValue on the root object. Can't store this in
    // _dependenciesByParentObject because it has no parent.
    private NameFixupToken _deferredRootProvideValue;

    public NameFixupGraph()
    {
        var referenceComparer = ReferenceEqualityComparer.Instance;
        _dependenciesByChildObject = new Dictionary<object, NameFixupToken>(referenceComparer);
        _dependenciesByName = new Dictionary<string, FrugalObjectList<NameFixupToken>>(StringComparer.Ordinal);
        _dependenciesByParentObject = new Dictionary<object, FrugalObjectList<NameFixupToken>>(referenceComparer);
        _resolvedTokensPendingProcessing = new Queue<NameFixupToken>();
        _uninitializedObjectsAtParseEnd = new HashSet<object>(referenceComparer);
    }

    public bool HasResolvedTokensPendingProcessing => _resolvedTokensPendingProcessing.Count > 0;

    // Add an edge to the graph. We need to look up edges in both directions, so each edge is
    // stored in two dictionaries.
    public void AddDependency(NameFixupToken fixupToken)
    {
        // Need to special case a deferred ProvideValue at the root, because it has no parent
        if (fixupToken.Target.Property is null)
        {
            Debug.Assert(fixupToken.Target.Instance is null &&
                         fixupToken.Target.InstanceType is null &&
                         fixupToken.FixupType == FixupType.MarkupExtensionFirstRun);
            Debug.Assert(_deferredRootProvideValue is null);
            _deferredRootProvideValue = fixupToken;
            return;
        }

        var parentObject = fixupToken.Target.Instance;
        // References aren't allowed in non-instantiating directives, except for:
        // - Initialization, in which case FixupTarget.Instance is the object whose property the
        //   initialized object will be assigned to; and
        // - Key, in which case the FixupTarget.Instance is the dictionary
        Debug.Assert(parentObject is not null);

        AddToMultiDict(_dependenciesByParentObject, parentObject, fixupToken);

        if (fixupToken.ReferencedObject is not null)
        {
            Debug.Assert(fixupToken.FixupType is FixupType.UnresolvedChildren or
                FixupType.MarkupExtensionFirstRun);
            // These fixups are only used for the immediate parent of the object, so there can
            // only be one per child instance
            Debug.Assert(!_dependenciesByChildObject.ContainsKey(fixupToken.ReferencedObject));

            _dependenciesByChildObject.Add(fixupToken.ReferencedObject, fixupToken);
        }
        else
        {
            Debug.Assert(fixupToken.FixupType is not FixupType.UnresolvedChildren and
                not FixupType.MarkupExtensionFirstRun);

            foreach (var name in fixupToken.NeededNames) AddToMultiDict(_dependenciesByName, name, fixupToken);
        }
    }

    public bool HasUnresolvedChildren(object parent)
    {
        if (parent is null) return false;

        return _dependenciesByParentObject.ContainsKey(parent);
    }

    public bool HasUnresolvedOrPendingChildren(object instance)
    {
        if (HasUnresolvedChildren(instance)) return true;

        foreach (var pendingToken in _resolvedTokensPendingProcessing)
            if (pendingToken.Target.Instance == instance)
                return true;

        return false;
    }

    public bool WasUninitializedAtEndOfParse(object instance)
    {
        return _uninitializedObjectsAtParseEnd.Contains(instance);
    }

    // Finds the names that this object's subtree is blocked on.
    public void GetDependentNames(object instance, List<string> result)
    {
        // We're only interested in the immediate subtree, not named-references to other subtrees
        // that might exist but not be fully initialized. So we only follow UnresolvedChildren and
        // MarkupExtensionFirstRun edges, which means there is no risk of cycles
        if (!_dependenciesByParentObject.TryGetValue(instance, out var dependencies)) return;

        for (var i = 0; i < dependencies.Count; i++)
        {
            var token = dependencies[i];
            if (token.FixupType is FixupType.MarkupExtensionFirstRun or
                FixupType.UnresolvedChildren)
                GetDependentNames(token.ReferencedObject, result);
            else if (token.NeededNames is not null)
                foreach (var name in token.NeededNames)
                    if (!result.Contains(name))
                        result.Add(name);
        }
    }

    // Remove a resolved dependency from the graph.
    // Enqueues all removed edges so that the ObjectWriter can process the dependents
    // (rerun converters, apply simple fixups, call EndInit on parent ojects, etc).
    public void ResolveDependenciesTo(object instance, string name)
    {
        // Remove any dependency on this instance
        NameFixupToken token = null;
        if (instance is not null)
            if (_dependenciesByChildObject.Remove(instance, out token))
            {
                RemoveTokenByParent(token);
                _resolvedTokensPendingProcessing.Enqueue(token);
            }

        // Remove any dependencies on this name, and return any tokens whose dependencies
        // have all been resolved.
        if (name is not null && _dependenciesByName.TryGetValue(name, out var nameDependencies))
        {
            var i = 0;
            while (i < nameDependencies.Count)
            {
                token = nameDependencies[i];

                // The same name can occur in multiple namescopes, so we need to make sure that
                // this named object is visible in the scope of the token.
                var resolvedName = token.ResolveName(name);
                if (instance != resolvedName)
                {
                    i++;
                    continue;
                }

                if (token.CanAssignDirectly)
                    // For simple fixups, we need to return the resolved object
                    token.ReferencedObject = instance;

                token.NeededNames.Remove(name);
                nameDependencies.RemoveAt(i);
                if (nameDependencies.Count == 0) _dependenciesByName.Remove(name);

                if (token.NeededNames.Count == 0)
                {
                    RemoveTokenByParent(token);
                    _resolvedTokensPendingProcessing.Enqueue(token);
                }
            }
        }
    }

    public NameFixupToken GetNextResolvedTokenPendingProcessing()
    {
        return _resolvedTokensPendingProcessing.Dequeue();
    }

    // ObjectWriter calls this whenever an object that has pending fixups goes off the stack.
    public void IsOffTheStack(object instance, string name, int lineNumber, int linePosition)
    {
        if (_dependenciesByParentObject.TryGetValue(instance, out var dependencies))
            for (var i = 0; i < dependencies.Count; i++)
            {
                dependencies[i].Target.InstanceIsOnTheStack = false;
                dependencies[i].Target.InstanceName = name;
                dependencies[i].Target.EndInstanceLineNumber = lineNumber;
                dependencies[i].Target.EndInstanceLinePosition = linePosition;
            }
    }

    public void AddEndOfParseDependency(object childThatHasUnresolvedChildren, FixupTarget parentObject)
    {
        NameFixupToken token = new()
        {
            Target = parentObject,
            FixupType = FixupType.UnresolvedChildren,
            ReferencedObject = childThatHasUnresolvedChildren
        };
        AddToMultiDict(_dependenciesByParentObject, parentObject.Instance, token);
        // We don't add to the _dependenciesByChildObject, because at end-of-parse, a single
        // child object can be a dependency of multiple parents
    }

    // At end of parse, removes and returns all remaining simple fixups, whether or not they
    // are resolved
    public IEnumerable<NameFixupToken> GetRemainingSimpleFixups()
    {
        foreach (var key in _dependenciesByParentObject.Keys) _uninitializedObjectsAtParseEnd.Add(key);

        List<string> names = new(_dependenciesByName.Keys);
        foreach (var name in names)
        {
            var dependencies = _dependenciesByName[name];
            var i = 0;
            while (i < dependencies.Count)
            {
                var token = dependencies[i];
                if (!token.CanAssignDirectly)
                {
                    i++;
                    continue;
                }

                dependencies.RemoveAt(i);
                if (dependencies.Count == 0) _dependenciesByName.Remove(name);

                RemoveTokenByParent(token);
                yield return token;
            }
        }
    }

    // At end of parse, removes and returns all remaining reparse fixups, whether or not they
    // are resolved. Assumes that all simple fixups have already been removed.
    public IEnumerable<NameFixupToken> GetRemainingReparses()
    {
        List<object> parentObjs = new(_dependenciesByParentObject.Keys);
        foreach (var parentObj in parentObjs)
        {
            var dependencies = _dependenciesByParentObject[parentObj];
            var i = 0;
            while (i < dependencies.Count)
            {
                var token = dependencies[i];
                if (token.FixupType is FixupType.MarkupExtensionFirstRun or
                    FixupType.UnresolvedChildren)
                {
                    i++;
                    continue;
                }

                // Remove this token from the _dependenciesByParentObject dictionary
                dependencies.RemoveAt(i);
                if (dependencies.Count == 0) _dependenciesByParentObject.Remove(parentObj);

                // Remove this token from the _dependenciesByName dictionary
                foreach (var name in token.NeededNames)
                {
                    var nameDependencies = _dependenciesByName[name];
                    if (nameDependencies.Count == 1)
                        nameDependencies.Remove(token);
                    else
                        _dependenciesByName.Remove(name);
                }

                yield return token;
            }
        }
    }

    // At end of parse, removes and returns all remaining MarkupExtensionFirstRun and UnresolvedChildren
    // tokens, even if they are not fully initialized. Assumes that all simple fixups and reparses have
    // already been removed.
    public IEnumerable<NameFixupToken> GetRemainingObjectDependencies()
    {
        // We'd like to return dependencies in a topologically sorted order, but the graph is
        // not acylic. (If it were, all references would have been resolved during the regular parse.)
        // However, we don't allow ProvideValue cycles. So find a MarkupExtension that doesn't have
        // dependencies on any other MarkupExtension.

        // Note: at this point we can't use _dependenciesByChildObject for general traversal,
        // because it's not updated by AddEndOfParseDependency. However, AddEndOfParseDependency
        // doesn't add MarkupExtension edges, so we can still use _dependenciesByChildObject for that.
        List<NameFixupToken> markupExtensionTokens = new();
        foreach (var curToken in _dependenciesByChildObject.Values)
            if (curToken.FixupType == FixupType.MarkupExtensionFirstRun)
                markupExtensionTokens.Add(curToken);

        while (markupExtensionTokens.Count > 0)
        {
            var found = false;
            var i = 0;
            while (i < markupExtensionTokens.Count)
            {
                var meToken = markupExtensionTokens[i];
                List<NameFixupToken> dependencies = new();
                if (!FindDependencies(meToken, dependencies))
                {
                    i++;
                    continue;
                }

                // Iterate the list in backwards order, so we return the deepest first
                for (var j = dependencies.Count - 1; j >= 0; j--)
                {
                    var token = dependencies[j];
                    RemoveTokenByParent(token);
                    yield return token;
                }

                found = true;
                markupExtensionTokens.RemoveAt(i);
            }

            if (!found)
                // We have MEs left, but they all have dependencies on other MEs.
                // That means we have a cycle.
                ThrowProvideValueCycle(markupExtensionTokens);
        }

        // For the remaining EndInits, we pick an arbitrary point and return a DFS of its dependencies
        while (_dependenciesByParentObject.Count > 0)
        {
            FrugalObjectList<NameFixupToken> startNodeOutEdges = null;
            foreach (var list in _dependenciesByParentObject.Values)
            {
                startNodeOutEdges = list;
                break;
            }

            for (var i = 0; i < startNodeOutEdges.Count; i++)
            {
                List<NameFixupToken> dependencies = new();
                FindDependencies(startNodeOutEdges[i], dependencies);
                // Iterate the list in backwards order, so we return the deepest first
                for (var j = dependencies.Count - 1; j >= 0; j--)
                {
                    var token = dependencies[j];
                    RemoveTokenByParent(token);
                    yield return token;
                }
            }
        }

        // Finally, if there was a deferred ProvideValue at the root, return it
        if (_deferredRootProvideValue is not null) yield return _deferredRootProvideValue;
    }

    // Depth-first traversal of the graph starting at a given edge. Ignores edges that would cause cycles.
    // Returns true if the dependency list is complete, false if we aborted because we found an ME.
    private bool FindDependencies(NameFixupToken inEdge, List<NameFixupToken> alreadyTraversed)
    {
        if (alreadyTraversed.Contains(inEdge))
            // Cycle, skip it
            return true;

        alreadyTraversed.Add(inEdge);
        if (inEdge.ReferencedObject is null ||
            !_dependenciesByParentObject.TryGetValue(inEdge.ReferencedObject, out var outEdges))
            // No dependencies, we're done with this subgraph
            return true;

        for (var i = 0; i < outEdges.Count; i++)
        {
            var outEdge = outEdges[i];
            if (outEdge.FixupType == FixupType.MarkupExtensionFirstRun) return false;

            Debug.Assert(outEdge.FixupType == FixupType.UnresolvedChildren);
            if (!FindDependencies(outEdge, alreadyTraversed)) return false;
        }

        return true;
    }

    private void RemoveTokenByParent(NameFixupToken token)
    {
        var parentInstance = token.Target.Instance;
        var parentDependencies = _dependenciesByParentObject[parentInstance];
        Debug.Assert(parentDependencies.Contains(token));

        if (parentDependencies.Count == 1)
            _dependenciesByParentObject.Remove(parentInstance);
        else
            parentDependencies.Remove(token);
    }

    private static void AddToMultiDict<TKey>(Dictionary<TKey, FrugalObjectList<NameFixupToken>> dict,
        TKey key, NameFixupToken value)
    {
        if (!dict.TryGetValue(key, out var tokenList))
        {
            tokenList = new FrugalObjectList<NameFixupToken>(1);
            dict.Add(key, tokenList);
        }

        tokenList.Add(value);
    }

    private static void ThrowProvideValueCycle(IEnumerable<NameFixupToken> markupExtensionTokens)
    {
        StringBuilder exceptionMessage = new();
        exceptionMessage.Append(SR.ProvideValueCycle);
        foreach (var token in markupExtensionTokens)
        {
            exceptionMessage.AppendLine();
            var meName = token.ReferencedObject.ToString();
            if (token.LineNumber != 0)
            {
                if (token.LinePosition != 0)
                    exceptionMessage.Append(SR.Format(SR.LineNumberAndPosition, meName, token.LineNumber,
                        token.LinePosition));
                else
                    exceptionMessage.Append(SR.Format(SR.LineNumberOnly, meName, token.LineNumber));
            }
            else
            {
                exceptionMessage.Append(meName);
            }
        }

        throw new XamlObjectWriterException(exceptionMessage.ToString());
    }
}