// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Markup;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.WindowsBase;
using MS.Utility;
// For ValueSerializerAttribute
// For DispatcherObject

namespace System.Windows;

[TypeConverter("System.Windows.Markup.DependencyPropertyConverter, PresentationFramework, Version=" +
               BuildInfo.WCP_VERSION + ", Culture=neutral, PublicKeyToken=" + BuildInfo.WCP_PUBLIC_KEY_TOKEN +
               ", Custom=null")]
[ValueSerializer(typeof(DependencyPropertyValueSerializer))]
public sealed class DependencyProperty
{
    public static readonly object UnsetValue = new NamedObject("DependencyProperty.UnsetValue");

    // Synchronized (write locks, lock-free reads): Covered by DependencyProperty.Synchronized
    /* property */
    internal static ItemStructList<DependencyProperty> RegisteredPropertyList = new(768);

    // Synchronized: Covered by DependencyProperty.Synchronized
    private static readonly Dictionary<FromNameKey, DependencyProperty> PropertyFromName = new();

    // Synchronized: Covered by DependencyProperty.Synchronized
    private static int GlobalIndexCount;

    // Global, cross-object synchronization
    internal static readonly Lock Synchronized = new();

    // Nullable Type
    private static readonly Type NullableType = typeof(Nullable<>);

    private CoerceValueCallback _designerCoerceValueCallback;

    // Synchronized (write locks, lock-free reads): Covered by DependencyProperty instance
    // This is a map that contains the IDs of derived classes that have overriden metadata
    /* property */
    internal InsertionSortMap _metadataMap;

    private Flags _packedData;


    private DependencyProperty(string name, Type propertyType, Type ownerType, PropertyMetadata defaultMetadata,
        ValidateValueCallback validateValueCallback)
    {
        Name = name;
        PropertyType = propertyType;
        OwnerType = ownerType;
        DefaultMetadata = defaultMetadata;
        ValidateValueCallback = validateValueCallback;

        Flags packedData;
        lock (Synchronized)
        {
            packedData = (Flags)GetUniqueGlobalIndex(ownerType, name);

            RegisteredPropertyList.Add(this);
        }

        if (propertyType.IsValueType) packedData |= Flags.IsValueType;

        if (propertyType == typeof(object)) packedData |= Flags.IsObjectType;

        if (typeof(Freezable).IsAssignableFrom(propertyType)) packedData |= Flags.IsFreezableType;

        if (propertyType == typeof(string)) packedData |= Flags.IsStringType;

        _packedData = packedData;
    }


    public string Name { get; }

    public Type PropertyType { get; }

    public Type OwnerType { get; }

    public PropertyMetadata DefaultMetadata { get; }

    public ValidateValueCallback ValidateValueCallback { get; }

    public int GlobalIndex => (int)(_packedData & Flags.GlobalIndexMask);

    internal bool IsObjectType => (_packedData & Flags.IsObjectType) != 0;

    internal bool IsValueType => (_packedData & Flags.IsValueType) != 0;

    internal bool IsFreezableType => (_packedData & Flags.IsFreezableType) != 0;

    internal bool IsStringType => (_packedData & Flags.IsStringType) != 0;

    internal bool IsPotentiallyInherited => (_packedData & Flags.IsPotentiallyInherited) != 0;

    internal bool IsDefaultValueChanged => (_packedData & Flags.IsDefaultValueChanged) != 0;

    internal bool IsPotentiallyUsingDefaultValueFactory =>
        (_packedData & Flags.IsPotentiallyUsingDefaultValueFactory) != 0;

    public bool ReadOnly => DependencyPropertyKey != null;

    internal DependencyPropertyKey DependencyPropertyKey { get; private set; }

    internal CoerceValueCallback DesignerCoerceValueCallback
    {
        get => _designerCoerceValueCallback;
        set
        {
            if (ReadOnly) throw new InvalidOperationException(SR.Format(SR.ReadOnlyDesignerCoersionNotAllowed, Name));

            _designerCoerceValueCallback = value;
        }
    }

