// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Xaml;
using MS.Internal.Xaml.Runtime;
using XAML3 = System.Windows.Markup;

namespace MS.Internal.Xaml.Context;

internal enum FixupType
{
    MarkupExtensionFirstRun, // An ME that can't be run because it has pending fixups on its properties
    MarkupExtensionRerun, // An ME that was run and returned a FixupToken
    PropertyValue, // A TC on a property that returned a FixupToken
    ObjectInitializationValue, // A TC on an object that returned a FixupToken
    UnresolvedChildren // An object that can't be EndInited because it has pending fixups on its properties
}

internal class FixupTargetKeyHolder
{
    public FixupTargetKeyHolder(object key)
    {
        Key = key;
    }

    public object Key { get; set; }
}

internal class FixupTarget : IAddLineInfo
{
    public XamlMember Property { get; set; }

    public object Instance { get; set; }

    public string InstanceName { get; set; }

    public XamlType InstanceType { get; set; }

    public int TemporaryCollectionIndex { get; set; }

    public int EndInstanceLineNumber { get; set; }

    public int EndInstanceLinePosition { get; set; }

    public FixupTargetKeyHolder KeyHolder { get; set; }

    public bool InstanceIsOnTheStack { get; set; }

    public bool InstanceWasGotten { get; set; }

    XamlException IAddLineInfo.WithLineInfo(XamlException ex)
    {
        if (EndInstanceLineNumber > 0) ex.SetLineInfo(EndInstanceLineNumber, EndInstanceLinePosition);

        return ex;
    }
}

internal class NameFixupToken : IAddLineInfo
{
    private XamlRuntime _runtime;

    private ObjectWriterContext _targetContext;

    public NameFixupToken()
    {
        NeededNames = new List<string>();
        NameScopeDictionaryList = new List<XAML3.INameScopeDictionary>();
        Target = new FixupTarget
        {
            TemporaryCollectionIndex = -1,
            InstanceIsOnTheStack = true
        };
    }

    public bool CanAssignDirectly { get; set; }
    public FixupType FixupType { get; set; }

    public int LineNumber { get; set; }
    public int LinePosition { get; set; }

    public FixupTarget Target { get; set; }

    public XamlRuntime Runtime
    {
        get => _runtime;
        set
        {
            Debug.Assert(_runtime is null);
            _runtime = value;
        }
    }

    public ObjectWriterContext TargetContext
    {
        get
        {
            _targetContext ??= new ObjectWriterContext(SavedContext, null, null, Runtime);

            return _targetContext;
        }
    }

    public XamlSavedContext SavedContext { get; set; }

    public List<XAML3.INameScopeDictionary> NameScopeDictionaryList { get; }

    public List<string> NeededNames { get; }

    // For simple fixups (CanAssignDirectly), this property is the referenced object when the
    // name is finally resolved.
    // For UnresolvedChildren fixups, this is the object that has
    // unresolved children (which is in turn blocking its parent, Target.Instance, from being
    // fully initialized).
    // For other fixup types, this property is null.
    public object ReferencedObject { get; set; }

    XamlException IAddLineInfo.WithLineInfo(XamlException ex)
    {
        if (LineNumber > 0) ex.SetLineInfo(LineNumber, LinePosition);

        return ex;
    }

    internal object ResolveName(string name)
    {
        object namedObject = null;
        if (CanAssignDirectly)
        {
            foreach (var nameScope in NameScopeDictionaryList)
            {
                namedObject = nameScope.FindName(name);
                if (namedObject is not null) break;
            }
        }
        else
        {
            TargetContext.IsInitializedCallback = null;
            namedObject = TargetContext.ResolveName(name, out _);
        }

        return namedObject;
    }
}