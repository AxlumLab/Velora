// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Client-side wrapper for Table Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation
{
#if (INTERNAL_COMPILE)
    internal class TablePattern: GridPattern
#else
    public class TablePattern: GridPattern
#endif
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------

        #region Constructors

        private TablePattern(AutomationElement el, SafePatternHandle hPattern, bool cached)
            : base(el, hPattern, cached)
        {
            // Done
        }

        #endregion Constructors


        //------------------------------------------------------
        //
        //  Public Constants / Readonly Fields
        //
        //------------------------------------------------------

        #region Public Constants and Readonly Fields

        public static new readonly AutomationPattern Pattern = TablePatternIdentifiers.Pattern;

        public static readonly AutomationProperty RowHeadersProperty = TablePatternIdentifiers.RowHeadersProperty;

        public static readonly AutomationProperty ColumnHeadersProperty = TablePatternIdentifiers.ColumnHeadersProperty;

        public static readonly AutomationProperty RowOrColumnMajorProperty = TablePatternIdentifiers.RowOrColumnMajorProperty;

        #endregion Public Constants and Readonly Fields


        //------------------------------------------------------
        //
        //  Public Properties
        //
        //------------------------------------------------------

        #region Public Properties

        public new TablePatternInformation Cached
        {
            get
            {
                Misc.ValidateCached(_cached);
                return new TablePatternInformation(_el, true);
            }
        }

        public new TablePatternInformation Current
        {
            get
            {
                Misc.ValidateCurrent(_hPattern);
                return new TablePatternInformation(_el, false);
            }
        }

        #endregion Public Properties


        //------------------------------------------------------
        //
        //  Internal Methods
        //
        //------------------------------------------------------

        #region Internal Methods

        internal static new object Wrap(AutomationElement el, SafePatternHandle hPattern, bool cached)
        {
            return new TablePattern(el, hPattern, cached);
        }

        #endregion Internal Methods


        //------------------------------------------------------
        //
        //  Private Fields
        //
        //------------------------------------------------------

        #region Private Fields

        // No new fields needed here - we use those inherited from base class

        #endregion Private Fields


        //------------------------------------------------------
        //
        //  Nested Classes
        //
        //------------------------------------------------------

        #region Nested Classes

        public struct TablePatternInformation
        {
            //------------------------------------------------------
            //
            //  Constructors
            //
            //------------------------------------------------------

            #region Constructors

            internal TablePatternInformation(AutomationElement el, bool useCache)
            {
                _el = el;
                _useCache = useCache;
            }

            #endregion Constructors


            //------------------------------------------------------
            //
            //  Public Properties
            //
            //------------------------------------------------------

            #region Public Properties

            public AutomationElement[] GetRowHeaders()
            {
                return (AutomationElement[])_el.GetPatternPropertyValue(RowHeadersProperty, _useCache);
            }

            public AutomationElement[] GetColumnHeaders()
            {
                return (AutomationElement[])_el.GetPatternPropertyValue(ColumnHeadersProperty, _useCache);
            }

            public int RowCount
            {
                get
                {
                    return (int)_el.GetPatternPropertyValue(RowCountProperty, _useCache);
                }
            }

            public int ColumnCount
            {
                get
                {
                    return (int)_el.GetPatternPropertyValue(ColumnCountProperty, _useCache);
                }
            }

            public RowOrColumnMajor RowOrColumnMajor
            {
                get
                {
                    return (RowOrColumnMajor)_el.GetPatternPropertyValue(RowOrColumnMajorProperty, _useCache);
                }
            }

            #endregion Public Properties

            //------------------------------------------------------
            //
            //  Private Fields
            //
            //------------------------------------------------------

            #region Private Fields

            private AutomationElement _el; // AutomationElement that contains the cache or live reference
            private bool _useCache; // true to use cache, false to use live reference to get current values

            #endregion Private Fields
        }
        #endregion Nested Classes
    }
}
