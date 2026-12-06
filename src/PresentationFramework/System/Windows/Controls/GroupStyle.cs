// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Description of UI for grouping.
//
// See spec at Grouping.mht
//

using System.ComponentModel;
using System.Windows.Data;
// [DefaultValue]

// CollectionViewGroup

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string
public class GroupStyle : INotifyPropertyChanged
{
    public static readonly ItemsPanelTemplate DefaultGroupPanel;

    internal static ItemsPanelTemplate DefaultStackPanel;
    internal static ItemsPanelTemplate DefaultVirtualizingStackPanel;
    private int _alternationCount;
    private Style _containerStyle;
    private StyleSelector _containerStyleSelector;
    private string _headerStringFormat;
    private DataTemplate _headerTemplate;
    private DataTemplateSelector _headerTemplateSelector;
    private bool _hidesIfEmpty;


    private ItemsPanelTemplate _panel;

    static GroupStyle()
    {
        ItemsPanelTemplate template = new(new FrameworkElementFactory(typeof(StackPanel)));
        template.Seal();
        DefaultGroupPanel = template;
        DefaultStackPanel = template;

        template = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
        template.Seal();
        DefaultVirtualizingStackPanel = template;

        Default = new GroupStyle();
    }


    public ItemsPanelTemplate Panel
    {
        get => _panel;
        set
        {
            _panel = value;
            OnPropertyChanged(nameof(Panel));
        }
    }

    [DefaultValue(null)]
    public Style ContainerStyle
    {
        get => _containerStyle;
        set
        {
            _containerStyle = value;
            OnPropertyChanged(nameof(ContainerStyle));
        }
    }

    [DefaultValue(null)]
    public StyleSelector ContainerStyleSelector
    {
        get => _containerStyleSelector;
        set
        {
            _containerStyleSelector = value;
            OnPropertyChanged(nameof(ContainerStyleSelector));
        }
    }

    [DefaultValue(null)]
    public DataTemplate HeaderTemplate
    {
        get => _headerTemplate;
        set
        {
            _headerTemplate = value;
            OnPropertyChanged(nameof(HeaderTemplate));
        }
    }

    [DefaultValue(null)]
    public DataTemplateSelector HeaderTemplateSelector
    {
        get => _headerTemplateSelector;
        set
        {
            _headerTemplateSelector = value;
            OnPropertyChanged(nameof(HeaderTemplateSelector));
        }
    }

    [DefaultValue(null)]
    public string HeaderStringFormat
    {
        get => _headerStringFormat;
        set
        {
            _headerStringFormat = value;
            OnPropertyChanged(nameof(HeaderStringFormat));
        }
    }

    [DefaultValue(false)]
    public bool HidesIfEmpty
    {
        get => _hidesIfEmpty;
        set
        {
            _hidesIfEmpty = value;
            OnPropertyChanged(nameof(HidesIfEmpty));
        }
    }

    [DefaultValue(0)]
    public int AlternationCount
    {
        get => _alternationCount;
        set
        {
            _alternationCount = value;
            IsAlternationCountSet = true;
            OnPropertyChanged(nameof(AlternationCount));
        }
    }

    public static GroupStyle Default { get; }

    internal bool IsAlternationCountSet { get; private set; }


    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }

    protected virtual event PropertyChangedEventHandler PropertyChanged;

    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (PropertyChanged != null) PropertyChanged(this, e);
    }


    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }
}

public delegate GroupStyle GroupStyleSelector(CollectionViewGroup group, int level);