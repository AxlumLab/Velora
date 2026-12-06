// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public class DependencyObjectType
{
    // Synchronized: Covered by DispatcherLock
    private static readonly Dictionary<Type, DependencyObjectType> DTypeFromCLRType = new();

    // Synchronized: Covered by DispatcherLock
    private static int DTypeCount;

    private static readonly object _lock = new();


    // DTypes may not be constructed outside of FromSystemType
    private DependencyObjectType()
    {
    }

    public int Id { get; private set; }

    public Type SystemType { get; private set; }

    public DependencyObjectType BaseType { get; private set; }

    public string Name => SystemType.Name;

    public static DependencyObjectType FromSystemType(Type systemType)
    {
        ArgumentNullException.ThrowIfNull(systemType);

        if (!typeof(DependencyObject).IsAssignableFrom(systemType))
            throw new ArgumentException(SR.Format(SR.DTypeNotSupportForSystemType, systemType.Name));

        return FromSystemTypeInternal(systemType);
    }

    internal static DependencyObjectType FromSystemTypeInternal(Type systemType)
    {
        Debug.Assert(systemType != null && typeof(DependencyObject).IsAssignableFrom(systemType),
            "Invalid systemType argument");

        DependencyObjectType retVal;

        lock (_lock)
        {
            // Recursive routine to (set up if necessary) and use the
            //  DTypeFromCLRType hashtable that is used for the actual lookup.
            retVal = FromSystemTypeRecursive(systemType);
        }

        return retVal;
    }

    // The caller must wrap this routine inside a locked block.
    //  This recursive routine manipulates the static hashtable DTypeFromCLRType
    //  and it must not be allowed to do this across multiple threads
    //  simultaneously.
    private static DependencyObjectType FromSystemTypeRecursive(Type systemType)
    {
        // Map a CLR Type to a DependencyObjectType
        if (!DTypeFromCLRType.TryGetValue(systemType, out var dType))
        {
            // No DependencyObjectType found, create
            dType = new DependencyObjectType
            {
                // Store CLR type
                SystemType = systemType
            };

            // Store reverse mapping
            DTypeFromCLRType[systemType] = dType;

            // Establish base DependencyObjectType and base property count
            if (systemType != typeof(DependencyObject))
                // Get base type
                dType.BaseType = FromSystemTypeRecursive(systemType.BaseType);

            // Store DependencyObjectType zero-based Id
            dType.Id = DTypeCount++;
        }

        return dType;
    }

    public bool IsInstanceOfType(DependencyObject dependencyObject)
    {
        if (dependencyObject != null)
        {
            var dType = dependencyObject.DependencyObjectType;

            do
            {
                if (dType.Id == Id) return true;

                dType = dType.BaseType;
            } while (dType != null);
        }

        return false;
    }

    public bool IsSubclassOf(DependencyObjectType dependencyObjectType)
    {
        // Check for null and return false, since this type is never a subclass of null.
        if (dependencyObjectType != null)
        {
            // A DependencyObjectType isn't considered a subclass of itself, so start with base type
            var dType = BaseType;

            while (dType != null)
            {
                if (dType.Id == dependencyObjectType.Id) return true;

                dType = dType.BaseType;
            }
        }

        return false;
    }

    public override int GetHashCode()
    {
        return Id;
    }
}