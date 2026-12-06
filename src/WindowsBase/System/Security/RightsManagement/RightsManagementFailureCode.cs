// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Security.RightsManagement;

public enum RightsManagementFailureCode
{
    Success = 0,


    InvalidLicense = unchecked((int)0x8004CF00),

    InfoNotInLicense = unchecked((int)0x8004CF01),

    InvalidLicenseSignature = unchecked((int)0x8004CF02),

    EncryptionNotPermitted = unchecked((int)0x8004CF04),

    RightNotGranted = unchecked((int)0x8004CF05),

    InvalidVersion = unchecked((int)0x8004CF06),

    InvalidEncodingType = unchecked((int)0x8004CF07),

    InvalidNumericalValue = unchecked((int)0x8004CF08),

    InvalidAlgorithmType = unchecked((int)0x8004CF09),


    EnvironmentNotLoaded = unchecked((int)0x8004CF0A),

    EnvironmentCannotLoad = unchecked((int)0x8004CF0B),

    TooManyLoadedEnvironments = unchecked((int)0x8004CF0C),

    IncompatibleObjects = unchecked((int)0x8004CF0E),


    LibraryFail = unchecked((int)0x8004CF0F),


    EnablingPrincipalFailure = unchecked((int)0x8004CF10),

    InfoNotPresent = unchecked((int)0x8004CF11),

    BadGetInfoQuery = unchecked((int)0x8004CF12),

    KeyTypeUnsupported = unchecked((int)0x8004CF13),

    CryptoOperationUnsupported = unchecked((int)0x8004CF14),

    ClockRollbackDetected = unchecked((int)0x8004CF15),

    QueryReportsNoResults = unchecked((int)0x8004CF16),

    UnexpectedException = unchecked((int)0x8004CF17),


    BindValidityTimeViolated = unchecked((int)0x8004CF18),

    BrokenCertChain = unchecked((int)0x8004CF19),

    BindPolicyViolation = unchecked((int)0x8004CF1B),

    ManifestPolicyViolation = unchecked((int)0x8004930C),

    BindRevokedLicense = unchecked((int)0x8004CF1C),

    BindRevokedIssuer = unchecked((int)0x8004CF1D),

    BindRevokedPrincipal = unchecked((int)0x8004CF1E),

    BindRevokedResource = unchecked((int)0x8004CF1F),

    BindRevokedModule = unchecked((int)0x8004CF20),

    BindContentNotInEndUseLicense = unchecked((int)0x8004CF21),

    BindAccessPrincipalNotEnabling = unchecked((int)0x8004CF22),

    BindAccessUnsatisfied = unchecked((int)0x8004CF23),

    BindIndicatedPrincipalMissing = unchecked((int)0x8004CF24),

    BindMachineNotFoundInGroupIdentity = unchecked((int)0x8004CF25),

    LibraryUnsupportedPlugIn = unchecked((int)0x8004CF26),

    BindRevocationListStale = unchecked((int)0x8004CF27),

    BindNoApplicableRevocationList = unchecked((int)0x8004CF28),

    InvalidHandle = unchecked((int)0x8004CF2C),

    BindIntervalTimeViolated = unchecked((int)0x8004CF2F),

    BindNoSatisfiedRightsGroup = unchecked((int)0x8004CF30),

    BindSpecifiedWorkMissing = unchecked((int)0x8004CF31),


    NoMoreData = unchecked((int)0x8004CF33),

    LicenseAcquisitionFailed = unchecked((int)0x8004CF34),

    IdMismatch = unchecked((int)0x8004CF35),

    TooManyCertificates = unchecked((int)0x8004CF36),

    NoDistributionPointUrlFound = unchecked((int)0x8004CF37),

    AlreadyInProgress = unchecked((int)0x8004CF38),

    GroupIdentityNotSet = unchecked((int)0x8004CF39),

    RecordNotFound = unchecked((int)0x8004CF3A),

    NoConnect = unchecked((int)0x8004CF3B),

    NoLicense = unchecked((int)0x8004CF3C),

    NeedsMachineActivation = unchecked((int)0x8004CF3D),

    NeedsGroupIdentityActivation = unchecked((int)0x8004CF3E),

    ActivationFailed = unchecked((int)0x8004CF40),

    Aborted = unchecked((int)0x8004CF41),

    OutOfQuota = unchecked((int)0x8004CF42),

    AuthenticationFailed = unchecked((int)0x8004CF43),

    ServerError = unchecked((int)0x8004CF44),

    InstallationFailed = unchecked((int)0x8004CF45),

    HidCorrupted = unchecked((int)0x8004CF46),

    InvalidServerResponse = unchecked((int)0x8004CF47),

    ServiceNotFound = unchecked((int)0x8004CF48),

    UseDefault = unchecked((int)0x8004CF49),

    ServerNotFound = unchecked((int)0x8004CF4A),

    InvalidEmail = unchecked((int)0x8004CF4B),

    ValidityTimeViolation = unchecked((int)0x8004CF4C),

    OutdatedModule = unchecked((int)0x8004CF4D),

    ServiceMoved = unchecked((int)0x8004CF5B),

    ServiceGone = unchecked((int)0x8004CF5C),

    AdEntryNotFound = unchecked((int)0x8004CF5D),

    NotAChain = unchecked((int)0x8004CF5E),

    RequestDenied = unchecked((int)0x8004CF5F),


    NotSet = unchecked((int)0x8004CF4E),

    MetadataNotSet = unchecked((int)0x8004CF4F),

    RevocationInfoNotSet = unchecked((int)0x8004CF50),

    InvalidTimeInfo = unchecked((int)0x8004CF51),

    RightNotSet = unchecked((int)0x8004CF52),


    LicenseBindingToWindowsIdentityFailed = unchecked((int)0x8004CF53),

    InvalidIssuanceLicenseTemplate = unchecked((int)0x8004CF54),

    InvalidKeyLength = unchecked((int)0x8004CF55),

    ExpiredOfficialIssuanceLicenseTemplate = unchecked((int)0x8004CF57),

    InvalidClientLicensorCertificate = unchecked((int)0x8004CF58),

    HidInvalid = unchecked((int)0x8004CF59),

    EmailNotVerified = unchecked((int)0x8004CF5A),

    DebuggerDetected = unchecked((int)0x8004CF60),

    InvalidLockboxType = unchecked((int)0x8004CF70),

    InvalidLockboxPath = unchecked((int)0x8004CF71),

    InvalidRegistryPath = unchecked((int)0x8004CF72),

    NoAesCryptoProvider = unchecked((int)0x8004CF73),

    GlobalOptionAlreadySet = unchecked((int)0x8004CF74),

    OwnerLicenseNotFound = unchecked((int)0x8004CF75)
}