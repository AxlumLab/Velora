// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public struct DependencyPropertyChangedEventArgs
{
    public DependencyPropertyChangedEventArgs(DependencyProperty property, object oldValue, object newValue)
    {
        Property = property;
        Metadata = null;
        _oldEntry = new EffectiveValueEntry(property);
        _newEntry = _oldEntry;
        _oldEntry.Value = oldValue;
        _newEntry.Value = newValue;

        _flags = 0;
        OperationType = OperationType.Unknown;
        IsAValueChange = true;
    }

    internal DependencyPropertyChangedEventArgs(DependencyProperty property, PropertyMetadata metadata, object oldValue,
        object newValue)
    {
        Property = property;
        Metadata = metadata;
        _oldEntry = new EffectiveValueEntry(property);
        _newEntry = _oldEntry;
        _oldEntry.Value = oldValue;
        _newEntry.Value = newValue;

        _flags = 0;
        OperationType = OperationType.Unknown;
        IsAValueChange = true;
    }

    internal DependencyPropertyChangedEventArgs(DependencyProperty property, PropertyMetadata metadata, object value)
    {
        Property = property;
        Metadata = metadata;
        _oldEntry = new EffectiveValueEntry(property)
        {
            Value = value
        };
        _newEntry = _oldEntry;

        _flags = 0;
        OperationType = OperationType.Unknown;
        IsASubPropertyChange = true;
    }

    internal DependencyPropertyChangedEventArgs(
        DependencyProperty property,
        PropertyMetadata metadata,
        bool isAValueChange,
        EffectiveValueEntry oldEntry,
        EffectiveValueEntry newEntry,
        OperationType operationType)
    {
        Property = property;
        Metadata = metadata;
        _oldEntry = oldEntry;
        _newEntry = newEntry;

        _flags = 0;
        OperationType = operationType;
        IsAValueChange = isAValueChange;

        // This is when a mutable default is promoted to a local value. On this operation mutable default 
        // value acquires a freezable context. However this value promotion operation is triggered 
        // whenever there has been a sub property change to the mutable default. Eg. Adding a TextEffect 
        // to a TextEffectCollection instance which is the mutable default. Since we missed the sub property 
        // change due to this add, we flip the IsASubPropertyChange bit on the following change caused by 
        // the value promotion to coalesce these operations. 
        IsASubPropertyChange = operationType == OperationType.ChangeMutableDefaultValue;
    }


    public DependencyProperty Property { get; }

    internal bool IsAValueChange
    {
        get => ReadPrivateFlag(PrivateFlags.IsAValueChange);
        set => WritePrivateFlag(PrivateFlags.IsAValueChange, value);
    }

    internal bool IsASubPropertyChange
    {
        get => ReadPrivateFlag(PrivateFlags.IsASubPropertyChange);
        set => WritePrivateFlag(PrivateFlags.IsASubPropertyChange, value);
    }

    internal PropertyMetadata Metadata { get; }

    internal OperationType OperationType { get; }


    public object OldValue
    {
        get
        {
            var oldEntry = OldEntry.GetFlattenedEntry(RequestFlags.FullyResolved);
            if (oldEntry.IsDeferredReference)
                // The value for this property was meant to come from a dictionary
                // and the creation of that value had been deferred until this
                // time for better performance. Now is the time to actually instantiate
                // this value by querying it from the dictionary. Once we have the
                // value we can actually replace the deferred reference marker
                // with the actual value.
                oldEntry.Value = ((DeferredReference)oldEntry.Value).GetValue(oldEntry.BaseValueSourceInternal);

            return oldEntry.Value;
        }
    }

    internal EffectiveValueEntry OldEntry => _oldEntry;

    internal BaseValueSourceInternal OldValueSource => _oldEntry.BaseValueSourceInternal;

    internal bool IsOldValueModified => _oldEntry.HasModifiers;

    internal bool IsOldValueDeferred => _oldEntry.IsDeferredReference;

    public object NewValue
    {
        get
        {
            var newEntry = NewEntry.GetFlattenedEntry(RequestFlags.FullyResolved);
            if (newEntry.IsDeferredReference)
                // The value for this property was meant to come from a dictionary 
                // and the creation of that value had been deferred until this 
                // time for better performance. Now is the time to actually instantiate 
                // this value by querying it from the dictionary. Once we have the 
                // value we can actually replace the deferred reference marker 
                // with the actual value.
                newEntry.Value = ((DeferredReference)newEntry.Value).GetValue(newEntry.BaseValueSourceInternal);

            return newEntry.Value;
        }
    }

    internal EffectiveValueEntry NewEntry => _newEntry;

    internal BaseValueSourceInternal NewValueSource => _newEntry.BaseValueSourceInternal;

    internal bool IsNewValueModified => _newEntry.HasModifiers;

    internal bool IsNewValueDeferred => _newEntry.IsDeferredReference;


    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    public override bool Equals(object obj)
    {
        return Equals((DependencyPropertyChangedEventArgs)obj);
    }

    public bool Equals(DependencyPropertyChangedEventArgs args)
    {
        return Property == args.Property &&
               Metadata == args.Metadata &&
               _oldEntry.Value == args._oldEntry.Value &&
               _newEntry.Value == args._newEntry.Value &&
               _flags == args._flags &&
               _oldEntry.BaseValueSourceInternal == args._oldEntry.BaseValueSourceInternal &&
               _newEntry.BaseValueSourceInternal == args._newEntry.BaseValueSourceInternal &&
               _oldEntry.HasModifiers == args._oldEntry.HasModifiers &&
               _newEntry.HasModifiers == args._newEntry.HasModifiers &&
               _oldEntry.IsDeferredReference == args._oldEntry.IsDeferredReference &&
               _newEntry.IsDeferredReference == args._newEntry.IsDeferredReference &&
               OperationType == args.OperationType;
    }

    public static bool operator ==(DependencyPropertyChangedEventArgs left, DependencyPropertyChangedEventArgs right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(DependencyPropertyChangedEventArgs left, DependencyPropertyChangedEventArgs right)
    {
        return !left.Equals(right);
    }


    private void WritePrivateFlag(PrivateFlags bit, bool value)
    {
        if (value)
            _flags |= bit;
        else
            _flags &= ~bit;
    }

    private bool ReadPrivateFlag(PrivateFlags bit)
    {
        return (_flags & bit) != 0;
    }


    private enum PrivateFlags : byte
    {
        IsAValueChange = 0x01,
        IsASubPropertyChange = 0x02
    }


    private PrivateFlags _flags;

    private EffectiveValueEntry _oldEntry;
    private EffectiveValueEntry _newEntry;
}

internal enum OperationType : byte
{
    Unknown = 0,
    AddChild = 1,
    RemoveChild = 2,
    Inherit = 3,
    ChangeMutableDefaultValue = 4
}