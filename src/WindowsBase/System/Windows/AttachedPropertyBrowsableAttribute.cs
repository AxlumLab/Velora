// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


namespace System.Windows;

public abstract class AttachedPropertyBrowsableAttribute : Attribute
{
    internal virtual bool UnionResults => false;


    internal abstract bool IsBrowsable(DependencyObject d, DependencyProperty dp);
}