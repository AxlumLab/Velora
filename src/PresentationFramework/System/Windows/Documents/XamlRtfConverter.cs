// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Xaml-Rtf Converter.
//

namespace System.Windows.Documents;

internal class XamlRtfConverter
{
    // Rtf encoding codepage that is 1252 ANSI
    internal const int RtfCodePage = 1252;


    // Flag that indicate the forcing paragragh for RtfToXamlReader

    // The output WpfPayload package for placing image data into it


    // ForceParagraph property indicates whether ForcePagraph for RtfToXamlReader.
    internal bool ForceParagraph { get; set; }

    // WpfPayload package property for getting or placing image data for Xaml content
    internal WpfPayload WpfPayload { get; set; }

    internal string ConvertXamlToRtf(string xamlContent)
    {
        // Check the parameter validation
        ArgumentNullException.ThrowIfNull(xamlContent);

        var rtfContent = string.Empty;

        if (xamlContent != string.Empty)
        {
            // Creating the converter that process the content data from Xaml to Rtf
            XamlToRtfWriter xamlToRtfWriter = new(xamlContent);

            // Set WpfPayload package that contained the image for the specified Xaml
            if (WpfPayload != null) xamlToRtfWriter.WpfPayload = WpfPayload;

            // Process the converting from xaml to rtf
            xamlToRtfWriter.Process();

            // Set rtf content that representing resulting from Xaml to Rtf converting.
            rtfContent = xamlToRtfWriter.Output;
        }

        return rtfContent;
    }

    internal string ConvertRtfToXaml(string rtfContent)
    {
        // Check the parameter validation
        ArgumentNullException.ThrowIfNull(rtfContent);

        // xaml content to be converted from rtf
        var xamlContent = string.Empty;

        if (rtfContent != string.Empty)
        {
            // Create RtfToXamlReader instance for converting the content 
            // from rtf to xaml and set ForceParagraph
            RtfToXamlReader rtfToXamlReader = new(rtfContent)
            {
                ForceParagraph = ForceParagraph
            };

            // Set WpfPayload package that contained the image for the specified Xaml
            if (WpfPayload != null) rtfToXamlReader.WpfPayload = WpfPayload;

            //Process the converting from rtf to xaml
            rtfToXamlReader.Process();

            // Set Xaml content string that representing resulting Rtf-Xaml converting
            xamlContent = rtfToXamlReader.Output;
        }

        return xamlContent;
    }
}