// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

/*++
    Description:
        SOM object that wraps an image on the page. The corresponding markup element can be either an image or
        a Path with an ImageBrush
--*/

namespace System.Windows.Documents;

internal sealed class FixedSOMImage : FixedSOMElement
{
    private FixedSOMImage(Rect imageRect, GeneralTransform trans, Uri sourceUri, FixedNode node, DependencyObject o) :
        base(node, trans)
    {
        _boundingRect = trans.TransformBounds(imageRect);
        Source = sourceUri;
        _startIndex = 0;
        _endIndex = 1;
        Name = AutomationProperties.GetName(o);
        HelpText = AutomationProperties.GetHelpText(o);
    }


    internal Uri Source { get; }

    internal string Name { get; }

    internal string HelpText { get; }


    public static FixedSOMImage Create(FixedPage page, Image image, FixedNode fixedNode)
    {
        Uri imageUri = null;
        if (image.Source is BitmapImage)
        {
            var imageSource = image.Source as BitmapImage;
            imageUri = imageSource.UriSource;
        }
        else if (image.Source is BitmapFrame)
        {
            var imageSource = image.Source as BitmapFrame;
            imageUri = new Uri(imageSource.ToString(), UriKind.RelativeOrAbsolute);
        }

        Rect sourceRect = new(image.RenderSize);

        var transform = image.TransformToAncestor(page);
        return new FixedSOMImage(sourceRect, transform, imageUri, fixedNode, image);
    }

    public static FixedSOMImage Create(FixedPage page, Path path, FixedNode fixedNode)
    {
        Debug.Assert(path.Fill is ImageBrush);
        var source = ((ImageBrush)path.Fill).ImageSource;
        Uri imageUri = null;
        if (source is BitmapImage)
        {
            var imageSource = source as BitmapImage;
            imageUri = imageSource.UriSource;
        }
        else if (source is BitmapFrame)
        {
            var imageSource = source as BitmapFrame;
            imageUri = new Uri(imageSource.ToString(), UriKind.RelativeOrAbsolute);
        }

        var sourceRect = path.Data.Bounds;
        var trans = path.TransformToAncestor(page);
        return new FixedSOMImage(sourceRect, trans, imageUri, fixedNode, path);
    }

#if DEBUG

    public override void Render(DrawingContext dc, string label, DrawDebugVisual debugVisual)
    {
        Pen pen = new(Brushes.Yellow, 1);
        var rect = _boundingRect;
        rect.Inflate(5, 5);
        dc.DrawRectangle(null, pen, rect);

        if (label != null && debugVisual == DrawDebugVisual.Paragraphs) RenderLabel(dc, label);
    }
#endif
}