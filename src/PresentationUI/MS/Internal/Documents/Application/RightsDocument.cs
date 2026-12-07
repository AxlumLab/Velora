// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.IO.Packaging;

namespace MS.Internal.Documents.Application
{
    internal class RightsDocument : StreamDocument<StreamProxy>
{
    #region Constructors
    //--------------------------------------------------------------------------
    // Constructors
    //--------------------------------------------------------------------------

    internal RightsDocument(Document dependency)
        : base(dependency) { }
    #endregion Constructors

    #region Internal Methods
    //--------------------------------------------------------------------------
    // Internal Methods
    //--------------------------------------------------------------------------

    internal bool IsDestinationProtected()
    {
        if (DestinationPackage != null)
        {
            return true;
        }

        Stream destinationStream = this.Dependency.Destination;

        return EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(
                destinationStream);
    }

    internal bool IsSourceProtected()
    {
        if (SourcePackage != null)
        {
            return true;
        }

        Stream sourceStream = this.Dependency.Source;

        return EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(
                sourceStream);
    }
    #endregion Internal Methods

    #region Internal Properties
    //--------------------------------------------------------------------------
    // Internal Properties
    //--------------------------------------------------------------------------

    internal EncryptedPackageEnvelope DestinationPackage
    {
        get { return _destination; }

        set { _destination = value; }
    }

    internal EncryptedPackageEnvelope SourcePackage
    {
        get { return _source; }

        set { _source = value; }
    }

    internal EncryptedPackageEnvelope WorkspacePackage
    {
        get { return _workspace; }

        set { _workspace = value; }
    }
    #endregion Internal Properties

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
                // our base is StreamDocument, as these packages support
                // the stream we want our base to release them first
                ReleaseStreams();

                // The only code that actually requires this assert are the
                // calls to Close. Regardless I've put the assert around the
                // whole block since the rest of the code under it is almost
                // all just checking packages for null or setting them to null.
                // This is much cleaner than having three separate asserts (and
                // three more try/finally blocks) for each Close call.
                try
                {
                    if (DestinationPackage != null)
                    {
                        if (DestinationPackage == SourcePackage)
                        {
                            SourcePackage = null;
                        }
                        DestinationPackage.Close();
                        DestinationPackage = null;
                    }
                }
                finally
                {
                    try
                    {
                        WorkspacePackage?.Close();
                        WorkspacePackage = null;
                    }
                    finally
                    {
                        SourcePackage?.Close();
                        SourcePackage = null;
                    }
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }
    #endregion IDisposable Members

    #region Private Fields
    //--------------------------------------------------------------------------
    // Private Fields
    //--------------------------------------------------------------------------

    private EncryptedPackageEnvelope _source;

    private EncryptedPackageEnvelope _workspace;

    private EncryptedPackageEnvelope _destination;
    #endregion Private Fields
}
}
