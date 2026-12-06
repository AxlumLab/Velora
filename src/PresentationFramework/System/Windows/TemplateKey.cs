// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Base class for DataTemplateKey, TableTemplateKey.
//

using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;

namespace System.Windows;

[TypeConverter(typeof(TemplateKeyConverter))]
public abstract class TemplateKey : ResourceKey, ISupportInitialize
{
    private readonly TemplateType _templateType;

    private object _dataType;
    private bool _initializing;

    protected TemplateKey(TemplateType templateType)
    {
        _dataType = null; // still needs to be initialized
        _templateType = templateType;
    }

    protected TemplateKey(TemplateType templateType, object dataType)
    {
        var ex = ValidateDataType(dataType, "dataType");
        if (ex != null)
            throw ex;

        _dataType = dataType;
        _templateType = templateType;
    }


    public object DataType
    {
        get => _dataType;
        set
        {
            if (!_initializing)
                throw new InvalidOperationException(SR.Format(SR.PropertyIsInitializeOnly, "DataType", GetType().Name));
            if (_dataType != null && value != _dataType)
                throw new InvalidOperationException(SR.Format(SR.PropertyIsImmutable, "DataType", GetType().Name));

            var ex = ValidateDataType(value, "value");
            if (ex != null)
                throw ex;

            _dataType = value;
        }
    }

    public override Assembly Assembly
    {
        get
        {
            var type = _dataType as Type;
            if (type != null) return type.Assembly;

            return null;
        }
    }


    void ISupportInitialize.BeginInit()
    {
        _initializing = true;
    }

    void ISupportInitialize.EndInit()
    {
        if (_dataType == null)
            throw new InvalidOperationException(SR.Format(SR.PropertyMustHaveValue, "DataType", GetType().Name));

        _initializing = false;
    }

    public override int GetHashCode()
    {
        // note that the hash code can change, but only during intialization
        // and only once (DataType can only be changed once, from null to
        // non-null, and that can only happen during [Begin/End]Init).
        // Technically this is still a violation of the "constant during
        // lifetime" rule, however in practice this is acceptable.  It is
        // very unlikely that someone will put a TemplateKey into a hashtable
        // before it is initialized.

        var hashcode = (int)_templateType;

        if (_dataType != null) hashcode += _dataType.GetHashCode();

        return hashcode;
    }

    public override bool Equals(object o)
    {
        if (o is TemplateKey key)
            return _templateType == key._templateType &&
                   Equals(_dataType, key._dataType);
        return false;
    }

    public override string ToString()
    {
        var type = DataType as Type;
        return DataType != null
            ? string.Create(TypeConverterHelper.InvariantEnglishUS, $"{GetType().Name}({DataType})")
            : string.Create(TypeConverterHelper.InvariantEnglishUS, $"{GetType().Name}(null)");
    }

    // Validate against these rules
    //  1. dataType must not be null (except at initialization, which is tested at EndInit)
    //  2. dataType must be either a Type (object data) or a string (XML tag name)
    //  3. dataType cannot be typeof(Object)
    internal static Exception ValidateDataType(object dataType, string argName)
    {
        Exception result = null;

        if (dataType == null)
            result = new ArgumentNullException(argName);
        else if (dataType is not Type and not string)
            result = new ArgumentException(SR.Format(SR.MustBeTypeOrString, dataType.GetType().Name), argName);
        else if (typeof(object).Equals(dataType)) result = new ArgumentException(SR.DataTypeCannotBeObject, argName);

        return result;
    }

    protected enum TemplateType
    {
        DataTemplate,
        TableTemplate
    }
}