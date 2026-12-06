// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: 3D material implementation.
//
//              See spec at http://avalon/medialayer/Specifications/Avalon3D%20API%20Spec.mht
//
//

using System.Windows.Media.Animation;

namespace System.Windows.Media.Media3D;

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string        
public abstract partial class Material : Animatable
{
    // Prevent 3rd parties from extending this abstract base class.
    internal Material()
    {
    }
}