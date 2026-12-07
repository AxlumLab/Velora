// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Read-only collection of AutomationElements - effectively a
// wrapper for Array

using System.Collections;

namespace System.Windows.Automation
{
#if (INTERNAL_COMPILE)
    internal class AutomationElementCollection: ICollection
#else
    public class AutomationElementCollection: ICollection
#endif
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------

        #region Constructors

        internal AutomationElementCollection(AutomationElement[] elements)
        {
            _elements = elements;
        }

        #endregion Constructors


        //------------------------------------------------------
        //
        //  Public Properties
        //
        //------------------------------------------------------

        #region Public Properties

        public AutomationElement this[int index]
        {
            get
            {
                return _elements[ index ];
            }
        }

        #endregion Public Properties



        //------------------------------------------------------
        //
        //  Interface ICollection
        //
        //------------------------------------------------------

        #region Interface ICollection

        public virtual void CopyTo( Array array, int index )
        {
            _elements.CopyTo( array, index );
        }

        public void CopyTo(AutomationElement[] array, int index)
        {
            ((ICollection)this).CopyTo(array, index);
        }

        public int Count
        {
            get
            {
                return _elements.Length;
            }
        }

        public virtual Object SyncRoot
        {
            get
            {
                // Don't return _elements.SyncRoot, since that may leak a reference to the array,
                // allowing it to be modified.
                return this;
            }
        }

        public virtual bool IsSynchronized
        {
            get
            {
                return false;
            }
        }

        public IEnumerator GetEnumerator()
        {
            return _elements.GetEnumerator();
        }

        #endregion Interface ICollection


        //------------------------------------------------------
        //
        //  Private Fields
        //
        //------------------------------------------------------

        #region Private Fields

        private AutomationElement[] _elements;

        #endregion Private Fields
    }
}
