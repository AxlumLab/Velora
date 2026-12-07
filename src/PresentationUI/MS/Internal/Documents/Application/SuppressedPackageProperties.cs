// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  Responsible for suppressing the Assert for unmanaged code permission and
//  replacing it with SecurityCritical attribute.

using System;
using System.IO.Packaging;

namespace MS.Internal.Documents.Application
{

    internal class SuppressedProperties : PackageProperties
{
    #region Constructors
    //--------------------------------------------------------------------------
    //  Constructors
    //--------------------------------------------------------------------------

    internal SuppressedProperties(EncryptedPackageEnvelope envelope)
    {
        _target = envelope.PackageProperties;
    }
    #endregion Constructors

    #region Public Properties
    //--------------------------------------------------------------------------
    //  Public Properties
    //--------------------------------------------------------------------------

    #region SummaryInformation properties

    public override string Title
    {

        get
        {
             return _target.Title;
        }

        set
        {
             _target.Title = value;
        }
    }

    public override string Subject
    {

        get
        {
            return _target.Subject;
        }

        set
        {
            _target.Subject = value;
        }
    }

    public override string Creator
    {

        get
        {
            return _target.Creator;
        }

        set
        {
            _target.Creator = value;
        }
    }

    public override string Keywords
    {

        get
        {
            return _target.Keywords;
        }

        set
        {
            _target.Keywords = value;
        }
    }

    public override string Description
    {

        get
        {
            return _target.Description;
        }

        set
        {
             _target.Description = value;
        }
    }

    public override string LastModifiedBy
    {

        get
        {
            return _target.LastModifiedBy;
        }

        set
        {
            _target.LastModifiedBy = value;
        }
    }

    public override string Revision
    {

        get
        {
            return _target.Revision;
        }

        set
        {
            _target.Revision = value;
        }
    }

    public override Nullable<DateTime> LastPrinted
    {

        get
        {
            return _target.LastPrinted;
        }

        set
        {
            _target.LastPrinted = value;
        }
    }

    public override Nullable<DateTime> Created
    {

        get
        {
            return _target.Created;
        }

        set
        {
            _target.Created = value;
        }
    }

    public override Nullable<DateTime> Modified
    {

        get
        {
            return _target.Modified;
        }

        set
        {
            _target.Modified = value;
        }
    }
    #endregion SummaryInformation properties

    #region DocumentSummaryInformation properties

    public override string Category
    {

        get
        {
            return _target.Category;
        }

        set
        {
            _target.Category = value;
        }    }

    public override string Identifier
    {

        get
        {
             return _target.Identifier;
        }

        set
        {
            _target.Identifier = value;
        }
    }

    public override string ContentType
    {

        get
        {
            return _target.ContentType;
        }

        set
        {
            _target.ContentType = value;
        }
    }

    public override string Language
    {

        get
        {
            return _target.Language;
        }

        set
        {
            _target.Language = value;
        }
    }

    public override string Version
    {

        get
        {
            return _target.Version;
        }

        set
        {
            _target.Version = value;
        }
    }

    public override string ContentStatus
    {

        get
        {
            return _target.ContentStatus;
        }

        set
        {
             _target.ContentStatus = value;
        }
    }

    #endregion DocumentSummaryInformation properties
    #endregion Public Properties

    #region IDisposable
    //--------------------------------------------------------------------------
    //  IDisposable Methods
    //--------------------------------------------------------------------------

    protected override void
    Dispose(
        bool disposing
        )
    {
        try
        {
            base.Dispose(true);
        }
        finally
        {
            _target.Dispose();
        }
    }

    #endregion IDisposable

    private PackageProperties _target;
}
}
