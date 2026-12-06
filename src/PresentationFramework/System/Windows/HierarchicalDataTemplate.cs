// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: HierarchicalDataTemplate adds hierarchy support to DataTemplate.
//
// Specs:       http://avalon/coreui/Specs%20%20Property%20Engine/Styling%20Revisited.doc
//

using System.Windows.Controls;
using System.Windows.Data;

namespace System.Windows;

public class HierarchicalDataTemplate : DataTemplate
{
    private int _alternationCount;
    private BindingGroup _itemBindingGroup;
    private Style _itemContainerStyle;
    private StyleSelector _itemContainerStyleSelector;
    private string _itemStringFormat;
    private DataTemplate _itemTemplate;
    private DataTemplateSelector _itemTemplateSelector;


    private BindingBase _itemsSourceBinding;


    public HierarchicalDataTemplate()
    {
    }

    public HierarchicalDataTemplate(object dataType) : base(dataType)
    {
    }


    public BindingBase ItemsSource
    {
        get => _itemsSourceBinding;
        set
        {
            CheckSealed();
            _itemsSourceBinding = value;
        }
    }

    public DataTemplate ItemTemplate
    {
        get => _itemTemplate;
        set
        {
            CheckSealed();
            _itemTemplate = value;
            IsItemTemplateSet = true;
        }
    }

    public DataTemplateSelector ItemTemplateSelector
    {
        get => _itemTemplateSelector;
        set
        {
            CheckSealed();
            _itemTemplateSelector = value;
            IsItemTemplateSelectorSet = true;
        }
    }

    public Style ItemContainerStyle
    {
        get => _itemContainerStyle;
        set
        {
            CheckSealed();
            _itemContainerStyle = value;
            IsItemContainerStyleSet = true;
        }
    }

    public StyleSelector ItemContainerStyleSelector
    {
        get => _itemContainerStyleSelector;
        set
        {
            CheckSealed();
            _itemContainerStyleSelector = value;
            IsItemContainerStyleSelectorSet = true;
        }
    }

    public string ItemStringFormat
    {
        get => _itemStringFormat;
        set
        {
            CheckSealed();
            _itemStringFormat = value;
            IsItemStringFormatSet = true;
        }
    }

    public int AlternationCount
    {
        get => _alternationCount;
        set
        {
            CheckSealed();
            _alternationCount = value;
            IsAlternationCountSet = true;
        }
    }

    public BindingGroup ItemBindingGroup
    {
        get => _itemBindingGroup;
        set
        {
            CheckSealed();
            _itemBindingGroup = value;
            IsItemBindingGroupSet = true;
        }
    }


    internal bool IsItemTemplateSet { get; private set; }

    internal bool IsItemTemplateSelectorSet { get; private set; }

    internal bool IsItemContainerStyleSet { get; private set; }

    internal bool IsItemContainerStyleSelectorSet { get; private set; }

    internal bool IsItemStringFormatSet { get; private set; }

    internal bool IsAlternationCountSet { get; private set; }

    internal bool IsItemBindingGroupSet { get; private set; }
}