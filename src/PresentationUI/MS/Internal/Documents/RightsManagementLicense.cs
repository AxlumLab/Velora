// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;

namespace MS.Internal.Documents
{
    internal sealed class RightsManagementLicense
    {
        #region Constructors (none)
        //------------------------------------------------------
        // Constructors (none)
        //------------------------------------------------------

        #endregion Constructors (none)

        #region Internal Methods
        //------------------------------------------------------
        // Internal Methods
        //------------------------------------------------------

        internal void AddPermission(RightsManagementPermissions permission)
        {
            _userRights |= permission;
        }

        internal bool HasPermission(RightsManagementPermissions permission)
        {
            return (((_userRights & permission) == permission) && IsLicenseValid);
        }

        internal RightsManagementPolicy ConvertToPolicy()
        {
            return (RightsManagementPolicy)(_userRights);
        }

        #endregion Internal Methods

        #region Internal Properties
        //------------------------------------------------------
        // Internal Properties
        //------------------------------------------------------

        internal bool IsLicenseValid
        {
            get
            {
                bool valid = true;

                // Check both whether the "valid from" date is in the future or the
                // "valid until" date is in the past.  In either case the license is not
                // valid, and we must return false.

                if ((ValidFrom.CompareTo(DateTime.UtcNow) > 0) ||
                    (ValidUntil.CompareTo(DateTime.UtcNow) < 0))
                {
                    valid = false;
                }

                return valid;
            }
        }

        internal DateTime ValidFrom
        {
            get { return _validFrom; }

            set { _validFrom = value; }
        }

        internal DateTime ValidUntil
        {
            get { return _validUntil; }

            set { _validUntil = value; }
        }

        internal RightsManagementUser LicensedUser
        {
            get { return _user; }

            set { _user = value; }
        }

        internal RightsManagementPermissions LicensePermissions
        {
            get { return _userRights; }

            set { _userRights = value; }
        }

        internal string ReferralInfoName
        {
            get { return _referralInfoName; }

            set { _referralInfoName = value; }
        }

        internal Uri ReferralInfoUri
        {
            get { return _referralInfoUri; }

            set { _referralInfoUri = value; }
        }


        #endregion Internal Properties

        #region Private Fields
        //------------------------------------------------------
        // Private Fields
        //------------------------------------------------------

        private DateTime _validFrom;
        private DateTime _validUntil;
        private RightsManagementUser _user;
        private RightsManagementPermissions _userRights;

        private string _referralInfoName;

        private Uri _referralInfoUri;

        #endregion Private Fields
    }
}