    internal static int RegisteredPropertyCount => RegisteredPropertyList.Count;

    internal static IEnumerable RegisteredProperties
    {
        get
        {
            foreach (var dp in RegisteredPropertyList.List)
                if (dp != null)
                    yield return dp;
        }
    }

    public static DependencyProperty Register(string name, Type propertyType, Type ownerType)
    {
        // Forwarding
        return Register(name, propertyType, ownerType, null, null);
    }

    public static DependencyProperty Register(string name, Type propertyType, Type ownerType,
        PropertyMetadata typeMetadata)
    {
        // Forwarding
        return Register(name, propertyType, ownerType, typeMetadata, null);
    }

    public static DependencyProperty Register(string name, Type propertyType, Type ownerType,
        PropertyMetadata typeMetadata, ValidateValueCallback validateValueCallback)
    {
        RegisterParameterValidation(name, propertyType, ownerType);

        // Register an attached property
        PropertyMetadata defaultMetadata = null;
        if (typeMetadata != null && typeMetadata.DefaultValueWasSet())
            defaultMetadata = new PropertyMetadata(typeMetadata.DefaultValue);

        var property = RegisterCommon(name, propertyType, ownerType, defaultMetadata, validateValueCallback);

        if (typeMetadata != null)
            // Apply type-specific metadata to owner type only
            property.OverrideMetadata(ownerType, typeMetadata);

        return property;
    }

    public static DependencyPropertyKey RegisterReadOnly(
        string name,
        Type propertyType,
        Type ownerType,
        PropertyMetadata typeMetadata)
    {
        return RegisterReadOnly(name, propertyType, ownerType, typeMetadata, null);
    }

    public static DependencyPropertyKey RegisterReadOnly(
        string name,
        Type propertyType,
        Type ownerType,
        PropertyMetadata typeMetadata,
        ValidateValueCallback validateValueCallback)
    {
        RegisterParameterValidation(name, propertyType, ownerType);

        PropertyMetadata defaultMetadata = null;

        if (typeMetadata != null && typeMetadata.DefaultValueWasSet())
            defaultMetadata = new PropertyMetadata(typeMetadata.DefaultValue);
        else
            defaultMetadata = AutoGeneratePropertyMetadata(propertyType, validateValueCallback, name, ownerType);

        //  We create a DependencyPropertyKey at this point with a null property
        // and set that in the _readOnlyKey field.  This is so the property is
        // marked as requiring a key immediately.  If something fails in the
        // initialization path, the property is still marked as needing a key.
        //  This is better than the alternative of creating and setting the key
        // later, because if that code fails the read-only property would not
        // be marked read-only.  The intent of this mildly convoluted code
        // is so we fail securely.
        DependencyPropertyKey authorizationKey = new(null); // No property yet, use null as placeholder.

        var property = RegisterCommon(name, propertyType, ownerType, defaultMetadata, validateValueCallback);

        property.DependencyPropertyKey = authorizationKey;

        authorizationKey.SetDependencyProperty(property);

        // No metadata specified, generate one so we can specify the authorized key.
        typeMetadata ??= AutoGeneratePropertyMetadata(propertyType, validateValueCallback, name, ownerType);

        // Authorize registering type for read-only access, create key.
        // Apply type-specific metadata to owner type only
        property.OverrideMetadata(ownerType, typeMetadata, authorizationKey);

        return authorizationKey;
    }

    public static DependencyPropertyKey RegisterAttachedReadOnly(string name, Type propertyType, Type ownerType,
        PropertyMetadata defaultMetadata)
    {
        return RegisterAttachedReadOnly(name, propertyType, ownerType, defaultMetadata, null);
    }

