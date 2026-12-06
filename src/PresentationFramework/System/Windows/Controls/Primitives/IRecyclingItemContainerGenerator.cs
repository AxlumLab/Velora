// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: IRecyclingItemContainerGenerator interface
//
// Spec: Item Container Recycling Spec.docx
//

namespace System.Windows.Controls.Primitives;

public interface IRecyclingItemContainerGenerator : IItemContainerGenerator
{
    void Recycle(GeneratorPosition position, int count);
}