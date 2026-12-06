// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      A helper class which deals with the operations related to the clipboard.
//
// Features:
//

using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml;

namespace MS.Internal.Ink;

// The bits which internally represents the formats supported by InkCanvas
[Flags]
internal enum InkCanvasClipboardDataFormats
{
    None = 0x00, // None
    XAML = 0x01, // XAML
    ISF = 0x02 // ISF
}

internal class ClipboardProcessor
{
    private static DependencyObjectType s_InkCanvasDType;


    private Dictionary<InkCanvasClipboardFormat, ClipboardData> _preferredClipboardData;


    internal ClipboardProcessor(InkCanvas inkCanvas)
    {
        ArgumentNullException.ThrowIfNull(inkCanvas);

        InkCanvas = inkCanvas;

        // Create our default preferred list - Only InkCanvasClipboardFormat.Isf is supported.
        _preferredClipboardData = new Dictionary<InkCanvasClipboardFormat, ClipboardData>();
        _preferredClipboardData.Add(InkCanvasClipboardFormat.InkSerializedFormat, new ISFClipboardData());
    }


    internal IEnumerable<InkCanvasClipboardFormat> PreferredFormats
    {
        get
        {
            Debug.Assert(_preferredClipboardData != null);

            foreach (var pair in _preferredClipboardData) yield return pair.Key;
        }
        set
        {
            Debug.Assert(value != null);

            Dictionary<InkCanvasClipboardFormat, ClipboardData> preferredData = new();

            foreach (var format in value)
                // If we find the duplicate format in our preferred list, we should just skip it.
                if (!preferredData.ContainsKey(format))
                {
                    ClipboardData clipboardData = null;
                    clipboardData = format switch
                    {
                        InkCanvasClipboardFormat.InkSerializedFormat => new ISFClipboardData(),
                        InkCanvasClipboardFormat.Xaml => new XamlClipboardData(),
                        InkCanvasClipboardFormat.Text => new TextClipboardData(),
                        _ => throw new ArgumentException(SR.InvalidClipboardFormat, nameof(value))
                    };
                    preferredData.Add(format, clipboardData);
                }

            _preferredClipboardData = preferredData;
        }
    }


    private InkCanvas InkCanvas { get; }

    private static DependencyObjectType InkCanvasDType
    {
        get
        {
            s_InkCanvasDType ??= DependencyObjectType.FromSystemTypeInternal(typeof(InkCanvas));

            return s_InkCanvasDType;
        }
    }


    internal bool CheckDataFormats(IDataObject dataObject)
    {
        Debug.Assert(dataObject != null && _preferredClipboardData != null);

        foreach (var pair in _preferredClipboardData)
            if (pair.Value.CanPaste(dataObject))
                return true;

        return false;
    }

    internal InkCanvasClipboardDataFormats CopySelectedData(IDataObject dataObject)
    {
        var copiedDataFormat = InkCanvasClipboardDataFormats.None;
        var inkCanvasSelection = InkCanvas.InkCanvasSelection;

        var strokes = inkCanvasSelection.SelectedStrokes;
        if (strokes.Count > 1)
        {
            // 
            // order the strokes so they are in the correct z-order
            // they appear in on the InkCanvas, or else they will be inconsistent
            // if copied / pasted
            StrokeCollection orderedStrokes = new();
            var inkCanvasStrokes = InkCanvas.Strokes; //cache to avoid multiple property gets
            for (var i = 0; i < inkCanvasStrokes.Count && strokes.Count != orderedStrokes.Count; i++)
            for (var j = 0; j < strokes.Count; j++)
                if (inkCanvasStrokes[i] == strokes[j])
                {
                    orderedStrokes.Add(strokes[j]);
                    break;
                }

            Debug.Assert(inkCanvasSelection.SelectedStrokes.Count == orderedStrokes.Count);
            //Make a copy collection since we will alter the transform before copying the data.
            strokes = orderedStrokes.Clone();
        }
        else
        {
            //we only have zero or one stroke so we don't need to order, but we 
            //do need to clone.
            strokes = strokes.Clone();
        }

        List<UIElement> elements = new(inkCanvasSelection.SelectedElements);
        var bounds = inkCanvasSelection.SelectionBounds;

        // Now copy the selection in the below orders.
        if (strokes.Count != 0 || elements.Count != 0)
        {
            // 
            // The selection should be translated to the origin (0, 0) related to its bounds.
            // Get the translate transform as a relative bounds.
            var transform = Matrix.Identity;
            transform.OffsetX = -bounds.Left;
            transform.OffsetY = -bounds.Top;

            // Add ISF data first.
            if (strokes.Count != 0)
            {
                // Transform the strokes first.
                inkCanvasSelection.TransformStrokes(strokes, transform);

                ClipboardData data = new ISFClipboardData(strokes);
                data.CopyToDataObject(dataObject);
                copiedDataFormat |= InkCanvasClipboardDataFormats.ISF;
            }

            // Then add XAML data.
            if (CopySelectionInXAML(dataObject, strokes, elements, transform, bounds.Size))
                // We have to create an InkCanvas as a container and add all the selection to it.
                copiedDataFormat |= InkCanvasClipboardDataFormats.XAML;
        }
        else
        {
            Debug.Assert(false, "CopySelectData: InkCanvas should have a selection!");
        }

        return copiedDataFormat;
    }

