// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: DataObject.Copying event arguments
//

namespace System.Windows;

public sealed class DataObjectCopyingEventArgs : DataObjectEventArgs
{
    public DataObjectCopyingEventArgs(IDataObject dataObject, bool isDragDrop) //
        : base(Windows.DataObject.CopyingEvent, isDragDrop)
    {
        ArgumentNullException.ThrowIfNull(dataObject);

        DataObject = dataObject;
    }


    public IDataObject DataObject { get; }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (DataObjectCopyingEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

public delegate void DataObjectCopyingEventHandler(object sender, DataObjectCopyingEventArgs e);