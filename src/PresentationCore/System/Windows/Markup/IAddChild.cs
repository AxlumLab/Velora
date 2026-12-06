// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* Description:
*
*
\***************************************************************************/

namespace System.Windows.Markup;

//[Obsolete("IAddChild is obsolete, use the [ContentProperty] attribute instead")]
public interface IAddChild
{
    void AddChild(object value);

    void AddText(string text);
}

internal interface IAddChildInternal : IAddChild
{
}