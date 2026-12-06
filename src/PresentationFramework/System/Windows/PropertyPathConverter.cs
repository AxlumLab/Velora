// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains converter for creating PropertyPath from string
//              and saving PropertyPath to string
//

using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows.Markup;

namespace System.Windows;

public sealed class PropertyPathConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType)
    {
        // We can only handle strings
        if (sourceType == typeof(string)) return true;

        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType)
    {
        // We can convert to a string.
        if (destinationType == typeof(string)) return true;

        return false;
    }

    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (source is string) return new PropertyPath((string)source, typeDescriptorContext);

        throw new ArgumentException(SR.Format(SR.CannotConvertType, source.GetType().FullName, typeof(PropertyPath)));
    }

    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(destinationType);

        if (destinationType != typeof(string))
            throw new ArgumentException(SR.Format(SR.CannotConvertType, typeof(PropertyPath),
                destinationType.FullName));

        if (value is not PropertyPath path)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(PropertyPath)),
                nameof(value));

        if (path.PathParameters.Count == 0)
            // if the path didn't use paramaters, just write it out as it is
            return path.Path;

        // if the path used parameters, convert them to (NamespacePrefix:OwnerType.DependencyPropertyName) syntax
        var originalPath = path.Path;
        var parameters = path.PathParameters;
        var manager = typeDescriptorContext == null
            ? null
            : typeDescriptorContext.GetService(typeof(XamlDesignerSerializationManager)) as
                XamlDesignerSerializationManager;
        ValueSerializer typeSerializer = null;
        IValueSerializerContext serializerContext = null;
        if (manager == null)
        {
            serializerContext = typeDescriptorContext as IValueSerializerContext;
            if (serializerContext != null)
                typeSerializer = ValueSerializer.GetSerializerFor(typeof(Type), serializerContext);
        }

        StringBuilder builder = new();

        var start = 0;
        for (var i = 0; i < originalPath.Length; ++i)
            // look for (n)
            if (originalPath[i] == '(')
            {
                int j;
                for (j = i + 1; j < originalPath.Length; ++j)
                    if (originalPath[j] == ')')
                        break;

                if (int.TryParse(originalPath.AsSpan(i + 1, j - i - 1),
                        NumberStyles.Integer,
                        TypeConverterHelper.InvariantEnglishUS.NumberFormat,
                        out var index))
                {
                    // found (n). Write out the path so far, including the opening (
                    builder.Append(originalPath.AsSpan(start, i - start + 1));

                    var pathPart = parameters[index];

                    // get the owner type and name of the accessor
                    PropertyPath.DowncastAccessor(pathPart, out var dp, out var pi, out var pd, out var doa);

                    Type type; // the accessor's ownerType, or type of indexer parameter
                    string name; // the accessor's propertyName, or string value of indexer parameter

                    if (dp != null)
                    {
                        type = dp.OwnerType;
                        name = dp.Name;
                    }
                    else if (pi != null)
                    {
                        type = pi.DeclaringType;
                        name = pi.Name;
                    }
                    else if (pd != null)
                    {
                        type = pd.ComponentType;
                        name = pd.Name;
                    }
                    else if (doa != null)
                    {
                        type = doa.OwnerType;
                        name = doa.PropertyName;
                    }
                    else
                    {
                        // pathPart is an Indexer Parameter
                        type = pathPart.GetType();
                        name = null;
                    }

                    // write out the type of the accessor or index parameter
                    if (typeSerializer != null)
                    {
                        builder.Append(typeSerializer.ConvertToString(type, serializerContext));
                    }
                    else
                    {
                        // Need the prefix here
                        string prefix = null;
                        if (prefix != null && prefix != string.Empty)
                        {
                            builder.Append(prefix);
                            builder.Append(':');
                        }

                        builder.Append(type.Name);
                    }

                    if (name != null)
                    {
                        // write out the accessor name
                        builder.Append('.');
                        builder.Append(name);
                        // write out the closing )
                        builder.Append(')');
                    }
                    else
                    {
                        // write out the ) that closes the parameter's type
                        builder.Append(')');

                        name = pathPart as string;
                        if (name == null)
                        {
                            // convert the parameter into string
                            var converter = TypeDescriptor.GetConverter(type);
                            if (converter.CanConvertTo(typeof(string)) && converter.CanConvertFrom(typeof(string)))
                                try
                                {
                                    name = converter.ConvertToString(pathPart);
                                }
                                catch (NotSupportedException)
                                {
                                }
                        }

                        // write out the parameter's value string
                        builder.Append(name);
                    }

                    // resume after the (n)
                    i = j;
                    start = j + 1;
                }
            }

        if (start < originalPath.Length) builder.Append(originalPath.AsSpan(start));

        return builder.ToString();
    }
}