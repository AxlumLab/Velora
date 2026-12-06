// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of Brush.
//              Brush is the abstract base class which describes how to fill 
//              a geometric area.
//
//

using System.ComponentModel;
using System.Windows.Media.Animation;
using MS.Internal;

namespace System.Windows.Media;

[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public abstract partial class Brush : Animatable, IFormattable
{
    internal static Brush Parse(string value, ITypeDescriptorContext context)
    {
        Brush brush;
        IFreezeFreezables freezer = null;
        if (context != null)
        {
            freezer = (IFreezeFreezables)context.GetService(typeof(IFreezeFreezables));
            if (freezer != null && freezer.FreezeFreezables)
            {
                brush = (Brush)freezer.TryGetFreezable(value);
                if (brush != null) return brush;
            }
        }

        brush = Parsers.ParseBrush(value, Markup.TypeConverterHelper.InvariantEnglishUS, context);

        if (brush != null && freezer != null && freezer.FreezeFreezables) freezer.TryFreeze(value, brush);

        return brush;
    }

    internal virtual bool CanSerializeToString()
    {
        return false;
    }
}