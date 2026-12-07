// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Extends Document with a single member TrancationalPackage.

using System.IO;

namespace MS.Internal.Documents.Application
{
    internal class PackageDocument : Document
{
    #region Constructors
    //--------------------------------------------------------------------------
    // Constructors
    //--------------------------------------------------------------------------

    internal PackageDocument(Document dependency)
        : base(dependency) { }

    #endregion Constructors

    #region Internal Properties
    //--------------------------------------------------------------------------
    // Internal Properties
    //--------------------------------------------------------------------------

    internal override Stream Destination
    {
        get
        {
            Invariant.Assert(Dependency != null);
            return Dependency.Destination;
        }
    }

    internal override Stream Source
    {
        get
        {
            Invariant.Assert(Dependency != null);
            return Dependency.Source;
        }
    }

    internal override Stream Workspace
    {
        get
        {
            Invariant.Assert(Dependency != null);
            return Dependency.Workspace;
        }
    }

    internal TransactionalPackage Package
    {
        get { return _package; }

        set { _package = value; }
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
                Package?.Close();
                Package = null;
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
    private TransactionalPackage _package;
    #endregion Private Fields
}
}
