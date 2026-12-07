// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Defines the interface for participating in a ChainOfDependencies.

namespace MS.Internal.Documents.Application
{
internal interface IChainOfDependenciesNode<T>
{
    T Dependency
    {
        get;
    }
}
}
