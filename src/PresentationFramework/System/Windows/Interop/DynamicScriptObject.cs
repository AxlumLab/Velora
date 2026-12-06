// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:  
//      Enables scripting support against the HTML DOM for XBAPs using the DLR
//      dynamic feature, as available through the dynamic keyword in C# 4.0 and
//      also supported in Visual Basic. Deprecated as XBAP is not supported.
//

using System.Dynamic;

namespace System.Windows.Interop;

public sealed class DynamicScriptObject : DynamicObject
{
    internal DynamicScriptObject()
    {
    }

    public override bool TryInvokeMember(InvokeMemberBinder binder, object[] args, out object result)
    {
        result = null;

        return false;
    }

    public override bool TryGetMember(GetMemberBinder binder, out object result)
    {
        result = null;

        return false;
    }

    public override bool TrySetMember(SetMemberBinder binder, object value)
    {
        return false;
    }

    public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object result)
    {
        result = null;

        return false;
    }

    public override bool TrySetIndex(SetIndexBinder binder, object[] indexes, object value)
    {
        return false;
    }

    public override bool TryInvoke(InvokeBinder binder, object[] args, out object result)
    {
        result = null;

        return false;
    }

    public override string ToString()
    {
        return null;
    }
}