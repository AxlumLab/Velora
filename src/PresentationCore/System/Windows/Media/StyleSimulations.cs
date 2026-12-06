// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//+-----------------------------------------------------------------------
//
//
//
//  Contents:  StyleSimulations declaration
//
//

namespace System.Windows.Media;

// Compatibility warning:
/************************/
// This enum has a mirror enum Cpp\DWriteWrapper\FontSimulation.h
// If any changes happens to StyleSimulations they should be reflected
// in FontSimulation.h

[Flags]
public enum StyleSimulations
{
    None = 0,
    BoldSimulation = 1,
    ItalicSimulation = 2,
    BoldItalicSimulation = BoldSimulation | ItalicSimulation
}