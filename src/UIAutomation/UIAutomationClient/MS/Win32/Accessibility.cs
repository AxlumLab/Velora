// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Accessibility
{
    // Signature contract for MSAA. Obtaining a native instance is unsupported.
    internal interface IAccessible
    {
        object get_accState(object child);
    }
}
