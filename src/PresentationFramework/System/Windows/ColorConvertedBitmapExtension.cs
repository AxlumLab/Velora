// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  Class for Xaml markup extension for static resource references.
*
*
\***************************************************************************/

using System.IO;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace System.Windows;

[MarkupExtensionReturnType(typeof(ColorConvertedBitmap))]
public class ColorConvertedBitmapExtension : MarkupExtension
{
    private readonly string _destinationProfile;

    private readonly string _image;
    private readonly string _sourceProfile;
    private Uri _baseUri;

    public ColorConvertedBitmapExtension()
    {
    }

    public ColorConvertedBitmapExtension(
        object image)
    {
        ArgumentNullException.ThrowIfNull(image);

        var tokens = ((string)image).Split(' ');

        foreach (var str in tokens)
            if (str.Length > 0)
            {
                if (_image == null)
                    _image = str;
                else if (_sourceProfile == null)
                    _sourceProfile = str;
                else if (_destinationProfile == null)
                    _destinationProfile = str;
                else
                    throw new InvalidOperationException(SR.ColorConvertedBitmapExtensionSyntax);
            }
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (_image == null) throw new InvalidOperationException(SR.ColorConvertedBitmapExtensionNoSourceImage);
        if (_sourceProfile == null)
            throw new InvalidOperationException(SR.ColorConvertedBitmapExtensionNoSourceProfile);

        // [BreakingChange] 
        // (NullReferenceException in ColorConvertedBitmapExtension.ProvideValue)
        // We really should throw an ArgumentNullException here for serviceProvider.

        // Save away the BaseUri.
        if (serviceProvider.GetService(typeof(IUriContext)) is not IUriContext uriContext)
            throw new InvalidOperationException(SR.Format(SR.MarkupExtensionNoContext, GetType().Name, "IUriContext"));
        _baseUri = uriContext.BaseUri;


        var imageUri = GetResolvedUri(_image);
        var sourceProfileUri = GetResolvedUri(_sourceProfile);
        var destinationProfileUri = GetResolvedUri(_destinationProfile);

        ColorContext sourceContext = new(sourceProfileUri);
        var destinationContext = destinationProfileUri != null
            ? new ColorContext(destinationProfileUri)
            : new ColorContext(PixelFormats.Default);

        var decoder = BitmapDecoder.Create(
            imageUri,
            BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.IgnoreImageCache,
            BitmapCacheOption.None
        );

        BitmapSource bitmap = decoder.Frames[0];
        FormatConvertedBitmap formatConverted = new(bitmap, PixelFormats.Bgra32, null, 0.0);

        object result = formatConverted;

        try
        {
            ColorConvertedBitmap colorConverted =
                new(formatConverted, sourceContext, destinationContext, PixelFormats.Bgra32);
            result = colorConverted;
        }
        catch (FileFormatException)
        {
            // Gracefully ignore non-matching profile
            // If the file contains a bad color context, we catch the exception here
            // since color transform isn't possible
            // with the given color context.
        }

        return result;
    }

    private Uri GetResolvedUri(string uri)
    {
        if (uri == null) return null;

        return new Uri(_baseUri, uri);
    }
}