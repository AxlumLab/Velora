// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

using System.ComponentModel;
using System.Windows.Media.Imaging;

namespace System.Windows.Media.Effects;

public sealed partial class BitmapEffectInput
{
    private static BitmapSource s_defaultInputSource;

    public BitmapEffectInput()
    {
    }

    public BitmapEffectInput(BitmapSource input)
    {
        Input = input;
    }

    public static BitmapSource ContextInputSource
    {
        get
        {
            if (s_defaultInputSource == null)
            {
                BitmapSource source = new UnmanagedBitmapWrapper(true);
                source.Freeze();
                s_defaultInputSource = source;
            }

            return s_defaultInputSource;
        }
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeInput()
    {
        return Input != ContextInputSource;
    }
}