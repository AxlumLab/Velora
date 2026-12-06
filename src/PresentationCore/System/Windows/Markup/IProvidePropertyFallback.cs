// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
internal interface IProvidePropertyFallback
{
    bool CanProvidePropertyFallback(string property);

    object ProvidePropertyFallback(string property, Exception cause);
}