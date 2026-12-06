// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Private.Windows.Ole;

namespace System.Windows;

public static class DataFormats
{
    private static bool s_initialized;

    public static readonly string Text = DataFormatNames.Text;

    public static readonly string UnicodeText = DataFormatNames.UnicodeText;

    public static readonly string Dib = DataFormatNames.Dib;

    public static readonly string Bitmap = DataFormatNames.Bitmap;

    public static readonly string EnhancedMetafile = DataFormatNames.Emf;

    public static readonly string MetafilePicture = DataFormatNames.Wmf;

    public static readonly string SymbolicLink = DataFormatNames.SymbolicLink;

    public static readonly string Dif = DataFormatNames.Dif;

    public static readonly string Tiff = DataFormatNames.Tiff;

    public static readonly string OemText = DataFormatNames.OemText;

    public static readonly string Palette = DataFormatNames.Palette;

    public static readonly string PenData = DataFormatNames.PenData;

    public static readonly string Riff = DataFormatNames.Riff;

    public static readonly string WaveAudio = DataFormatNames.WaveAudio;

    public static readonly string FileDrop = DataFormatNames.FileDrop;

    public static readonly string Locale = DataFormatNames.Locale;

    public static readonly string Html = DataFormatNames.Html;

    public static readonly string Rtf = DataFormatNames.Rtf;

    public static readonly string CommaSeparatedValue = DataFormatNames.Csv;

    public static readonly string StringFormat = DataFormatNames.String;

    public static readonly string Serializable = DataFormatNames.Serializable;

    public static readonly string Xaml = DataFormatNames.Xaml;

    public static readonly string XamlPackage = DataFormatNames.XamlPackage;

    public static DataFormat GetDataFormat(int id)
    {
        return DataFormatsCore.GetOrAddFormat(id);
    }

    public static DataFormat GetDataFormat(string format)
    {
        ArgumentNullException.ThrowIfNull(format);

        if (format == string.Empty) throw new ArgumentException(SR.DataObject_EmptyFormatNotAllowed);

        // Ensures the predefined Win32 data formats into our format list.
        EnsurePredefined();

        return DataFormatsCore.GetOrAddFormat(format);
    }

    internal static string ConvertToDataFormats(TextDataFormat textDataformat)
    {
        return textDataformat switch
        {
            TextDataFormat.Text => DataFormatNames.Text,
            TextDataFormat.UnicodeText => DataFormatNames.UnicodeText,
            TextDataFormat.Rtf => DataFormatNames.Rtf,
            TextDataFormat.Html => DataFormatNames.Html,
            TextDataFormat.CommaSeparatedValue => DataFormatNames.Csv,
            TextDataFormat.Xaml => DataFormatNames.Xaml,
            _ => DataFormatNames.UnicodeText
        };
    }

    internal static bool IsValidTextDataFormat(TextDataFormat textDataFormat)
    {
        return textDataFormat is TextDataFormat.Text
            or TextDataFormat.UnicodeText
            or TextDataFormat.Rtf
            or TextDataFormat.Html
            or TextDataFormat.CommaSeparatedValue
            or TextDataFormat.Xaml;
    }

    private static void EnsurePredefined()
    {
        if (!s_initialized)
        {
            s_initialized = true;

            // Add the WPF specific data formats by getting the ids for each.
            DataFormatsCore.GetOrAddFormat(DataFormatNames.Xaml);
            DataFormatsCore.GetOrAddFormat(DataFormatNames.InkSerializedFormat);
        }
    }
}