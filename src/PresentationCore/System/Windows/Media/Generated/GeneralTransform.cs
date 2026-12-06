// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Windows.Media.Animation;

namespace System.Windows.Media;

public abstract partial class GeneralTransform : Animatable, IFormattable
{
    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(format, provider);
    }


    public new GeneralTransform Clone()
    {
        return (GeneralTransform)base.Clone();
    }

    public new GeneralTransform CloneCurrentValue()
    {
        return (GeneralTransform)base.CloneCurrentValue();
    }


    public override string ToString()
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, null /* format provider */);
    }

    public string ToString(IFormatProvider provider)
    {
        ReadPreamble();
        // Delegate to the internal method which implements all ToString calls.
        return ConvertToString(null /* format string */, provider);
    }

    internal virtual string ConvertToString(string format, IFormatProvider provider)
    {
        return base.ToString();
    }
}