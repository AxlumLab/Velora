// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;
using MS.Internal;
// DesignerSerializationVisibility
// BindingBase
// [ContentProperty]

// Helper


namespace System.Windows.Controls;

[ContentProperty("Header")]
[StyleTypedProperty(Property = "HeaderContainerStyle", StyleTargetType = typeof(GridViewColumnHeader))]
[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string
public class GridViewColumn : DependencyObject, INotifyPropertyChanged
{
    internal const string c_DisplayMemberBindingName = "DisplayMemberBinding";

    internal const string c_ActualWidthName = "ActualWidth";


    // For all the DPs on GridViewColumn, null is treated as unset,
    // because it's impossible to distinguish null and unset.
    // Change a property between null and unset, PropertyChangedCallback will not be called.


    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(
            "Header",
            typeof(object),
            typeof(GridViewColumn),
            new FrameworkPropertyMetadata(
                OnHeaderChanged)
        );


    public static readonly DependencyProperty HeaderContainerStyleProperty =
        DependencyProperty.Register(
            "HeaderContainerStyle",
            typeof(Style),
            typeof(GridViewColumn),
            new FrameworkPropertyMetadata(
                OnHeaderContainerStyleChanged)
        );


    public static readonly DependencyProperty HeaderTemplateProperty =
        DependencyProperty.Register(
            "HeaderTemplate",
            typeof(DataTemplate),
            typeof(GridViewColumn),
            new FrameworkPropertyMetadata(
                OnHeaderTemplateChanged)
        );


    public static readonly DependencyProperty HeaderTemplateSelectorProperty =
        DependencyProperty.Register(
            "HeaderTemplateSelector",
            typeof(DataTemplateSelector),
            typeof(GridViewColumn),
            new FrameworkPropertyMetadata(
                OnHeaderTemplateSelectorChanged)
        );


    public static readonly DependencyProperty HeaderStringFormatProperty =
        DependencyProperty.Register(
            "HeaderStringFormat",
            typeof(string),
            typeof(GridViewColumn),
            new FrameworkPropertyMetadata(
                null,
                OnHeaderStringFormatChanged));


    public static readonly DependencyProperty CellTemplateProperty =
        DependencyProperty.Register(
            "CellTemplate",
            typeof(DataTemplate),
            typeof(GridViewColumn),
            new PropertyMetadata(
                OnCellTemplateChanged)
        );


    public static readonly DependencyProperty CellTemplateSelectorProperty =
        DependencyProperty.Register(
            "CellTemplateSelector",
            typeof(DataTemplateSelector),
            typeof(GridViewColumn),
            new PropertyMetadata(
                OnCellTemplateSelectorChanged)
        );


    public static readonly DependencyProperty WidthProperty =
        FrameworkElement.WidthProperty.AddOwner(
            typeof(GridViewColumn),
            new PropertyMetadata(
                double.NaN /* default value */,
                OnWidthChanged)
        );

    private double _actualWidth;


    private BindingBase _displayMemberBinding;

    // Fields to implement DO's inheritance context
    private DependencyObject _inheritanceContext;
    private ColumnMeasureState _state;


    public GridViewColumn()
    {
        ResetPrivateData();

        // Descendant of this class can override the metadata to give it
        // a value other than NaN and without trigger the propertychange
        // callback and thus, result in _state be out-of-sync with the
        // Width property.
        _state = double.IsNaN(Width) ? ColumnMeasureState.Init : ColumnMeasureState.SpecificWidth;
    }

    public object Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public Style HeaderContainerStyle
    {
        get => (Style)GetValue(HeaderContainerStyleProperty);
        set => SetValue(HeaderContainerStyleProperty, value);
    }

    public DataTemplate HeaderTemplate
    {
        get => (DataTemplate)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector HeaderTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(HeaderTemplateSelectorProperty);
        set => SetValue(HeaderTemplateSelectorProperty, value);
    }


    public string HeaderStringFormat
    {
        get => (string)GetValue(HeaderStringFormatProperty);
        set => SetValue(HeaderStringFormatProperty, value);
    }


    public BindingBase DisplayMemberBinding
    {
        get => _displayMemberBinding;
        set
        {
            if (_displayMemberBinding != value)
            {
                _displayMemberBinding = value;
                OnDisplayMemberBindingChanged();
            }
        }
    }

    public DataTemplate CellTemplate
    {
        get => (DataTemplate)GetValue(CellTemplateProperty);
        set => SetValue(CellTemplateProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector CellTemplateSelector
    {
        get => (DataTemplateSelector)GetValue(CellTemplateSelectorProperty);
        set => SetValue(CellTemplateSelectorProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double Width
    {
        get => (double)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }


    public double ActualWidth
    {
        get => _actualWidth;

        private set
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0.0)
            {
                Debug.Fail("Invalid value for ActualWidth.");
            }
            else if (_actualWidth != value)
            {
                _actualWidth = value;
                OnPropertyChanged(c_ActualWidthName);
            }
        }
    }


    internal ColumnMeasureState State
    {
        get => _state;
        set
        {
            if (_state != value)
            {
                _state = value;

                if (value != ColumnMeasureState.Init) // Headered, Data or SpecificWidth
                    UpdateActualWidth();
                else
                    DesiredWidth = 0.0;
            }
            else if (value == ColumnMeasureState.SpecificWidth)
            {
                UpdateActualWidth();
            }
        }
    }

    // NOTE: Perf optimization. To avoid re-search index again and again
    // by every GridViewRowPresenter, add an index here.
    internal int ActualIndex { get; set; }

    internal double DesiredWidth { get; private set; }


    internal override DependencyObject InheritanceContext => _inheritanceContext;


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }


    public override string ToString()
    {
        return SR.Format(SR.ToStringFormatString_GridViewColumn, GetType(), Header);
    }

    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (GridViewColumn)d;
        c.OnPropertyChanged(HeaderProperty.Name);
    }

    private static void OnHeaderContainerStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (GridViewColumn)d;
        c.OnPropertyChanged(HeaderContainerStyleProperty.Name);
    }

    private static void OnHeaderTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (GridViewColumn)d;
        // Check to prevent Template and TemplateSelector at the same time
        Helper.CheckTemplateAndTemplateSelector("Header", HeaderTemplateProperty, HeaderTemplateSelectorProperty, c);
        c.OnPropertyChanged(HeaderTemplateProperty.Name);
    }

    private static void OnHeaderTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (GridViewColumn)d;
        // Check to prevent Template and TemplateSelector at the same time
        Helper.CheckTemplateAndTemplateSelector("Header", HeaderTemplateProperty, HeaderTemplateSelectorProperty, c);
        c.OnPropertyChanged(HeaderTemplateSelectorProperty.Name);
    }

    private static void OnHeaderStringFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ctrl = (GridViewColumn)d;
        ctrl.OnHeaderStringFormatChanged((string)e.OldValue, (string)e.NewValue);
    }

    protected virtual void OnHeaderStringFormatChanged(string oldHeaderStringFormat, string newHeaderStringFormat)
    {
    }

    private void OnDisplayMemberBindingChanged()
    {
        OnPropertyChanged(c_DisplayMemberBindingName);
    }

    private static void OnCellTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (GridViewColumn)d;
        c.OnPropertyChanged(CellTemplateProperty.Name);
    }

    private static void OnCellTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (GridViewColumn)d;
        c.OnPropertyChanged(CellTemplateSelectorProperty.Name);
    }

    private static void OnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var c = (GridViewColumn)d;

        var newWidth = (double)e.NewValue;

        // reset DesiredWidth if width is set to auto
        c.State = double.IsNaN(newWidth) ? ColumnMeasureState.Init : ColumnMeasureState.SpecificWidth;

        c.OnPropertyChanged(WidthProperty.Name);
    }

    private event PropertyChangedEventHandler _propertyChanged;


    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (_propertyChanged != null) _propertyChanged(this, e);
    }


    // Propagate theme changes to contained headers
    internal void OnThemeChanged()
    {
        if (Header != null)
            if (Header is DependencyObject d)
            {
                Helper.DowncastToFEorFCE(d, out var fe, out var fce, false);

                if (fe != null || fce != null)
                    TreeWalkHelper.InvalidateOnResourcesChange(fe, fce, ResourcesChangeInfo.ThemeChangeInfo);
            }
    }

    internal double EnsureWidth(double width)
    {
        if (width > DesiredWidth) DesiredWidth = width;
        return DesiredWidth;
    }

    internal void ResetPrivateData()
    {
        ActualIndex = -1;
        DesiredWidth = 0.0;
        _state = double.IsNaN(Width) ? ColumnMeasureState.Init : ColumnMeasureState.SpecificWidth;
    }

    // Receive a new inheritance context
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        // reinforce that no one can compete to be mentor of this element.
        if (_inheritanceContext == null && context != null)
        {
            // Pick up the new context
            _inheritanceContext = context;
            OnInheritanceContextChanged(EventArgs.Empty);
        }
    }

    // Remove an inheritance context
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty property)
    {
        if (_inheritanceContext == context)
        {
            // clear the context
            _inheritanceContext = null;
            OnInheritanceContextChanged(EventArgs.Empty);
        }
    }


    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }

    private void UpdateActualWidth()
    {
        ActualWidth = State == ColumnMeasureState.SpecificWidth ? Width : DesiredWidth;
    }
}

internal enum ColumnMeasureState
{
    Init = 0,

    Headered = 1,

    Data = 2,

    SpecificWidth = 3
}