// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Structure changed event args class
//
//  
//

using System.Runtime.InteropServices;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal delegate void StructureChangedEventHandler(object sender, StructureChangedEventArgs e);
#else
public delegate void StructureChangedEventHandler(object sender, StructureChangedEventArgs e);
#endif

[ComVisible(true)]
[Guid("e4cfef41-071d-472c-a65c-c14f59ea81eb")]
#if INTERNAL_COMPILE
internal enum StructureChangeType
#else
public enum StructureChangeType
#endif
{
    ChildAdded,
    ChildRemoved,
    ChildrenInvalidated,
    ChildrenBulkAdded,
    ChildrenBulkRemoved,
    ChildrenReordered
}

#if INTERNAL_COMPILE
internal sealed class StructureChangedEventArgs : AutomationEventArgs
#else
public sealed class StructureChangedEventArgs : AutomationEventArgs
#endif
{
    private readonly int[] _runtimeID;


    public StructureChangedEventArgs(StructureChangeType structureChangeType, int[] runtimeId)
        : base(AutomationElementIdentifiers.StructureChangedEvent)
    {
        ArgumentNullException.ThrowIfNull(runtimeId);
        StructureChangeType = structureChangeType;
        _runtimeID = (int[])runtimeId.Clone();
    }

    public StructureChangeType StructureChangeType { get; }


    public int[] GetRuntimeId()
    {
        return (int[])_runtimeID.Clone();
    }
}