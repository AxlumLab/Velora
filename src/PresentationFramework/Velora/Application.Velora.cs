// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

namespace System.Windows;

public partial class Application
{
    private void VeloraEnsureHost()
    {
        // No hidden Win32 _parkingHwnd needed on cross-platform hosts.
    }
}

#endif