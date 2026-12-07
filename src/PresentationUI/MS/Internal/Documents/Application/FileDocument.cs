// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  Extends StreamDocument with CriticalFileTokens for use by FileController
//  FilePresentation and DocumentStream.

using System.IO;

namespace MS.Internal.Documents.Application
{
    internal class FileDocument : StreamDocument<DocumentStream>
{
    #region Constructors
    //--------------------------------------------------------------------------
    // Constructors
    //--------------------------------------------------------------------------

#if DRT
    internal FileDocument(Document dependency)
        : base(dependency) { }
#endif

    public FileDocument(CriticalFileToken fileToken)
        : base(null)
    {
        _sourceToken = fileToken;
    }

    public FileDocument(Stream existing)
        : base(null)
    {
        SourceProxy = DocumentStream.Open(existing);
    }

    #endregion Constructors

    #region Internal Properties
    //--------------------------------------------------------------------------
    // Internal Properties
    //--------------------------------------------------------------------------

    internal CriticalFileToken DestinationToken
    {
        get { return _destinationToken; }
        set { _destinationToken = value; }
    }

    internal CriticalFileToken SourceToken
    {
        get { return _sourceToken; }
    }

    internal bool SwapDestination
    {
        get { return _swapFile; }
        set { _swapFile = value; }
    }

    #endregion Internal Properties

    #region Private Fields
    //--------------------------------------------------------------------------
    // Private Fields
    //--------------------------------------------------------------------------

    private CriticalFileToken _destinationToken;

    private CriticalFileToken _sourceToken;

    private bool _swapFile;
    #endregion Private Fields
}
}
