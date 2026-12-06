// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Xaml;
using XAML3 = System.Windows.Markup;

namespace MS.Internal.Xaml.Context;

[DebuggerDisplay("{ToString()}")]
internal class ObjectWriterFrame : XamlCommonFrame
{
    private HashSet<XamlMember> _assignedProperties;
    private ObjectWriterFrameFlags _flags;
    private object _key;
    private Dictionary<XamlMember, object> _preconstructionPropertyValues;

    public ObjectWriterFrame()
    {
    }

    public ObjectWriterFrame(ObjectWriterFrame source)
        : base(source)
    {
        // Calling the getter will instantiate new Dictionaries.
        // So we just check the field instead to verify that it isn't
        // being used.
        if (source._preconstructionPropertyValues is not null)
            _preconstructionPropertyValues = new Dictionary<XamlMember, object>(source.PreconstructionPropertyValues);

        if (source._assignedProperties is not null)
            _assignedProperties = new HashSet<XamlMember>(source.AssignedProperties);

        _key = source._key;
        _flags = source._flags;
        Instance = source.Instance;
        Collection = source.Collection;
        NameScopeDictionary = source.NameScopeDictionary;
        PositionalCtorArgs = source.PositionalCtorArgs;
        InstanceRegisteredName = source.InstanceRegisteredName;
    }

    public object Instance { get; set; }
    public object Collection { get; set; }

    public bool WasAssignedAtCreation
    {
        get => GetFlag(ObjectWriterFrameFlags.WasAssignedAtCreation);
        set => SetFlag(ObjectWriterFrameFlags.WasAssignedAtCreation, value);
    }

    public bool IsObjectFromMember
    {
        get => GetFlag(ObjectWriterFrameFlags.IsObjectFromMember);
        set => SetFlag(ObjectWriterFrameFlags.IsObjectFromMember, value);
    }

    public bool IsPropertyValueSet
    {
        get => GetFlag(ObjectWriterFrameFlags.IsPropertyValueSet);
        set => SetFlag(ObjectWriterFrameFlags.IsPropertyValueSet, value);
    }

    public bool IsKeySet
    {
        get => GetFlag(ObjectWriterFrameFlags.IsKeySet);
        private set => SetFlag(ObjectWriterFrameFlags.IsKeySet, value);
    }

    public bool IsTypeConvertedObject
    {
        get => GetFlag(ObjectWriterFrameFlags.IsTypeConvertedObject);
        set => SetFlag(ObjectWriterFrameFlags.IsTypeConvertedObject, value);
    }

    // The following three flags are interrelated. See XamlObjectWritr.Logic_ShouldConvertKey
    // for more details.
    public bool KeyIsUnconverted
    {
        get => GetFlag(ObjectWriterFrameFlags.KeyIsUnconverted);
        set => SetFlag(ObjectWriterFrameFlags.KeyIsUnconverted, value);
    }

    public bool ShouldConvertChildKeys
    {
        get => GetFlag(ObjectWriterFrameFlags.ShouldConvertChildKeys);
        set => SetFlag(ObjectWriterFrameFlags.ShouldConvertChildKeys, value);
    }

    public bool ShouldNotConvertChildKeys
    {
        get => GetFlag(ObjectWriterFrameFlags.ShouldNotConvertChildKeys);
        set => SetFlag(ObjectWriterFrameFlags.ShouldNotConvertChildKeys, value);
    }

    public XAML3.INameScopeDictionary NameScopeDictionary { get; set; }
    public object[] PositionalCtorArgs { get; set; }

    public object Key
    {
        get
        {
            // We use a special KeyHolder in some x:Reference scenarios.
            // We need to unwrap this when returning.
            if (_key is FixupTargetKeyHolder ftkh) return ftkh.Key;

            return _key;
        }
        set
        {
            _key = value;
            IsKeySet = true;
        }
    }

    public string InstanceRegisteredName { get; set; }

    public Dictionary<XamlMember, object> PreconstructionPropertyValues
    {
        get
        {
            _preconstructionPropertyValues ??= new Dictionary<XamlMember, object>();

            return _preconstructionPropertyValues;
        }
    }

    public bool HasPreconstructionPropertyValuesDictionary => _preconstructionPropertyValues is not null;

    public HashSet<XamlMember> AssignedProperties
    {
        get
        {
            _assignedProperties ??= new HashSet<XamlMember>();

            return _assignedProperties;
        }
    }

    public override void Reset()
    {
        base.Reset();
        _preconstructionPropertyValues = null;
        _assignedProperties = null;
        Instance = null;
        Collection = null;
        NameScopeDictionary = null;
        PositionalCtorArgs = null;
        InstanceRegisteredName = null;
        _flags = ObjectWriterFrameFlags.None;
        _key = null;
    }

    // Must be able to clone the ObjectWriterFrame as
    // context for Templates
    public override XamlFrame Clone()
    {
        return new ObjectWriterFrame(this);
    }

    public override string ToString()
    {
        var type = XamlType is null ? string.Empty : XamlType.Name;
        var prop = Member is null ? "-" : Member.Name;
        var inst = Instance is null ? "-" : Instance is string ? Instance.ToString() : "*";
        var coll = Collection is null ? "-" : "*";
        var res = string.Create(TypeConverterHelper.InvariantEnglishUS, $"{type}.{prop} inst={inst} coll={coll}");
        return res;
    }

    private bool GetFlag(ObjectWriterFrameFlags flag)
    {
        return (_flags & flag) != ObjectWriterFrameFlags.None;
    }

    private void SetFlag(ObjectWriterFrameFlags flag, bool value)
    {
        if (value)
            _flags |= flag;
        else
            _flags &= ~flag;
    }

    [Flags]
    private enum ObjectWriterFrameFlags : byte
    {
        None = 0,
        WasAssignedAtCreation = 0x01,
        IsObjectFromMember = 0x02,
        IsPropertyValueSet = 0x04,
        IsKeySet = 0x08,
        IsTypeConvertedObject = 0x10,
        KeyIsUnconverted = 0x20,
        ShouldConvertChildKeys = 0x40,
        ShouldNotConvertChildKeys = 0x80
    }
}