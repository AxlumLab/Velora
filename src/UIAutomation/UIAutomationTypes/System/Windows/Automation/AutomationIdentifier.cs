// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Base class for Automation Idenfitiers (Property, Event, etc.)


using System.Collections;
using System.Diagnostics;
using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal class AutomationIdentifier : IComparable
#else
public class AutomationIdentifier : IComparable
#endif
{
    // As of 8/18/03 there were 187 entries added in a normal loading
    private static readonly Hashtable _idTable = new(200, 1.0f);
    private readonly UiaCoreTypesApi.AutomationIdType _type;


    private Guid _guid;


    // All Guids will be empty now since we are not calling UiaLookupId, but we need to keep the Guid
    // constructor and field because VS reflects into it
    internal AutomationIdentifier(UiaCoreTypesApi.AutomationIdType type, int id, string programmaticName)
        : this(type, id, Guid.Empty, programmaticName)
    {
    }

    // Internal so only our own derived classes can actually
    // use this class. (3rd party classes can try deriving,
    // but the internal ctor will prevent instantiation.)
    internal AutomationIdentifier(UiaCoreTypesApi.AutomationIdType type, int id, Guid guid, string programmaticName)
    {
        Debug.Assert(id != 0);
        Id = id;
        _type = type;
        _guid = guid;
        ProgrammaticName = programmaticName;
    }


    public int Id { get; }

    public string ProgrammaticName { get; }

    public int CompareTo(object obj)
    {
        Debug.Assert(obj != null, "Null obj!");
        ArgumentNullException.ThrowIfNull(obj);

        // Ordering allows arrays of references to these to be sorted - though the sort order is undefined.
        Debug.Assert(obj is AutomationIdentifier, "CompareTo called with unexpected type");
        return GetHashCode() - obj.GetHashCode();
    }


    public override bool Equals(object obj)
    {
        return obj == this;
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }


    internal static AutomationIdentifier Register(UiaCoreTypesApi.AutomationIdType type, int id,
        string programmaticName)
    {
        // Keep past behavior, if the id is not supported by the current OS, return null 
        if (!IsIdSupported(type, id)) return null;
        lock (_idTable)
        {
            // See if instance already exists...
            var autoid = (AutomationIdentifier)_idTable[id];
            if (autoid != null) return autoid;

            // If not, create one...
            switch (type)
            {
                case UiaCoreTypesApi.AutomationIdType.Property:
                    autoid = new AutomationProperty(id, programmaticName); break;
                case UiaCoreTypesApi.AutomationIdType.Event: autoid = new AutomationEvent(id, programmaticName); break;
                case UiaCoreTypesApi.AutomationIdType.TextAttribute:
                    autoid = new AutomationTextAttribute(id, programmaticName); break;
                case UiaCoreTypesApi.AutomationIdType.Pattern:
                    autoid = new AutomationPattern(id, programmaticName); break;
                case UiaCoreTypesApi.AutomationIdType.ControlType:
                    autoid = new ControlType(id, programmaticName); break;

                default:
                    Debug.Fail("Invalid type specified for AutomationIdentifier");
                    throw new InvalidOperationException("Invalid type specified for AutomationIdentifier");
            }

            _idTable[id] = autoid;
            return autoid;
        }
    }

    internal static AutomationIdentifier LookupById(UiaCoreTypesApi.AutomationIdType type, int id)
    {
        AutomationIdentifier autoid;
        lock (_idTable)
        {
            autoid = (AutomationIdentifier)_idTable[id];
        }

        if (autoid == null) return null;

        if (autoid._type != type) return null;

        return autoid;
    }


    private static bool IsIdSupported(UiaCoreTypesApi.AutomationIdType type, int id)
    {
        return type switch
        {
            UiaCoreTypesApi.AutomationIdType.Property => IsPropertySupported(id),
            UiaCoreTypesApi.AutomationIdType.Event => IsEventSupported(id),
            UiaCoreTypesApi.AutomationIdType.TextAttribute => IsTextAttributeSupported(id),
            UiaCoreTypesApi.AutomationIdType.Pattern => IsPatternSupported(id),
            UiaCoreTypesApi.AutomationIdType.ControlType => IsControlTypeSupported(id),
            _ => false
        };
    }

    private static bool IsPropertySupported(int id)
    {
        return id >= (int)AutomationIdentifierConstants.FirstProperty
               && id <= (int)AutomationIdentifierConstants.LastSupportedProperty;
    }

    private static bool IsEventSupported(int id)
    {
        return id >= (int)AutomationIdentifierConstants.FirstEvent
               && id <= (int)AutomationIdentifierConstants.LastSupportedEvent;
    }

    private static bool IsPatternSupported(int id)
    {
        return id >= (int)AutomationIdentifierConstants.FirstPattern
               && id <= (int)AutomationIdentifierConstants.LastSupportedPattern;
    }

    private static bool IsTextAttributeSupported(int id)
    {
        return id >= (int)AutomationIdentifierConstants.FirstTextAttribute
               && id <= (int)AutomationIdentifierConstants.LastSupportedTextAttribute;
    }

    private static bool IsControlTypeSupported(int id)
    {
        return id >= (int)AutomationIdentifierConstants.FirstControlType
               && id <= (int)AutomationIdentifierConstants.LastSupportedControlType;
    }
}