// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Defines the interface for participating in a ChainOfResponsibility.

namespace MS.Internal.Documents.Application
{
internal interface IChainOfResponsibiltyNode<T>
{
    bool IsResponsible(T subject);
}
}
