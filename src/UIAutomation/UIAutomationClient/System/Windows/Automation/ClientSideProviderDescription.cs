// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Structure containing information about a proxy

using System.Windows.Automation.Provider;

namespace System.Windows.Automation
{
    [Flags]
#if (INTERNAL_COMPILE)
    internal enum ClientSideProviderMatchIndicator
#else
    public enum ClientSideProviderMatchIndicator
#endif
    {
        None = 0x00,

        AllowSubstringMatch = 0x01,

        DisallowBaseClassNameMatch = 0x02,
    }

#if (INTERNAL_COMPILE)
    internal delegate IRawElementProviderSimple ClientSideProviderFactoryCallback( IntPtr hwnd, int idChild, int idObject );
#else
    public delegate IRawElementProviderSimple ClientSideProviderFactoryCallback(IntPtr hwnd, int idChild, int idObject);
#endif

#if (INTERNAL_COMPILE)
    internal struct ClientSideProviderDescription
#else
    public struct ClientSideProviderDescription
#endif
    {
        private string                _className;
        private string                _imageName;
        private ClientSideProviderMatchIndicator _flags;
        private ClientSideProviderFactoryCallback _proxyFactoryCallback;

        public ClientSideProviderDescription(ClientSideProviderFactoryCallback clientSideProviderFactoryCallback, string className)
        {
            // Null and Empty string mean different things here.
            if (className != null)
                _className = className.ToLower( System.Globalization.CultureInfo.InvariantCulture );
            else
                _className = null;
            _flags = 0;
            _imageName = null;
            _proxyFactoryCallback = clientSideProviderFactoryCallback;
        }


        public ClientSideProviderDescription(ClientSideProviderFactoryCallback clientSideProviderFactoryCallback, string className, string imageName, ClientSideProviderMatchIndicator flags)
        {
            // Null and Empty string mean different things here
            if (className != null)
                _className = className.ToLower( System.Globalization.CultureInfo.InvariantCulture );
            else
                _className = null;

            _flags = flags;

            // Null and Empty string mean different things here
            if (imageName != null)
                _imageName = imageName.ToLower( System.Globalization.CultureInfo.InvariantCulture );
            else
                _imageName = null;

            _proxyFactoryCallback = clientSideProviderFactoryCallback;
        }


        public string ClassName
        {
            get
            {
                return _className;
            }
        }

        public ClientSideProviderMatchIndicator Flags
        {
            get
            {
                return _flags;
            }
        }

        public string ImageName
        {
            get
            {
                return _imageName;
            }
        }

        public ClientSideProviderFactoryCallback ClientSideProviderFactoryCallback
        {
            get
            {
                return _proxyFactoryCallback;
            }
        }
    }
}
