// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.PresentationCore;
// TypeConverterHelper, UriHolder

// BindUriHelper

namespace System.Windows.Input;

public class CursorConverter : TypeConverter
{
    private StandardValuesCollection _standardValues;

    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        if (sourceType == typeof(string)) return true;
        return false;
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(string)) return true;

        return false;
    }

    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
    {
        if (_standardValues is null)
        {
            var properties = typeof(Cursors).GetProperties(BindingFlags.Public | BindingFlags.Static);
            var values = new object[properties.Length]; //Could use Cursor but its wrapped in ICollection anyways

            for (var i = 0; i < properties.Length; i++)
            {
                var info = properties[i];

                values[i] = info.GetValue(null, null);
            }

            _standardValues = new StandardValuesCollection(values);
        }

        return _standardValues;
    }

    public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
    {
        return true;
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is string)
        {
            var text = ((string)value).Trim();

            if (text != string.Empty)
            {
                if (text.LastIndexOf('.') == -1)
                {
                    var ct = Enum.Parse<CursorType>(text);

                    switch (ct)
                    {
                        case CursorType.Arrow:
                            return Cursors.Arrow;
                        case CursorType.AppStarting:
                            return Cursors.AppStarting;
                        case CursorType.Cross:
                            return Cursors.Cross;
                        case CursorType.Help:
                            return Cursors.Help;
                        case CursorType.IBeam:
                            return Cursors.IBeam;
                        case CursorType.SizeAll:
                            return Cursors.SizeAll;
                        case CursorType.SizeNESW:
                            return Cursors.SizeNESW;
                        case CursorType.SizeNS:
                            return Cursors.SizeNS;
                        case CursorType.SizeNWSE:
                            return Cursors.SizeNWSE;
                        case CursorType.SizeWE:
                            return Cursors.SizeWE;
                        case CursorType.UpArrow:
                            return Cursors.UpArrow;
                        case CursorType.Wait:
                            return Cursors.Wait;
                        case CursorType.Hand:
                            return Cursors.Hand;
                        case CursorType.No:
                            return Cursors.No;
                        case CursorType.None:
                            return Cursors.None;
                        case CursorType.Pen:
                            return Cursors.Pen;
                        case CursorType.ScrollNS:
                            return Cursors.ScrollNS;
                        case CursorType.ScrollWE:
                            return Cursors.ScrollWE;
                        case CursorType.ScrollAll:
                            return Cursors.ScrollAll;
                        case CursorType.ScrollN:
                            return Cursors.ScrollN;
                        case CursorType.ScrollS:
                            return Cursors.ScrollS;
                        case CursorType.ScrollW:
                            return Cursors.ScrollW;
                        case CursorType.ScrollE:
                            return Cursors.ScrollE;
                        case CursorType.ScrollNW:
                            return Cursors.ScrollNW;
                        case CursorType.ScrollNE:
                            return Cursors.ScrollNE;
                        case CursorType.ScrollSW:
                            return Cursors.ScrollSW;
                        case CursorType.ScrollSE:
                            return Cursors.ScrollSE;
                        case CursorType.ArrowCD:
                            return Cursors.ArrowCD;
                    }
                }
                else
                {
                    if (text.EndsWith(".cur", StringComparison.OrdinalIgnoreCase) ||
                        text.EndsWith(".ani", StringComparison.OrdinalIgnoreCase))
                    {
                        var uriHolder = TypeConverterHelper.GetUriFromUriContext(context, text);
                        var finalUri = BindUriHelper.GetResolvedUri(uriHolder.BaseUri, uriHolder.OriginalUri);

                        if (finalUri.IsAbsoluteUri && finalUri.IsFile) return new Cursor(finalUri.LocalPath);

                        var request = WpfWebRequestHelper.CreateRequest(finalUri);
                        WpfWebRequestHelper.ConfigCachePolicy(request, false);
                        return new Cursor(WpfWebRequestHelper.GetResponseStream(request));
                    }
                }
            }
            else
            {
                // An empty string means no cursor.
                return null;
            }
        }

        throw GetConvertFromException(value);
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);

        // If value is not a Cursor or null, it will throw GetConvertToException.
        if (destinationType == typeof(string))
        {
            if (value is Cursor cursor) return cursor.ToString();

            return string.Empty;
        }

        throw GetConvertToException(value, destinationType);
    }
}