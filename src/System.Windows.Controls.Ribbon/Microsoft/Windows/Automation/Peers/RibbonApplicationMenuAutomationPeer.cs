// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


#region Using declarations

using System.Collections.Generic;
#if RIBBON_IN_FRAMEWORK
using System.Windows.Controls.Ribbon;

#if RIBBON_IN_FRAMEWORK
namespace System.Windows.Automation.Peers
#else
namespace Microsoft.Windows.Automation.Peers
#endif
{
#else
    using Microsoft.Windows.Controls.Ribbon;
#endif

    #endregion

    public class RibbonApplicationMenuAutomationPeer : RibbonMenuButtonAutomationPeer
    {
        #region Constructors

        public RibbonApplicationMenuAutomationPeer(RibbonApplicationMenu owner)
            : base(owner)
        {
        }

        #endregion

        #region AutomationPeer overrides

        protected override List<AutomationPeer> GetChildrenCore()
        {
            List<AutomationPeer> children = base.GetChildrenCore();
            RibbonApplicationMenu menu = Owner as RibbonApplicationMenu; 
            UIElement element = menu.FooterPaneHost;
            if (element != null)
            {
                if (children == null)
                {
                    children = new List<AutomationPeer>();
                }
                children.Add(RibbonHelper.CreatePeer(element));
            }

            element = menu.AuxiliaryPaneHost;
            if (element != null)
            {
                if (children == null)
                {
                    children = new List<AutomationPeer>();
                }
                children.Add(RibbonHelper.CreatePeer(element));
            }

            return children;
        }

        #endregion

    }
}