    internal bool PasteData(IDataObject dataObject, ref StrokeCollection newStrokes, ref List<UIElement> newElements)
    {
        Debug.Assert(dataObject != null && _preferredClipboardData != null);

        // We honor the order in our preferred list.
        foreach (var pair in _preferredClipboardData)
        {
            var format = pair.Key;
            var data = pair.Value;

            if (data.CanPaste(dataObject))
            {
                switch (format)
                {
                    case InkCanvasClipboardFormat.Xaml:
                    {
                        var xamlData = (XamlClipboardData)data;
                        xamlData.PasteFromDataObject(dataObject);

                        var elements = xamlData.Elements;

                        if (elements != null && elements.Count != 0)
                        {
                            // If the Xaml data has been set in an InkCanvas, the top element will be a container InkCanvas.
                            // In this case, the new elements will be the children of the container.
                            // Otherwise, the new elements will be whatever data from the data object.
                            if (elements.Count == 1 && elements[0] is InkCanvas inkCanvas)
                                TearDownInkCanvasContainer(inkCanvas, ref newStrokes, ref newElements);
                            else
                                // The new elements are the data in the data object.
                                newElements = elements;
                        }

                        break;
                    }
                    case InkCanvasClipboardFormat.InkSerializedFormat:
                    {
                        // Retrieve the stroke data.
                        var isfData = (ISFClipboardData)data;
                        isfData.PasteFromDataObject(dataObject);

                        newStrokes = isfData.Strokes;
                        break;
                    }
                    case InkCanvasClipboardFormat.Text:
                    {
                        // Convert the text data in the data object to a text box element.
                        var textData = (TextClipboardData)data;
                        textData.PasteFromDataObject(dataObject);
                        newElements = textData.Elements;
                        break;
                    }
                }

                // Once we've done pasting, just return now.
                return true;
            }
        }

        // Nothing gets pasted.
        return false;
    }


    private bool CopySelectionInXAML(IDataObject dataObject, StrokeCollection strokes, List<UIElement> elements,
        Matrix transform, Size size)
    {
        InkCanvas inkCanvas = new();

        // We already transform the Strokes in CopySelectedData.
        if (strokes.Count != 0) inkCanvas.Strokes = strokes;

        var elementCount = elements.Count;
        if (elementCount != 0)
        {
            var inkCanvasSelection = InkCanvas.InkCanvasSelection;

            for (var i = 0; i < elementCount; i++)
            {
                // NOTICE-2005/05/05-WAYNEZEN,
                // An element can't be added to two visual trees.
                // So, we cannot add the elements to the new container since they have been added to the current InkCanvas.
                // Here we have to do is according to the suggestion from Avalon team -
                //      1. Presist the elements to Xaml 
                //      2. Load the xaml to create the new instances of the elements.
                //      3. Add the new instances to the new container.
                var xml = XamlWriter.Save(elements[i]);

                var newElement = XamlReader.Load(new XmlTextReader(new StringReader(xml)), true) as UIElement;
                ((IAddChild)inkCanvas).AddChild(newElement);

                // Now we tranform the element.
                inkCanvasSelection.UpdateElementBounds(elements[i], newElement, transform);
            }
        }

        if (inkCanvas != null)
        {
            inkCanvas.Width = size.Width;
            inkCanvas.Height = size.Height;

            ClipboardData data = new XamlClipboardData([inkCanvas]);

            try
            {
                data.CopyToDataObject(dataObject);
            }
            catch (SecurityException)
            {
                // If we hit a SecurityException under the PartialTrust, we should just fail the copy
                // operation.
                inkCanvas = null;
            }
        }

        return inkCanvas != null;
    }

    private void TearDownInkCanvasContainer(InkCanvas rootInkCanvas, ref StrokeCollection newStrokes,
        ref List<UIElement> newElements)
    {
        newStrokes = rootInkCanvas.Strokes;

        if (rootInkCanvas.Children.Count != 0)
        {
            List<UIElement> children = new(rootInkCanvas.Children.Count);
            foreach (UIElement uiElement in rootInkCanvas.Children) children.Add(uiElement);

            // Remove the children for the container
            foreach (var child in children) rootInkCanvas.Children.Remove(child);

            // The new elements will be the children.
            newElements = children;
        }
    }
}