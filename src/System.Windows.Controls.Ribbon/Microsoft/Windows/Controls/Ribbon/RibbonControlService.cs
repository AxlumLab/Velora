// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


#region Using declarations

using System.Windows.Media;
#if RIBBON_IN_FRAMEWORK
using System.Windows.Controls.Ribbon.Primitives;
using Microsoft.Windows.Controls;

#if RIBBON_IN_FRAMEWORK
namespace System.Windows.Controls.Ribbon
#else
namespace Microsoft.Windows.Controls.Ribbon
#endif
{
#else
    using Microsoft.Windows.Controls.Ribbon.Primitives;
#endif

    #endregion

    public static class RibbonControlService
    {
        #region ImageSource Properties

        public static readonly DependencyProperty LargeImageSourceProperty =
            DependencyProperty.RegisterAttached("LargeImageSource", typeof(ImageSource), typeof(RibbonControlService), 
                new FrameworkPropertyMetadata(null, OnLargeImageSourceChanged));

        public static ImageSource GetLargeImageSource(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (ImageSource)element.GetValue(LargeImageSourceProperty);
        }

        public static void SetLargeImageSource(DependencyObject element, ImageSource value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(LargeImageSourceProperty, value);
        }

        private static void OnLargeImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            UpdateDefaultControlSizeDefinition(d);
        }

        public static readonly DependencyProperty SmallImageSourceProperty =
            DependencyProperty.RegisterAttached("SmallImageSource", typeof(ImageSource), typeof(RibbonControlService), 
                new FrameworkPropertyMetadata(null, OnSmallImageSourceChanged));

        public static ImageSource GetSmallImageSource(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (ImageSource)element.GetValue(SmallImageSourceProperty);
        }

        public static void SetSmallImageSource(DependencyObject element, ImageSource value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(SmallImageSourceProperty, value);
        }

        private static void OnSmallImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            UpdateDefaultControlSizeDefinition(d);
        }

        #endregion

        #region Label Properties

        public static readonly DependencyProperty LabelProperty =
            DependencyProperty.RegisterAttached("Label", typeof(string), typeof(RibbonControlService), 
                new FrameworkPropertyMetadata(null, OnLabelChanged));

        public static string GetLabel(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (string)element.GetValue(LabelProperty);
        }

        public static void SetLabel(DependencyObject element, string value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(LabelProperty, value);
        }

        private static void OnLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            UpdateDefaultControlSizeDefinition(d);
        }

        #endregion

        #region ToolTip Properties

        public static readonly DependencyProperty ToolTipTitleProperty =
            DependencyProperty.RegisterAttached("ToolTipTitle", typeof(string), typeof(RibbonControlService), new FrameworkPropertyMetadata(null));

        public static string GetToolTipTitle(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (string)element.GetValue(ToolTipTitleProperty);
        }

        public static void SetToolTipTitle(DependencyObject element, string value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(ToolTipTitleProperty, value);
        }

        public static readonly DependencyProperty ToolTipDescriptionProperty =
            DependencyProperty.RegisterAttached("ToolTipDescription", typeof(string), typeof(RibbonControlService), new FrameworkPropertyMetadata(null));

        public static string GetToolTipDescription(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (string)element.GetValue(ToolTipDescriptionProperty);
        }

        public static void SetToolTipDescription(DependencyObject element, string value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(ToolTipDescriptionProperty, value);
        }

        public static readonly DependencyProperty ToolTipImageSourceProperty =
            DependencyProperty.RegisterAttached("ToolTipImageSource", typeof(ImageSource), typeof(RibbonControlService), new FrameworkPropertyMetadata(null));

        public static ImageSource GetToolTipImageSource(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (ImageSource)element.GetValue(ToolTipImageSourceProperty);
        }

        public static void SetToolTipImageSource(DependencyObject element, ImageSource value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(ToolTipImageSourceProperty, value);
        }

        public static readonly DependencyProperty ToolTipFooterTitleProperty =
            DependencyProperty.RegisterAttached("ToolTipFooterTitle", typeof(string), typeof(RibbonControlService), new FrameworkPropertyMetadata(null));

        public static string GetToolTipFooterTitle(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (string)element.GetValue(ToolTipFooterTitleProperty);
        }

        public static void SetToolTipFooterTitle(DependencyObject element, string value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(ToolTipFooterTitleProperty, value);
        }

        public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
            DependencyProperty.RegisterAttached("ToolTipFooterDescription", typeof(string), typeof(RibbonControlService), new FrameworkPropertyMetadata(null));

        public static string GetToolTipFooterDescription(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (string)element.GetValue(ToolTipFooterDescriptionProperty);
        }

        public static void SetToolTipFooterDescription(DependencyObject element, string value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(ToolTipFooterDescriptionProperty, value);
        }

        public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
            DependencyProperty.RegisterAttached("ToolTipFooterImageSource", typeof(ImageSource), typeof(RibbonControlService), new FrameworkPropertyMetadata(null));

        public static ImageSource GetToolTipFooterImageSource(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (ImageSource)element.GetValue(ToolTipFooterImageSourceProperty);
        }

        public static void SetToolTipFooterImageSource(DependencyObject element, ImageSource value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(ToolTipFooterImageSourceProperty, value);
        }

        #endregion

        #region Visual States Properties
 
        internal static readonly DependencyPropertyKey RibbonPropertyKey =
                DependencyProperty.RegisterAttachedReadOnly(
                            "Ribbon",
                            typeof(Ribbon), 
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

        public static readonly DependencyProperty RibbonProperty = RibbonPropertyKey.DependencyProperty;

        public static Ribbon GetRibbon(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (Ribbon)element.GetValue(RibbonProperty);
        }

        internal static void SetRibbon(DependencyObject element, Ribbon value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(RibbonPropertyKey, value);
        }

        public static readonly DependencyProperty MouseOverBorderBrushProperty =
                DependencyProperty.RegisterAttached(
                            "MouseOverBorderBrush",
                            typeof(Brush),
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null));

        public static Brush GetMouseOverBorderBrush(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (Brush)element.GetValue(MouseOverBorderBrushProperty); 
        }

        public static void SetMouseOverBorderBrush(DependencyObject element, Brush value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(MouseOverBorderBrushProperty, value); 
        }
            
        public static readonly DependencyProperty MouseOverBackgroundProperty =
                DependencyProperty.RegisterAttached(
                            "MouseOverBackground",
                            typeof(Brush),
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null));

        public static Brush GetMouseOverBackground(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (Brush)element.GetValue(MouseOverBackgroundProperty); 
        }

        public static void SetMouseOverBackground(DependencyObject element, Brush value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(MouseOverBackgroundProperty, value);
        }

        public static readonly DependencyProperty PressedBorderBrushProperty =
                DependencyProperty.RegisterAttached(
                            "PressedBorderBrush",
                            typeof(Brush),
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null));

        public static Brush GetPressedBorderBrush(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (Brush)element.GetValue(PressedBorderBrushProperty); 
        }

        public static void SetPressedBorderBrush(DependencyObject element, Brush value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(PressedBorderBrushProperty, value);
        }

        public static readonly DependencyProperty PressedBackgroundProperty =
                DependencyProperty.RegisterAttached(
                            "PressedBackground",
                            typeof(Brush),
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null));

        public static Brush GetPressedBackground(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (Brush)element.GetValue(PressedBackgroundProperty);
        }

        public static void SetPressedBackground(DependencyObject element, Brush value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(PressedBackgroundProperty, value);
        }

        public static readonly DependencyProperty CheckedBackgroundProperty =
                DependencyProperty.RegisterAttached(
                            "CheckedBackground",
                            typeof(Brush),
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null));

        public static Brush GetCheckedBackground(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (Brush)element.GetValue(CheckedBackgroundProperty);
        }

        public static void SetCheckedBackground(DependencyObject element, Brush value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(CheckedBackgroundProperty, value);
        }

        public static readonly DependencyProperty CheckedBorderBrushProperty =
                DependencyProperty.RegisterAttached(
                            "CheckedBorderBrush",
                            typeof(Brush),
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null));

        public static Brush GetCheckedBorderBrush(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (Brush)element.GetValue(CheckedBorderBrushProperty);
        }

        public static void SetCheckedBorderBrush(DependencyObject element, Brush value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(CheckedBorderBrushProperty, value);
        }

        public static readonly DependencyProperty FocusedBackgroundProperty =
                DependencyProperty.RegisterAttached(
                            "FocusedBackground",
                            typeof(Brush),
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null));

        public static Brush GetFocusedBackground(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (Brush)element.GetValue(FocusedBackgroundProperty);
        }

        public static void SetFocusedBackground(DependencyObject element, Brush value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(FocusedBackgroundProperty, value);
        }

        public static readonly DependencyProperty FocusedBorderBrushProperty =
                DependencyProperty.RegisterAttached(
                            "FocusedBorderBrush",
                            typeof(Brush),
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null));

        public static Brush GetFocusedBorderBrush(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (Brush)element.GetValue(FocusedBorderBrushProperty);
        }

        public static void SetFocusedBorderBrush(DependencyObject element, Brush value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(FocusedBorderBrushProperty, value);
        }

        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.RegisterAttached(
                    "CornerRadius",
                    typeof(CornerRadius),
                    typeof(RibbonControlService),
                    new FrameworkPropertyMetadata(new CornerRadius()));

        public static CornerRadius GetCornerRadius(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (CornerRadius)element.GetValue(CornerRadiusProperty);
        }

        public static void SetCornerRadius(DependencyObject element, CornerRadius value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(CornerRadiusProperty, value);
        }

        #endregion Visual States Properties

        #region Resizing

        public static readonly DependencyProperty ControlSizeDefinitionProperty =
            DependencyProperty.RegisterAttached(
                    "ControlSizeDefinition", 
                    typeof(RibbonControlSizeDefinition), 
                    typeof(RibbonControlService),
                    new FrameworkPropertyMetadata(null, 
                        new PropertyChangedCallback(OnControlSizeDefinitionChanged),
                        new CoerceValueCallback(CoerceControlSizeDefinition)));

        public static RibbonControlSizeDefinition GetControlSizeDefinition(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (RibbonControlSizeDefinition)element.GetValue(ControlSizeDefinitionProperty);
        }

        public static void SetControlSizeDefinition(DependencyObject element, RibbonControlSizeDefinition value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(ControlSizeDefinitionProperty, value);
        }

        private static void OnControlSizeDefinitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            DependencyObject ancestor = TreeHelper.FindVisualAncestor(d,
                delegate(DependencyObject element)
                {
                    return (element is RibbonGroupsPanel);
                });
            if (ancestor != null)
            {
                TreeHelper.InvalidateMeasureForVisualAncestorPath(d, delegate(DependencyObject element)
                {
                    return (element == ancestor);
                });
            }
        }

        private static object CoerceControlSizeDefinition(DependencyObject d, object baseValue)
        {
            if (baseValue == null)
            {
                RibbonControlSizeDefinition defaultControlSizeDefinition = RibbonControlService.GetDefaultControlSizeDefinition(d);
                if (defaultControlSizeDefinition == null)
                {
                    d.CoerceValue(DefaultControlSizeDefinitionProperty);
                    defaultControlSizeDefinition = RibbonControlService.GetDefaultControlSizeDefinition(d);
                }
                return defaultControlSizeDefinition;
            }
            return baseValue;
        }

        public static RibbonControlSizeDefinition GetDefaultControlSizeDefinition(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (RibbonControlSizeDefinition)element.GetValue(DefaultControlSizeDefinitionProperty);
        }

        public static void SetDefaultControlSizeDefinition(DependencyObject element, RibbonControlSizeDefinition value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(DefaultControlSizeDefinitionProperty, value);
        }

        // Using a DependencyProperty as the backing store for DefaultControlSizeDefinition.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty DefaultControlSizeDefinitionProperty =
            DependencyProperty.RegisterAttached("DefaultControlSizeDefinition", typeof(RibbonControlSizeDefinition), typeof(RibbonControlService), 
                new FrameworkPropertyMetadata(null, new PropertyChangedCallback(OnDefaultControlSizeDefinitionChanged), new CoerceValueCallback(CoerceDefaultControlSizeDefinition)));

        private static void OnDefaultControlSizeDefinitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (GetControlSizeDefinition(d) == e.OldValue)
            {
                RibbonGroupItemsPanel ribbonGroupItemsPanel = TreeHelper.FindVisualAncestor<RibbonGroupItemsPanel>(d);
                if (ribbonGroupItemsPanel != null)
                {
                    RibbonGroup ribbonGroup = TreeHelper.FindVisualAncestor<RibbonGroup>(ribbonGroupItemsPanel);
                    ribbonGroup?.UpdateGroupSizeDefinitionsAsync();
                }
            }

            d.CoerceValue(ControlSizeDefinitionProperty);
        }

        private static object CoerceDefaultControlSizeDefinition(DependencyObject d, object baseValue)
        {
            if (baseValue == null)
            {
                RibbonImageSize imageSize = RibbonImageSize.Collapsed;
                if (RibbonControlService.GetLargeImageSource(d) != null)
                {
                    imageSize = RibbonImageSize.Large;
                }
                else if (RibbonControlService.GetSmallImageSource(d) != null)
                {
                    imageSize = RibbonImageSize.Small;
                }
                bool isLabelVisible = !string.IsNullOrEmpty(RibbonControlService.GetLabel(d));

                return RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(imageSize, isLabelVisible);
            }
            return baseValue;
        }

        private static void UpdateDefaultControlSizeDefinition(DependencyObject d)
        {
            d.CoerceValue(DefaultControlSizeDefinitionProperty);

            // If the element belongs to a ControlGroup, then
            // coerce DefaultControlSizeDefinition for the ControlGroup too.
            if (RibbonControlService.GetIsInControlGroup(d))
            {
                RibbonControlGroup controlGroup = TreeHelper.FindVisualAncestor<RibbonControlGroup>(d);
                controlGroup?.CoerceValue(DefaultControlSizeDefinitionProperty);
            }
        }

        #endregion Resizing

        #region ControlGroup

        internal static readonly DependencyPropertyKey IsInControlGroupPropertyKey =
            DependencyProperty.RegisterAttachedReadOnly(
                    "IsInControlGroup", 
                    typeof(bool), 
                    typeof(RibbonControlService),
                    new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty IsInControlGroupProperty = IsInControlGroupPropertyKey.DependencyProperty;

        public static bool GetIsInControlGroup(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (bool)element.GetValue(IsInControlGroupProperty);
        }

        internal static void SetIsInControlGroup(DependencyObject element, bool value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(IsInControlGroupPropertyKey, value);
        }

        #endregion ControlGroup

        #region QAT

        public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
            DependencyProperty.RegisterAttached(
                    "CanAddToQuickAccessToolBarDirectly",
                    typeof(bool),
                    typeof(RibbonControlService),
                    new FrameworkPropertyMetadata(false, RibbonHelper.OnCanAddToQuickAccessToolBarDirectlyChanged, RibbonHelper.OnCoerceCanAddToQuickAccessToolBarDirectly));

        public static bool GetCanAddToQuickAccessToolBarDirectly(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (bool)element.GetValue(CanAddToQuickAccessToolBarDirectlyProperty);
        }

        public static void SetCanAddToQuickAccessToolBarDirectly(DependencyObject element, bool value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(CanAddToQuickAccessToolBarDirectlyProperty, value);
        }

        internal static readonly DependencyPropertyKey IsInQuickAccessToolBarPropertyKey =
            DependencyProperty.RegisterAttachedReadOnly(
                    "IsInQuickAccessToolBar", 
                    typeof(bool), 
                    typeof(RibbonControlService),
                    new FrameworkPropertyMetadata(false, new PropertyChangedCallback(RibbonHelper.OnIsInQATChanged)));

        public static readonly DependencyProperty IsInQuickAccessToolBarProperty = 
            IsInQuickAccessToolBarPropertyKey.DependencyProperty;

        public static bool GetIsInQuickAccessToolBar(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (bool)element.GetValue(IsInQuickAccessToolBarProperty);
        }

        internal static void SetIsInQuickAccessToolBar(DependencyObject element, bool value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(IsInQuickAccessToolBarPropertyKey, value);
        }

        public static readonly DependencyProperty QuickAccessToolBarControlSizeDefinitionProperty =
            DependencyProperty.RegisterAttached(
                    "QuickAccessToolBarControlSizeDefinition", 
                    typeof(RibbonControlSizeDefinition), 
                    typeof(RibbonControlService),
                    new FrameworkPropertyMetadata(null));

        public static RibbonControlSizeDefinition GetQuickAccessToolBarControlSizeDefinition(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (RibbonControlSizeDefinition)element.GetValue(QuickAccessToolBarControlSizeDefinitionProperty);
        }

        public static void SetQuickAccessToolBarControlSizeDefinition(DependencyObject element, RibbonControlSizeDefinition value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(QuickAccessToolBarControlSizeDefinitionProperty, value);
        }

        public static readonly DependencyProperty QuickAccessToolBarIdProperty =
                DependencyProperty.RegisterAttached(
                            "QuickAccessToolBarId",
                            typeof(object),
                            typeof(RibbonControlService),
                            new FrameworkPropertyMetadata(null, RibbonHelper.OnCoerceQuickAccessToolBarId));

        public static object GetQuickAccessToolBarId(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return element.GetValue(QuickAccessToolBarIdProperty);
        }

        public static void SetQuickAccessToolBarId(DependencyObject element, object value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(QuickAccessToolBarIdProperty, value);
        }

        #endregion QAT

        #region KeyboardNavigation

        public static bool GetShowKeyboardCues(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return (bool)element.GetValue(ShowKeyboardCuesProperty);
        }

        internal static void SetShowKeyboardCues(DependencyObject element, bool value)
        {
            ArgumentNullException.ThrowIfNull(element);
            element.SetValue(ShowKeyboardCuesPropertyKey, value);
        }

        private static readonly DependencyPropertyKey ShowKeyboardCuesPropertyKey = 
            DependencyProperty.RegisterAttachedReadOnly("ShowKeyboardCues", typeof(bool), typeof(RibbonControlService), new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty ShowKeyboardCuesProperty = ShowKeyboardCuesPropertyKey.DependencyProperty;

        #endregion KeyboardNavigation

        #region DismissPopup

        public static readonly RoutedEvent DismissPopupEvent = EventManager.RegisterRoutedEvent("DismissPopup", RoutingStrategy.Bubble, typeof(RibbonDismissPopupEventHandler), typeof(RibbonControlService));

        public static void AddDismissPopupHandler(DependencyObject element, RibbonDismissPopupEventHandler handler)
        {
            RibbonHelper.AddHandler(element, DismissPopupEvent, handler);
        }

        public static void RemoveDismissPopupHandler(DependencyObject element, RibbonDismissPopupEventHandler handler)
        {
            RibbonHelper.RemoveHandler(element, DismissPopupEvent, handler);
        }

        #endregion DismissPopup

    }
}
