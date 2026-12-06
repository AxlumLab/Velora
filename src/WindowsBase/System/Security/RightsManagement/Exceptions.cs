// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.Serialization;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

[Serializable]
public class RightsManagementException : Exception
{
    private const string _serializationFailureCodeAttributeName = "FailureCode";

    public RightsManagementException() :
        base(SR.RmExceptionGenericMessage)
    {
    }

    public RightsManagementException(string message) : base(message)
    {
    }

    public RightsManagementException(string message, Exception innerException) :
        base(message, innerException)
    {
    }


    public RightsManagementException(RightsManagementFailureCode failureCode) :
        base(Errors.GetLocalizedFailureCodeMessageWithDefault(failureCode))
    {
        FailureCode =
            failureCode; // we do not check the validity of the failureCode range , as it might contain a generic 
        //  HR code, not covered by the RightsManagementFailureCode enumeration 
    }


    public RightsManagementException(RightsManagementFailureCode failureCode, string message) :
        base(message)
    {
        FailureCode =
            failureCode; // we do not check the validity of the failureCode range , as it might contain a generic 
        //  HR code, not covered by the RightsManagementFailureCode enumeration 
    }

    public RightsManagementException(RightsManagementFailureCode failureCode, Exception innerException) :
        base(Errors.GetLocalizedFailureCodeMessageWithDefault(failureCode), innerException)
    {
        FailureCode =
            failureCode; // we do not check the validity of the failureCode range , as it might contain a generic 
        //  HR code, not covered by the RightsManagementFailureCode enumeration 
    }


    public RightsManagementException(RightsManagementFailureCode failureCode, string message,
        Exception innerException) :
        base(message, innerException)
    {
        FailureCode =
            failureCode; // we do not check the validity of the failureCode range , as it might contain a generic 
        //  HR code, not covered by the RightsManagementFailureCode enumeration 
    }

#pragma warning disable SYSLIB0051 // Type or member is obsolete
    protected RightsManagementException(SerializationInfo info, StreamingContext context) :
        base(info, context)
    {
        FailureCode = (RightsManagementFailureCode)info.GetInt32(_serializationFailureCodeAttributeName);
        // we do not check the validity of the failureCode range , as it might contain a generic 
        //  HR code, not covered by the RightsManagementFailureCode enumeration 
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete

    public RightsManagementFailureCode FailureCode { get; }
#pragma warning disable CS0672 // Member overrides obsolete member
#pragma warning disable SYSLIB0051 // Type or member is obsolete
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        ArgumentNullException.ThrowIfNull(info);

        base.GetObjectData(info, context);
        info.AddValue(_serializationFailureCodeAttributeName, (int)FailureCode);
    }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
#pragma warning restore CS0672 // Member overrides obsolete member
}

