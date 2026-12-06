// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class AttachedPropertyBrowsableForTypeAttribute : AttachedPropertyBrowsableAttribute
{
    private DependencyObjectType _dTargetType;
    private bool _dTargetTypeChecked;


    public AttachedPropertyBrowsableForTypeAttribute(Type targetType)
    {
        ArgumentNullException.ThrowIfNull(targetType);
        TargetType = targetType;
    }


    public Type TargetType { get; }


    public override object TypeId => this;

    internal override bool UnionResults => true;


    public override bool Equals(object obj)
    {
        if (obj is not AttachedPropertyBrowsableForTypeAttribute other)
            return false;
        return TargetType == other.TargetType;
    }

    public override int GetHashCode()
    {
        return TargetType.GetHashCode();
    }


    internal override bool IsBrowsable(DependencyObject d, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(dp);

        // Get the dependency object type for our target type.
        // We cannot assume the user didn't do something wrong and
        // feed us a type that is not a dependency object, but that is
        // rare enough that it is worth the try/catch here rather than
        // a double IsAssignableFrom (one here, and one in DependencyObjectType).
        // We still use a flag here rather than checking for a null
        // _dTargetType so that a bad property that throws won't consistently
        // slow the system down with ArgumentExceptions.

        if (!_dTargetTypeChecked)
        {
            try
            {
                _dTargetType = DependencyObjectType.FromSystemType(TargetType);
            }
            catch (ArgumentException)
            {
            }

            _dTargetTypeChecked = true;
        }


        if (_dTargetType != null && _dTargetType.IsInstanceOfType(d)) return true;

        return false;
    }
}