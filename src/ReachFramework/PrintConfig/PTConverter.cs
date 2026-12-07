// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


Abstract:

    Definition and implementation of the public PrintTicketConverter class.
    This class is separated from printing LAPI and exposed directly because
    we don't want printing LAPI to have dependency on the legacy binary DEVMODE.


--*/

using System.IO;
using System.Runtime.InteropServices;
using MS.Internal.Printing.Configuration;

//[assembly:System.Runtime.InteropServices.ComVisibleAttribute(false)]

namespace System.Printing.Interop
{
    #region Public Types

    [ComVisible(false)]
    public enum BaseDevModeType
    {
        UserDefault = 0,

        PrinterDefault = 1
    }

    #endregion Public Types

    #region PrintTicketConverter class

    [ComVisible(false)]
    public sealed class PrintTicketConverter : IDisposable
    {
        #region Constructors

        public PrintTicketConverter(string deviceName, int clientPrintSchemaVersion)
        {
            // Check input argument
            ArgumentNullException.ThrowIfNull(deviceName);

            // Check if we can support the schema version client has requested
            ArgumentOutOfRangeException.ThrowIfGreaterThan(clientPrintSchemaVersion, MaxPrintSchemaVersion);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clientPrintSchemaVersion);

            // Instantiate the provider object this converter instance will use.
            // PTProvider constructor throws exception if it fails for any reason.
            _ptProvider = PTProviderBase.Create(deviceName,
                                         MaxPrintSchemaVersion,
                                         clientPrintSchemaVersion);

            //Create Dispatcher object to insure the PrintTicketConverted is utilized from the same thread
            _accessVerifier = new PrintSystemDispatcherObject();
        }

        #endregion Constructors

        #region Public Properties

        public static int MaxPrintSchemaVersion
        {
            get
            {
                return _maxPrintSchemaVersion;
            }
        }

        #endregion Public Properties

        #region Public Methods

        public PrintTicket ConvertDevModeToPrintTicket(byte[] devMode)
        {
            return ConvertDevModeToPrintTicket(devMode, PrintTicketScope.JobScope);
        }

        public PrintTicket ConvertDevModeToPrintTicket(byte[]           devMode,
                                                       PrintTicketScope scope)
        {
            ObjectDisposedException.ThrowIf(_disposed, typeof(PrintTicketConverter));

            //Check to insure that the PrintTicketConverter is being called from the same thread that instantiated it
            VerifyAccess();

            return InternalConvertDevModeToPrintTicket(_ptProvider, devMode, scope);
        }

        public byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket,
                                                  BaseDevModeType baseType)
        {
            return ConvertPrintTicketToDevMode(printTicket, baseType, PrintTicketScope.JobScope);
        }

        public byte[] ConvertPrintTicketToDevMode(PrintTicket      printTicket,
                                                  BaseDevModeType  baseType,
                                                  PrintTicketScope scope)
        {
            ObjectDisposedException.ThrowIf(_disposed, typeof(PrintTicketConverter));

            //Check to insure that the PrintTicketConverter is being called from the same thread that instantiated it
            VerifyAccess();

            return InternalConvertPrintTicketToDevMode(_ptProvider, printTicket, baseType, scope);
        }

        #endregion Public Methods

        #region Internal Methods

        internal static PrintTicket InternalConvertDevModeToPrintTicket(PTProviderBase provider,
                                                                        byte[] devMode,
                                                                        PrintTicketScope scope)
        {
            // validate devMode parameter
            ArgumentNullException.ThrowIfNull(devMode);

            // validate sope parameter
            if ((scope != PrintTicketScope.PageScope) &&
                (scope != PrintTicketScope.DocumentScope) &&
                (scope != PrintTicketScope.JobScope))
            {
                throw new ArgumentOutOfRangeException(nameof(scope));
            }

            MemoryStream ptStream = provider.ConvertDevModeToPrintTicket(devMode, scope);

            return new PrintTicket(ptStream);
        }

        internal static byte[] InternalConvertPrintTicketToDevMode(PTProviderBase provider,
                                                                   PrintTicket printTicket,
                                                                   BaseDevModeType baseType,
                                                                   PrintTicketScope scope)
        {
            // Input PrinTicket can't be null.
            ArgumentNullException.ThrowIfNull(printTicket);

            // Validate the base type value.
            if ((baseType != BaseDevModeType.UserDefault) &&
                (baseType != BaseDevModeType.PrinterDefault))
            {
                throw new ArgumentOutOfRangeException(nameof(baseType));
            }

            // Validate scope value.
            if ((scope != PrintTicketScope.PageScope) &&
                (scope != PrintTicketScope.DocumentScope) &&
                (scope != PrintTicketScope.JobScope))
            {
                throw new ArgumentOutOfRangeException(nameof(scope));
            }

            MemoryStream ptStream = printTicket.GetXmlStream();

            return provider.ConvertPrintTicketToDevMode(ptStream, baseType, scope);
        }

        #endregion Internal Methods

        #region Private methods

        private void VerifyAccess()
        {
            _accessVerifier.VerifyThreadLocality();
        }


        #endregion Private Methods

        // No need to implement the finalizer since we are using SafeHandle to wrap the unmanaged resource.

        #region IDisposable Members

        void IDisposable.Dispose()
        {
            DisposeImpl();
        }

        public void Dispose()
        {
            DisposeImpl();
        }

        private void DisposeImpl()
        {
            if (!this._disposed)
            {
                _ptProvider.Release();
                _ptProvider = null;
                this._disposed = true;
            }
        }

        #endregion

        #region Private Fields

        private const int _maxPrintSchemaVersion = 1;

        private PTProviderBase _ptProvider;

        private bool _disposed;

        private PrintSystemDispatcherObject _accessVerifier;

        #endregion Private Fields
    }

    #endregion PrintTicketConverter class
}
