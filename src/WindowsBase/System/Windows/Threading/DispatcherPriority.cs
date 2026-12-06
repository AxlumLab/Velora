// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Threading;

public enum DispatcherPriority
{
    Invalid = -1,

    Inactive = 0,

    SystemIdle,

    ApplicationIdle,

    ContextIdle,

    Background,

    Input,

    Loaded,

    Render,

    DataBind,

    Normal,

    Send
}