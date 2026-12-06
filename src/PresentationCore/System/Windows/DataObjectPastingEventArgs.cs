// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows;

public sealed class DataObjectPastingEventArgs : DataObjectEventArgs
{
    private IDataObject _dataObject;

    private string _formatToApply;


    public DataObjectPastingEventArgs(IDataObject dataObject, bool isDragDrop, string formatToApply) //
        : base(Windows.DataObject.PastingEvent, isDragDrop)
    {
        ArgumentNullException.ThrowIfNull(dataObject);

        ArgumentNullException.ThrowIfNull(formatToApply);

        if (formatToApply == string.Empty) throw new ArgumentException(SR.DataObject_EmptyFormatNotAllowed);

        if (!dataObject.GetDataPresent(formatToApply))
            throw new ArgumentException(SR.Format(SR.DataObject_DataFormatNotPresentOnDataObject, formatToApply));

        SourceDataObject = dataObject;
        _dataObject = dataObject;
        _formatToApply = formatToApply;
    }


    public IDataObject SourceDataObject { get; }

    public IDataObject DataObject
    {
        get => _dataObject;

        set
        {
            string[] availableFormats;

            ArgumentNullException.ThrowIfNull(value);

            availableFormats = value.GetFormats(false);
            if (availableFormats == null || availableFormats.Length == 0)
                throw new ArgumentException(SR.DataObject_DataObjectMustHaveAtLeastOneFormat);

            _dataObject = value;
            _formatToApply = availableFormats[0];
        }
    }

    public string FormatToApply
    {
        get => _formatToApply;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (!_dataObject.GetDataPresent(value))
                throw new ArgumentException(SR.Format(SR.DataObject_DataFormatNotPresentOnDataObject, value));

            _formatToApply = value;
        }
    }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (DataObjectPastingEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}

public delegate void DataObjectPastingEventHandler(object sender, DataObjectPastingEventArgs e);