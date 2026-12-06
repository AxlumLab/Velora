// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Reflection;

namespace MS.Internal.ComponentModel;

internal class AttachedPropertyMethodSelector : Binder
{
    public override MethodBase SelectMethod(BindingFlags bindingAttr, MethodBase[] match, Type[] types,
        ParameterModifier[] modifiers)
    {
        // Short circuit for cases where someone didn't pass in a types array.
        if (types == null)
        {
            if (match.Length > 1) throw new AmbiguousMatchException();

            return match[0];
        }

        for (var idx = 0; idx < match.Length; idx++)
        {
            var candidate = match[idx];
            var parameters = candidate.GetParameters();
            if (ParametersMatch(parameters, types)) return candidate;
        }

        return null;
    }

    private static bool ParametersMatch(ParameterInfo[] parameters, Type[] types)
    {
        if (parameters.Length != types.Length) return false;

        // IsAssignableFrom is not cheap.  Do this in two passes.
        // Our first pass checks for exact type matches.  Only on
        // the second pass do we do an IsAssignableFrom.

        var compat = true;
        for (var idx = 0; idx < parameters.Length; idx++)
        {
            var p = parameters[idx];
            var t = types[idx];

            if (p.ParameterType != t)
            {
                compat = false;
                break;
            }
        }

        if (compat) return true;

        // Second pass uses IsAssignableFrom to check for compatible types.
        compat = true;
        for (var idx = 0; idx < parameters.Length; idx++)
        {
            var p = parameters[idx];
            var t = types[idx];

            if (!t.IsAssignableFrom(p.ParameterType))
            {
                compat = false;
                break;
            }
        }

        return compat;
    }

    public override MethodBase BindToMethod(BindingFlags bindingAttr, MethodBase[] match, ref object[] args,
        ParameterModifier[] modifiers, CultureInfo culture, string[] names, out object state)
    {
        // We are only a method binder.
        throw new NotImplementedException();
    }

    public override FieldInfo BindToField(BindingFlags bindingAttr, FieldInfo[] match, object value,
        CultureInfo culture)
    {
        // We are only a method binder.
        throw new NotImplementedException();
    }


    public override object ChangeType(object value, Type type, CultureInfo culture)
    {
        // We are only a method binder.
        throw new NotImplementedException();
    }

    public override void ReorderArgumentArray(ref object[] args, object state)
    {
        // We are only a method binder.
        throw new NotImplementedException();
    }

    public override PropertyInfo SelectProperty(BindingFlags bindingAttr, PropertyInfo[] match, Type returnType,
        Type[] indexes, ParameterModifier[] modifiers)
    {
        // We are only a method binder.
        throw new NotImplementedException();
    }
}