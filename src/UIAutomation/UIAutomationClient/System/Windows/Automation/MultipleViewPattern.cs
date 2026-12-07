// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Client-side wrapper for MultipleView Pattern

using MS.Internal.Automation;

namespace System.Windows.Automation
{
#if (INTERNAL_COMPILE)
    internal class MultipleViewPattern: BasePattern
#else
    public class MultipleViewPattern: BasePattern
#endif
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------

        #region Constructors

        private MultipleViewPattern(AutomationElement el, SafePatternHandle hPattern, bool cached)
            : base(el, hPattern)
        {
            _hPattern = hPattern;
            _cached = cached;
        }

        #endregion Constructors


        //------------------------------------------------------
        //
        //  Public Constants / Readonly Fields
        //
        //------------------------------------------------------

        #region Public Constants and Readonly Fields

        public static readonly AutomationPattern Pattern = MultipleViewPatternIdentifiers.Pattern;

        public static readonly AutomationProperty CurrentViewProperty = MultipleViewPatternIdentifiers.CurrentViewProperty;

        public static readonly AutomationProperty SupportedViewsProperty = MultipleViewPatternIdentifiers.SupportedViewsProperty;

        #endregion Public Constants and Readonly Fields


        //------------------------------------------------------
        //
        //  Public Methods
        //
        //------------------------------------------------------

        #region Public Methods

        public string GetViewName( int viewId )
        {
            return UiaCoreApi.MultipleViewPattern_GetViewName(_hPattern, viewId);
        }

        public void SetCurrentView( int viewId )
        {
            UiaCoreApi.MultipleViewPattern_SetCurrentView(_hPattern, viewId);
        }
        #endregion Public Methods


        //------------------------------------------------------
        //
        //  Public Properties
        //
        //------------------------------------------------------

        #region Public Properties
        public MultipleViewPatternInformation Cached
        {
            get
            {
                Misc.ValidateCached(_cached);
                return new MultipleViewPatternInformation(_el, true);
            }
        }

        public MultipleViewPatternInformation Current
        {
            get
            {
                Misc.ValidateCurrent(_hPattern);
                return new MultipleViewPatternInformation(_el, false);
            }
        }

        #endregion Public Properties


        //------------------------------------------------------
        //
        //  Internal Methods
        //
        //------------------------------------------------------

        #region Internal Methods

        internal static object Wrap(AutomationElement el, SafePatternHandle hPattern, bool cached)
        {
            return new MultipleViewPattern(el, hPattern, cached);
        }

        #endregion Internal Methods


        //------------------------------------------------------
        //
        //  Private Fields
        //
        //------------------------------------------------------

        #region Private Fields

        private SafePatternHandle _hPattern;
        private bool _cached;

        #endregion Private Fields


        //------------------------------------------------------
        //
        //  Nested Classes
        //
        //------------------------------------------------------

        #region Nested Classes

        public struct MultipleViewPatternInformation
        {
            //------------------------------------------------------
            //
            //  Constructors
            //
            //------------------------------------------------------

            #region Constructors

            internal MultipleViewPatternInformation(AutomationElement el, bool useCache)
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

            public int CurrentView
            {
                get
                {
                    return (int)_el.GetPatternPropertyValue(CurrentViewProperty, _useCache);
                }
            }

            public int [] GetSupportedViews()
            {
                return (int [])_el.GetPatternPropertyValue(SupportedViewsProperty, _useCache);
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
