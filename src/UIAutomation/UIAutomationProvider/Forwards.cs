// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// This file specifies type-forwarding attributes, used by both the
// real assembly and the reference assembly.
//

using System.Runtime.CompilerServices;
using System.Windows.Automation.Provider;

[assembly: TypeForwardedTo(typeof(IRawElementProviderSimple))]
[assembly: TypeForwardedTo(typeof(ITextRangeProvider))]
[assembly: TypeForwardedTo(typeof(ProviderOptions))]