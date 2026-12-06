// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     ContentLocatorBase represents an object that identifies a piece of data.  It 
//     can be an ordered list of ContentLocatorParts (in which case its a 
//     ContentLocator) or it can be a set of Locators (in which case its a 
//     ContentLocatorGroup).
//
//     Spec: Simplifying Store Cache Model.doc
//

using System.ComponentModel;
using MS.Internal.Annotations;

namespace System.Windows.Annotations;

public abstract class ContentLocatorBase : INotifyPropertyChanged2, IOwnedObject
{
    internal ContentLocatorBase()
    {
    }


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    bool IOwnedObject.Owned { get; set; }


    public abstract object Clone();


    internal void FireLocatorChanged(string name)
    {
        if (_propertyChanged != null) _propertyChanged(this, new PropertyChangedEventArgs(name));
    }

    internal abstract ContentLocatorBase Merge(ContentLocatorBase other);

    private event PropertyChangedEventHandler _propertyChanged;
}