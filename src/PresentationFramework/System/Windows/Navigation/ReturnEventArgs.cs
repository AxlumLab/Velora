// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//              ReturnEventArgs is a generic flavor of EventArgs, 
//              that enable setting, getting a typed value that's 
//              passed between Pagefunctions. 
//

namespace System.Windows.Navigation;

public class ReturnEventArgs<T> : EventArgs
{
    public ReturnEventArgs()
    {
    }

    public ReturnEventArgs(T result)
    {
        Result = result;
    }


    public T Result { get; set; }
}