    public static DependencyPropertyKey RegisterAttachedReadOnly(string name, Type propertyType, Type ownerType,
        PropertyMetadata defaultMetadata, ValidateValueCallback validateValueCallback)
    {
        RegisterParameterValidation(name, propertyType, ownerType);

        // Establish default metadata for all types, if none is provided
        defaultMetadata ??= AutoGeneratePropertyMetadata(propertyType, validateValueCallback, name, ownerType);

        //  We create a DependencyPropertyKey at this point with a null property
        // and set that in the _readOnlyKey field.  This is so the property is
        // marked as requiring a key immediately.  If something fails in the
        // initialization path, the property is still marked as needing a key.
        //  This is better than the alternative of creating and setting the key
        // later, because if that code fails the read-only property would not
        // be marked read-only.  The intent of this mildly convoluted code
        // is so we fail securely.
        DependencyPropertyKey authorizedKey = new(null);

        var property = RegisterCommon(name, propertyType, ownerType, defaultMetadata, validateValueCallback);

        property.DependencyPropertyKey = authorizedKey;

        authorizedKey.SetDependencyProperty(property);

        return authorizedKey;
    }

    public static DependencyProperty RegisterAttached(string name, Type propertyType, Type ownerType)
    {
        // Forwarding
        return RegisterAttached(name, propertyType, ownerType, null, null);
    }

    public static DependencyProperty RegisterAttached(string name, Type propertyType, Type ownerType,
        PropertyMetadata defaultMetadata)
    {
        // Forwarding
        return RegisterAttached(name, propertyType, ownerType, defaultMetadata, null);
    }

    public static DependencyProperty RegisterAttached(string name, Type propertyType, Type ownerType,
        PropertyMetadata defaultMetadata, ValidateValueCallback validateValueCallback)
    {
        RegisterParameterValidation(name, propertyType, ownerType);

        return RegisterCommon(name, propertyType, ownerType, defaultMetadata, validateValueCallback);
    }

