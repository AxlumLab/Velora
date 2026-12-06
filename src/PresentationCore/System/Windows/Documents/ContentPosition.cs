// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
//
// Description: Represents a certain content's position. This position is 
//              content specific. 
//
//

namespace System.Windows.Documents;

public abstract class ContentPosition
{
    public static readonly ContentPosition Missing = new MissingContentPosition();


    private class MissingContentPosition : ContentPosition
    {
    }
}