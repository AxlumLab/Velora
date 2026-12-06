// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;
#if OLD_AUTOMATION
using System.Windows.Automation.Provider;
#endif

namespace System.Windows.Controls;

#if OLD_AUTOMATION
[Automation(AccessibilityControlType = "Menu")]
#endif
public class Menu : MenuBase
{
    public static readonly DependencyProperty IsMainMenuProperty =
        DependencyProperty.Register(
            "IsMainMenu",
            typeof(bool),
            typeof(Menu),
            new FrameworkPropertyMetadata(
                BooleanBoxes.TrueBox,
                OnIsMainMenuChanged));

    private static readonly DependencyObjectType _dType;


    private KeyboardNavigation.EnterMenuModeEventHandler _enterMenuModeHandler;

    static Menu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Menu), new FrameworkPropertyMetadata(typeof(Menu)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Menu));

        ItemsPanelProperty.OverrideMetadata(typeof(Menu), new FrameworkPropertyMetadata(GetDefaultPanel()));
        IsTabStopProperty.OverrideMetadata(typeof(Menu), new FrameworkPropertyMetadata(false));

        KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(typeof(Menu),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(Menu),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));

        EventManager.RegisterClassHandler(typeof(Menu), AccessKeyManager.AccessKeyPressedEvent,
            new AccessKeyPressedEventHandler(OnAccessKeyPressed));

        ControlsTraceLogger.AddControl(TelemetryControls.Menu);
    }

    public bool IsMainMenu
    {
        get => (bool)GetValue(IsMainMenuProperty);
        set => SetValue(IsMainMenuProperty, BooleanBoxes.Box(value));
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 28;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static ItemsPanelTemplate GetDefaultPanel()
    {
        FrameworkElementFactory panel = new(typeof(WrapPanel));
        ItemsPanelTemplate template = new(panel);
        template.Seal();
        return template;
    }

    private static void OnIsMainMenuChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var menu = d as Menu;
        if ((bool)e.NewValue)
            menu.SetupMainMenu();
        else
            menu.CleanupMainMenu();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new MenuAutomationPeer(this);
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        if (IsMainMenu) SetupMainMenu();
    }

    private void SetupMainMenu()
    {
        if (_enterMenuModeHandler == null)
        {
            _enterMenuModeHandler = OnEnterMenuMode;
            KeyboardNavigation.Current.EnterMenuMode += _enterMenuModeHandler;
        }
    }

    private void CleanupMainMenu()
    {
        if (_enterMenuModeHandler != null) KeyboardNavigation.Current.EnterMenuMode -= _enterMenuModeHandler;
    }

    private static object OnGetIsMainMenu(DependencyObject d)
    {
        return BooleanBoxes.Box(((Menu)d).IsMainMenu);
    }


    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        MenuItem.PrepareMenuItem(element, item);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;

        var key = e.Key;
        switch (key)
        {
            case Key.Down:
            case Key.Up:
                if (CurrentSelection != null)
                {
                    // Only for non vertical layout Up/Down open the submenu
                    var itemsHost = ItemsHost;
                    var isVertical = itemsHost != null && itemsHost.HasLogicalOrientation &&
                                     itemsHost.LogicalOrientation == Orientation.Vertical;
                    if (!isVertical)
                    {
                        CurrentSelection.OpenSubmenuWithKeyboard();
                        e.Handled = true;
                    }
                }

                break;
            case Key.Left:
            case Key.Right:
                if (CurrentSelection != null)
                {
                    // Only for vertical layout Left/Right open the submenu
                    var itemsHost = ItemsHost;
                    var isVertical = itemsHost != null && itemsHost.HasLogicalOrientation &&
                                     itemsHost.LogicalOrientation == Orientation.Vertical;
                    if (isVertical)
                    {
                        CurrentSelection.OpenSubmenuWithKeyboard();
                        e.Handled = true;
                    }
                }

                break;
        }
    }

    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        if (e.Handled) return;

        // We don't use win32 menu's, so we need to emulate the win32
        // behavior for hitting Space while in menu mode.  Alt+Space
        // will be handled as a SysKey by the DefaultWindowProc, but
        // Alt, then Space needs to be special cased here because we prevent win32.
        // from entering menu mode.  In WPF the equiv. of win32 menu mode is having
        // a main menu with focus and no menu items opened.
        if (e.UserInitiated &&
            e.Text == " " &&
            IsMainMenu &&
            (CurrentSelection == null || !CurrentSelection.IsSubmenuOpen))
        {
            // We need to exit menu mode because it holds capture and prevents
            // the system menu from showing.
            IsMenuMode = false;
            if (PresentationSource.CriticalFromVisual(this) is HwndSource source)
            {
                source.ShowSystemMenu();
                e.Handled = true;
            }
        }
    }

    protected override void HandleMouseButton(MouseButtonEventArgs e)
    {
        base.HandleMouseButton(e);

        if (e.Handled) return;

        if (e.ChangedButton is not MouseButton.Left and not MouseButton.Right) return;

        // We want to dismiss when someone clicks on the menu bar, so
        // really we're interested in clicks that bubble up from an
        // element whose TemplatedParent is the Menu.
        if (IsMenuMode)
            if (e.OriginalSource is FrameworkElement element && (element == this || element.TemplatedParent == this))
            {
                IsMenuMode = false;
                e.Handled = true;
            }
    }

    internal override bool FocusItem(ItemInfo info, ItemNavigateArgs itemNavigateArgs)
    {
        var returnValue = base.FocusItem(info, itemNavigateArgs);
        // Trying to navigate from the current menuitem (this) to an adjacent menuitem.

        if (itemNavigateArgs.DeviceUsed is KeyboardDevice)
            // If the item is a TopLevelHeader then when you navigate onto it, the submenu will open
            // and we should select the first item in the submenu.  The parent MenuItem will take care
            // of opening the submenu but doesn't know whether focus changed because of a mouse action
            // or a keyboard action.  Help out by focusing the first thing in the new submenu.
            // Assume that KeyboardNavigation.Current.Navigate moved focus onto the element onto which
            // it navigated.
            if (info.Container is MenuItem newSelection
                && newSelection.Role == MenuItemRole.TopLevelHeader
                && newSelection.IsSubmenuOpen)
                newSelection.NavigateToStart(itemNavigateArgs);

        return returnValue;
    }


    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
    {
        // If ALT is down, then blend our scope into the one above. Maybe bad, but only if Menu is not top-level.
        if (!(Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt)))
        {
            e.Scope = sender;
            e.Handled = true;
        }
    }

    private bool OnEnterMenuMode(object sender, EventArgs e)
    {
        // Don't enter menu mode if someone has capture
        if (Mouse.Captured != null)
            return false;

        // Need to check that ALT/F10 happened in our source.
        var source = sender as PresentationSource;
        PresentationSource mySource = null;

        mySource = PresentationSource.CriticalFromVisual(this);
        if (source == mySource)
            // Give focus to the first possible element in the ItemsControl
            for (var i = 0; i < Items.Count; i++)
                if (ItemContainerGenerator.ContainerFromIndex(i) is MenuItem menuItem && Items[i] is not Separator)
                    if (menuItem.Focus())
                        return true;

        return false;
    }
}