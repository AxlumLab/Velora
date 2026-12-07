// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.



#region Using declarations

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

    public class RibbonToolTipAutomationPeer : ToolTipAutomationPeer
    {
        #region Constructors

        public RibbonToolTipAutomationPeer(RibbonToolTip owner): base(owner)
        {
        }

        #endregion

        #region AutomationPeer overrides

        protected override string GetClassNameCore()
        {
            return "RibbonToolTip";
        }


        protected override string GetNameCore()
        {
            string name = base.GetNameCore();
            if (String.IsNullOrEmpty(name))
            {
                name = ((RibbonToolTip)Owner).Title;
            }

            return name;
        }

        #endregion
    }
}
