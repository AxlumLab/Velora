// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


#if RIBBON_IN_FRAMEWORK
namespace System.Windows.Controls.Ribbon
#else
namespace Microsoft.Windows.Controls.Ribbon
#endif
{
    public class RibbonDismissPopupEventArgs : RoutedEventArgs
    {
        public RibbonDismissPopupEventArgs()
            : this(RibbonDismissPopupMode.Always)
        {
        }

        public RibbonDismissPopupEventArgs(RibbonDismissPopupMode dismissMode)
            : base()
        {
            RoutedEvent = RibbonControlService.DismissPopupEvent;
            DismissMode = dismissMode;
        }

        public RibbonDismissPopupMode DismissMode
        {
            get;
            private set;
        }

        protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
        {
            RibbonDismissPopupEventHandler handler = (RibbonDismissPopupEventHandler)genericHandler;
            handler(genericTarget, this);
        }
    }
}