// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      An abstract clipboard data class
//
// Features:
//


using System.Windows;

namespace MS.Internal.Ink;

internal abstract class ClipboardData
{
    internal bool CopyToDataObject(IDataObject dataObject)
    {
        // Check if the data can be copied
        if (CanCopy())
        {
            // Do copy.
            DoCopy(dataObject);
            return true;
        }

        return false;
    }

    internal void PasteFromDataObject(IDataObject dataObject)
    {
        // Check if we can paste.
        if (CanPaste(dataObject))
            // Do Paste.
            DoPaste(dataObject);
    }

    internal abstract bool CanPaste(IDataObject dataObject);


    // Those are the abstract methods which need to be implemented in the derived classes.
    protected abstract bool CanCopy();
    protected abstract void DoCopy(IDataObject dataObject);
    protected abstract void DoPaste(IDataObject dataObject);
}