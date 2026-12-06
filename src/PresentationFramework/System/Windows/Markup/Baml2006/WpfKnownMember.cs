// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;
using XamlReader = System.Windows.Markup.XamlReader;

namespace System.Windows.Baml2006;

// XamlMember for Known BAML Members.
//
internal class WpfKnownMember : WpfXamlMember
{
    private readonly Type _type;
    private byte _bitField;
    private Type _deferringLoader;
    private Func<object, object> _getDelegate;

    private Action<object, object> _setDelegate;
    private Type _typeConverterType;

    public WpfKnownMember(XamlSchemaContext schema,
        XamlType declaringType,
        string name,
        DependencyProperty dProperty,
        bool isReadOnly,
        bool isAttachable)
        : base(dProperty, isAttachable)
    {
        DependencyProperty = dProperty;
        ReadOnly = isReadOnly;
    }

    public WpfKnownMember(XamlSchemaContext schema,
        XamlType declaringType,
        string name,
        Type type,
        bool isReadOnly,
        bool isAttachable)
        : base(name, declaringType, isAttachable)
    {
        _type = type;
        ReadOnly = isReadOnly;
    }

    private bool Frozen
    {
        get => WpfXamlType.GetFlag(ref _bitField, (byte)BoolMemberBits.Frozen);
        set => WpfXamlType.SetFlag(ref _bitField, (byte)BoolMemberBits.Frozen, value);
    }

    private bool ReadOnly
    {
        get => WpfXamlType.GetFlag(ref _bitField, (byte)BoolMemberBits.ReadOnly);
        set
        {
            CheckFrozen();
            WpfXamlType.SetFlag(ref _bitField, (byte)BoolMemberBits.ReadOnly, value);
        }
    }

    public bool HasSpecialTypeConverter
    {
        get => WpfXamlType.GetFlag(ref _bitField, (byte)BoolMemberBits.HasSpecialTypeConverter);
        set
        {
            CheckFrozen();
            WpfXamlType.SetFlag(ref _bitField, (byte)BoolMemberBits.HasSpecialTypeConverter, value);
        }
    }

    public bool Ambient
    {
        get => WpfXamlType.GetFlag(ref _bitField, (byte)BoolMemberBits.Ambient);
        set
        {
            CheckFrozen();
            WpfXamlType.SetFlag(ref _bitField, (byte)BoolMemberBits.Ambient, value);
        }
    }

    public bool IsReadPrivate
    {
        get => WpfXamlType.GetFlag(ref _bitField, (byte)BoolMemberBits.ReadPrivate);
        set
        {
            CheckFrozen();
            WpfXamlType.SetFlag(ref _bitField, (byte)BoolMemberBits.ReadPrivate, value);
        }
    }

    public bool IsWritePrivate
    {
        get => WpfXamlType.GetFlag(ref _bitField, (byte)BoolMemberBits.WritePrivate);
        set
        {
            CheckFrozen();
            WpfXamlType.SetFlag(ref _bitField, (byte)BoolMemberBits.WritePrivate, value);
        }
    }

    public Action<object, object> SetDelegate
    {
        get => _setDelegate;
        set
        {
            CheckFrozen();
            _setDelegate = value;
        }
    }

    public Func<object, object> GetDelegate
    {
        get => _getDelegate;
        set
        {
            CheckFrozen();
            _getDelegate = value;
        }
    }

    public Type TypeConverterType
    {
        get => _typeConverterType;
        set
        {
            CheckFrozen();
            _typeConverterType = value;
        }
    }

    public Type DeferringLoaderType
    {
        get => _deferringLoader;
        set
        {
            CheckFrozen();
            _deferringLoader = value;
        }
    }

    protected override bool LookupIsUnknown()
    {
        return false;
    }

    public void Freeze()
    {
        Frozen = true;
    }

    private void CheckFrozen()
    {
        if (Frozen) throw new InvalidOperationException("Can't Assign to Known Member attributes");
    }

    protected override XamlMemberInvoker LookupInvoker()
    {
        return new WpfKnownMemberInvoker(this);
    }

    protected override XamlValueConverter<TypeConverter> LookupTypeConverter()
    {
        var schema = XamlReader.BamlSharedSchemaContext;

        if (HasSpecialTypeConverter) return schema.GetXamlType(_typeConverterType).TypeConverter;

        if (_typeConverterType != null) return schema.GetTypeConverter(_typeConverterType);

        return null;
    }

    protected override XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader()
    {
        if (_deferringLoader != null)
        {
            var schema = XamlReader.BamlSharedSchemaContext;
            return schema.GetDeferringLoader(_deferringLoader);
        }

        return null;
    }

    protected override bool LookupIsReadOnly()
    {
        return ReadOnly;
    }

    protected override XamlType LookupType()
    {
        if (DependencyProperty != null)
            return XamlReader.BamlSharedSchemaContext.GetXamlType(DependencyProperty.PropertyType);
        return XamlReader.BamlSharedSchemaContext.GetXamlType(_type);
    }

    protected override MemberInfo LookupUnderlyingMember()
    {
        return base.LookupUnderlyingMember();
    }

    protected override bool LookupIsAmbient()
    {
        return Ambient;
    }

    protected override bool LookupIsWritePublic()
    {
        return !IsWritePrivate;
    }

    protected override bool LookupIsReadPublic()
    {
        return !IsReadPrivate;
    }

    // None of the known members need the content-property fallback
    protected override WpfXamlMember GetAsContentProperty()
    {
        return this;
    }

    [Flags]
    private enum BoolMemberBits
    {
        Frozen = 0x0001,
        HasSpecialTypeConverter = 0x0002,
        ReadOnly = 0x0004,
        Ambient = 0x0008,
        ReadPrivate = 0x0010,
        WritePrivate = 0x0020
    }
}