// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Reflection;
using System.Xaml.Schema;

namespace System.Windows.Baml2006;

internal class WpfMemberInvoker : XamlMemberInvoker
{
    private readonly WpfXamlMember _member;
    private bool _hasShouldSerializeMethodBeenLookedup;
    private MethodInfo _shouldSerializeMethod;

    public WpfMemberInvoker(WpfXamlMember member) : base(member)
    {
        _member = member;
    }

    public override void SetValue(object instance, object value)
    {
        if (instance is DependencyObject dObject)
        {
            if (_member.DependencyProperty != null)
            {
                dObject.SetValue(_member.DependencyProperty, value);
                return;
            }

            if (_member.RoutedEvent != null)
                if (value is Delegate handler)
                {
                    UIElement.AddHandler(dObject, _member.RoutedEvent, handler);
                    return;
                }
        }

        base.SetValue(instance, value);
    }

    public override object GetValue(object instance)
    {
        if (instance is DependencyObject dObject && _member.DependencyProperty != null)
        {
            var result = dObject.GetValue(_member.DependencyProperty);
            if (result != null) return result;
            // Getter fallback: see comment on WpfXamlMember.AsContentProperty
            if (!_member.ApplyGetterFallback || _member.UnderlyingMember == null) return result;
        }

        return base.GetValue(instance);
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