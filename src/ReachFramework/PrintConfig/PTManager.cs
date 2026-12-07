// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


Abstract:

    Definition and implementation of the internal PrintTicketManager class.
    This class should only be internally used by printing LAPI. Application's
    access to PrintTicket and PrintCapabilities functions should be via printing LAPI.


--*/

using System.IO;
using System.Runtime.InteropServices;
using System.Printing.Interop;
using MS.Internal.Printing.Configuration;
using System.Windows.Xps.Serialization; // for Toolbox

using MS.Utility;

namespace System.Printing
{
    #region Public Types

    [ComVisible(false)]
    public enum ConflictStatus
    {
        NoConflict = 0,

        ConflictResolved = 1
    };

    [ComVisible(false)]
    public struct ValidationResult
    {
        #region Constructors

        internal ValidationResult(MemoryStream   validatedPrintTicketStream,
                                  ConflictStatus conflictStatus)
        {
            _ptStream = validatedPrintTicketStream;
            _status = conflictStatus;
            _printTicket = null;
        }

        #endregion Constructors

        #region Public Properties

        public PrintTicket ValidatedPrintTicket
        {
            get
            {
                if (_printTicket == null)
                {
                    _printTicket = new PrintTicket(_ptStream);
                }

                return _printTicket;
            }
        }

        public ConflictStatus ConflictStatus
        {
            get
            {
                return _status;
            }
        }

        #endregion Public Properties

        #region Public Methods

        public override bool Equals(object o)
        {
            if(o == null || !(o is ValidationResult))
            {
                return false;
            }

            return Equals((ValidationResult)o);
        }

        public override int GetHashCode()
        {
            int hashCode = NullHashCode;

            int ptStreamHash = (this._ptStream != null) ? this._ptStream.GetHashCode() : NullHashCode;
            hashCode = (hashCode << 5) + ptStreamHash;
            hashCode = (hashCode << 5) + this.ValidatedPrintTicket.GetHashCode();

            return hashCode;
        }

        public static bool operator == (ValidationResult a, ValidationResult b)
        {
            return a.Equals(b);
        }

        public static bool operator != (ValidationResult a, ValidationResult b)
        {
            return !(a == b);
        }

        #endregion Public Methods

        #region Private Methods

        private bool Equals(ValidationResult other)
        {
            return
                   object.Equals(this.ConflictStatus, other.ConflictStatus)
                && object.ReferenceEquals(this._ptStream, other._ptStream)
                && object.ReferenceEquals(this._printTicket, other._printTicket);
        }

        #endregion Private Methods

        #region Private Fields

        private MemoryStream _ptStream;
        private ConflictStatus _status;
        private PrintTicket _printTicket;

        private const int NullHashCode = 0x61E04917; //sufficiently large prime number
        #endregion Private Fields
    };

    [ComVisible(false)]
    public enum PrintTicketScope
    {
        PageScope = 0,

        DocumentScope = 1,

        JobScope = 2,
    }

    #endregion Public Types

    #region PrintTicketManager class

    internal class PrintTicketManager : IDisposable
    {
        #region Constructors

        public PrintTicketManager(string deviceName, int clientPrintSchemaVersion)
        {
            // Check input argument
            ArgumentNullException.ThrowIfNull(deviceName);

            // Check if we can support the schema version client has requested
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clientPrintSchemaVersion);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(clientPrintSchemaVersion, MaxPrintSchemaVersion);

            // Instantiate a new PTProvider instance. PTProvider constructor throws exception if it fails for any reason.
            _ptProvider = PTProviderBase.Create(deviceName,
                                             MaxPrintSchemaVersion,
                                             clientPrintSchemaVersion);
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

        public PrintCapabilities GetPrintCapabilities(PrintTicket printTicket)
        {
            MemoryStream pcStream = GetPrintCapabilitiesAsXml(printTicket);

            PrintCapabilities retCap = new PrintCapabilities(pcStream);

            pcStream.Close();
            return retCap;
        }

        public MemoryStream GetPrintCapabilitiesAsXml(PrintTicket printTicket)
        {
            Toolbox.EmitEvent(EventTrace.Event.WClientDRXGetPrintCapStart);

            ObjectDisposedException.ThrowIf(_disposed, typeof(PrintTicketManager));

            MemoryStream ptStream = null;

            if (printTicket != null)
            {
                ptStream = printTicket.GetXmlStream();
            }

            MemoryStream pcStream = _ptProvider.GetPrintCapabilities(ptStream);

            Toolbox.EmitEvent(EventTrace.Event.WClientDRXGetPrintCapEnd);

            return pcStream;
        }

        public ValidationResult MergeAndValidatePrintTicket(PrintTicket   basePrintTicket,
                                                            PrintTicket   deltaPrintTicket)
        {
            return MergeAndValidatePrintTicket(basePrintTicket, deltaPrintTicket, PrintTicketScope.JobScope);
        }


        public ValidationResult MergeAndValidatePrintTicket(PrintTicket      basePrintTicket,
                                                            PrintTicket      deltaPrintTicket,
                                                            PrintTicketScope scope)
        {
            ObjectDisposedException.ThrowIf(_disposed, typeof(PrintTicketManager));

            // Base PrintTicket is required. Delta PrintTicket is optional.
            ArgumentNullException.ThrowIfNull(basePrintTicket);

            // validate scope value
            if ((scope != PrintTicketScope.PageScope) &&
                (scope != PrintTicketScope.DocumentScope) &&
                (scope != PrintTicketScope.JobScope))
            {
                throw new ArgumentOutOfRangeException(nameof(scope));
            }

            MemoryStream baseStream = null, deltaStream = null, resultStream = null;
            ConflictStatus status;

            baseStream = basePrintTicket.GetXmlStream();

            if (deltaPrintTicket != null)
            {
                deltaStream = deltaPrintTicket.GetXmlStream();
            }

            resultStream = _ptProvider.MergeAndValidatePrintTicket(baseStream,
                                                                   deltaStream,
                                                                   scope,
                                                                   out status);

            return new ValidationResult(resultStream, status);
        }

        public PrintTicket ConvertDevModeToPrintTicket(byte[] devMode)
        {
            ObjectDisposedException.ThrowIf(_disposed, typeof(PrintTicketManager));

            return PrintTicketConverter.InternalConvertDevModeToPrintTicket(_ptProvider,
                                                                            devMode,
                                                                            PrintTicketScope.JobScope);
        }

        public byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket,
                                                  BaseDevModeType baseType)
        {
            ObjectDisposedException.ThrowIf(_disposed, typeof(PrintTicketManager));

            return PrintTicketConverter.InternalConvertPrintTicketToDevMode(_ptProvider,
                                                                            printTicket,
                                                                            baseType,
                                                                            PrintTicketScope.JobScope);
        }

        #endregion Public Methods

        #region Dispose Pattern
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
            {
                return;
            }

            if (disposing)
            {
                _ptProvider?.Dispose();
                _ptProvider = null;
            }

            _disposed = true;
        }

        #endregion Dispose Pattern

        public virtual void Release()
        {
            if (!this._disposed)
            {
                _ptProvider.Release();
                _ptProvider = null;

                this._disposed = true;
            }
        }

        #region Private Fields

        private const int _maxPrintSchemaVersion = 1;

        private PTProviderBase _ptProvider;

        private bool _disposed;

        #endregion Private Fields
    }

    #endregion PrintTicketManager class
}
