// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   A base class that allows storing parser records for later instantiation.
//

namespace System.Windows.Markup;

public abstract class XamlInstanceCreator
{
    public abstract object CreateObject();
}