/*
    [Serializable()]
    public class NotActivatedException : RightsManagementException
    {
        public NotActivatedException() : base()
        {}

        public NotActivatedException(string message) : base(message)
        {}

        public NotActivatedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected NotActivatedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class ServiceDiscoveryException : RightsManagementException
    {
        public ServiceDiscoveryException() : base()
        {}

        public ServiceDiscoveryException(string message) : base(message)
        {}

        public ServiceDiscoveryException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ServiceDiscoveryException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class ServerConnectionFailureException : RightsManagementException
    {
        public ServerConnectionFailureException() : base()
        {}

        public ServerConnectionFailureException(string message) : base(message)
        {}

        public ServerConnectionFailureException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ServerConnectionFailureException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class ServerNotFoundException : RightsManagementException
    {
        public ServerNotFoundException() : base()
        {}

        public ServerNotFoundException(string message) : base(message)
        {}

        public ServerNotFoundException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ServerNotFoundException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class InvalidServerResponseException : RightsManagementException
    {
        public InvalidServerResponseException() : base()
        {}

        public InvalidServerResponseException(string message) : base(message)
        {}

        public InvalidServerResponseException(string message, Exception innerException) : base(message, innerException)
        { }

        protected InvalidServerResponseException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class ActiveDirectoryEntryNotFoundException : RightsManagementException
    {
        public ActiveDirectoryEntryNotFoundException() : base()
        {}

        public ActiveDirectoryEntryNotFoundException(string message) : base(message)
        {}

        public ActiveDirectoryEntryNotFoundException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ActiveDirectoryEntryNotFoundException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }

    [Serializable()]
    public class ServerErrorException : RightsManagementException
    {
        public ServerErrorException() : base()
        {}

        public ServerErrorException(string message) : base(message)
        {}

        public ServerErrorException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ServerErrorException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class HardwareIdCorruptionException : RightsManagementException
    {
        public HardwareIdCorruptionException() : base()
        {}

        public HardwareIdCorruptionException(string message) : base(message)
        {}

        public HardwareIdCorruptionException(string message, Exception innerException) : base(message, innerException)
        { }

        protected HardwareIdCorruptionException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class InstallationFailedException : RightsManagementException
    {
        public InstallationFailedException() : base()
        {}

        public InstallationFailedException(string message) : base(message)
        {}

        public InstallationFailedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected InstallationFailedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class AuthenticationFailedException : RightsManagementException
    {
        public AuthenticationFailedException() : base()
        {}

        public AuthenticationFailedException(string message) : base(message)
        {}

        public AuthenticationFailedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected AuthenticationFailedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class ActivationFailedException : RightsManagementException
    {
        public ActivationFailedException() : base()
        {}

        public ActivationFailedException(string message) : base(message)
        {}

        public ActivationFailedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ActivationFailedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class OutOfQuotaException : RightsManagementException
    {
        public OutOfQuotaException() : base()
        {}

        public OutOfQuotaException(string message) : base(message)
        {}

        public OutOfQuotaException(string message, Exception innerException) : base(message, innerException)
        { }

        protected OutOfQuotaException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }

    [Serializable()]
    public class InvalidLicenseException : RightsManagementException
    {
        public InvalidLicenseException() : base()
        {}

        public InvalidLicenseException(string message) : base(message)
        {}

        public InvalidLicenseException(string message, Exception innerException) : base(message, innerException)
        { }

        protected InvalidLicenseException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class InvalidLicenseSignatureException : RightsManagementException
    {
        public InvalidLicenseSignatureException() : base()
        {}

        public InvalidLicenseSignatureException(string message) : base(message)
        {}

        public InvalidLicenseSignatureException(string message, Exception innerException) : base(message, innerException)
        { }

        protected InvalidLicenseSignatureException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class EncryptionNotPermittedException : RightsManagementException
    {
        public EncryptionNotPermittedException() : base()
        {}

        public EncryptionNotPermittedException(string message) : base(message)
        {}

        public EncryptionNotPermittedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected EncryptionNotPermittedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class RightNotGrantedException : RightsManagementException
    {
        public RightNotGrantedException() : base()
        {}

        public RightNotGrantedException(string message) : base(message)
        {}

        public RightNotGrantedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected RightNotGrantedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class InvalidVersionException : RightsManagementException
    {
        public InvalidVersionException() : base()
        {}

        public InvalidVersionException(string message) : base(message)
        {}

        public InvalidVersionException(string message, Exception innerException) : base(message, innerException)
        { }

        protected InvalidVersionException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class SecurityProcessorNotLoadedException : RightsManagementException
    {
        public SecurityProcessorNotLoadedException() : base()
        {}

        public SecurityProcessorNotLoadedException(string message) : base(message)
        {}

        public SecurityProcessorNotLoadedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected SecurityProcessorNotLoadedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class SecurityProcessorAlreadyLoadedException : RightsManagementException
    {
        public SecurityProcessorAlreadyLoadedException() : base()
        {}

        public SecurityProcessorAlreadyLoadedException(string message) : base(message)
        {}

        public SecurityProcessorAlreadyLoadedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected SecurityProcessorAlreadyLoadedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class ClockRollbackDetectedException : RightsManagementException
    {
        public ClockRollbackDetectedException() : base()
        {}

        public ClockRollbackDetectedException(string message) : base(message)
        {}

        public ClockRollbackDetectedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ClockRollbackDetectedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class UnexpectedErrorException : RightsManagementException
    {
        public UnexpectedErrorException() : base()
        {}

        public UnexpectedErrorException(string message) : base(message)
        {}

        public UnexpectedErrorException(string message, Exception innerException) : base(message, innerException)
        { }

        protected UnexpectedErrorException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class ValidityTimeViolatedException : RightsManagementException
    {
        public ValidityTimeViolatedException() : base()
        {}

        public ValidityTimeViolatedException(string message) : base(message)
        {}

        public ValidityTimeViolatedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ValidityTimeViolatedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class BrokenCertChainException : RightsManagementException
    {
        public BrokenCertChainException() : base()
        {}

        public BrokenCertChainException(string message) : base(message)
        {}

        public BrokenCertChainException(string message, Exception innerException) : base(message, innerException)
        { }

        protected BrokenCertChainException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class PolicyViolationException : RightsManagementException
    {
        public PolicyViolationException() : base()
        {}

        public PolicyViolationException(string message) : base(message)
        {}

        public PolicyViolationException(string message, Exception innerException) : base(message, innerException)
        { }

        protected PolicyViolationException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class RevokedLicenseException : RightsManagementException
    {
        public RevokedLicenseException() : base()
        {}

        public RevokedLicenseException(string message) : base(message)
        {}

        public RevokedLicenseException(string message, Exception innerException) : base(message, innerException)
        { }

        protected RevokedLicenseException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class ContentNotInUseLicenseException : RightsManagementException
    {
        public ContentNotInUseLicenseException() : base()
        {}

        public ContentNotInUseLicenseException(string message) : base(message)
        {}

        public ContentNotInUseLicenseException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ContentNotInUseLicenseException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class IndicatedPrincipalMissingException : RightsManagementException
    {
        public IndicatedPrincipalMissingException() : base()
        {}

        public IndicatedPrincipalMissingException(string message) : base(message)
        {}

        public IndicatedPrincipalMissingException(string message, Exception innerException) : base(message, innerException)
        { }

        protected IndicatedPrincipalMissingException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class MachineNotFoundInGroupIdentityException : RightsManagementException
    {
        public MachineNotFoundInGroupIdentityException() : base()
        {}

        public MachineNotFoundInGroupIdentityException(string message) : base(message)
        {}

        public MachineNotFoundInGroupIdentityException(string message, Exception innerException) : base(message, innerException)
        { }

        protected MachineNotFoundInGroupIdentityException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class IntervalTimeViolatedException : RightsManagementException
    {
        public IntervalTimeViolatedException() : base()
        {}

        public IntervalTimeViolatedException(string message) : base(message)
        {}

        public IntervalTimeViolatedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected IntervalTimeViolatedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class InvalidHardwareIdException : RightsManagementException
    {
        public InvalidHardwareIdException() : base()
        {}

        public InvalidHardwareIdException(string message) : base(message)
        {}

        public InvalidHardwareIdException(string message, Exception innerException) : base(message, innerException)
        { }

        protected InvalidHardwareIdException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class DebuggerDetectedException : RightsManagementException
    {
        public DebuggerDetectedException() : base()
        {}

        public DebuggerDetectedException(string message) : base(message)
        {}

        public DebuggerDetectedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected DebuggerDetectedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class EmailNotVerifiedException : RightsManagementException
    {
        public EmailNotVerifiedException() : base()
        {}

        public EmailNotVerifiedException(string message) : base(message)
        {}

        public EmailNotVerifiedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected EmailNotVerifiedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class NotCertifiedException : RightsManagementException
    {
        public NotCertifiedException() : base()
        {}

        public NotCertifiedException(string message) : base(message)
        {}

        public NotCertifiedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected NotCertifiedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class InvalidUnsignedPublishLicenseException : RightsManagementException
    {
        public InvalidUnsignedPublishLicenseException() : base()
        {}

        public InvalidUnsignedPublishLicenseException(string message) : base(message)
        {}

        public InvalidUnsignedPublishLicenseException(string message, Exception innerException) : base(message, innerException)
        { }

        protected InvalidUnsignedPublishLicenseException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class InvalidContentKeyLengthException : RightsManagementException
    {
        public InvalidContentKeyLengthException() : base()
        {}

        public InvalidContentKeyLengthException(string message) : base(message)
        {}

        public InvalidContentKeyLengthException(string message, Exception innerException) : base(message, innerException)
        { }

        protected InvalidContentKeyLengthException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class ExpiredPublishLicenseException : RightsManagementException
    {
        public ExpiredPublishLicenseException() : base()
        {}

        public ExpiredPublishLicenseException(string message) : base(message)
        {}

        public ExpiredPublishLicenseException(string message, Exception innerException) : base(message, innerException)
        { }

        protected ExpiredPublishLicenseException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class UseLicenseAcquisitionFailedException : RightsManagementException
    {
        public UseLicenseAcquisitionFailedException() : base()
        {}

        public UseLicenseAcquisitionFailedException(string message) : base(message)
        {}

        public UseLicenseAcquisitionFailedException(string message, Exception innerException) : base(message, innerException)
        { }

        protected UseLicenseAcquisitionFailedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
    [Serializable()]
    public class IncompatiblePublishLicenseException : RightsManagementException
    {
        public IncompatiblePublishLicenseException() : base()
        {}

        public IncompatiblePublishLicenseException(string message) : base(message)
        {}

        public IncompatiblePublishLicenseException(string message, Exception innerException) : base(message, innerException)
        { }

        protected IncompatiblePublishLicenseException(SerializationInfo info, StreamingContext context) : base(info, context)
        {}
    }
*/