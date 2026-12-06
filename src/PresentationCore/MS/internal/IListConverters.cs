// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Converters for IList<double>, IList<ushort>, IList<Point>
//              IList<bool> and IList<char>. 

using System.ComponentModel;
using System.Globalization;
using System.Text;
using MS.Internal;

namespace System.Windows.Media.Converters;

//
// The following are IList converters for IList<double>, IList<ushort>, IList<bool>, IList<Point>, IList<char>. 
// More code sharing might be achieved by creating a generic TypeConverter. But XAML parser doesn't 
// support generic TypeConverter now. 
//

public abstract class BaseIListConverter : TypeConverter
{
    internal const char DelimiterChar = ' ';

    internal TokenizerHelper _tokenizer;

    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t)
    {
        return t == typeof(string); // can only convert from string 
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        return destinationType == typeof(string); // can only convert to string
    }

    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object value)
    {
        if (null == value) throw GetConvertFromException(value);


        if (value is not string s)
            throw new ArgumentException(SR.Format(SR.General_BadType, "ConvertFrom"), nameof(value));

        return ConvertFromCore(td, ci, s);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (destinationType != null)
            return ConvertToCore(context, culture, value, destinationType);

        // Pass unhandled cases to base class (which will throw exceptions for null value or destinationType.)
        return base.ConvertTo(context, culture, value, destinationType);
    }

    internal abstract object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value);

    internal abstract object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType);
}

public sealed class DoubleIListConverter : BaseIListConverter
{
    // A double is estimated to take 5 characters on average, plus 1 delimiter, e.g. "5.328 ". 
    private const int EstimatedCharCountPerItem = 6;

    internal override object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value)
    {
        _tokenizer = new TokenizerHelper(value, '\0', DelimiterChar);

        // Estimate the output list's capacity from length of the input string. 
        List<double> list = new(Math.Min(256, value.Length / EstimatedCharCountPerItem + 1));

        while (_tokenizer.NextToken()) list.Add(Convert.ToDouble(_tokenizer.GetCurrentToken(), ci));
        return list;
    }

    internal override object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (value is not IList<double> list) throw GetConvertToException(value, destinationType);

        // Estimate the output string's length from the element count of the List. 
        StringBuilder builder = new(EstimatedCharCountPerItem * list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            if (i > 0)
                builder.Append(DelimiterChar);

            builder.Append(list[i].ToString(culture));
        }

        return builder.ToString();
    }
}

public sealed class UShortIListConverter : BaseIListConverter
{
    // A ushort is estimated to take 2 characters on average, plus 1 delimiter. 
    private const int EstimatedCharCountPerItem = 3;

    internal override object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value)
    {
        _tokenizer = new TokenizerHelper(value, '\0', DelimiterChar);
        List<ushort> list = new(Math.Min(256, value.Length / EstimatedCharCountPerItem + 1));
        while (_tokenizer.NextToken()) list.Add(Convert.ToUInt16(_tokenizer.GetCurrentToken(), ci));
        return list;
    }

    internal override object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (value is not IList<ushort> list) throw GetConvertToException(value, destinationType);

        StringBuilder builder = new(EstimatedCharCountPerItem * list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            if (i > 0)
                builder.Append(DelimiterChar);

            builder.Append(list[i].ToString(culture));
        }

        return builder.ToString();
    }
}

public sealed class BoolIListConverter : BaseIListConverter
{
    // A bool takes 1 character plus 1 delimiter. 
    private const int EstimatedCharCountPerItem = 2;

    internal override object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value)
    {
        _tokenizer = new TokenizerHelper(value, '\0', DelimiterChar);
        List<bool> list = new(Math.Min(256, value.Length / EstimatedCharCountPerItem + 1));
        while (_tokenizer.NextToken()) list.Add(Convert.ToInt32(_tokenizer.GetCurrentToken(), ci) != 0);
        return list;
    }

    internal override object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (value is not IList<bool> list) throw GetConvertToException(value, destinationType);

        StringBuilder builder = new(EstimatedCharCountPerItem * list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            if (i > 0)
                builder.Append(DelimiterChar);

            builder.Append(list[i] ? 1 : 0);
        }

        return builder.ToString();
    }
}

public sealed class PointIListConverter : BaseIListConverter
{
    // A point takes 2 double and 2 delimiters. Estimated to be 12 characters.         
    private const int EstimatedCharCountPerItem = 12;

    private readonly PointConverter converter = new();

    internal override object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value)
    {
        _tokenizer = new TokenizerHelper(value, '\0', DelimiterChar);

        List<Point> list = new(Math.Min(256, value.Length / EstimatedCharCountPerItem + 1));
        while (_tokenizer.NextToken()) list.Add((Point)converter.ConvertFrom(td, ci, _tokenizer.GetCurrentToken()));
        return list;
    }

    internal override object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (value is not IList<Point> list) throw GetConvertToException(value, destinationType);

        StringBuilder builder = new(EstimatedCharCountPerItem * list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            if (i > 0)
                builder.Append(DelimiterChar);

            builder.Append((string)converter.ConvertTo(context, culture, list[i], typeof(string)));
        }

        return builder.ToString();
    }
}

public sealed class CharIListConverter : BaseIListConverter
{
    internal override object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value)
    {
        return value.ToCharArray();
    }

    internal override object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (value is not IList<char> list) throw GetConvertToException(value, destinationType);

        // An intermediate allocation is needed to construct the string as string doesn't take IList<char> 
        // in its constructor. 
        var chars = new char[list.Count];
        list.CopyTo(chars, 0);
        return new string(chars);
    }
}