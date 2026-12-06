// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Xaml.Schema;

namespace System.Windows.Baml2006;

internal class WpfKnownMemberInvoker : XamlMemberInvoker
{
    private readonly WpfKnownMember _member;
    private bool _hasShouldSerializeMethodBeenLookedup;
    private MethodInfo _shouldSerializeMethod;

    public WpfKnownMemberInvoker(WpfKnownMember member) : base(member)
    {
        _member = member;
    }

    public override object GetValue(object instance)
    {
        if (_member.DependencyProperty != null)
            return ((DependencyObject)instance).GetValue(_member.DependencyProperty);

        return _member.GetDelegate(instance);
    }

    public override void SetValue(object instance, object value)
    {
        if (_member.DependencyProperty != null)
            ((DependencyObject)instance).SetValue(_member.DependencyProperty, value);
        else
            _member.SetDelegate(instance, value);
    }

    public override ShouldSerializeResult ShouldSerializeValue(object instance)
    {
        // Look up the ShouldSerializeMethod
        if (!_hasShouldSerializeMethodBeenLookedup)
        {
            var declaringType = _member.UnderlyingMember.DeclaringType;
            var methodName = $"ShouldSerialize{_member.Name}";
            var flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
            Type[] args = [typeof(DependencyObject)];
            if (_member.IsAttachable)
            {
                _shouldSerializeMethod = declaringType.GetMethod(methodName, flags, null, args, null);
            }
            else
            {
                flags |= BindingFlags.Instance;
                _shouldSerializeMethod = declaringType.GetMethod(methodName, flags, null, args, null);
            }

            _hasShouldSerializeMethodBeenLookedup = true;
        }

        // Invoke the method if we found one
        if (_shouldSerializeMethod != null)
        {
            bool result;
            var args = new object[] { instance as DependencyObject };
            if (_member.IsAttachable)
                result = (bool)_shouldSerializeMethod.Invoke(null, args);
            else
                result = (bool)_shouldSerializeMethod.Invoke(instance, args);

            return result ? ShouldSerializeResult.True : ShouldSerializeResult.False;
        }

        if (instance is DependencyObject dObject && _member.DependencyProperty != null)
        {
            // Call DO's ShouldSerializeProperty to see if the property is set.
            // If the property is unset, the property should not be serialized
            var isPropertySet = dObject.ShouldSerializeProperty(_member.DependencyProperty);

            if (!isPropertySet) return ShouldSerializeResult.False;
        }

        return base.ShouldSerializeValue(instance);
    }
}