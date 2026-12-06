// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;
using MS.Internal.KnownBoxes;

namespace System.Windows;

internal class UncommonField<T>
{
    private readonly T _defaultValue;
    private bool _hasBeenSet;

    public UncommonField() : this(default)
    {
    }

    public UncommonField(T defaultValue)
    {
        _defaultValue = defaultValue;
        _hasBeenSet = false;

        lock (DependencyProperty.Synchronized)
        {
            GlobalIndex = DependencyProperty.GetUniqueGlobalIndex(null, null);

            DependencyProperty.RegisteredPropertyList.Add();
        }
    }

    internal int GlobalIndex { get; }

    public void SetValue(DependencyObject instance, T value)
    {
        ArgumentNullException.ThrowIfNull(instance);

        var entryIndex = instance.LookupEntry(GlobalIndex);

        // Set the value if it's not the default, otherwise remove the value.
        if (!ReferenceEquals(value, _defaultValue))
        {
            object valueObject;

            if (typeof(T) == typeof(bool))
                // Use shared boxed instances rather than creating new objects for each SetValue call.
                valueObject = BooleanBoxes.Box(Unsafe.As<T, bool>(ref value));
            else
                valueObject = value;

            instance.SetEffectiveValue(entryIndex, null, GlobalIndex, null, valueObject, BaseValueSourceInternal.Local);
            _hasBeenSet = true;
        }
        else
        {
            instance.UnsetEffectiveValue(entryIndex, null, null);
        }
    }

    public T GetValue(DependencyObject instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        if (_hasBeenSet)
        {
            var entryIndex = instance.LookupEntry(GlobalIndex);

            if (entryIndex.Found)
            {
                var value = instance.EffectiveValues[entryIndex.Index].LocalValue;

                if (value != DependencyProperty.UnsetValue) return (T)value;
            }

            return _defaultValue;
        }

        return _defaultValue;
    }


    public void ClearValue(DependencyObject instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        var entryIndex = instance.LookupEntry(GlobalIndex);

        instance.UnsetEffectiveValue(entryIndex, null, null);
    }
}