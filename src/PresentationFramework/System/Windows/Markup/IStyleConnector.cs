// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//   Provides methods used internally by the StyleBamlReader
//

namespace System.Windows.Markup;

public interface IStyleConnector
{
    void Connect(int connectionId, object target);
}