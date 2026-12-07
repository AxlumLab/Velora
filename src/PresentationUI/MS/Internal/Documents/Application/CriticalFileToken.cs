// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//  The CriticalFileToken class ensures file represented is the one the
//  user has authorized us to manipulate.

using System;

namespace MS.Internal.Documents.Application
{
    internal sealed class CriticalFileToken
{
    #region Constructors
    //--------------------------------------------------------------------------
    // Constructors
    //--------------------------------------------------------------------------

    internal CriticalFileToken(Uri location)
    {
        _location = location;
    }
    #endregion Constructors

    #region Object Members
    //--------------------------------------------------------------------------
    // Object Members
    //--------------------------------------------------------------------------

    public static bool operator ==(CriticalFileToken a, CriticalFileToken b)
    {
        bool result = false;

        if (((object)a) == null)
        {
            if (((object)b) == null)
            {
                result = true;
            }
        }
        else
        {
            if (((object)b) != null)
            {
                result = a._location.ToString().Equals(
                b._location.ToString(),
                StringComparison.OrdinalIgnoreCase);
            }
        }
        return result;
    }

    public static bool operator !=(CriticalFileToken a, CriticalFileToken b)
    {

        return !(a==b);
    }

    public override bool Equals(object obj)
    {
        return (this == (obj as CriticalFileToken));
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }
    #endregion Object Members

    #region Internal Properties
    //--------------------------------------------------------------------------
    // Internal Properties
    //--------------------------------------------------------------------------

    internal Uri Location
    {
        get
        {
            return _location;
        }
    }
    #endregion Internal Properties

    #region Private Fields
    //--------------------------------------------------------------------------
    // Private Fields
    //--------------------------------------------------------------------------

    private Uri _location;
    #endregion Private Fields
}
}
