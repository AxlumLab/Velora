// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Facade class that contains client configutation options (eg. proxies)
//

using System.Reflection;
using MS.Internal.Automation;

namespace System.Windows.Automation
{
#if (INTERNAL_COMPILE)
    internal static class ClientSettings
#else
    public static class ClientSettings
#endif
    {
        //------------------------------------------------------
        //
        //  Public Methods
        //
        //------------------------------------------------------

        #region Public Methods

        #region Proxies / Client-side providers

        public static void RegisterClientSideProviderAssembly(AssemblyName assemblyName)
        {
            ArgumentNullException.ThrowIfNull(assemblyName);

            ProxyManager.RegisterProxyAssembly( assemblyName );
        }

        public static void RegisterClientSideProviders(ClientSideProviderDescription[] clientSideProviderDescription)
        {
            ArgumentNullException.ThrowIfNull(clientSideProviderDescription);

            ProxyManager.RegisterWindowHandlers(clientSideProviderDescription);
        }

        #endregion Proxies / Client-side providers

        #endregion Public Methods
    }
}
