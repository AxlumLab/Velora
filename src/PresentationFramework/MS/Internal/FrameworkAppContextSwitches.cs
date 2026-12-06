// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.CompilerServices;

// When building PresentationFramework, 'LocalAppContext' from WindowsBase.dll conflicts
// with 'LocalAppContext' from PresentationCore.dll since there is InternalsVisibleTo set
#pragma warning disable CS0436 // Type conflicts with imported type

namespace MS.Internal;

internal static class FrameworkAppContextSwitches
{
    internal const string DoNotApplyLayoutRoundingToMarginsAndBorderThicknessSwitchName =
        "Switch.MS.Internal.DoNotApplyLayoutRoundingToMarginsAndBorderThickness";

    internal const string GridStarDefinitionsCanExceedAvailableSpaceSwitchName =
        "Switch.System.Windows.Controls.Grid.StarDefinitionsCanExceedAvailableSpace";

    internal const string SelectionPropertiesCanLagBehindSelectionChangedEventSwitchName =
        "Switch.System.Windows.Controls.TabControl.SelectionPropertiesCanLagBehindSelectionChangedEvent";

    internal const string DoNotUseFollowParentWhenBindingToADODataRelationSwitchName =
        "Switch.System.Windows.Data.DoNotUseFollowParentWhenBindingToADODataRelation";


    // Switch to enable non-adorner based rendering of TextSelection in TextBox and PasswordBox.
    internal const string UseAdornerForTextboxSelectionRenderingSwitchName =
        "Switch.System.Windows.Controls.Text.UseAdornerForTextboxSelectionRendering";


    // Switch to enable appending the local assembly version to the Uri being set for ResourceDictionary.Source via Baml2006ReaderInternal.
    internal const string AppendLocalAssemblyVersionForSourceUriSwitchName =
        "Switch.System.Windows.Baml2006.AppendLocalAssemblyVersionForSourceUri";


    // Switch to enable IList indexer hiding a custom indexer in a binding path
    internal const string IListIndexerHidesCustomIndexerSwitchName =
        "Switch.System.Windows.Data.Binding.IListIndexerHidesCustomIndexer";


    // Switch to enable keyboard navigation from a hyperlink to go to the wrong place
    internal const string KeyboardNavigationFromHyperlinkInItemsControlIsNotRelativeToFocusedElementSwitchName =
        "Switch.System.Windows.Controls.KeyboardNavigationFromHyperlinkInItemsControlIsNotRelativeToFocusedElement";


    // Switch to opt-out of the ItemAutomationPeer weak-reference.
    // Setting this to true can avoid NRE crashes, but re-introduces memory leaks
    internal const string ItemAutomationPeerKeepsItsItemAliveSwitchName =
        "Switch.System.Windows.Automation.Peers.ItemAutomationPeerKeepsItsItemAlive";


    // Switch to opt-out Fluent theme Window Backdrop feature
    internal const string DisableFluentThemeWindowBackdropSwitchName =
        "Switch.System.Windows.Appearance.DisableFluentThemeWindowBackdrop";


    // Switch to disable DynamicResource optimizations
    internal const string DisableDynamicResourceOptimizationSwitchName =
        "Switch.System.Windows.Controls.DisableDynamicResourceOptimization";

    // Opt-out of blocking non-pack absolute URIs and UNC paths on Uri/ImageSource properties
    // in the restrictive XAML reader, and of TextRange.Load engaging the restrictive reader.
    internal const string OptOutOfRestrictiveXamlUriBlockSwitchName =
        "Switch.System.Windows.Markup.OptOutOfRestrictiveXamlUriBlock";

    // Opt-out of blocking WebBrowser, Frame, NavigationWindow in the restrictive XAML reader.
    internal const string OptOutOfNavigationTypeRestrictiveXamlBlockSwitchName =
        "Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock";

    internal const string OptOutOfRestrictiveXamlNavigationBlockSwitchName =
        "Switch.System.Windows.Navigation.OptOutOfRestrictiveXamlNavigationBlock";

    // Swtich to disable DWM crash containment
    internal const string DisableDWMCrashContainmentSwitchName =
        "Switch.System.Windows.Media.DisableDWMCrashContainment";

