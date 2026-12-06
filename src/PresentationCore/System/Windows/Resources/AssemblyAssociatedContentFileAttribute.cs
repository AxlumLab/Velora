// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//      Attribute definition for loose content files
//
//              
//

namespace System.Windows.Resources;

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class AssemblyAssociatedContentFileAttribute : Attribute
{
    public AssemblyAssociatedContentFileAttribute(string relativeContentFilePath)
    {
        RelativeContentFilePath = relativeContentFilePath;
    }

    public string RelativeContentFilePath { get; }
}