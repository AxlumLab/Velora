// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Text;

#if RIBBON_IN_FRAMEWORK
namespace System.Windows.Controls.Ribbon
#else
namespace Microsoft.Windows.Controls.Ribbon
#endif
{
    public class StringCollectionConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            return (sourceType == typeof(string)) || base.CanConvertFrom(context, sourceType);
        }

        public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
        {
            if (destinationType == typeof(string))
            {
                return true;
            }

            return base.CanConvertTo(context, destinationType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            string valueAsStr = value as string;
            if (valueAsStr != null)
            {
                string str = valueAsStr.Trim();
                if (str.Length == 0)
                {
                    return null;
                }

                char ch = ',';
                if (culture != null)
                {
                    ch = culture.TextInfo.ListSeparator[0];
                }
                string[] strings = str.Split(ch);
                StringCollection stringCollection = new StringCollection();
                foreach (string s in strings)
                {
                    stringCollection.Add(s);
                }

                return stringCollection;
            }
            
            return base.ConvertFrom(context, culture, value);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            ArgumentNullException.ThrowIfNull(value);
            ArgumentNullException.ThrowIfNull(destinationType);

            StringCollection stringCollectionValue = value as StringCollection;
            if (stringCollectionValue != null)
            {
                if (destinationType == typeof(string))
                {
                    char ch = ',';
                    if (culture != null)
                    {
                        ch = culture.TextInfo.ListSeparator[0];
                    }
                    StringBuilder sb = new StringBuilder();
                    int count = stringCollectionValue.Count;
                    for (int i = 0; i < count; i++)
                    {
                        if (i != 0)
                        {
                            sb.Append(ch);
                        }
                        sb.Append(stringCollectionValue[i]);
                    }
                    return sb.ToString();
                }
            }

            // Pass unhandled cases to base class
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
