// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: TextServicesProperty implementation.
//

using MS.Win32;
namespace System.Windows.Documents;

internal class TextServicesProperty
{
    private readonly TextStore _textstore;


    private TextServicesPropertyRanges _propertyRanges;


    internal TextServicesProperty(TextStore textstore)
    {
        _textstore = textstore;
    }


    internal void OnEndEdit(
        UnsafeNativeMethods.ITfContext context,
        int ecReadOnly,
        UnsafeNativeMethods.ITfEditRecord editRecord)
    {
        _propertyRanges ??= new TextServicesDisplayAttributePropertyRanges(_textstore);

        _propertyRanges.OnEndEdit(context, ecReadOnly, editRecord);
    }

    // Callback from TextStore.OnLayoutUpdated.
    // Updates composition display attribute adorner on-screen location.
    internal void OnLayoutUpdated()
    {
        var displayAttributes = _propertyRanges as TextServicesDisplayAttributePropertyRanges;

        displayAttributes?.OnLayoutUpdated();
    }
}