    private static void RegisterParameterValidation(string name, Type propertyType, Type ownerType)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Length == 0) throw new ArgumentException(SR.StringEmpty, nameof(name));

        ArgumentNullException.ThrowIfNull(ownerType);
        ArgumentNullException.ThrowIfNull(propertyType);
    }

    private static DependencyProperty RegisterCommon(string name, Type propertyType, Type ownerType,
        PropertyMetadata defaultMetadata, ValidateValueCallback validateValueCallback)
    {
        FromNameKey key = new(name, ownerType);
        lock (Synchronized)
        {
            if (PropertyFromName.ContainsKey(key))
                throw new ArgumentException(SR.Format(SR.PropertyAlreadyRegistered, name, ownerType.Name));
        }

        // Establish default metadata for all types, if none is provided
        if (defaultMetadata == null)
        {
            defaultMetadata = AutoGeneratePropertyMetadata(propertyType, validateValueCallback, name, ownerType);
        }
        else // Metadata object is provided.
        {
            // If the defaultValue wasn't specified auto generate one
            if (!defaultMetadata.DefaultValueWasSet())
                defaultMetadata.DefaultValue = AutoGenerateDefaultValue(propertyType);

            ValidateMetadataDefaultValue(defaultMetadata, propertyType, name, validateValueCallback);
        }

        // Create property
        DependencyProperty dp = new(name, propertyType, ownerType, defaultMetadata, validateValueCallback);

        // Seal (null means being used for default metadata, calls OnApply)
        defaultMetadata.Seal(dp, null);

        if (defaultMetadata.IsInherited) dp._packedData |= Flags.IsPotentiallyInherited;

        if (defaultMetadata.UsingDefaultValueFactory) dp._packedData |= Flags.IsPotentiallyUsingDefaultValueFactory;


        // Map owner type to this property
        // Build key
        lock (Synchronized)
        {
            PropertyFromName[key] = dp;
        }


        if (TraceDependencyProperty.IsEnabled)
            TraceDependencyProperty.TraceActivityItem(
                TraceDependencyProperty.Register,
                dp,
                dp.OwnerType);


        return dp;
    }

    private static object AutoGenerateDefaultValue(
        Type propertyType)
    {
        // Default per-type metadata not provided, create
        object defaultValue = null;

        // Auto-assigned default value
        if (propertyType.IsValueType)
            // Value-types have default-constructed type default values
            defaultValue = Activator.CreateInstance(propertyType);

        return defaultValue;
    }

    private static PropertyMetadata AutoGeneratePropertyMetadata(
        Type propertyType,
        ValidateValueCallback validateValueCallback,
        string name,
        Type ownerType)
    {
        // Default per-type metadata not provided, create
        var defaultValue = AutoGenerateDefaultValue(propertyType);

        // If a validator is passed in, see if the default value makes sense.
        if (validateValueCallback != null &&
            !validateValueCallback(defaultValue))
            // Didn't work - require the caller to specify one.
            throw new ArgumentException(SR.Format(SR.DefaultValueAutoAssignFailed, name, ownerType.Name));

        return new PropertyMetadata(defaultValue);
    }

    // Validate the default value in the given metadata
    private static void ValidateMetadataDefaultValue(
        PropertyMetadata defaultMetadata,
        Type propertyType,
        string propertyName,
        ValidateValueCallback validateValueCallback)
    {
        // If we are registered to use the DefaultValue factory we can
        // not validate the DefaultValue at registration time, so we
        // early exit.
        if (defaultMetadata.UsingDefaultValueFactory) return;

        ValidateDefaultValueCommon(defaultMetadata.DefaultValue, propertyType,
            propertyName, validateValueCallback, true);
    }

    // Validate the given default value, used by PropertyMetadata.GetDefaultValue()
    // when the DefaultValue factory is used.
    // These default values are allowed to have thread-affinity.
    internal void ValidateFactoryDefaultValue(object defaultValue)
    {
        ValidateDefaultValueCommon(defaultValue, PropertyType, Name, ValidateValueCallback, false);
    }

    private static void ValidateDefaultValueCommon(
        object defaultValue,
        Type propertyType,
        string propertyName,
        ValidateValueCallback validateValueCallback,
        bool checkThreadAffinity)
    {
        // Ensure default value is the correct type
        if (!IsValidType(defaultValue, propertyType))
            throw new ArgumentException(SR.Format(SR.DefaultValuePropertyTypeMismatch, propertyName));

        // An Expression used as default value won't behave as expected since
        //  it doesn't get evaluated.  We explicitly fail it here.
        if (defaultValue is Expression) throw new ArgumentException(SR.DefaultValueMayNotBeExpression);

        if (checkThreadAffinity)
            // If the default value is a DispatcherObject with thread affinity
            // we cannot accept it as a default value. If it implements ISealable
            // we attempt to seal it; if not we throw  an exception. Types not
            // deriving from DispatcherObject are allowed - it is up to the user to
            // make any custom types free-threaded.
            if (defaultValue is DispatcherObject dispatcherObject && dispatcherObject.Dispatcher != null)
            {
                // Try to make the DispatcherObject free-threaded if it's an
                // ISealable.
                if (dispatcherObject is ISealable valueAsISealable && valueAsISealable.CanSeal)
                {
                    Invariant.Assert(!valueAsISealable.IsSealed,
                        "A Sealed ISealable must not have dispatcher affinity");

                    valueAsISealable.Seal();

                    Invariant.Assert(dispatcherObject.Dispatcher == null,
                        "ISealable.Seal() failed after ISealable.CanSeal returned true");
                }
                else
                {
                    throw new ArgumentException(SR.Format(SR.DefaultValueMustBeFreeThreaded, propertyName));
                }
            }


        // After checking for correct type, check default value against
        //  validator (when one is given)
        if (validateValueCallback != null &&
            !validateValueCallback(defaultValue))
            throw new ArgumentException(SR.Format(SR.DefaultValueInvalid, propertyName));
    }


    private void SetupOverrideMetadata(
        Type forType,
        PropertyMetadata typeMetadata,
        out DependencyObjectType dType,
        out PropertyMetadata baseMetadata)
    {
        ArgumentNullException.ThrowIfNull(forType);
        ArgumentNullException.ThrowIfNull(typeMetadata);

        if (typeMetadata.Sealed) throw new ArgumentException(SR.TypeMetadataAlreadyInUse);

        if (!typeof(DependencyObject).IsAssignableFrom(forType))
            throw new ArgumentException(SR.Format(SR.TypeMustBeDependencyObjectDerived, forType.Name));

        // Ensure default value is a correct value (if it was supplied,
        // otherwise, the default value will be taken from the base metadata
        // which was already validated)
        if (typeMetadata.IsDefaultValueModified)
            // Will throw ArgumentException if fails.
            ValidateMetadataDefaultValue(typeMetadata, PropertyType, Name, ValidateValueCallback);

        // Force all base classes to register their metadata
        dType = DependencyObjectType.FromSystemType(forType);

        // Get metadata for the base type
        baseMetadata = GetMetadata(dType.BaseType);

        // Make sure overriding metadata is the same type or derived type of
        // the base metadata
        if (!baseMetadata.GetType().IsAssignableFrom(typeMetadata.GetType()))
            throw new ArgumentException(SR.OverridingMetadataDoesNotMatchBaseMetadataType);
    }


    public void OverrideMetadata(Type forType, PropertyMetadata typeMetadata)
    {
        SetupOverrideMetadata(forType, typeMetadata, out var dType, out var baseMetadata);

        if (ReadOnly)
            // Readonly and no DependencyPropertyKey - not allowed.
            throw new InvalidOperationException(SR.Format(SR.ReadOnlyOverrideNotAllowed, Name));

        ProcessOverrideMetadata(forType, typeMetadata, dType, baseMetadata);
    }

    public void OverrideMetadata(Type forType, PropertyMetadata typeMetadata, DependencyPropertyKey key)
    {
        SetupOverrideMetadata(forType, typeMetadata, out var dType, out var baseMetadata);

        ArgumentNullException.ThrowIfNull(key);

        if (ReadOnly)
        {
            // If the property is read-only, the key must match this property
            //  and the key must match that in the base metadata.

            if (key.DependencyProperty != this)
                throw new ArgumentException(SR.Format(SR.ReadOnlyOverrideKeyNotAuthorized, Name));

            VerifyReadOnlyKey(key);
        }
        else
        {
            throw new InvalidOperationException(SR.PropertyNotReadOnly);
        }

        // Either the property doesn't require a key, or the key match was
        //  successful.  Proceed with the metadata override.
        ProcessOverrideMetadata(forType, typeMetadata, dType, baseMetadata);
    }

    private void ProcessOverrideMetadata(
        Type forType,
        PropertyMetadata typeMetadata,
        DependencyObjectType dType,
        PropertyMetadata baseMetadata)
    {
        // Store per-Type metadata for this property. Locks only on Write.
        // Datastructure guaranteed to be valid for non-locking readers
        lock (Synchronized)
        {
            if (UnsetValue == _metadataMap[dType.Id])
                _metadataMap[dType.Id] = typeMetadata;
            else
                throw new ArgumentException(SR.Format(SR.TypeMetadataAlreadyRegistered, forType.Name));
        }

        // Merge base's metadata into this metadata
        // CALLBACK
        typeMetadata.InvokeMerge(baseMetadata, this);

        // Type metadata may no longer change (calls OnApply)
        typeMetadata.Seal(this, forType);

        if (typeMetadata.IsInherited) _packedData |= Flags.IsPotentiallyInherited;

        if (typeMetadata.DefaultValueWasSet() && typeMetadata.DefaultValue != DefaultMetadata.DefaultValue)
            _packedData |= Flags.IsDefaultValueChanged;

        if (typeMetadata.UsingDefaultValueFactory) _packedData |= Flags.IsPotentiallyUsingDefaultValueFactory;
    }


    internal object GetDefaultValue(DependencyObjectType dependencyObjectType)
    {
        if (!IsDefaultValueChanged) return DefaultMetadata.DefaultValue;

        return GetMetadata(dependencyObjectType).DefaultValue;
    }

    internal object GetDefaultValue(Type forType)
    {
        if (!IsDefaultValueChanged) return DefaultMetadata.DefaultValue;

        return GetMetadata(DependencyObjectType.FromSystemTypeInternal(forType)).DefaultValue;
    }

    public PropertyMetadata GetMetadata(Type forType)
    {
        ArgumentNullException.ThrowIfNull(forType);
        return GetMetadata(DependencyObjectType.FromSystemType(forType));
    }

    public PropertyMetadata GetMetadata(DependencyObject dependencyObject)
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        return GetMetadata(dependencyObject.DependencyObjectType);
    }

    public PropertyMetadata GetMetadata(DependencyObjectType dependencyObjectType)
    {
        // All static constructors for this DType and all base types have already
        // been run. If no overriden metadata was provided, then look up base types.
        // If no metadata found on base types, then return default

        if (null != dependencyObjectType)
        {
            // Do we in fact have any overrides at all?
            var index = _metadataMap.Count - 1;
            int Id;
            object value;

            if (index < 0)
                // No overrides or it's the base class
                return DefaultMetadata;

            if (index == 0)
            {
                // Only 1 override
                _metadataMap.GetKeyValuePair(index, out Id, out value);

                // If there is overriden metadata, then there is a base class with
                // lower or equal Id of this class, or this class is already a base class
                // of the overridden one. Therefore dependencyObjectType won't ever
                // become null before we exit the while loop
                while (dependencyObjectType.Id > Id) dependencyObjectType = dependencyObjectType.BaseType;

                if (Id == dependencyObjectType.Id)
                    // Return the override
                    return (PropertyMetadata)value;
                // Return default metadata
            }
            else
            {
                // We have more than 1 override for this class, so we will have to loop through
                // both the overrides and the class Id
                if (0 != dependencyObjectType.Id)
                    do
                    {
                        // Get the Id of the most derived class with overridden metadata
                        _metadataMap.GetKeyValuePair(index, out Id, out value);
                        --index;

                        // If the Id of this class is less than the override, then look for an override
                        // with an equal or lower Id until we run out of overrides
                        while (dependencyObjectType.Id < Id && index >= 0)
                        {
                            _metadataMap.GetKeyValuePair(index, out Id, out value);
                            --index;
                        }

                        // If there is overriden metadata, then there is a base class with
                        // lower or equal Id of this class, or this class is already a base class
                        // of the overridden one. Therefore dependencyObjectType won't ever
                        // become null before we exit the while loop
                        while (dependencyObjectType.Id > Id) dependencyObjectType = dependencyObjectType.BaseType;

                        if (Id == dependencyObjectType.Id)
                            // Return the override
                            return (PropertyMetadata)value;
                    } while (index >= 0);
            }
        }

        return DefaultMetadata;
    }


    public DependencyProperty AddOwner(Type ownerType)
    {
        // Forwarding
        return AddOwner(ownerType, null);
    }

    public DependencyProperty AddOwner(Type ownerType, PropertyMetadata typeMetadata)
    {
        ArgumentNullException.ThrowIfNull(ownerType);

        // Map owner type to this property
        // Build key
        FromNameKey key = new(Name, ownerType);

        lock (Synchronized)
        {
            if (PropertyFromName.ContainsKey(key))
                throw new ArgumentException(SR.Format(SR.PropertyAlreadyRegistered, Name, ownerType.Name));
        }

        if (typeMetadata != null) OverrideMetadata(ownerType, typeMetadata);

        lock (Synchronized)
        {
            PropertyFromName[key] = this;
        }

        return this;
    }

    public override int GetHashCode()
    {
        return GlobalIndex;
    }

    public bool IsValidType(object value)
    {
        return IsValidType(value, PropertyType);
    }


    public bool IsValidValue(object value)
    {
        if (!IsValidType(value, PropertyType)) return false;

        if (ValidateValueCallback != null)
            // CALLBACK
            return ValidateValueCallback(value);

        return true;
    }

    internal void VerifyReadOnlyKey(DependencyPropertyKey candidateKey)
    {
        Debug.Assert(ReadOnly, "Why are we trying to validate read-only key on a property that is not read-only?");

        if (DependencyPropertyKey != candidateKey) throw new ArgumentException(SR.ReadOnlyKeyNotAuthorized);
    }

    internal bool IsValidValueInternal(object value)
    {
        if (ValidateValueCallback != null)
            // CALLBACK
            return ValidateValueCallback(value);

        return true;
    }

    internal static DependencyProperty FromName(string name, Type ownerType)
    {
        DependencyProperty dp = null;

        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(ownerType);

        while (ownerType != null)
        {
            // Ensure static constructor of type has run
            RuntimeHelpers.RunClassConstructor(ownerType.TypeHandle);

            // Locate property
            FromNameKey key = new(name, ownerType);
            lock (Synchronized)
            {
                if (PropertyFromName.TryGetValue(key, out dp))
                    return dp;
            }

            ownerType = ownerType.BaseType;
        }

        return dp;
    }


    public override string ToString()
    {
        return Name;
    }


    internal static bool IsValidType(object value, Type propertyType)
    {
        if (value == null)
        {
            // Null values are invalid for value-types
            if (propertyType.IsValueType &&
                !(propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == NullableType))
                return false;
        }
        else
        {
            // Non-null default value, ensure its the correct type
            if (!propertyType.IsInstanceOfType(value)) return false;
        }

        return true;
    }

    // Synchronized: Covered by DependencyProperty.Synchronized
    internal static int GetUniqueGlobalIndex(Type ownerType, string name)
    {
        // Prevent GlobalIndex from overflow. DependencyProperties are meant to be static members and are to be registered
        // only via static constructors. However there is no cheap way of ensuring this, without having to do a stack walk. Hence
        // concievably people could register DependencyProperties via instance methods and therefore cause the GlobalIndex to
        // overflow. This check will explicitly catch this error, instead of silently malfuntioning.
        if (GlobalIndexCount >= (int)Flags.GlobalIndexMask)
        {
            if (ownerType != null)
                throw new InvalidOperationException(SR.Format(SR.TooManyDependencyProperties,
                    ownerType.Name + "." + name));

            throw new InvalidOperationException(SR.Format(SR.TooManyDependencyProperties, "ConstantProperty"));
        }

        // Covered by Synchronized by caller
        return GlobalIndexCount++;
    }

    private readonly struct FromNameKey : IEquatable<FromNameKey>
    {
        public FromNameKey(string name, Type ownerType)
        {
            _name = name;
            _ownerType = ownerType;

            _hashCode = _name.GetHashCode() ^ _ownerType.GetHashCode();
        }

        public override int GetHashCode()
        {
            return _hashCode;
        }

        public override bool Equals(object o)
        {
            return o is FromNameKey key && Equals(key);
        }

        public bool Equals(FromNameKey key)
        {
            return _name.Equals(key._name) && _ownerType == key._ownerType;
        }

        private readonly string _name;
        private readonly Type _ownerType;

        private readonly int _hashCode;
    }


    [Flags]
    private enum Flags
    {
        GlobalIndexMask = 0x0000FFFF,
        IsValueType = 0x00010000,
        IsFreezableType = 0x00020000,
        IsStringType = 0x00040000,
        IsPotentiallyInherited = 0x00080000,
        IsDefaultValueChanged = 0x00100000,
        IsPotentiallyUsingDefaultValueFactory = 0x00200000,

        IsObjectType = 0x00400000
        // 0xFF800000   free bits
    }
}