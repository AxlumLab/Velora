// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media.Animation;

internal class IndependentlyAnimatedPropertyMetadata : UIPropertyMetadata
{
    internal IndependentlyAnimatedPropertyMetadata(object defaultValue) : base(defaultValue)
    {
    }

    internal IndependentlyAnimatedPropertyMetadata(object defaultValue,
        PropertyChangedCallback propertyChangedCallback, CoerceValueCallback coerceValueCallback)
        : base(defaultValue, propertyChangedCallback, coerceValueCallback)
    {
    }

    internal override PropertyMetadata CreateInstance()
    {
        return new IndependentlyAnimatedPropertyMetadata(DefaultValue);
    }
}