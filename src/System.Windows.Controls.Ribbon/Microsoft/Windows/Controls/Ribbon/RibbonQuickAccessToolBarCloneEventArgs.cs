// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


#if RIBBON_IN_FRAMEWORK
namespace System.Windows.Controls.Ribbon
#else
namespace Microsoft.Windows.Controls.Ribbon
#endif
{
    public class RibbonQuickAccessToolBarCloneEventArgs : RoutedEventArgs
    {
        public RibbonQuickAccessToolBarCloneEventArgs(UIElement targetElement)
        {
            _instanceToBeCloned = targetElement;
            this.RoutedEvent = RibbonQuickAccessToolBar.CloneEvent;
        }

        public UIElement InstanceToBeCloned
        {
            get
            {
                return _instanceToBeCloned;
            }
        }

        public UIElement CloneInstance
        {
            get;
            set;
        }

        protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
        {
            RibbonQuickAccessToolBarCloneEventHandler handler = (RibbonQuickAccessToolBarCloneEventHandler)genericHandler;
            handler(genericTarget, this);
        }

        private UIElement _instanceToBeCloned;
    }
}