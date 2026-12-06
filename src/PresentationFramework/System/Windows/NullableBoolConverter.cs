// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;

namespace System.Windows;

public class NullableBoolConverter : NullableConverter
{
    [ThreadStatic] private static StandardValuesCollection _standardValues;

    public NullableBoolConverter()
        : base(typeof(bool?))
    {
    }


    public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
    {
        return true;
    }

    public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
    {
        return true;
    }

    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
    {
        return _standardValues ??= new StandardValuesCollection(new bool?[]
        {
            true, false, null
        });
    }
}