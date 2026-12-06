// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Description of grouping based on a property value.
//
// See spec at Grouping.mht
//

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using MS.Internal;
// IComparer
// [DefaultValue]
// CultureInfo

// XmlHelper

namespace System.Windows.Data;

public class PropertyGroupDescription : GroupDescription
{
    private IValueConverter _converter;


    private string _propertyName;
    private PropertyPath _propertyPath;
    private StringComparison _stringComparison = StringComparison.Ordinal;


    public PropertyGroupDescription()
    {
    }

    public PropertyGroupDescription(string propertyName)
    {
        UpdatePropertyName(propertyName);
    }

    public PropertyGroupDescription(string propertyName,
        IValueConverter converter)
    {
        UpdatePropertyName(propertyName);
        _converter = converter;
    }

    public PropertyGroupDescription(string propertyName,
        IValueConverter converter,
        StringComparison stringComparison)
    {
        UpdatePropertyName(propertyName);
        _converter = converter;
        _stringComparison = stringComparison;
    }


    [DefaultValue(null)]
    public string PropertyName
    {
        get => _propertyName;
        set
        {
            UpdatePropertyName(value);
            OnPropertyChanged(nameof(PropertyName));
        }
    }

    [DefaultValue(null)]
    public IValueConverter Converter
    {
        get => _converter;
        set
        {
            _converter = value;
            OnPropertyChanged(nameof(Converter));
        }
    }

    [DefaultValue(StringComparison.Ordinal)]
    public StringComparison StringComparison
    {
        get => _stringComparison;
        set
        {
            _stringComparison = value;
            OnPropertyChanged(nameof(StringComparison));
        }
    }

    public static IComparer CompareNameAscending { get; } = new NameComparer(ListSortDirection.Ascending);

    public static IComparer CompareNameDescending { get; } = new NameComparer(ListSortDirection.Descending);


    public override object GroupNameFromItem(object item, int level, CultureInfo culture)
    {
        object value;

        // get the property value
        if (string.IsNullOrEmpty(PropertyName))
            value = item;
        else if (SystemXmlHelper.TryGetValueFromXmlNode(item, PropertyName, out var xmlValue))
            value = xmlValue;
        else if (item != null)
            using (_propertyPath.SetContext(item))
            {
                value = _propertyPath.GetValue();
            }
        else
            value = null;

        // apply the converter to the value
        if (Converter != null) value = Converter.Convert(value, typeof(object), level, culture);

        return value;
    }

    public override bool NamesMatch(object groupName, object itemName)
    {
        if (groupName is string s1 && itemName is string s2) return string.Equals(s1, s2, StringComparison);

        return Equals(groupName, itemName);
    }


    private void UpdatePropertyName(string propertyName)
    {
        _propertyName = propertyName;
        _propertyPath = !string.IsNullOrEmpty(propertyName) ? new PropertyPath(propertyName) : null;
    }

    private void OnPropertyChanged(string propertyName)
    {
        OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
    }


    private class NameComparer : IComparer
    {
        private readonly ListSortDirection _direction;

        public NameComparer(ListSortDirection direction)
        {
            _direction = direction;
        }

        int IComparer.Compare(object x, object y)
        {
            CollectionViewGroup group;
            object xName, yName;

            group = x as CollectionViewGroup;
            xName = group?.Name ?? x;

            group = y as CollectionViewGroup;
            yName = group?.Name ?? y;

            var value = Comparer.DefaultInvariant.Compare(xName, yName);
            return _direction == ListSortDirection.Ascending ? value : -value;
        }
    }
}