// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


Abstract:

    Definition and implementation of the internal managed PTProvider and NativeMethods classes.
    Base class for interface that hide from PrintTicketManager and PrintTicketConverter the complexity
    of calling into the unmanaged component to get PrintTicket and PrintCapabilities provider services.

--*/

using System.IO;
using System.Printing;
using System.Printing.Interop;

namespace MS.Internal.Printing.Configuration
{
    #region PTProviderBase class

    // current code in following PTProvider class is only using try...finally... to
    // release unmanaged memory. This needs to be changed to use Whidbey's new CriticalFinalizer
    // support when its M3 drop is available

    internal abstract class PTProviderBase : IDisposable
    {
        #region Public Methods

        public static PTProviderBase Create(string deviceName, int maxVersion, int clientVersion) {
            PTProviderBase result = null;

            try
            {
                if (!TestHook._isFallbackPrintingEnabled)
                {
                    result = new PTProvider(deviceName, maxVersion, clientVersion);
                }
            }
            catch (PrintingNotSupportedException)
            {
                result = null;
            }

            if (result == null)
            {
                result = new FallbackPTProvider(deviceName, maxVersion, clientVersion);
            }

            return result;
        }

        public abstract MemoryStream GetPrintCapabilities(MemoryStream printTicket);

        public abstract MemoryStream MergeAndValidatePrintTicket(MemoryStream basePrintTicket,
                                                        MemoryStream deltaPrintTicket,
                                                        PrintTicketScope scope,
                                                        out ConflictStatus conflictStatus);

        public abstract MemoryStream ConvertDevModeToPrintTicket(byte[] devMode, PrintTicketScope scope);

        public abstract byte[] ConvertPrintTicketToDevMode(MemoryStream printTicket, BaseDevModeType baseType, PrintTicketScope scope);

        #endregion Public Methods

        #region Protected Members

        public abstract void Release();

        #endregion

        # region Dispose Pattern
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected abstract void Dispose(bool disposing);

        #endregion
    }

    #endregion PTProviderBase class
}
