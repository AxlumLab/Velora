// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public sealed class DataObjectSettingDataEventArgs : DataObjectEventArgs
{
    public DataObjectSettingDataEventArgs(IDataObject dataObject, string format) //
        : base(Windows.DataObject.SettingDataEvent, false)
    {
        ArgumentNullException.ThrowIfNull(dataObject);

        ArgumentNullException.ThrowIfNull(format);

        DataObject = dataObject;
        Format = format;
    }


    public IDataObject DataObject { get; }

    public string Format { get; }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (DataObjectSettingDataEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

public delegate void DataObjectSettingDataEventHandler(object sender, DataObjectSettingDataEventArgs e);