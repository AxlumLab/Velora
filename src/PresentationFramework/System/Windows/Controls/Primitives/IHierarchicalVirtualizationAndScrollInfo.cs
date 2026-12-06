// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: IHierarchicalVirtualizationAndScrollInfo interface
//

namespace System.Windows.Controls.Primitives;

public interface IHierarchicalVirtualizationAndScrollInfo
{
    HierarchicalVirtualizationConstraints Constraints { get; set; }

    HierarchicalVirtualizationHeaderDesiredSizes HeaderDesiredSizes { get; }

    HierarchicalVirtualizationItemDesiredSizes ItemDesiredSizes { get; set; }

    Panel ItemsHost { get; }

    bool MustDisableVirtualization { get; set; }

    bool InBackgroundLayout { get; set; }
}