// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


    Abstract:
        This file contains the definition  and implementation
        for the XpsPartBase class.  This class is the base
        class for all pieces that represent main parts in a
        Xps package such as fixed documents, fixed pages,
        resources, etc.


--*/
namespace System.Windows.Xps.Packaging
{
    public abstract class XpsPartBase
    {
        #region Constructors

        internal
        XpsPartBase(
            XpsManager    xpsManager
            )
        {
            ArgumentNullException.ThrowIfNull(xpsManager);

            _xpsManager = xpsManager;
        }

        #endregion Constructors

        #region Public properties

        public Uri Uri
        {
            get
            {
                return _uri;
            }
            set
            {
                _uri = value;
            }
        }

        #endregion Public properties

        #region Public methods

        internal
        virtual
        void
        CommitInternal(
            )
        {
            if (null != _xpsManager)
            {
                _xpsManager = null;
            }
        }

        #endregion Public methods

        #region Internal properties

        internal XpsManager CurrentXpsManager
        {
            get
            {
                return _xpsManager;
            }
        }

        #endregion Internal properties

        #region Private data

        private XpsManager _xpsManager;
        private Uri _uri;

        #endregion Private data
    }
}
