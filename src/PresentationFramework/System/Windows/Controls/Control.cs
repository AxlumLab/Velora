// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal.KnownBoxes;
using MS.Utility;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls;

public class Control : FrameworkElement
{
    [CommonDependencyProperty] public static readonly DependencyProperty BorderBrushProperty
        = Border.BorderBrushProperty.AddOwner(typeof(Control),
            new FrameworkPropertyMetadata(
                Border.BorderBrushProperty.DefaultMetadata.DefaultValue,
                FrameworkPropertyMetadataOptions.None));

    [CommonDependencyProperty] public static readonly DependencyProperty BorderThicknessProperty
        = Border.BorderThicknessProperty.AddOwner(typeof(Control),
            new FrameworkPropertyMetadata(
                Border.BorderThicknessProperty.DefaultMetadata.DefaultValue,
                FrameworkPropertyMetadataOptions.None));

    [CommonDependencyProperty] public static readonly DependencyProperty BackgroundProperty =
        Panel.BackgroundProperty.AddOwner(typeof(Control),
            new FrameworkPropertyMetadata(
                Panel.BackgroundProperty.DefaultMetadata.DefaultValue,
                FrameworkPropertyMetadataOptions.None));

    [CommonDependencyProperty] public static readonly DependencyProperty ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner(
            typeof(Control),
            new FrameworkPropertyMetadata(SystemColors.ControlTextBrush,
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner(
            typeof(Control),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontFamily,
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner(
            typeof(Control),
            new FrameworkPropertyMetadata(SystemFonts.ThemeMessageFontSize,
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty FontStretchProperty
        = TextElement.FontStretchProperty.AddOwner(typeof(Control),
            new FrameworkPropertyMetadata(TextElement.FontStretchProperty.DefaultMetadata.DefaultValue,
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty FontStyleProperty =
        TextElement.FontStyleProperty.AddOwner(
            typeof(Control),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontStyle,
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty FontWeightProperty =
        TextElement.FontWeightProperty.AddOwner(
            typeof(Control),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontWeight,
                FrameworkPropertyMetadataOptions.Inherits));

    [CommonDependencyProperty] public static readonly DependencyProperty HorizontalContentAlignmentProperty =
        DependencyProperty.Register(
            "HorizontalContentAlignment",
            typeof(HorizontalAlignment),
            typeof(Control),
            new FrameworkPropertyMetadata(HorizontalAlignment.Left),
            ValidateHorizontalAlignmentValue);

    [CommonDependencyProperty] public static readonly DependencyProperty VerticalContentAlignmentProperty =
        DependencyProperty.Register(
            "VerticalContentAlignment",
            typeof(VerticalAlignment),
            typeof(Control),
            new FrameworkPropertyMetadata(VerticalAlignment.Top),
            ValidateVerticalAlignmentValue);

    [CommonDependencyProperty] public static readonly DependencyProperty TabIndexProperty
        = KeyboardNavigation.TabIndexProperty.AddOwner(typeof(Control));

    [CommonDependencyProperty] public static readonly DependencyProperty IsTabStopProperty
        = KeyboardNavigation.IsTabStopProperty.AddOwner(typeof(Control));

    [CommonDependencyProperty] public static readonly DependencyProperty PaddingProperty
        = DependencyProperty.Register("Padding",
            typeof(Thickness), typeof(Control),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    [CommonDependencyProperty] public static readonly DependencyProperty TemplateProperty =
        DependencyProperty.Register(
            "Template",
            typeof(ControlTemplate),
            typeof(Control),
            new FrameworkPropertyMetadata(
                null, // default value
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnTemplateChanged));


    public static readonly RoutedEvent PreviewMouseDoubleClickEvent =
        EventManager.RegisterRoutedEvent("PreviewMouseDoubleClick", RoutingStrategy.Direct,
            typeof(MouseButtonEventHandler), typeof(Control));

    public static readonly RoutedEvent MouseDoubleClickEvent = EventManager.RegisterRoutedEvent("MouseDoubleClick",
        RoutingStrategy.Direct, typeof(MouseButtonEventHandler), typeof(Control));

    internal ControlBoolFlags _controlBoolField; // Cache valid bits

    // Property caches
    private ControlTemplate _templateCache;

    static Control()
    {
        FocusableProperty.OverrideMetadata(typeof(Control), new FrameworkPropertyMetadata(BooleanBoxes.TrueBox));

        EventManager.RegisterClassHandler(typeof(Control), PreviewMouseLeftButtonDownEvent,
            new MouseButtonEventHandler(HandleDoubleClick), true);
        EventManager.RegisterClassHandler(typeof(Control), MouseLeftButtonDownEvent,
            new MouseButtonEventHandler(HandleDoubleClick), true);
        EventManager.RegisterClassHandler(typeof(Control), PreviewMouseRightButtonDownEvent,
            new MouseButtonEventHandler(HandleDoubleClick), true);
        EventManager.RegisterClassHandler(typeof(Control), MouseRightButtonDownEvent,
            new MouseButtonEventHandler(HandleDoubleClick), true);

        // change handlers to update validation visual state
        IsKeyboardFocusedPropertyKey.OverrideMetadata(typeof(Control),
            new PropertyMetadata(OnVisualStatePropertyChanged));
    }

    public Control()
    {
        // Initialize the _templateCache to the default value for TemplateProperty.
        // If the default value is non-null then wire it to the current instance.
        var metadata = TemplateProperty.GetMetadata(DependencyObjectType);
        var defaultValue = (ControlTemplate)metadata.DefaultValue;
        if (defaultValue != null)
            OnTemplateChanged(this,
                new DependencyPropertyChangedEventArgs(TemplateProperty, metadata, null, defaultValue));
    }

    [Bindable(true)]
    [Category("Appearance")]
    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }


    [Bindable(true)]
    [Category("Appearance")]
    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    [Localizability(LocalizationCategory.Font)]
    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    [TypeConverter(typeof(FontSizeConverter))]
    [Bindable(true)]
    [Category("Appearance")]
    [Localizability(LocalizationCategory.None)]
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public FontStretch FontStretch
    {
        get => (FontStretch)GetValue(FontStretchProperty);
        set => SetValue(FontStretchProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public FontStyle FontStyle
    {
        get => (FontStyle)GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    [Bindable(true)]
    [Category("Layout")]
    public HorizontalAlignment HorizontalContentAlignment
    {
        get => (HorizontalAlignment)GetValue(HorizontalContentAlignmentProperty);
        set => SetValue(HorizontalContentAlignmentProperty, value);
    }

    [Bindable(true)]
    [Category("Layout")]
    public VerticalAlignment VerticalContentAlignment
    {
        get => (VerticalAlignment)GetValue(VerticalContentAlignmentProperty);
        set => SetValue(VerticalContentAlignmentProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public int TabIndex
    {
        get => (int)GetValue(TabIndexProperty);
        set => SetValue(TabIndexProperty, value);
    }

    [Bindable(true)]
    [Category("Behavior")]
    public bool IsTabStop
    {
        get => (bool)GetValue(IsTabStopProperty);
        set => SetValue(IsTabStopProperty, BooleanBoxes.Box(value));
    }

    [Bindable(true)]
    [Category("Layout")]
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }


    public ControlTemplate Template
    {
        get => _templateCache;
        set => SetValue(TemplateProperty, value);
    }

    // Internal Helper so the FrameworkElement could see this property
    internal override FrameworkTemplate TemplateInternal => Template;

    // Internal Helper so the FrameworkElement could see the template cache
    internal override FrameworkTemplate TemplateCache
    {
        get => _templateCache;
        set => _templateCache = (ControlTemplate)value;
    }

    protected internal virtual bool HandlesScrolling => false;

    internal bool VisualStateChangeSuspended
    {
        get => ReadControlFlag(ControlBoolFlags.VisualStateChangeSuspended);
        set => WriteControlFlag(ControlBoolFlags.VisualStateChangeSuspended, value);
    }

    private static bool IsMarginValid(object value)
    {
        var t = (Thickness)value;
        return t.Left >= 0.0d
               && t.Right >= 0.0d
               && t.Top >= 0.0d
               && t.Bottom >= 0.0d;
    }

    // Internal helper so FrameworkElement could see call the template changed virtual
    internal override void OnTemplateChangedInternal(FrameworkTemplate oldTemplate, FrameworkTemplate newTemplate)
    {
        OnTemplateChanged((ControlTemplate)oldTemplate, (ControlTemplate)newTemplate);
    }

    // Property invalidation callback invoked when TemplateProperty is invalidated
    private static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (Control)d;
        StyleHelper.UpdateTemplateCache(c, (FrameworkTemplate)e.OldValue, (FrameworkTemplate)e.NewValue,
            TemplateProperty);
    }

    protected virtual void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
    }


    public override string ToString()
    {
        string plainText = null;

        // GetPlainText overrides may try to access thread critical data
        if (CheckAccess())
            plainText = GetPlainText();
        else
            //Not on dispatcher, try posting to the dispatcher with 20ms timeout
            plainText = (string)Dispatcher.Invoke(DispatcherPriority.Send, new TimeSpan(0, 0, 0, 0, 20),
                new DispatcherOperationCallback(delegate { return GetPlainText(); }), null);

        // If there is plain text associated with this control, show it too.
        if (!string.IsNullOrEmpty(plainText))
            return SR.Format(SR.ToStringFormatString_Control, base.ToString(), plainText);

        return base.ToString();
    }

    public event MouseButtonEventHandler PreviewMouseDoubleClick
    {
        add => AddHandler(PreviewMouseDoubleClickEvent, value);
        remove => RemoveHandler(PreviewMouseDoubleClickEvent, value);
    }

    protected virtual void OnPreviewMouseDoubleClick(MouseButtonEventArgs e)
    {
        RaiseEvent(e);
    }

    public event MouseButtonEventHandler MouseDoubleClick
    {
        add => AddHandler(MouseDoubleClickEvent, value);
        remove => RemoveHandler(MouseDoubleClickEvent, value);
    }

    protected virtual void OnMouseDoubleClick(MouseButtonEventArgs e)
    {
        RaiseEvent(e);
    }

    private static void HandleDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            var ctrl = (Control)sender;
            MouseButtonEventArgs doubleClick = new(e.MouseDevice, e.Timestamp, e.ChangedButton, e.StylusDevice);

            if (e.RoutedEvent == PreviewMouseLeftButtonDownEvent ||
                e.RoutedEvent == PreviewMouseRightButtonDownEvent)
            {
                doubleClick.RoutedEvent = PreviewMouseDoubleClickEvent;
                doubleClick.Source = e.OriginalSource; // Set OriginalSource because initially is null
                doubleClick.OverrideSource(e.Source);
                ctrl.OnPreviewMouseDoubleClick(doubleClick);
            }
            else
            {
                doubleClick.RoutedEvent = MouseDoubleClickEvent;
                doubleClick.Source = e.OriginalSource; // Set OriginalSource because initially is null
                doubleClick.OverrideSource(e.Source);
                ctrl.OnMouseDoubleClick(doubleClick);
            }

            // If MouseDoubleClick event is handled - we delegate the state to original MouseButtonEventArgs
            if (doubleClick.Handled)
                e.Handled = true;
        }
    }


    internal override void OnPreApplyTemplate()
    {
        VisualStateChangeSuspended = true;
        base.OnPreApplyTemplate();
    }

    internal override void OnPostApplyTemplate()
    {
        base.OnPostApplyTemplate();

        VisualStateChangeSuspended = false;
        UpdateVisualState(false);
    }


    internal void UpdateVisualState()
    {
        UpdateVisualState(true);
    }

    internal void UpdateVisualState(bool useTransitions)
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGeneral | EventTrace.Keyword.KeywordPerf,
            EventTrace.Level.Info, EventTrace.Event.UpdateVisualStateStart);
        if (!VisualStateChangeSuspended) ChangeVisualState(useTransitions);
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGeneral | EventTrace.Keyword.KeywordPerf,
            EventTrace.Level.Info, EventTrace.Event.UpdateVisualStateEnd);
    }

    internal virtual void ChangeVisualState(bool useTransitions)
    {
        ChangeValidationVisualState(useTransitions);
    }

    internal void ChangeValidationVisualState(bool useTransitions)
    {
        if (Validation.GetHasError(this))
        {
            if (IsKeyboardFocused)
                VisualStateManager.GoToState(this, VisualStates.StateInvalidFocused, useTransitions);
            else
                VisualStateManager.GoToState(this, VisualStates.StateInvalidUnfocused, useTransitions);
        }
        else
        {
            VisualStateManager.GoToState(this, VisualStates.StateValid, useTransitions);
        }
    }


    internal static void OnVisualStatePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Due to inherited properties, its safer not to cast to control because this might get fired for
        // non-controls.
        var control = d as Control;
        control?.UpdateVisualState();
    }

    protected override Size MeasureOverride(Size constraint)
    {
        var count = VisualChildrenCount;

        if (count > 0)
        {
            var child = (UIElement)GetVisualChild(0);
            if (child != null)
            {
                child.Measure(constraint);
                return child.DesiredSize;
            }
        }

        return new Size(0.0, 0.0);
    }

    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        var count = VisualChildrenCount;

        if (count > 0)
        {
            var child = (UIElement)GetVisualChild(0);
            child?.Arrange(new Rect(arrangeBounds));
        }

        return arrangeBounds;
    }

    internal bool ReadControlFlag(ControlBoolFlags reqFlag)
    {
        return (_controlBoolField & reqFlag) != 0;
    }

    internal void WriteControlFlag(ControlBoolFlags reqFlag, bool set)
    {
        if (set)
            _controlBoolField |= reqFlag;
        else
            _controlBoolField &= ~reqFlag;
    }


    internal enum ControlBoolFlags : ushort
    {
        ContentIsNotLogical = 0x0001, // used in contentcontrol.cs
        IsSpaceKeyDown = 0x0002, // used in ButtonBase.cs
        HeaderIsNotLogical = 0x0004, // used in HeaderedContentControl.cs, HeaderedItemsControl.cs
        CommandDisabled = 0x0008, // used in ButtonBase.cs, MenuItem.cs
        ContentIsItem = 0x0010, // used in contentcontrol.cs
        HeaderIsItem = 0x0020, // used in HeaderedContentControl.cs, HeaderedItemsControl.cs
        ScrollHostValid = 0x0040, // used in ItemsControl.cs
        ContainsSelection = 0x0080, // used in TreeViewItem.cs
        VisualStateChangeSuspended = 0x0100 // used in Control.cs
    }
}