// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Represents the current UI state of the application.

using System;

namespace MS.Internal.Documents.Application
{
    [Serializable]
    internal struct DocumentApplicationState
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------
        public DocumentApplicationState(double zoom, double horizontalOffset, double verticalOffset,
            int maxPagesAcross)
        {
            // set local values
            _zoom = zoom;
            _horizontalOffset = horizontalOffset;
            _verticalOffset = verticalOffset;
            _maxPagesAcross = maxPagesAcross;
        }

        //------------------------------------------------------
        //
        //  Public Properties
        //
        //------------------------------------------------------

        #region Public Properties

        public double Zoom
        {
            get
            {
                return _zoom;
            }
        }

        public double HorizontalOffset
        {
            get
            {
                return _horizontalOffset;
            }
        }

        public double VerticalOffset
        {
            get
            {
                return _verticalOffset;
            }
        }

        public int MaxPagesAcross
        {
            get
            {
                return _maxPagesAcross;
            }
        }

        #endregion Public Properties

        //------------------------------------------------------
        //
        //  Private Fields
        //
        //------------------------------------------------------

        #region Private Fields
        private double      _zoom;
        private double      _horizontalOffset;
        private double      _verticalOffset;
        private int         _maxPagesAcross;
        #endregion Private Fields
    }

}
