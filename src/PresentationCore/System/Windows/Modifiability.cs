// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Modifiability enum used by LocalizabilityAttribute 
//

#if PBTCOMPILER
namespace MS.Internal.Globalization
#else
namespace System.Windows;
#endif

// Less restrictive value has a higher numeric value
// NOTE: Enum values must be made in sync with the enum parsing logic in 
// Framework/MS/Internal/Globalization/LocalizationComments.cs
#if PBTCOMPILER
internal enum Modifiability
#else
public enum Modifiability
#endif
{
    Unmodifiable = 0,

    Modifiable = 1,

    Inherit = 2
}