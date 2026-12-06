// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.ComponentModel;
using System.Reflection;

namespace System.Windows.Controls;

public class DataGridAutoGeneratingColumnEventArgs : EventArgs
{
    private object _propertyDescriptor;

    public DataGridAutoGeneratingColumnEventArgs(string propertyName, Type propertyType, DataGridColumn column) :
        this(column, propertyName, propertyType, null)
    {
    }

    internal DataGridAutoGeneratingColumnEventArgs(DataGridColumn column, ItemPropertyInfo itemPropertyInfo) :
        this(column, itemPropertyInfo.Name, itemPropertyInfo.PropertyType, itemPropertyInfo.Descriptor)
    {
    }

    internal DataGridAutoGeneratingColumnEventArgs(
        DataGridColumn column,
        string propertyName,
        Type propertyType,
        object propertyDescriptor)
    {
        Column = column;
        PropertyName = propertyName;
        PropertyType = propertyType;
        PropertyDescriptor = propertyDescriptor;
    }


    public DataGridColumn Column { get; set; }

    public string PropertyName { get; }

    public Type PropertyType { get; }

    public object PropertyDescriptor
    {
        get => _propertyDescriptor;

        private set
        {
            if (value == null)
            {
                _propertyDescriptor = null;
            }
            else
            {
                Debug.Assert(
                    typeof(PropertyDescriptor).IsAssignableFrom(value.GetType()) ||
                    typeof(PropertyInfo).IsAssignableFrom(value.GetType()),
                    "Property descriptor should be either a PropertyDescriptor or a PropertyInfo");
                _propertyDescriptor = value;
            }
        }
    }

    public bool Cancel { get; set; }
}