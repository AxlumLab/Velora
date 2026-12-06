// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Documents;

//
// Description: Proxy object passed to the property system to delay load
//              TextProperty values.
//

namespace System.Windows.Controls;

// Proxy object passed to the property system to delay load TextProperty
// values.
internal class DeferredRunTextReference : DeferredReference
{
    // Run mapped to this object.
    private readonly Run _run;


    internal DeferredRunTextReference(Run run)
    {
        _run = run;
    }


    // Does the real work to calculate the current TextProperty value.
    internal override object GetValue(BaseValueSourceInternal valueSource)
    {
        return TextRangeBase.GetTextInternal(_run.ContentStart, _run.ContentEnd);
    }

    // Gets the type of the value it represents
    internal override Type GetValueType()
    {
        return typeof(string);
    }
}