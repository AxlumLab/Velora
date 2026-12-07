// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Extends Document with a support for StreamProxy versus simply stream.


using System.IO;

namespace MS.Internal.Documents.Application
{
    internal class StreamDocument<T> : Document where T : StreamProxy
{
    #region Constructors
    //--------------------------------------------------------------------------
    // Constructors
    //--------------------------------------------------------------------------

    internal StreamDocument(Document dependency)
        : base(dependency) { }

    #endregion Constructors

    #region Internal Properties
    //--------------------------------------------------------------------------
    // Internal Properties
    //--------------------------------------------------------------------------

    internal override Stream Destination
    {
        get { return _destination; }
    }

    internal T DestinationProxy
    {
        get { return _destination; }
        set { _destination = value; }
    }

    internal override Stream Source
    {
        get { return _source; }
    }

    internal T SourceProxy
    {
        get { return _source; }
        set { _source = value; }
    }

    internal override Stream Workspace
    {
        get { return _workspace; }
    }

    internal T WorkspaceProxy
    {
        get { return _workspace; }
        set { _workspace = value; }
    }

    #endregion Internal Properties

    #region Protected Methods
    //--------------------------------------------------------------------------
    // Protected Methods
    //--------------------------------------------------------------------------

    protected void ReleaseStreams()
    {
        try
        {
            // closing in revers order of creation
            if (DestinationProxy != null)
            {
                if (DestinationProxy == SourceProxy)
                {
                    SourceProxy = null;
                }
                DestinationProxy.Close();
                DestinationProxy = null;
            }
        }
        finally
        {
            try
            {
                    WorkspaceProxy?.Close();
                    WorkspaceProxy = null;
            }
            finally
            {
                    SourceProxy?.Close();
                    SourceProxy = null;
            }
        }
    }

    #endregion Protected Methods

    #region IDisposable Members
    //--------------------------------------------------------------------------
    // IDisposable Members
    //--------------------------------------------------------------------------

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                ReleaseStreams();
            }
        }
        finally
        {
            base.Dispose(true);
        }
    }
    #endregion IDisposable Members

    #region Private Fields
    //--------------------------------------------------------------------------
    // Private Fields
    //--------------------------------------------------------------------------

    private T _destination;
    private T _source;
    private T _workspace;
    #endregion Private Fields
}
}
