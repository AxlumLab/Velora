// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//

namespace System.Windows.Controls;

public class TextChange
{
    internal TextChange()
    {
    }


    public int Offset { get; internal set; }

    public int AddedLength { get; internal set; }

    public int RemovedLength { get; internal set; }
}