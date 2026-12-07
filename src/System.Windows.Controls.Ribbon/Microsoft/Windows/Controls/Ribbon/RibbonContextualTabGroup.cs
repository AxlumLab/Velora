// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


#region Using declarations

using System.Collections;
using System.Collections.Generic;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Markup;
#if RIBBON_IN_FRAMEWORK
using Microsoft.Windows.Controls;

#if RIBBON_IN_FRAMEWORK
namespace System.Windows.Controls.Ribbon
#else
namespace Microsoft.Windows.Controls.Ribbon
#endif
{
#else
    using Microsoft.Windows.Automation.Peers;
#endif

    #endregion

    [ContentProperty("Header")]
    public class RibbonContextualTabGroup : Control
    {
        #region Fields
        
        internal const double TabHeaderSeparatorHeightDelta = 4.0;

        private TabsEnumerable _tabs = null;
        
        #endregion

        #region Constructors

        static RibbonContextualTabGroup()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(RibbonContextualTabGroup), new FrameworkPropertyMetadata(typeof(RibbonContextualTabGroup)));
            VisibilityProperty.OverrideMetadata(typeof(RibbonContextualTabGroup), new FrameworkPropertyMetadata(Visibility.Collapsed, new PropertyChangedCallback(OnVisibilityChanged), new CoerceValueCallback(CoerceVisibility)));
            FocusableProperty.OverrideMetadata(typeof(RibbonContextualTabGroup), new FrameworkPropertyMetadata(false));
#if RIBBON_IN_FRAMEWORK
            AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(typeof(RibbonContextualTabGroup), new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
#endif
        }

        #endregion

        #region Public Properties

        public static readonly DependencyProperty HeaderProperty =
                DependencyProperty.Register(
                        "Header",
                        typeof(object),
                        typeof(RibbonContextualTabGroup),
                        new FrameworkPropertyMetadata(
                                (object) null,
                                new PropertyChangedCallback(OnHeaderChanged)));


        public object Header
        {
            get { return GetValue(HeaderProperty); }
            set { SetValue(HeaderProperty, value); }
        }

        private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            RibbonContextualTabGroup ctrl = (RibbonContextualTabGroup) d;
            ctrl.OnHeaderChanged(e.OldValue, e.NewValue);
        }

        protected virtual void OnHeaderChanged(object oldHeader, object newHeader)
        {
            RemoveLogicalChild(oldHeader);
            AddLogicalChild(newHeader);
            UpdateTabs(false /* clear */);
        }

        public static readonly DependencyProperty HeaderTemplateProperty =
                DependencyProperty.Register(
                        "HeaderTemplate",
                        typeof(DataTemplate),
                        typeof(RibbonContextualTabGroup),
                        new FrameworkPropertyMetadata(
                                (DataTemplate) null));

        public DataTemplate HeaderTemplate
        {
            get { return (DataTemplate) GetValue(HeaderTemplateProperty); }
            set { SetValue(HeaderTemplateProperty, value); }
        }


        public static readonly DependencyProperty HeaderTemplateSelectorProperty =
                DependencyProperty.Register(
                        "HeaderTemplateSelector",
                        typeof(DataTemplateSelector),
                        typeof(RibbonContextualTabGroup),
                        new FrameworkPropertyMetadata(
                                (DataTemplateSelector) null));

        public DataTemplateSelector HeaderTemplateSelector
        {
            get { return (DataTemplateSelector) GetValue(HeaderTemplateSelectorProperty); }
            set { SetValue(HeaderTemplateSelectorProperty, value); }
        }

        public static readonly DependencyProperty HeaderStringFormatProperty =
                DependencyProperty.Register(
                        "HeaderStringFormat",
                        typeof(String),
                        typeof(RibbonContextualTabGroup),
                        new FrameworkPropertyMetadata(
                                (String) null));


        public String HeaderStringFormat
        {
            get { return (String) GetValue(HeaderStringFormatProperty); }
            set { SetValue(HeaderStringFormatProperty, value); }
        }

        public static readonly DependencyProperty RibbonProperty =
            RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonContextualTabGroup));

        public Ribbon Ribbon
        {
            get { return RibbonControlService.GetRibbon(this); }
        }

        #endregion

        #region Internal Properties

        internal bool ShowLabelToolTip
        {
            get { return RibbonHelper.GetIsContentTooltip(VisualChild, Header); }
            set { RibbonHelper.SetContentAsToolTip(this, VisualChild, Header, value); }
        }

        private FrameworkElement VisualChild
        {
            get
            {
                return VisualChildrenCount == 0 ? null : (GetVisualChild(0) as FrameworkElement);
            }
        }

        internal IEnumerable<RibbonTab> Tabs
        {
            get
            {
                if (_tabs == null)
                {
                    _tabs = new TabsEnumerable(this);
                }
                return _tabs;
            }
        }

        internal RibbonTab FirstVisibleTab
        {
            get
            {
                IEnumerable<RibbonTab> tabs = Tabs;
                if (tabs != null)
                {
                    foreach (RibbonTab tab in tabs)
                    {
                        if (tab.Visibility == Visibility.Visible)
                        {
                            return tab;
                        }
                    }
                }
                return null;
            }
        }

        internal double TabsDesiredWidth
        {
            get;
            set;
        }

        internal double IdealDesiredWidth
        {
            get;
            set;
        }

        internal double DesiredExtraPaddingPerTab
        {
            get;
            set;
        }

        internal double ArrangeWidth
        {
            get;
            set;
        }

        internal double ArrangeX
        {
            get;
            set;
        }

        #endregion

        #region Protected Methods

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new RibbonContextualTabGroupAutomationPeer(this);
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1 || e.ChangedButton == MouseButton.Right )
            {
                this.CaptureMouse();
                if (this.IsMouseCaptured)
                {
                    // Though we have already checked this state, our call to CaptureMouse
                    // could also end up changing the state, so we check it again.
                    if (e.ButtonState != MouseButtonState.Pressed)
                    {
                        // Release capture since we decided not to press the button.
                        this.ReleaseMouseCapture();
                    }
                }
                e.Handled = true;
            }
            else if( e.ClickCount == 2 && e.ChangedButton == MouseButton.Left)
            {
                // On DoubleClick maximize/restore the window
                RibbonWindow ribbonWindow = Window.GetWindow(this) as RibbonWindow; 
                if( ribbonWindow != null )
                {
#if RIBBON_IN_FRAMEWORK
                    if (SystemCommands.MaximizeWindowCommand.CanExecute(null, ribbonWindow))
                    {
                        SystemCommands.MaximizeWindowCommand.Execute( /*parameter*/ null, /* target*/ ribbonWindow);
                        e.Handled = true;
                    }
                    else if (SystemCommands.RestoreWindowCommand.CanExecute(null, ribbonWindow))
                    {
                        SystemCommands.RestoreWindowCommand.Execute(/*parameter*/ null, /* target*/ ribbonWindow);
                        e.Handled = true;
                    }
#else
                    if (Microsoft.Windows.Shell.SystemCommands.MaximizeWindowCommand.CanExecute(null, ribbonWindow))
                    {
                        Microsoft.Windows.Shell.SystemCommands.MaximizeWindowCommand.Execute( /*parameter*/ null, /* target*/ ribbonWindow);
                        e.Handled = true;
                    }
                    else if (Microsoft.Windows.Shell.SystemCommands.RestoreWindowCommand.CanExecute(null, ribbonWindow))
                    {
                        Microsoft.Windows.Shell.SystemCommands.RestoreWindowCommand.Execute(/*parameter*/ null, /* target*/ ribbonWindow);
                        e.Handled = true;
                    }
#endif
                }
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            if (this.IsMouseCaptured)
            {
                this.ReleaseMouseCapture();
                if (IsMouseOver)
                {
                    if (e.ChangedButton == MouseButton.Left && this.Ribbon != null)
                    {
                        // Selects the first tab in this contextual group.
                        this.Ribbon.NotifyMouseClickedOnContextualTabGroup(this);
                        e.Handled = true;
                    }
                    else if (e.ChangedButton == MouseButton.Right)
                    {
                        // Show SystemMenu
                        RibbonWindow ribbonWindow = Window.GetWindow(this) as RibbonWindow;
                        if (ribbonWindow != null)
                        {
#if RIBBON_IN_FRAMEWORK
                            if (SystemCommands.ShowSystemMenuCommand.CanExecute(null, ribbonWindow))
                            {
                                SystemCommands.ShowSystemMenuCommand.Execute( /*parameter*/ null, /* target*/ ribbonWindow);
                                e.Handled = true;
                            }
#else
                            if (Microsoft.Windows.Shell.SystemCommands.ShowSystemMenuCommand.CanExecute(null, ribbonWindow))
                            {
                                Microsoft.Windows.Shell.SystemCommands.ShowSystemMenuCommand.Execute( /*parameter*/ null, /* target*/ ribbonWindow);
                                e.Handled = true;
                            }
#endif
                        }
                    }
                }
            }

            base.OnMouseUp(e);
        }

        #endregion

        #region Private Methods

        internal void PrepareTabGroupHeader(object item,
                                        DataTemplate itemTemplate,
                                        DataTemplateSelector itemTemplateSelector,
                                        string itemStringFormat)
        {
            UpdateTabs(false /* clear */);

            if (item != this)
            {
                // copy styles from the ItemsControl
                if (PropertyHelper.IsDefaultValue(this, HeaderProperty))
                {
                    Header = item;
                }
                if (itemTemplate != null)
                    SetValue(HeaderTemplateProperty, itemTemplate);
                if (itemTemplateSelector != null)
                    SetValue(HeaderTemplateSelectorProperty, itemTemplateSelector);
                if (itemStringFormat != null)
                    SetValue(HeaderStringFormatProperty, itemStringFormat);
            }
        }

        internal void ClearTabGroupHeader()
        {
            UpdateTabs(true /* clear */);
        }

        private static object CoerceVisibility(DependencyObject d, object baseValue)
        {
            // Always coerce Hidden to Collapsed
            if ((Visibility)baseValue == Visibility.Hidden)
                return Visibility.Collapsed;
            return baseValue;
        }

        private static void OnVisibilityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            ((RibbonContextualTabGroup)sender).CoerceTabsVisibility();
        }

        private void UpdateTabs(bool clear)
        {
            if (Ribbon != null)
            {
                for (int i = 0; i < Ribbon.Items.Count; i++)
                {
                    RibbonTab tab = Ribbon.ItemContainerGenerator.ContainerFromIndex(i) as RibbonTab;
                    if (tab != null && tab.IsContextualTab && Object.Equals(tab.ContextualTabGroupHeader, Header))
                    {
                        if (!clear)
                        {
                            if (tab.ContextualTabGroup == null)
                            {
                                tab.ContextualTabGroup = this;
                                tab.CoerceValue(VisibilityProperty);
                            }
                        }
                        else
                        {
                            tab.CoerceValue(VisibilityProperty);
                            tab.ContextualTabGroup = null;
                        }
                    }
                }
            }
        }

        private void CoerceTabsVisibility()
        {
            IEnumerable<RibbonTab> tabs = Tabs;
            if (tabs != null)
            {
                foreach (RibbonTab tab in tabs)
                {
                    tab.CoerceValue(VisibilityProperty);
                }
            }
        }

        #endregion

        #region Tabs

        private class TabsEnumerable : IEnumerable<RibbonTab>
        {
            #region Constructor And Properties

            public TabsEnumerable(RibbonContextualTabGroup tabGroup)
            {
                ContextualTabGroup = tabGroup;
            }

            private RibbonContextualTabGroup ContextualTabGroup
            {
                get;
                set;
            }

            #endregion

            #region IEnumerable<RibbonTab> Members

            public IEnumerator<RibbonTab> GetEnumerator()
            {
                Ribbon ribbon = ContextualTabGroup.Ribbon;
                if (ribbon != null)
                {
                    int itemCount = ribbon.Items.Count;
                    for (int i = 0; i < itemCount; i++)
                    {
                        RibbonTab tab = ribbon.ItemContainerGenerator.ContainerFromIndex(i) as RibbonTab;
                        if (tab != null &&
                            tab.IsContextualTab &&
                            object.ReferenceEquals(ContextualTabGroup, tab.ContextualTabGroup))
                        {
                            yield return tab;
                        }
                    }
                }
            }

            #endregion

            #region IEnumerable Members

            IEnumerator IEnumerable.GetEnumerator()
            {
                return this.GetEnumerator();
            }

            #endregion
        }

        #endregion
    }
}
