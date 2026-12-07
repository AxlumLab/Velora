// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations
{
    [Flags]
    [SuppressMessage("Microsoft.Naming", "CA1714:FlagsEnumsShouldHavePluralNames", Justification="Name is plural")]
    public enum Manipulations2D
    {
        None = 0,
        TranslateX = 1,
        TranslateY = 2,
        Translate = TranslateX | TranslateY,
        Scale = 4,
        Rotate = 8,
        All = Translate | Rotate | Scale
    }

    internal static class Manipulations2DUtil
    {
        public static bool IsValid(this Manipulations2D value)
        {
            int maskedValue = (int)value & ~(int)Manipulations2D.All;
            return maskedValue == 0;
        }

        public static void CheckValue(this Manipulations2D value, string property)
        {
            if (!value.IsValid())
            {
                throw Exceptions.ArgumentOutOfRange(property, value);
            }
        }

        public static bool SupportsAny(this Manipulations2D value, Manipulations2D supported)
        {
            return (value & supported) != 0;
        }
    }
}
