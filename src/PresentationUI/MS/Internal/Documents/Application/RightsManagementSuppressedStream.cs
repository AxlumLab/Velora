// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Implements the Decorator pattern from Design Patterns for Stream

using System;
using System.IO;

using SR = System.Windows.TrustUI.SR;

namespace MS.Internal.Documents.Application
{

    internal sealed class RightsManagementSuppressedStream : StreamProxy
{
    #region Constructors
    //--------------------------------------------------------------------------
    // Constructors
    //--------------------------------------------------------------------------

    internal RightsManagementSuppressedStream(Stream targetOfProxy, bool isWriteAllowed)
        : base(targetOfProxy, true)
    {
        _allowWrite = isWriteAllowed;
    }

    #endregion Constructors

    #region Stream Overrides
    //--------------------------------------------------------------------------
    // Stream Overrides
    //--------------------------------------------------------------------------

    public override bool CanRead
    {
        get
        {
            return base.CanRead;
        }
    }

    public override bool CanWrite
    {
        get
        {
            if (!AllowWrite)
            {
                return false;
            }

            return base.CanWrite;
        }
    }

    public override void Close()
    {
        base.Close();
    }

    public override void Flush()
    {
        base.Flush();
    }

    public override long Length
    {
        get
        {
            return base.Length;
        }
    }

    public override long Position
    {
        get
        {
            return base.Position;
        }

        set
        {
            base.Position = value;
        }
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        return base.Read(buffer, offset, count);
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        return base.Seek(offset, origin);
    }

    public override void SetLength(long value)
    {
        ThrowIfReadOnly();

        base.SetLength(value);
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        ThrowIfReadOnly();

        base.Write(buffer, offset, count);
    }

    #endregion Stream Overrides

    #region Private Methods
    //--------------------------------------------------------------------------
    // Private Methods
    //--------------------------------------------------------------------------

    private void ThrowIfReadOnly()
    {
        if (!AllowWrite)
        {
            throw new InvalidOperationException(
                SR.RightsManagementExceptionNoRightsForOperation);
        }
    }

    #endregion Private Methods

    #region Private Properties
    //--------------------------------------------------------------------------
    // Private Properties
    //--------------------------------------------------------------------------

    private bool AllowWrite
    {
        get
        {
            return _allowWrite;
        }
    }

    #endregion Private Properties

    #region Private Fields
    //--------------------------------------------------------------------------
    // Private Fields
    //--------------------------------------------------------------------------

    private bool _allowWrite;

    #endregion Private Fields
}
}