    private static int _doNotApplyLayoutRoundingToMarginsAndBorderThickness;
    private static int _gridStarDefinitionsCanExceedAvailableSpace;
    private static int _selectionPropertiesCanLagBehindSelectionChangedEvent;
    private static int _doNotUseFollowParentWhenBindingToADODataRelation;
    private static int _useAdornerForTextboxSelectionRendering;
    private static int _AppendLocalAssemblyVersionForSourceUriSwitchName;
    private static int _IListIndexerHidesCustomIndexer;
    private static int _KeyboardNavigationFromHyperlinkInItemsControlIsNotRelativeToFocusedElement;
    private static int _ItemAutomationPeerKeepsItsItemAlive;
    private static int _DisableFluentThemeWindowBackdrop;
    private static int _DisableDynamicResourceOptimization;
    private static int _optOutOfRestrictiveXamlUriBlock;
    private static int _optOutOfNavigationTypeRestrictiveXamlBlock;
    private static int _optOutOfRestrictiveXamlNavigationBlock;
    private static int _disableDWMCrashContainment;

    public static bool DoNotApplyLayoutRoundingToMarginsAndBorderThickness
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DoNotApplyLayoutRoundingToMarginsAndBorderThicknessSwitchName,
            ref _doNotApplyLayoutRoundingToMarginsAndBorderThickness);
    }

    public static bool GridStarDefinitionsCanExceedAvailableSpace
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(GridStarDefinitionsCanExceedAvailableSpaceSwitchName,
            ref _gridStarDefinitionsCanExceedAvailableSpace);
    }

    public static bool SelectionPropertiesCanLagBehindSelectionChangedEvent
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(SelectionPropertiesCanLagBehindSelectionChangedEventSwitchName,
            ref _selectionPropertiesCanLagBehindSelectionChangedEvent);
    }

    public static bool DoNotUseFollowParentWhenBindingToADODataRelation
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DoNotUseFollowParentWhenBindingToADODataRelationSwitchName,
            ref _doNotUseFollowParentWhenBindingToADODataRelation);
    }

    public static bool UseAdornerForTextboxSelectionRendering
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(UseAdornerForTextboxSelectionRenderingSwitchName,
            ref _useAdornerForTextboxSelectionRendering);
    }

    public static bool AppendLocalAssemblyVersionForSourceUri
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(AppendLocalAssemblyVersionForSourceUriSwitchName,
            ref _AppendLocalAssemblyVersionForSourceUriSwitchName);
    }

    public static bool IListIndexerHidesCustomIndexer
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(IListIndexerHidesCustomIndexerSwitchName,
            ref _IListIndexerHidesCustomIndexer);
    }

    public static bool KeyboardNavigationFromHyperlinkInItemsControlIsNotRelativeToFocusedElement
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(
            KeyboardNavigationFromHyperlinkInItemsControlIsNotRelativeToFocusedElementSwitchName,
            ref _KeyboardNavigationFromHyperlinkInItemsControlIsNotRelativeToFocusedElement);
    }

    public static bool ItemAutomationPeerKeepsItsItemAlive
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(ItemAutomationPeerKeepsItsItemAliveSwitchName,
            ref _ItemAutomationPeerKeepsItsItemAlive);
    }

    public static bool DisableFluentThemeWindowBackdrop
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableFluentThemeWindowBackdropSwitchName,
            ref _DisableFluentThemeWindowBackdrop);
    }

    public static bool DisableDynamicResourceOptimization
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableDynamicResourceOptimizationSwitchName,
            ref _DisableDynamicResourceOptimization);
    }

    public static bool OptOutOfRestrictiveXamlUriBlock
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(OptOutOfRestrictiveXamlUriBlockSwitchName,
            ref _optOutOfRestrictiveXamlUriBlock);
    }

    public static bool OptOutOfNavigationTypeRestrictiveXamlBlock
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(OptOutOfNavigationTypeRestrictiveXamlBlockSwitchName,
            ref _optOutOfNavigationTypeRestrictiveXamlBlock);
    }

    public static bool OptOutOfRestrictiveXamlNavigationBlock
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(OptOutOfRestrictiveXamlNavigationBlockSwitchName,
            ref _optOutOfRestrictiveXamlNavigationBlock);
    }

    public static bool DisableDWMCrashContainment
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => LocalAppContext.GetCachedSwitchValue(DisableDWMCrashContainmentSwitchName,
            ref _disableDWMCrashContainment);
    }
}

#pragma warning restore CS0436 // Type conflicts with imported type