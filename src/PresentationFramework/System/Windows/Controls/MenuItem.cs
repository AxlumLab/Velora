// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.Commands;
using MS.Internal.KnownBoxes;

// Disable CS3001: Warning as Error: not CLS-compliant
#pragma warning disable CS3001

namespace System.Windows.Controls;

public enum MenuItemRole
{
    TopLevelItem,

    TopLevelHeader,

    SubmenuItem,

    SubmenuHeader
}

[DefaultEvent("Click")]
[Localizability(LocalizationCategory.Menu)]
[TemplatePart(Name = "PART_Popup", Type = typeof(Popup))]
[StyleTypedProperty(Property = "ItemContainerStyle", StyleTargetType = typeof(MenuItem))]
public class MenuItem : HeaderedItemsControl, ICommandSource
{
    private const string PopupTemplateName = "PART_Popup";

    private static ComponentResourceKey _topLevelItemTemplateKey;
    private static ComponentResourceKey _topLevelHeaderTemplateKey;
    private static ComponentResourceKey _submenuItemTemplateKey;
    private static ComponentResourceKey _submenuHeaderTemplateKey;


    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent("Click", RoutingStrategy.Bubble,
        typeof(RoutedEventHandler), typeof(MenuItem));

    internal static readonly RoutedEvent PreviewClickEvent = EventManager.RegisterRoutedEvent("PreviewClick",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MenuItem));

    public static readonly RoutedEvent CheckedEvent = EventManager.RegisterRoutedEvent("Checked",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MenuItem));

    public static readonly RoutedEvent UncheckedEvent = EventManager.RegisterRoutedEvent("Unchecked",
        RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MenuItem));


    public static readonly RoutedEvent SubmenuOpenedEvent =
        EventManager.RegisterRoutedEvent("SubmenuOpened", RoutingStrategy.Bubble, typeof(RoutedEventHandler),
            typeof(MenuItem));

    public static readonly RoutedEvent SubmenuClosedEvent =
        EventManager.RegisterRoutedEvent("SubmenuClosed", RoutingStrategy.Bubble, typeof(RoutedEventHandler),
            typeof(MenuItem));

    public static readonly DependencyProperty CommandProperty =
        ButtonBase.CommandProperty.AddOwner(
            typeof(MenuItem),
            new FrameworkPropertyMetadata(
                null,
                OnCommandChanged));


    public static readonly DependencyProperty CommandParameterProperty =
        ButtonBase.CommandParameterProperty.AddOwner(
            typeof(MenuItem),
            new FrameworkPropertyMetadata(
                null,
                OnCommandParameterChanged));

    public static readonly DependencyProperty CommandTargetProperty =
        ButtonBase.CommandTargetProperty.AddOwner(
            typeof(MenuItem),
            new FrameworkPropertyMetadata((IInputElement)null));

    public static readonly DependencyProperty IsSubmenuOpenProperty =
        DependencyProperty.Register(
            "IsSubmenuOpen",
            typeof(bool),
            typeof(MenuItem),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsSubmenuOpenChanged,
                CoerceIsSubmenuOpen));

    private static readonly DependencyPropertyKey RolePropertyKey =
        DependencyProperty.RegisterReadOnly(
            "Role",
            typeof(MenuItemRole),
            typeof(MenuItem),
            new FrameworkPropertyMetadata(MenuItemRole.TopLevelItem));

    public static readonly DependencyProperty RoleProperty =
        RolePropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsCheckableProperty =
        DependencyProperty.Register(
            "IsCheckable",
            typeof(bool),
            typeof(MenuItem),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                OnIsCheckableChanged));

    private static readonly DependencyPropertyKey IsPressedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsPressed",
            typeof(bool),
            typeof(MenuItem),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsPressedProperty = IsPressedPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsHighlightedPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "IsHighlighted",
            typeof(bool),
            typeof(MenuItem),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsHighlightedProperty =
        IsHighlightedPropertyKey.DependencyProperty;

    public static readonly DependencyProperty IsCheckedProperty =
        DependencyProperty.Register(
            "IsChecked",
            typeof(bool),
            typeof(MenuItem),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.Journal,
                OnIsCheckedChanged));

    public static readonly DependencyProperty StaysOpenOnClickProperty =
        DependencyProperty.Register(
            "StaysOpenOnClick",
            typeof(bool),
            typeof(MenuItem),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    internal static readonly DependencyProperty IsSelectedProperty =
        Selector.IsSelectedProperty.AddOwner(
            typeof(MenuItem),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsSelectedChanged));

    public static readonly DependencyProperty InputGestureTextProperty =
        DependencyProperty.Register(
            "InputGestureText",
            typeof(string),
            typeof(MenuItem),
            new FrameworkPropertyMetadata(string.Empty,
                OnInputGestureTextChanged,
                CoerceInputGestureText));

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(
            "Icon",
            typeof(object),
            typeof(MenuItem),
            new FrameworkPropertyMetadata((object)null));

    // This is used to disable animations after the menu has displayed once
    private static readonly DependencyPropertyKey IsSuspendingPopupAnimationPropertyKey
        = DependencyProperty.RegisterReadOnly("IsSuspendingPopupAnimation", typeof(bool), typeof(MenuItem),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    public static readonly DependencyProperty IsSuspendingPopupAnimationProperty =
        IsSuspendingPopupAnimationPropertyKey.DependencyProperty;

    public static readonly DependencyProperty ItemContainerTemplateSelectorProperty =
        MenuBase.ItemContainerTemplateSelectorProperty.AddOwner(
            typeof(MenuItem),
            new FrameworkPropertyMetadata(new DefaultItemContainerTemplateSelector()));

    public static readonly DependencyProperty UsesItemContainerTemplateProperty =
        MenuBase.UsesItemContainerTemplateProperty.AddOwner(typeof(MenuItem));

    // This is so that MenuItems inside a ContextMenu can behave differently
    internal static readonly DependencyProperty InsideContextMenuProperty
        = DependencyProperty.RegisterAttached("InsideContextMenu", typeof(bool), typeof(MenuItem),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox, FrameworkPropertyMetadataOptions.Inherits));

    private static readonly DependencyProperty BooleanFieldStoreProperty = DependencyProperty.RegisterAttached(
        "BooleanFieldStore",
        typeof(BoolField),
        typeof(MenuItem),
        new FrameworkPropertyMetadata(new BoolField())
    );

    private static readonly DependencyObjectType _dType;
    private DispatcherTimer _closeHierarchyTimer;

    private object _currentItem;

    private MenuItem _currentSelection;
    private DispatcherTimer _openHierarchyTimer;
    private Popup _submenuPopup;

    private bool _userInitiatedPress;


    static MenuItem()
    {
        HeaderProperty.OverrideMetadata(typeof(MenuItem), new FrameworkPropertyMetadata(null, CoerceHeader));

        EventManager.RegisterClassHandler(typeof(MenuItem), AccessKeyManager.AccessKeyPressedEvent,
            new AccessKeyPressedEventHandler(OnAccessKeyPressed));
        EventManager.RegisterClassHandler(typeof(MenuItem), MenuBase.IsSelectedChangedEvent,
            new RoutedPropertyChangedEventHandler<bool>(OnIsSelectedChanged));

        ForegroundProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata(SystemColors.MenuTextBrush));
        FontFamilyProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontFamily));
        FontSizeProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata(SystemFonts.ThemeMessageFontSize));
        FontStyleProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontStyle));
        FontWeightProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontWeight));

        // Disable tooltips on menu item when submenu is open
        ToolTipService.IsEnabledProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata(null, CoerceToolTipIsEnabled));

