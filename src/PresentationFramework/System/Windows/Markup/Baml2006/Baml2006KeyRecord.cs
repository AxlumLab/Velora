// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Xaml;

namespace System.Windows.Baml2006;

[DebuggerDisplay("{_data}")]
internal class KeyRecord
{
    private readonly object _data;

    private List<object> _resources;

    public KeyRecord(bool shared, bool sharedSet, int valuePosition, Type keyType) :
        this(shared, sharedSet, valuePosition)
    {
        _data = keyType;
    }

    public KeyRecord(bool shared, bool sharedSet, int valuePosition, string keyString) :
        this(shared, sharedSet, valuePosition)
    {
        _data = keyString;
    }

    public KeyRecord(bool shared, bool sharedSet, int valuePosition, XamlSchemaContext context) :
        this(shared, sharedSet, valuePosition)
    {
        _data = new XamlNodeList(context, 8);
    }

    private KeyRecord(bool shared, bool sharedSet, int valuePosition)
    {
        Shared = shared;
        SharedSet = sharedSet;
        ValuePosition = valuePosition;
    }

    public bool Shared { get; }

    public bool SharedSet { get; }

    public long ValuePosition { get; set; }
    public int ValueSize { get; set; }
    public byte Flags { get; set; }

    // This can either be a StaticResource or an OptimizedStaticResource
    // Since they don't share anything in common, we've made this a list of objects.
    public List<object> StaticResources
    {
        get
        {
            _resources ??= new List<object>();

            return _resources;
        }
    }

    public bool HasStaticResources => _resources != null && _resources.Count > 0;

    public StaticResource LastStaticResource
    {
        get
        {
            Debug.Assert(StaticResources[^1] is StaticResource);
            return StaticResources[^1] as StaticResource;
        }
    }

    public string KeyString => _data as string;

    public Type KeyType => _data as Type;

    public XamlNodeList KeyNodeList => _data as XamlNodeList;
}

internal class StaticResource
{
    public StaticResource(XamlType type, XamlSchemaContext schemaContext)
    {
        ResourceNodeList = new XamlNodeList(schemaContext, 8);
        ResourceNodeList.Writer.WriteStartObject(type);
    }

    public XamlNodeList ResourceNodeList { get; }
}

internal class OptimizedStaticResource
{
    private static readonly byte TypeExtensionValueMask = 0x01;
    private static readonly byte StaticExtensionValueMask = 0x02;

    public OptimizedStaticResource(byte flags, short keyId)
    {
        IsKeyTypeExtension = (flags & TypeExtensionValueMask) != 0;
        IsKeyStaticExtension = (flags & StaticExtensionValueMask) != 0;

        KeyId = keyId;
    }

    public short KeyId { get; set; }

    public object KeyValue { get; set; }

    public bool IsKeyStaticExtension { get; }

    public bool IsKeyTypeExtension { get; }
}