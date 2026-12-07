// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


#if RIBBON_IN_FRAMEWORK
namespace System.Windows.Controls
#else
namespace Microsoft.Windows.Controls
#endif
{
    public class KeyTipAccessedEventArgs : RoutedEventArgs
    {
        public KeyTipAccessedEventArgs()
        {
        }

        public DependencyObject TargetKeyTipScope { get; set; }

        protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
        {
            KeyTipAccessedEventHandler handler = (KeyTipAccessedEventHandler)genericHandler;
            handler(genericTarget, this);
        }
    }

    public delegate void KeyTipAccessedEventHandler(object sender,
                                    KeyTipAccessedEventArgs e);
}