// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Object supplied as the source when the resource is fetched from the SystemResources
//

namespace System.Windows;

internal sealed class SystemResourceHost
{
    private static SystemResourceHost _instance;

    //prevent creation
    private SystemResourceHost()
    {
    }

    internal static SystemResourceHost Instance
    {
        get
        {
            _instance ??= new SystemResourceHost();
            return _instance;
        }
    }
}