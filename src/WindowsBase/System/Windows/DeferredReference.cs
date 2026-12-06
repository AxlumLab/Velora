// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: Proxy object passed to the property system to delay load values.
//

namespace System.Windows;

// Proxy object passed to the property system to delay load values.
//
// The property system will make a GetValue callback (dereferencing the
// reference) inside DependencyProperty.GetValue calls, or before
// coercion callbacks to derived classes.
//
// DeferredReference instances are passed directly to ValidateValue
// callbacks (which always go to the DependencyProperty owner class),
// and also to CoerceValue callbacks on the owner class only.  THEREFORE,
// IT IS CRITICAL THAT WE NEVER ASSIGN A DEFERREDREFERENCE INSTANCE
// TO A NON-INTERNAL CLASS.
internal abstract class DeferredReference
{
    // Deferences a property value on demand.
    internal abstract object GetValue(BaseValueSourceInternal valueSource);

    // Gets the type of the value it represents
    internal abstract Type GetValueType();
}

internal class DeferredMutableDefaultReference : DeferredReference
{
    internal DeferredMutableDefaultReference(PropertyMetadata metadata, DependencyObject d, DependencyProperty dp)
    {
        SourceObject = d;
        SourceProperty = dp;
        SourceMetadata = metadata;
    }


    internal PropertyMetadata SourceMetadata { get; }

    protected DependencyObject SourceObject { get; }

    protected DependencyProperty SourceProperty { get; }


    internal override object GetValue(BaseValueSourceInternal valueSource)
    {
        return SourceMetadata.GetDefaultValue(SourceObject, SourceProperty);
    }

    // Gets the type of the value it represents
    internal override Type GetValueType()
    {
        return SourceProperty.PropertyType;
    }
}