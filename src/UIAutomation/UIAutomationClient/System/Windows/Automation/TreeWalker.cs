// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: TreeWalker class, allows client to walk custom views of
//              UIAutomation tree.

using System.Windows.Automation.Provider;

namespace System.Windows.Automation
{
#if (INTERNAL_COMPILE)
    internal sealed class TreeWalker
#else
    public sealed class TreeWalker
#endif
    {
        //------------------------------------------------------
        //
        //  Constructors
        //
        //------------------------------------------------------

        #region Constructors

        public TreeWalker(Condition condition)
        {
            ArgumentNullException.ThrowIfNull(condition);
            _condition = condition;
        }

        #endregion Constructors


        //------------------------------------------------------
        //
        //  Public Constants / Readonly Fields
        //
        //------------------------------------------------------

        #region Public Constants and Readonly Fields

        public static readonly TreeWalker RawViewWalker = new TreeWalker(Automation.RawViewCondition);

        public static readonly TreeWalker ControlViewWalker = new TreeWalker(Automation.ControlViewCondition);

        public static readonly TreeWalker ContentViewWalker = new TreeWalker(Automation.ContentViewCondition);

        #endregion Public Constants and Readonly Fields


        //------------------------------------------------------
        //
        //  Public Methods
        //
        //------------------------------------------------------

        #region Public Methods

        public AutomationElement GetParent(AutomationElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return element.Navigate(NavigateDirection.Parent, _condition, null);
        }

        public AutomationElement GetFirstChild(AutomationElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return element.Navigate(NavigateDirection.FirstChild, _condition, null);
        }

        public AutomationElement GetLastChild(AutomationElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return element.Navigate(NavigateDirection.LastChild, _condition, null);
        }

        public AutomationElement GetNextSibling(AutomationElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return element.Navigate(NavigateDirection.NextSibling, _condition, null);
        }

        public AutomationElement GetPreviousSibling(AutomationElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return element.Navigate(NavigateDirection.PreviousSibling, _condition, null);
        }

        public AutomationElement Normalize(AutomationElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return element.Normalize(_condition, null);
        }


        public AutomationElement GetParent(AutomationElement element, CacheRequest request)
        {
            ArgumentNullException.ThrowIfNull(element);
            ArgumentNullException.ThrowIfNull(request);
            return element.Navigate(NavigateDirection.Parent, _condition, request);
        }

        public AutomationElement GetFirstChild(AutomationElement element, CacheRequest request)
        {
            ArgumentNullException.ThrowIfNull(element);
            ArgumentNullException.ThrowIfNull(request);
            return element.Navigate(NavigateDirection.FirstChild, _condition, request);
        }

        public AutomationElement GetLastChild(AutomationElement element, CacheRequest request)
        {
            ArgumentNullException.ThrowIfNull(element);
            ArgumentNullException.ThrowIfNull(request);
            return element.Navigate(NavigateDirection.LastChild, _condition, request);
        }

        public AutomationElement GetNextSibling(AutomationElement element, CacheRequest request)
        {
            ArgumentNullException.ThrowIfNull(element);
            ArgumentNullException.ThrowIfNull(request);
            return element.Navigate(NavigateDirection.NextSibling, _condition, request);
        }

        public AutomationElement GetPreviousSibling(AutomationElement element, CacheRequest request)
        {
            ArgumentNullException.ThrowIfNull(element);
            ArgumentNullException.ThrowIfNull(request);
            return element.Navigate(NavigateDirection.PreviousSibling, _condition, request);
        }

        public AutomationElement Normalize(AutomationElement element, CacheRequest request)
        {
            ArgumentNullException.ThrowIfNull(element);
            ArgumentNullException.ThrowIfNull(request);
            return element.Normalize(_condition, request);
        }

        #endregion Public Methods


        //------------------------------------------------------
        //
        //  Public Properties
        //
        //------------------------------------------------------

        #region Public Properties

        public Condition Condition
        {
            get
            {
                return _condition;
            }
        }

        #endregion Public Properties


        //------------------------------------------------------
        //
        //  Private Fields
        //
        //------------------------------------------------------

        #region Private Fields

        private Condition _condition;

        #endregion Private Fields
    }
}