#if OLD_AUTOMATION
        AutomationProvider.AcceleratorKeyProperty.OverrideMetadata(typeof(MenuItem), new FrameworkPropertyMetadata(null, (PropertyChangedCallback)null, new CoerceValueCallback(OnCoerceAcceleratorKey)));
#endif

        DefaultStyleKeyProperty.OverrideMetadata(typeof(MenuItem), new FrameworkPropertyMetadata(typeof(MenuItem)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(MenuItem));

        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.None));

        // Disable default focus visual for MenuItem.
        FocusVisualStyleProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata((object)null /* default value */));


        // While the menu is opened, Input Method should be suspended.
        // the docusmen focus of Cicero should not be changed but key typing should not be
        // dispatched to IME/TIP.
        InputMethod.IsInputMethodSuspendedProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata(BooleanBoxes.TrueBox, FrameworkPropertyMetadataOptions.Inherits));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(typeof(MenuItem),
            new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
    }


    public static ResourceKey TopLevelItemTemplateKey
    {
        get
        {
            _topLevelItemTemplateKey ??= new ComponentResourceKey(typeof(MenuItem), "TopLevelItemTemplateKey");

            return _topLevelItemTemplateKey;
        }
    }

    public static ResourceKey TopLevelHeaderTemplateKey
    {
        get
        {
            _topLevelHeaderTemplateKey ??= new ComponentResourceKey(typeof(MenuItem), "TopLevelHeaderTemplateKey");

            return _topLevelHeaderTemplateKey;
        }
    }

    public static ResourceKey SubmenuItemTemplateKey
    {
        get
        {
            _submenuItemTemplateKey ??= new ComponentResourceKey(typeof(MenuItem), "SubmenuItemTemplateKey");

            return _submenuItemTemplateKey;
        }
    }

    public static ResourceKey SubmenuHeaderTemplateKey
    {
        get
        {
            _submenuHeaderTemplateKey ??= new ComponentResourceKey(typeof(MenuItem), "SubmenuHeaderTemplateKey");

            return _submenuHeaderTemplateKey;
        }
    }

    protected override bool IsEnabledCore => base.IsEnabledCore && CanExecute;

    [Bindable(true)]
    [Browsable(false)]
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsSubmenuOpen
    {
        get => (bool)GetValue(IsSubmenuOpenProperty);
        set => SetValue(IsSubmenuOpenProperty, BooleanBoxes.Box(value));
    }

    [Category("Behavior")] public MenuItemRole Role => (MenuItemRole)GetValue(RoleProperty);

    [Bindable(true)]
    [Category("Behavior")]
    public bool IsCheckable
    {
        get => (bool)GetValue(IsCheckableProperty);
        set => SetValue(IsCheckableProperty, value);
    }

    [Browsable(false)]
    [Category("Appearance")]
    public bool IsPressed
    {
        get => (bool)GetValue(IsPressedProperty);
        protected set => SetValue(IsPressedPropertyKey, BooleanBoxes.Box(value));
    }

    [Browsable(false)]
    [Category("Appearance")]
    public bool IsHighlighted
    {
        get => (bool)GetValue(IsHighlightedProperty);
        protected set => SetValue(IsHighlightedPropertyKey, BooleanBoxes.Box(value));
    }

    [Bindable(true)]
    [Category("Appearance")]
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, BooleanBoxes.Box(value));
    }

    [Bindable(true)]
    [Category("Behavior")]
    public bool StaysOpenOnClick
    {
        get => (bool)GetValue(StaysOpenOnClickProperty);
        set => SetValue(StaysOpenOnClickProperty, BooleanBoxes.Box(value));
    }

    internal bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, BooleanBoxes.Box(value));
    }

    [Bindable(true)]
    [CustomCategory("Content")]
    public string InputGestureText
    {
        get => (string)GetValue(InputGestureTextProperty);
        set => SetValue(InputGestureTextProperty, value);
    }

    [Bindable(true)]
    [CustomCategory("Content")]
    public object Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsSuspendingPopupAnimation
    {
        get => (bool)GetValue(IsSuspendingPopupAnimationProperty);
        internal set => SetValue(IsSuspendingPopupAnimationPropertyKey, BooleanBoxes.Box(value));
    }

    public ItemContainerTemplateSelector ItemContainerTemplateSelector
    {
        get => (ItemContainerTemplateSelector)GetValue(ItemContainerTemplateSelectorProperty);
        set => SetValue(ItemContainerTemplateSelectorProperty, value);
    }

    public bool UsesItemContainerTemplate
    {
        get => (bool)GetValue(UsesItemContainerTemplateProperty);
        set => SetValue(UsesItemContainerTemplateProperty, value);
    }

    protected internal override bool HandlesScrolling => true;

    private bool IsInMenuMode
    {
        get
        {
            if (LogicalParent is MenuBase parentMenu) return parentMenu.IsMenuMode;

            return false;
        }
    }

    private bool OpenOnMouseEnter
    {
        get
        {
            if (LogicalParent is MenuBase parentMenu)
            {
                Debug.Assert(!parentMenu.OpenOnMouseEnter || parentMenu.IsMenuMode,
                    "OpenOnMouseEnter can only be true when IsMenuMode is true");
                return parentMenu.OpenOnMouseEnter;
            }

            return false;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    private bool InsideContextMenu => (bool)GetValue(InsideContextMenuProperty);

    internal object LogicalParent
    {
        get
        {
            if (Parent != null) return Parent;

            return ItemsControlFromItemContainer(this);
        }
    }

    private MenuItem CurrentSibling
    {
        get
        {
            var parent = LogicalParent;
            MenuItem sibling = null;

            if (parent is MenuItem menuItemParent)
            {
                sibling = menuItemParent.CurrentSelection;
            }
            else
            {
                if (parent is MenuBase menuParent) sibling = menuParent.CurrentSelection;
            }

            if (sibling == this) sibling = null;

            return sibling;
        }
    }

    private bool IsMouseOverSibling
    {
        get
        {
            // If the mouse is over our parent but not over us, then
            // the mouse must be somewhere in a sibling hierarchy.
            //
            // NOTE: If this check were changed to CurrentSibling.IsMouseOver
            //       then our behavior becomes identical to the behavior
            //       of the start menu, where a menu doesn't close unless
            //       you have settled on another hierarchy.  Here we will
            //       close unless you are settled on this item's hierarchy.
            if (LogicalParent is FrameworkElement parent && IsMouseReallyOver(parent) && !IsMouseOver) return true;

            return false;
        }
    }


    private MenuItem CurrentSelection
    {
        get => _currentSelection;

        set
        {
            _currentSelection?.SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.FalseBox);

            _currentSelection = value;

            _currentSelection?.SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.TrueBox);

            // NOTE: (Win32 disparity) If CurrentSelection changes to null
            //       and the focus was within the old CurrentSelection, we
            //       the parent should take focus back.  In Win32 the "virtual"
            //       focus was tracked by way of the currently selected guy in
            //       If you were selected but none of your children were, you
            //       were effectively selected.  It should be relatively easy to
            //       enable this behavior by checking if IsKeyboardFocusWithin is true
            //       on the previous child and then setting Focus to ourselves
            //       when _currentSelection becomes null.  We would need to do this
            //       here and in MenuBase.CurrentSelection.
        }
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 42;

    private bool CanExecute
    {
        get => !ReadControlFlag(ControlBoolFlags.CommandDisabled);
        set
        {
            if (value != CanExecute)
            {
                WriteControlFlag(ControlBoolFlags.CommandDisabled, !value);
                CoerceValue(IsEnabledProperty);
            }
        }
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    public static ResourceKey SeparatorStyleKey => SystemResourceKey.MenuItemSeparatorStyleKey;

    [Bindable(true)]
    [Category("Action")]
    [Localizability(LocalizationCategory.NeverLocalize)]
    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    [Bindable(true)]
    [Category("Action")]
    [Localizability(LocalizationCategory.NeverLocalize)]
    public object CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    [Bindable(true)]
    [Category("Action")]
    public IInputElement CommandTarget
    {
        get => (IInputElement)GetValue(CommandTargetProperty);
        set => SetValue(CommandTargetProperty, value);
    }

    [Category("Behavior")]
    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);

        remove => RemoveHandler(ClickEvent, value);
    }

    [Category("Behavior")]
    public event RoutedEventHandler Checked
    {
        add => AddHandler(CheckedEvent, value);

        remove => RemoveHandler(CheckedEvent, value);
    }

    [Category("Behavior")]
    public event RoutedEventHandler Unchecked
    {
        add => AddHandler(UncheckedEvent, value);

        remove => RemoveHandler(UncheckedEvent, value);
    }

    [Category("Behavior")]
    public event RoutedEventHandler SubmenuOpened
    {
        add => AddHandler(SubmenuOpenedEvent, value);
        remove => RemoveHandler(SubmenuOpenedEvent, value);
    }

    [Category("Behavior")]
    public event RoutedEventHandler SubmenuClosed
    {
        add => AddHandler(SubmenuClosedEvent, value);
        remove => RemoveHandler(SubmenuClosedEvent, value);
    }


    // Set the header to the command text if no header has been explicitly specified
    private static object CoerceHeader(DependencyObject d, object value)
    {
        var menuItem = (MenuItem)d;
        RoutedUICommand uiCommand;

        // If no header has been set, use the command's text
        if (value == null && !menuItem.HasNonDefaultValue(HeaderProperty))
        {
            uiCommand = menuItem.Command as RoutedUICommand;
            if (uiCommand != null) value = uiCommand.Text;
            return value;
        }

        // If the header had been set to a UICommand by the ItemsControl, replace it with the command's text
        uiCommand = value as RoutedUICommand;

        if (uiCommand != null)
        {
            // The header is equal to the command.
            // If this MenuItem was generated for the command, then go ahead and overwrite the header
            // since the generator automatically set the header.
            var parent = ItemsControlFromItemContainer(menuItem);
            if (parent != null)
            {
                var originalItem = parent.ItemContainerGenerator.ItemFromContainer(menuItem);

                if (originalItem == value) return uiCommand.Text;
            }
        }

        return value;
    }

    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (MenuItem)d;
        item.OnCommandChanged((ICommand)e.OldValue, (ICommand)e.NewValue);
    }

    private void OnCommandChanged(ICommand oldCommand, ICommand newCommand)
    {
        if (oldCommand != null) UnhookCommand(oldCommand);
        if (newCommand != null) HookCommand(newCommand);

        CoerceValue(HeaderProperty);
        CoerceValue(InputGestureTextProperty);
    }

    private void UnhookCommand(ICommand command)
    {
        CanExecuteChangedEventManager.RemoveHandler(command, OnCanExecuteChanged);
        UpdateCanExecute();
    }

    private void HookCommand(ICommand command)
    {
        CanExecuteChangedEventManager.AddHandler(command, OnCanExecuteChanged);
        UpdateCanExecute();
    }

    private void OnCanExecuteChanged(object sender, EventArgs e)
    {
        UpdateCanExecute();
    }

    private void UpdateCanExecute()
    {
        SetBoolField(this, BoolField.CanExecuteInvalid, false);
        if (Command != null)
        {
            // Perf optimization - only raise CanExecute event if the menu is open
            if (ItemsControlFromItemContainer(this) is not MenuItem parent || parent.IsSubmenuOpen)
            {
                CanExecute = CommandHelpers.CanExecuteCommandSource(this);
            }
            else
            {
                CanExecute = true;
                SetBoolField(this, BoolField.CanExecuteInvalid, true);
            }
        }
        else
        {
            CanExecute = true;
        }
    }

    private static void OnCommandParameterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (MenuItem)d;
        item.UpdateCanExecute();
    }

    private static object CoerceIsSubmenuOpen(DependencyObject d, object value)
    {
        if ((bool)value)
        {
            var mi = (MenuItem)d;
            if (!mi.IsLoaded)
            {
                mi.RegisterToOpenOnLoad();
                return BooleanBoxes.FalseBox;
            }
        }

        return value;
    }

    // Disable tooltips on opened menu items
    private static object CoerceToolTipIsEnabled(DependencyObject d, object value)
    {
        var mi = (MenuItem)d;
        return mi.IsSubmenuOpen ? BooleanBoxes.FalseBox : value;
    }

    private void RegisterToOpenOnLoad()
    {
        Loaded += OpenOnLoad;
    }

    private void OpenOnLoad(object sender, RoutedEventArgs e)
    {
        // Open menu after it has rendered (Loaded is fired before 1st render)
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new DispatcherOperationCallback(delegate
        {
            CoerceValue(IsSubmenuOpenProperty);

            return null;
        }), null);
    }

    private static void OnIsSubmenuOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var menuItem = (MenuItem)d;

        var oldValue = (bool)e.OldValue;
        var newValue = (bool)e.NewValue;
        // The IsSubmenuOpen value has changed; this should stop any timers
        // we may have set to open/close the menus.
        menuItem.StopTimer(ref menuItem._openHierarchyTimer);
        menuItem.StopTimer(ref menuItem._closeHierarchyTimer);

        if (UIElementAutomationPeer.FromElement(menuItem) is MenuItemAutomationPeer peer)
        {
            peer.ResetChildrenCache();
            peer.RaiseExpandCollapseAutomationEvent(oldValue, newValue);
        }

        if (newValue)
        {
            CommandManager
                .InvalidateRequerySuggested(); // Should post an idle queue item to update IsEnabled on commands

            // When menuitem's submenu opens, it should be selected.
            menuItem.SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.TrueBox);

            var role = menuItem.Role;
            if (role == MenuItemRole.TopLevelHeader) menuItem.SetMenuMode(true);
            menuItem.CurrentSelection = null;

            // When our submenu opens, update our siblings so they do not animate
            menuItem.NotifySiblingsToSuspendAnimation();

            // Force update of CanExecute when opening menu.
            for (var i = 0; i < menuItem.Items.Count; i++)
                if (menuItem.ItemContainerGenerator.ContainerFromIndex(i) is MenuItem subItem &&
                    GetBoolField(subItem, BoolField.CanExecuteInvalid))
                    subItem.UpdateCanExecute();

            menuItem.OnSubmenuOpened(new RoutedEventArgs(SubmenuOpenedEvent, menuItem));


            SetBoolField(menuItem, BoolField.IgnoreMouseEvents, true);
            SetBoolField(menuItem, BoolField.MouseEnterOnMouseMove, false);

            // MenuItem should ignore any mouse enter or move events until the menu has fully
            // opened.  Otherwise we may highlight a menu item under the mouse even though
            // the user opened the menu with the keyboard
            // This is fired below input priority so any mouse events happen before setting the flag
            menuItem.Dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(delegate
            {
                SetBoolField(menuItem, BoolField.IgnoreMouseEvents, false);
                return null;
            }), null);
        }
        else
        {
            // Our submenu is closing, so close our submenu's submenu
            if (menuItem.CurrentSelection != null)
            {
                // We're about to close the submenu -- if focus is within
                // the subtree, we need to take it back so that Focus isn't
                // left in an orphaned tree.
                if (menuItem.CurrentSelection.IsKeyboardFocusWithin) menuItem.Focus();

                if (menuItem.CurrentSelection.IsSubmenuOpen)
                    menuItem.CurrentSelection.SetCurrentValueInternal(IsSubmenuOpenProperty, BooleanBoxes.FalseBox);
            }
            else
            {
                // We need to take focus out of the subtree if we close
                // the submenu.  Above we can be sure that focus will be
                // on the selected item so we just need to check if IsFocusWithin
                // is true on the selected item.  If we have no CurrentSelection,
                // we have to be a little more aggressive and take focus
                // back if IsFocusWithin is true.
                //
                // NOTE: This could potentially steal focus back from something
                //       within the menuitem's header (say, a TextBox) but it is
                //       unlikely that focus will be within a header while the submenu
                //       is open.

                if (menuItem.IsKeyboardFocusWithin)
                    if (!menuItem.Focus())
                    {
                        // Shoot, we couldn't take focus out of the submenu
                        // and put it back on ourselves.  Now focus is in a
                        // disconnected subtree.  Ultimately core input will
                        // disallow this, presumably by setting focus to null.
                        // For now we won't handle this case.
                    }
            }

            menuItem.CurrentSelection = null;

            if (menuItem.IsMouseOver && menuItem.Role == MenuItemRole.SubmenuHeader)
                // If the mouse is inside the subtree, then we will get a mouse leave, but we want to ignore it
                // to maintain the highlight.
                SetBoolField(menuItem, BoolField.IgnoreNextMouseLeave, true);

            // When our submenu closes, update our children so they will animate
            menuItem.NotifyChildrenToResumeAnimation();

            // No Popup in the style so fire closed now
            if (menuItem._submenuPopup == null)
                menuItem.OnSubmenuClosed(new RoutedEventArgs(SubmenuClosedEvent, menuItem));
        }

        menuItem.CoerceValue(ToolTipService.IsEnabledProperty);
    }

    private void OnPopupClosed(object source, EventArgs e)
    {
        OnSubmenuClosed(new RoutedEventArgs(SubmenuClosedEvent, this));
    }

    protected virtual void OnSubmenuOpened(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected virtual void OnSubmenuClosed(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    private void UpdateRole()
    {
        MenuItemRole type;

        if (!IsCheckable && HasItems)
        {
            if (LogicalParent is Menu)
                type = MenuItemRole.TopLevelHeader;
            else
                type = MenuItemRole.SubmenuHeader;
        }
        else
        {
            if (LogicalParent is Menu)
                type = MenuItemRole.TopLevelItem;
            else
                type = MenuItemRole.SubmenuItem;
        }

        SetValue(RolePropertyKey, type);
    }

    private static void OnIsCheckableChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        ((MenuItem)target).UpdateRole();
    }

    private void UpdateIsPressed()
    {
        Rect itemBounds = new(new Point(), RenderSize);

        if (Mouse.LeftButton == MouseButtonState.Pressed &&
            IsMouseOver &&
            itemBounds.Contains(Mouse.GetPosition(this)))
            IsPressed = true;
        else
            ClearValue(IsPressedPropertyKey);
    }

    protected virtual void OnChecked(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    protected virtual void OnUnchecked(RoutedEventArgs e)
    {
        RaiseEvent(e);
    }

    private static void OnIsCheckedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var menuItem = (MenuItem)d;

        var oldValue = (bool)e.OldValue;
        var newValue = (bool)e.NewValue;

        if (newValue)
            menuItem.OnChecked(new RoutedEventArgs(CheckedEvent));
        else
            menuItem.OnUnchecked(new RoutedEventArgs(UncheckedEvent));

        var peer = UIElementAutomationPeer.FromElement(menuItem) as MenuItemAutomationPeer;
        peer?.RaiseToggleStatePropertyChangedEvent(oldValue, newValue);
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var menuItem = (MenuItem)d;
        // When IsSelected changes, IsHighlighted should reflect IsSelected
        // Note: it is okay for IsHighlighted and IsSelected to be different.
        //       Selection and highlight will separate when mousing around in
        //       a submenu when any timers are active.  Until you hover long
        //       enough and your selection is "committed", selection and highlight
        //       can disagree.
        menuItem.SetValue(IsHighlightedPropertyKey, e.NewValue);

        // If IsSelected is changing to false, make sure to close
        // our submenu before doing anything.
        if ((bool)e.OldValue)
        {
            if (menuItem.IsSubmenuOpen) menuItem.SetCurrentValueInternal(IsSubmenuOpenProperty, BooleanBoxes.FalseBox);

            // Also stop any timers immediately when we become deselected.
            menuItem.StopTimer(ref menuItem._openHierarchyTimer);
            menuItem.StopTimer(ref menuItem._closeHierarchyTimer);
        }

        menuItem.RaiseEvent(new RoutedPropertyChangedEventArgs<bool>((bool)e.OldValue, (bool)e.NewValue,
            MenuBase.IsSelectedChangedEvent));
    }

    private static void OnIsSelectedChanged(object sender, RoutedPropertyChangedEventArgs<bool> e)
    {
        // If IsSelected changed on a child of the MenuItem, change CurrentSelection
        // to the element that sent the event and handle the event.
        if (sender != e.OriginalSource)
        {
            var menuItem = (MenuItem)sender;

            if (e.OriginalSource is MenuItem source)
            {
                if (e.NewValue)
                {
                    // If the item is now selected, we should stop any timers which will
                    // close the submenu.  This is for the case where one mouses out of
                    // the current selection but then comes back.
                    if (menuItem.CurrentSelection == source) menuItem.StopTimer(ref menuItem._closeHierarchyTimer);

                    // If the MenuItem is selected and it's a new item that's a child of ours,
                    // change the CurrentSelection.
                    if (menuItem.CurrentSelection != source && source.LogicalParent == menuItem)
                    {
                        if (menuItem.CurrentSelection != null && menuItem.CurrentSelection.IsSubmenuOpen)
                            menuItem.CurrentSelection.SetCurrentValueInternal(IsSubmenuOpenProperty,
                                BooleanBoxes.FalseBox);

                        menuItem.CurrentSelection = source;
                    }
                }
                else
                {
                    // If the item is no longer selected
                    // If the MenuItem has been deselected and it's the CurrentSelection,
                    // set our CurrentSelection to null.
                    if (menuItem.CurrentSelection == source) menuItem.CurrentSelection = null;
                }

                // Mark the event as handled as long as it came from a MenuItem underneath us
                // even if we didn't necessarily do anything.
                e.Handled = true;
            }
        }
    }

    private static void OnInputGestureTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
#if OLD_AUTOMATION
        d.CoerceValue(AutomationProvider.AcceleratorKeyProperty);
#endif
    }

    // Gets the input gesture text from the command text if it hasn't been explicitly specified
    private static object CoerceInputGestureText(DependencyObject d, object value)
    {
        var menuItem = (MenuItem)d;

        if (string.IsNullOrEmpty((string)value) && !menuItem.HasNonDefaultValue(InputGestureTextProperty)
                                                && menuItem.Command is RoutedCommand routedCommand)
        {
            var col = routedCommand.InputGestures;
            if (col != null && col.Count >= 1)
                // Search for the first key gesture
                for (var i = 0; i < col.Count; i++)
                    if (((IList)col)[i] is KeyGesture keyGesture)
                        return keyGesture.GetDisplayStringForCulture(CultureInfo.CurrentCulture);
        }

        return value;
    }

    // When opening the menu item, tell all other menu items at the same
    // level that their submenus should not animate
    private void NotifySiblingsToSuspendAnimation()
    {
        // Don't need to set this property if it is already false
        if (!IsSuspendingPopupAnimation)
        {
            var openedWithKeyboard = GetBoolField(this, BoolField.OpenedWithKeyboard);

            // When opened by the keyboard, don't animate - set menumode on all items
            // otherwise ignore this MenuItem so it animates when opening
            var ignore = openedWithKeyboard ? null : this;

            var parent = ItemsControlFromItemContainer(this);
            MenuBase.SetSuspendingPopupAnimation(parent, ignore, true);

            if (!openedWithKeyboard)
                // Delay setting InMenuMode on this until after bindings have done their
                // work and opened the popup (if it exists)
                Dispatcher.BeginInvoke(DispatcherPriority.Input,
                    (DispatcherOperationCallback)delegate(object arg)
                    {
                        ((MenuItem)arg).IsSuspendingPopupAnimation = true;
                        return null;
                    },
                    this);
            else
                SetBoolField(this, BoolField.OpenedWithKeyboard, false);
        }
    }

    // Set IsSuspendingAnimation=false on all our children
    private void NotifyChildrenToResumeAnimation()
    {
        MenuBase.SetSuspendingPopupAnimation(this, null, false);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new MenuItemAutomationPeer(this);
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        UpdateRole();
#if OLD_AUTOMATION
        CoerceValue(AutomationProvider.AcceleratorKeyProperty);
#endif
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        PrepareMenuItem(element, item);
    }

    internal static void PrepareMenuItem(DependencyObject element, object item)
    {
        if (element is MenuItem menuItem)
        {
            if (item is ICommand command)
                if (!menuItem.HasNonDefaultValue(CommandProperty))
                    menuItem.Command = command;

            if (GetBoolField(menuItem, BoolField.CanExecuteInvalid)) menuItem.UpdateCanExecute();
        }
        else
        {
            if (item is Separator separator)
            {
                var vs = separator.GetValueSource(StyleProperty, null, out var hasModifiers);
                if (vs <= BaseValueSourceInternal.ImplicitReference)
                    separator.SetResourceReference(StyleProperty, SeparatorStyleKey);

                separator.DefaultStyleKey = SeparatorStyleKey;
            }
        }
    }

    protected virtual void OnClick()
    {
        OnClickImpl(false);
    }

    internal virtual void OnClickCore(bool userInitiated)
    {
        OnClick();
    }

    internal void OnClickImpl(bool userInitiated)
    {
        if (IsCheckable) SetCurrentValueInternal(IsCheckedProperty, BooleanBoxes.Box(!IsChecked));
        // Sub menu items will always be focused if they are moused over or keyboard navigated onto.
        // When you click on a top-level menu item it should take focus.
        // Sub menu items will not be focused if the mouse has moved out of
        // the active hierarchy and has not settled on a new hierarchy yet.
        if (!IsKeyboardFocusWithin) FocusOrSelect();

        // Raise the preview click.  This will be handled by the parent menu and cause this submenu to disappear.
        // It will also block until render-priority queue items have completed.
        RaiseEvent(new RoutedEventArgs(PreviewClickEvent, this));

        // Raise the automation event first *before* raising the Click event -
        // otherwise automation may not get the event until after raising the click
        // event returns, which could be problematic if the handler for that event
        // displayed a modal dialog or did other significant work.
        if (AutomationPeer.ListenerExists(AutomationEvents.InvokePatternOnInvoked))
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(this);
            peer?.RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);
        }

        // We have just caused all the popup windows to be hidden and queued for async
        // destroy (at < render priority).  Hiding the window will cause the underlying windows
        // to be queued for repaint -- we need to wait for any windows in our context to repaint.
        Dispatcher.BeginInvoke(DispatcherPriority.Render, new DispatcherOperationCallback(InvokeClickAfterRender),
            userInitiated);
    }

    private object InvokeClickAfterRender(object arg)
    {
        var userInitiated = (bool)arg;
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        CommandHelpers.CriticalExecuteCommandSource(this, userInitiated);
        return null;
    }


    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!e.Handled)
        {
            HandleMouseDown(e);
            UpdateIsPressed();
            if (e.UserInitiated) _userInitiatedPress = true;
        }

        base.OnMouseLeftButtonDown(e);
    }


    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        if (!e.Handled)
        {
            HandleMouseDown(e);
            if (e.UserInitiated) _userInitiatedPress = true;
        }

        base.OnMouseRightButtonDown(e);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!e.Handled)
        {
            HandleMouseUp(e);
            UpdateIsPressed();
            _userInitiatedPress = false;
        }

        base.OnMouseLeftButtonUp(e);
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        if (!e.Handled)
        {
            HandleMouseUp(e);
            _userInitiatedPress = false;
        }

        base.OnMouseRightButtonUp(e);
    }

    private void HandleMouseDown(MouseButtonEventArgs e)
    {
        // ((0, 0), RenderSize) is the closest we can get to checking if the
        // mouse event was on the header portion of the MenuItem (i.e. not on
        // any part of the submenu)
        Rect r = new(new Point(), RenderSize);

        if (r.Contains(e.GetPosition(this)))
            if (e.ChangedButton == MouseButton.Left || (e.ChangedButton == MouseButton.Right && InsideContextMenu))
            {
                // Click happens on down for headers
                var role = Role;

                if (role is MenuItemRole.TopLevelHeader or MenuItemRole.SubmenuHeader) ClickHeader();
            }

        // Handle mouse messages b/c they were over me, I just didn't use it
        e.Handled = true;
    }

    private void HandleMouseUp(MouseButtonEventArgs e)
    {
        // See comment above in HandleMouseDown.
        Rect r = new(new Point(), RenderSize);

        if (r.Contains(e.GetPosition(this)))
            if (e.ChangedButton == MouseButton.Left || (e.ChangedButton == MouseButton.Right && InsideContextMenu))
            {
                // Click happens on up for items
                var role = Role;

                if (role is MenuItemRole.TopLevelItem or MenuItemRole.SubmenuItem)
                {
                    if (_userInitiatedPress)
                        ClickItem(e.UserInitiated);
                    else
                        // This is the case where the mouse down happened on a different element
                        // but the mouse up is happening on the menuitem. this is to prevent spoofing
                        // attacks where someone substitutes an element with a menu item
                        ClickItem(false);
                }
                // Need to close on second click
                /*
                // Click happens on up for top level items that are already open
                if (role == MenuItemRole.TopLevelHeader && IsSubmenuOpen)
                {
                    ClickHeader();
                    e.Handled = true;
                }
                */
            }

        if (e.ChangedButton != MouseButton.Right || InsideContextMenu)
            // Handle all clicks unless there's a possibility of a ContextMenu inside a Menu.
            e.Handled = true;
    }

    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        var menuItem = sender as MenuItem;
        var isScope = false;

        if (e.Target == null)
        {
            // MenuItem access key should not work if something else beside MenuBase has capture
            if (Mouse.Captured is null or MenuBase)
            {
                e.Target = menuItem;

                // special case is if we are the original source and our submenu is open,
                // this is the case where the mouse moved over the header and focus is on
                // the menu item but really you want to access key processing to be in your
                // submenu.
                // This assumes that no one will ever directly register a MenuItem with the AKM.
                if (e.OriginalSource == menuItem && menuItem.IsSubmenuOpen) isScope = true;
            }
            else
            {
                e.Handled = true;
            }
        }
        else if (e.Scope == null)
        {
            // We want menu items to be a scope, but not for any AKs in its header.

            // If e.Target is already filled in, check if it's a MenuItem.
            // If it is and it's not us, we are its scope (i.e. we're the first MenuItem
            // above it in the chain).  If it's not a MenuItem, we have to take the long way.
            if (e.Target != menuItem && e.Target is MenuItem)
            {
                isScope = true;
            }
            else
            {
                // This case handles when you have some non-MenuItem in a menu that can be
                // the target of access keys, like a Button.

                // MenuItems are a scope for all access keys which are outside of themselves.
                // e.Source is the logical element in which the event was raised.
                // If we can walk from the source to ourselves, then we are not correct
                // scope of this access key; some parent should be.

                var source = e.Source as DependencyObject;

                while (source != null)
                {
                    // If we walk up to this Menuitem, we are not the scope.
                    if (source == menuItem) break;


                    // If we walk up to an item which is one of our children, we are their scope.
                    if (source is UIElement uiElement && ItemsControlFromItemContainer(uiElement) == menuItem)
                    {
                        isScope = true;
                        break;
                    }

                    source = GetFrameworkParent(source);
                }
            }
        }

        if (isScope)
        {
            e.Scope = menuItem;
            e.Handled = true;
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);

        var role = Role;

        // When we're a top-level menuitem we have to check if the menu has capture.
        // If it doesn't we fall to the else below where we are just mousing around
        // the top-level menuitems.
        // (Note that Submenu items/headers do not have to look for capture.)
        if (((role == MenuItemRole.TopLevelHeader || role == MenuItemRole.TopLevelItem) && IsInMenuMode)
            || role == MenuItemRole.SubmenuHeader || role == MenuItemRole.SubmenuItem)
        {
            MouseLeaveInMenuMode(role);
        }
        else
        {
            // Here we don't have capture and we're just mousing over
            // top-level menu items.  IsSelected should correspond to IsMouseOver.
            if (IsMouseOver != IsSelected) SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.Box(IsMouseOver));
        }

        UpdateIsPressed();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Ignore any mouse moves on ourselves while the popup is opening.
        if (ItemsControlFromItemContainer(this) is MenuItem parent &&
            GetBoolField(parent, BoolField.MouseEnterOnMouseMove))
        {
            SetBoolField(parent, BoolField.MouseEnterOnMouseMove, false);
            MouseEnterHelper();
        }
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        MouseEnterHelper();
    }

    private void MouseEnterHelper()
    {
        var parent = ItemsControlFromItemContainer(this);
        // Do not enter and highlight this item until the popup has opened
        // This prevents immediately selecting a submenu item when opening the menu
        // because the mouse was already where the menu item appeared
        if (parent == null || !GetBoolField(parent, BoolField.IgnoreMouseEvents))
        {
            var role = Role;

            // When we're a top-level menuitem we have to check if the menu has capture.
            // If it doesn't we fall to the else below where we are just mousing around
            // the top-level menuitems.
            // (Note that Submenu items/headers do not have to look for capture.)
            if (((role == MenuItemRole.TopLevelHeader || role == MenuItemRole.TopLevelItem) && OpenOnMouseEnter)
                || role == MenuItemRole.SubmenuHeader || role == MenuItemRole.SubmenuItem)
            {
                MouseEnterInMenuMode(role);
            }
            else
            {
                // Here we don't have capture and we're just mousing over
                // top-level menu items.  IsSelected should correspond to IsMouseOver.
                if (IsMouseOver != IsSelected)
                    SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.Box(IsMouseOver));
            }

            UpdateIsPressed();
        }
        else if (parent is MenuItem)
        {
            SetBoolField(parent, BoolField.MouseEnterOnMouseMove, true);
        }
    }

    private void MouseEnterInMenuMode(MenuItemRole role)
    {
        switch (role)
        {
            case MenuItemRole.TopLevelHeader:
            case MenuItemRole.TopLevelItem:
            {
                // When mousing over a top-level hierarchy, it should open immediately.
                if (!IsSubmenuOpen) OpenHierarchy(role);
            }
                break;

            case MenuItemRole.SubmenuHeader:
            case MenuItemRole.SubmenuItem:
            {
                // If the current sibling has an open hierarchy, we cannot
                // move focus/selection immediately.  Instead we must set
                // a timer to open after MenuShowDelay ms.  If the sibling has
                // no hierarchy open, it is safe to select the item immediately.
                var sibling = CurrentSibling;

                if (sibling == null || !sibling.IsSubmenuOpen)
                {
                    if (!IsSubmenuOpen)
                    {
                        // Try to focus/select this item.
                        FocusOrSelect();
                    }
                    else
                    {
                        // If the submenu is open, then it should already be selected.
                        Debug.Assert(IsSelected, "When IsSubmenuOpen = true, IsSelected should be true as well");

                        // Need to make sure that when we leave the hierarchy and come back
                        // that the item is highlighted.
                        IsHighlighted = true;
                    }
                }
                else
                {
                    // Highlight this item and remove the highlight
                    // from its sibling selected MenuItem
                    sibling.IsHighlighted = false;
                    IsHighlighted = true;
                }

                // If the submenu isn't open already, OpenHierarchy after MenuShowDelay ms
                if (!IsSelected || !IsSubmenuOpen)
                    // When the timout happens, OpenHierarchy will select this item
                    SetTimerToOpenHierarchy();
            }
                break;
        }


        // Now that we're over this menu hierarchy with the mouse, we
        // should stop any timers which might cause this hierarchy to close.
        StopTimer(ref _closeHierarchyTimer);
    }

    private void MouseLeaveInMenuMode(MenuItemRole role)
    {
        // When mouse moves out of a submenu item, we should deselect
        // the item.  This is what Win32 does, and our menus don't
        // feel right without it.
        if (role is MenuItemRole.SubmenuHeader or MenuItemRole.SubmenuItem)
        {
            if (GetBoolField(this, BoolField.IgnoreNextMouseLeave))
            {
                // The mouse was within a submenu that closed. A submenu header is receiving this
                // message, but we want to ignore this one.
                SetBoolField(this, BoolField.IgnoreNextMouseLeave, false);
            }
            else
            {
                if (!IsSubmenuOpen)
                {
                    // When the submenu isn't open we can deselect the item right away.
                    if (IsSelected)
                        SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.FalseBox);
                    else
                        // If it's not selected it might just be highlighted,
                        // so remove the highlight.
                        IsHighlighted = false;

                    if (IsKeyboardFocusWithin)
                    {
                        var parent = ItemsControlFromItemContainer(this);
                        parent?.Focus();
                    }
                }
                else
                {
                    // If the submenu is open and the mouse moved to some sibling
                    // hierarchy, we need to delay and deselect the item after
                    // MenuShowDelay ms, as long as the item doesn't get re-selected.
                    if (IsMouseOverSibling) SetTimerToCloseHierarchy();
                }
            }
        }

        // No matter what, we've left the menu item and we should
        // stop any timer which would cause the item to open.
        StopTimer(ref _openHierarchyTimer);
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);

        // Focus drives selection.  If a MenuItem is focused, it should
        // select itself.
        if (!e.Handled && e.NewFocus == this) SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.TrueBox);
    }

    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);

        if (IsKeyboardFocusWithin && !IsSelected)
            // If an item within us got focus (probably programatically), we need to become selected
            SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.TrueBox);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        var handled = false;

        var key = e.Key;
        var role = Role;
        var flowDirection = FlowDirection;

        // In Right to Left mode we switch Right and Left keys
        if (flowDirection == FlowDirection.RightToLeft)
        {
            if (key == Key.Right)
                key = Key.Left;
            else if (key == Key.Left) key = Key.Right;
        }

        switch (key)
        {
            case Key.Tab:
                if (role == MenuItemRole.SubmenuHeader && IsSubmenuOpen && CurrentSelection == null)
                {
                    if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
                        NavigateToEnd(new ItemNavigateArgs(e.Device, Keyboard.Modifiers));
                    else
                        NavigateToStart(new ItemNavigateArgs(e.Device, Keyboard.Modifiers));

                    handled = true;
                }

                break;

            case Key.Right:
                if (role == MenuItemRole.SubmenuHeader && !IsSubmenuOpen)
                {
                    OpenSubmenuWithKeyboard();
                    handled = true;
                }

                break;

            case Key.Enter:
            {
                if (role is MenuItemRole.SubmenuItem or MenuItemRole.TopLevelItem)
                {
                    Debug.Assert(IsHighlighted,
                        "MenuItem got Key.Enter but was not highlighted -- focus did not follow highlight?");
                    ClickItem(e.UserInitiated);
                    handled = true;
                }
                else if (role == MenuItemRole.TopLevelHeader)
                {
                    // should this and the next one fire click events as well?
                    OpenSubmenuWithKeyboard();
                    handled = true;
                }
                else if (role == MenuItemRole.SubmenuHeader && !IsSubmenuOpen)
                {
                    OpenSubmenuWithKeyboard();
                    handled = true;
                }
            }
                break;

            // If a menuitem gets a down or up key and the submenu is open, we should focus the first or last
            // item in the submenu (respectively).  If the submenu is not opened, this will be handled by Menu.
            case Key.Down:
            {
                if (role == MenuItemRole.SubmenuHeader && IsSubmenuOpen && CurrentSelection == null)
                {
                    NavigateToStart(new ItemNavigateArgs(e.Device, Keyboard.Modifiers));
                    handled = true;
                }
            }
                break;

            case Key.Up:
            {
                if (role == MenuItemRole.SubmenuHeader && IsSubmenuOpen && CurrentSelection == null)
                {
                    NavigateToEnd(new ItemNavigateArgs(e.Device, Keyboard.Modifiers));
                    handled = true;
                }
            }
                break;

            case Key.Left:
            case Key.Escape:
            {
                // If Left or Escape is pressed on a Submenu Item or Header, the submenu should be closed.
                // Closing the submenu will move focus out of the submenu and onto the parent MenuItem.
                if (role is not MenuItemRole.TopLevelHeader and not MenuItemRole.TopLevelItem)
                    if (IsSubmenuOpen)
                    {
                        SetCurrentValueInternal(IsSubmenuOpenProperty, BooleanBoxes.FalseBox);
                        handled = true;
                    }
            }
                break;
        }


        if (!handled)
        {
            var parent = ItemsControlFromItemContainer(this);
            /*
             * This sets the ignore flag and adds a dispatcher that will run after all rendering has completed.
             * parent can be null when this is in the visual tree but not in an ItemsList.  Not recomended but still possible.
             * The IgnoreFlag could be set if multiple KeyPresses happen before the key ups.  There only needs to be one dispatcher
             * on the queue.
             * */
            if (parent != null && !GetBoolField(parent, BoolField.IgnoreMouseEvents))
            {
                //Ignore Mouse Events
                SetBoolField(parent, BoolField.IgnoreMouseEvents, true);

                // MenuItem should ignore any mouse enter or move events until the menu has fully
                // moved.  So this is added to the Dispatcher with Background
                parent.Dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(delegate
                {
                    SetBoolField(parent, BoolField.IgnoreMouseEvents, false);
                    return null;
                }), null);
            }

            // Use the unadulterated e.Key here because the later translation
            // to FocusNavigationDirection takes this into account.
            handled = MenuItemNavigate(e.Key, e.KeyboardDevice.Modifiers);
        }

        if (handled) e.Handled = true;
    }

    protected override void OnAccessKey(AccessKeyEventArgs e)
    {
        base.OnAccessKey(e);

        if (!e.IsMultiple)
        {
            var type = Role;

            switch (type)
            {
                case MenuItemRole.TopLevelItem:
                case MenuItemRole.SubmenuItem:
                {
                    ClickItem(e.UserInitiated);
                }
                    break;

                case MenuItemRole.TopLevelHeader:
                case MenuItemRole.SubmenuHeader:
                {
                    OpenSubmenuWithKeyboard();
                }
                    break;
            }
        }
    }

    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        // We use visual triggers to place the popup based on RoleProperty.
        // Update the RoleProperty when Items property changes so popup can be placed accordingly.
        UpdateRole();
        base.OnItemsChanged(e);
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        var ret = item is MenuItem or Separator;
        if (!ret) _currentItem = item;

        return ret;
    }

    protected override bool ShouldApplyItemContainerStyle(DependencyObject container, object item)
    {
        if (item is Separator) return false;

        return base.ShouldApplyItemContainerStyle(container, item);
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        var currentItem = _currentItem;
        _currentItem = null;

        if (UsesItemContainerTemplate)
        {
            var itemContainerTemplate = ItemContainerTemplateSelector.SelectTemplate(currentItem, this);
            if (itemContainerTemplate != null)
            {
                object itemContainer = itemContainerTemplate.LoadContent();
                if (itemContainer is MenuItem or Separator) return itemContainer as DependencyObject;

                throw new InvalidOperationException(SR.Format(SR.InvalidItemContainer, GetType().Name, nameof(MenuItem),
                    nameof(Separator), itemContainer));
            }
        }

        return new MenuItem();
    }

    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        UpdateRole();

        // Windows OS bug:1988393; DevDiv bug:107459
        // MenuItem template contains ItemsPresenter where Grid.IsSharedSizeScope="true" and need to inherits PrivateSharedSizeScopeProperty value
        // Property inheritance walk the locial tree if possible and skip the visual tree where ItemsPresenter is
        // Workaround here will be to copy the property value from MenuItem visual parent

        var newParent = VisualTreeHelper.GetParentInternal(this);

        // logical parent != null
        // visual parent != null
        // logical parent != visual parent <-- we are in the MenuItem is a logical child of a MenuItem case, not a data container case
        // --- Set one-way binding with visual parent for DefinitionBase.PrivateSharedSizeScopeProperty
        // NOTE: It seems impossible to get shared size scope to work in this hierarchical scenario
        // under normal conditions, so putting this binding here without respecting an author's desire for
        // shared size scope on the MenuItem container should be OK, since they wouldn't be able to
        // get it to work anyway.
        if (Parent != null && newParent != null && Parent != newParent)
        {
            Binding binding = new()
            {
                Path = new PropertyPath(DefinitionBase.PrivateSharedSizeScopeProperty),
                Mode = BindingMode.OneWay,
                Source = newParent
            };
            BindingOperations.SetBinding(this, DefinitionBase.PrivateSharedSizeScopeProperty, binding);
        }

        // visual parent == null
        // --- Clear binding for DefinitionBase.PrivateSharedSizeScopeProperty
        if (newParent == null) BindingOperations.ClearBinding(this, DefinitionBase.PrivateSharedSizeScopeProperty);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _submenuPopup?.Closed -= OnPopupClosed;
        _submenuPopup = GetTemplateChild(PopupTemplateName) as Popup;
        _submenuPopup?.Closed += OnPopupClosed;
    }


    private void SetMenuMode(bool menuMode)
    {
        Debug.Assert(Role is MenuItemRole.TopLevelHeader or MenuItemRole.TopLevelItem, "MenuItem was not top-level");


        if (LogicalParent is MenuBase parentMenu)
            if (parentMenu.IsMenuMode != menuMode)
                parentMenu.IsMenuMode = menuMode;
    }

    internal static void SetInsideContextMenuProperty(UIElement element, bool value)
    {
        element.SetValue(InsideContextMenuProperty, BooleanBoxes.Box(value));
    }


    internal void ClickItem()
    {
        ClickItem(false);
    }

    private void ClickItem(bool userInitiated)
    {
        try
        {
            OnClickCore(userInitiated);
        }
        finally
        {
            // When you click a top-level item, we need to exit menu mode.
            if (Role == MenuItemRole.TopLevelItem && !StaysOpenOnClick) SetMenuMode(false);
        }
    }

    internal void ClickHeader()
    {
        if (!IsKeyboardFocusWithin) FocusOrSelect();

        if (IsSubmenuOpen)
        {
            if (Role == MenuItemRole.TopLevelHeader) SetMenuMode(false);
        }
        else
        {
            // Immediately open the menu when it's clicked. This will stop any
            // timers to open or close the submenu.
            OpenMenu();
        }
    }

    internal bool OpenMenu()
    {
        if (!IsSubmenuOpen)
        {
            // Verify that the parent of the MenuItem is valid;
            var owner = ItemsControlFromItemContainer(this);
            owner ??= VisualTreeHelper.GetParent(this) as ItemsControl;

            if (owner is not null and (MenuItem or MenuBase))
            {
                // Parent must be MenuItem or MenuBase in order for menus to open.
                // Otherwise, odd behavior will occur.
                SetCurrentValueInternal(IsSubmenuOpenProperty, BooleanBoxes.TrueBox);
                return true; // The value was actually changed
            }
        }

        return false;
    }

    internal void OpenSubmenuWithKeyboard()
    {
        SetBoolField(this, BoolField.OpenedWithKeyboard, true);
        if (OpenMenu()) NavigateToStart(new ItemNavigateArgs(Keyboard.PrimaryDevice, Keyboard.Modifiers));
    }

    private bool MenuItemNavigate(Key key, ModifierKeys modifiers)
    {
        if (key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            var parent = ItemsControlFromItemContainer(this);
            if (parent != null)
            {
                if (!parent.HasItems) return false;

                var count = parent.Items.Count;

                // Optimize for the case where the submenu contains one item.

                if (count == 1 && parent is not Menu)
                    // Return true if we were navigating up/down (we cycled around).
                    if (key == Key.Up && key == Key.Down)
                        return true;

                object previousFocus = Keyboard.FocusedElement;
                parent.NavigateByLine(parent.FocusedInfo, KeyboardNavigation.KeyToTraversalDirection(key),
                    new ItemNavigateArgs(Keyboard.PrimaryDevice, modifiers));
                object currentFocus = Keyboard.FocusedElement;
                if (currentFocus != previousFocus && currentFocus != this) return true;
            }
        }

        return false;
    }

    private static bool IsMouseReallyOver(FrameworkElement elem)
    {
        var isMouseOver = elem.IsMouseOver;

        if (isMouseOver)
            if (Mouse.Captured == elem && Mouse.DirectlyOver == elem)
                // The mouse is not over any of the children of this captured element.
                // Assuming that this means that the mouse is not really over the element.
                return false;

        return isMouseOver;
    }

    private void OpenHierarchy(MenuItemRole role)
    {
        FocusOrSelect();

        if (role is MenuItemRole.TopLevelHeader or MenuItemRole.SubmenuHeader) OpenMenu();
    }

    private void FocusOrSelect()
    {
        // Setting focus will cause the item to be selected,
        // but if we fail to focus we should still select.
        // (This is to help enable focusless menus).
        // Check IsKeyboardFocusWithin to allow rich content within the menuitem.
        if (!IsKeyboardFocusWithin
            // But only acquire focus if the window we are inside of is currently active or there is no window.
            // Otherwise we would potentially steal focus from other applications.
            && (Window.GetWindow(this)?.IsActive ?? true))
            Focus();

        if (!IsSelected)
            // If it's already focused, make sure it's also selected.
            SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.TrueBox);

        // If the item is selected we should ensure that it's highlighted.
        if (IsSelected && !IsHighlighted) IsHighlighted = true;
    }

    private void SetTimerToOpenHierarchy()
    {
        if (_openHierarchyTimer == null)
        {
            _openHierarchyTimer = new DispatcherTimer(DispatcherPriority.Normal);
            _openHierarchyTimer.Tick += delegate
            {
                OpenHierarchy(Role);
                StopTimer(ref _openHierarchyTimer);
            };
        }
        else
        {
            _openHierarchyTimer.Stop();
        }

        StartTimer(_openHierarchyTimer);
    }

    private void SetTimerToCloseHierarchy()
    {
        if (_closeHierarchyTimer == null)
        {
            _closeHierarchyTimer = new DispatcherTimer(DispatcherPriority.Normal);
            _closeHierarchyTimer.Tick += delegate
            {
                // Deselect the item; will remove highlight and collapse hierarchy.
                SetCurrentValueInternal(IsSelectedProperty, BooleanBoxes.FalseBox);
                StopTimer(ref _closeHierarchyTimer);
            };
        }
        else
        {
            _closeHierarchyTimer.Stop();
        }

        StartTimer(_closeHierarchyTimer);
    }

    private void StopTimer(ref DispatcherTimer timer)
    {
        timer?.Stop();
        timer = null;
    }

    private void StartTimer(DispatcherTimer timer)
    {
        Debug.Assert(timer != null, "timer should not be null.");
        Debug.Assert(!timer.IsEnabled, "timer should not be running.");

        timer.Interval = TimeSpan.FromMilliseconds(SystemParameters.MenuShowDelay);
        timer.Start();
    }

    private static object OnCoerceAcceleratorKey(DependencyObject d, object value)
    {
        if (value == null)
        {
            var inputGestureText = ((MenuItem)d).InputGestureText;
            if (inputGestureText != string.Empty) value = inputGestureText;
        }

        return value;
    }

    private static bool GetBoolField(UIElement element, BoolField field)
    {
        return ((BoolField)element.GetValue(BooleanFieldStoreProperty) & field) != 0;
    }

    private static void SetBoolField(UIElement element, BoolField field, bool value)
    {
        if (value)
            element.SetValue(BooleanFieldStoreProperty, (BoolField)element.GetValue(BooleanFieldStoreProperty) | field);
        else
            element.SetValue(BooleanFieldStoreProperty,
                (BoolField)element.GetValue(BooleanFieldStoreProperty) & ~field);
    }

    [Flags]
    private enum BoolField
    {
        OpenedWithKeyboard = 0x01,
        IgnoreNextMouseLeave = 0x02,
        IgnoreMouseEvents = 0x04,
        MouseEnterOnMouseMove = 0x08,
        CanExecuteInvalid = 0x10
    }
}