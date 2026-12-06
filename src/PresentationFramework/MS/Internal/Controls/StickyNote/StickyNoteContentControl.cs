// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implementation of StickyNoteControl's internal TextBox/RichTextBox and InkCanvas helper classes.
//
//              See spec at StickyNoteControlSpec.mht
//

using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Xml;

namespace MS.Internal.Controls.StickyNote;

internal abstract class StickyNoteContentControl
{
    // The maximum size of a byte buffer before its converted to a base64 string.
    protected const long MaxBufferSize = int.MaxValue / 4 * 3;


    protected FrameworkElement _innerControl;


    protected StickyNoteContentControl(FrameworkElement innerControl)
    {
        SetInnerControl(innerControl);
    }


    private StickyNoteContentControl()
    {
    }


    public abstract bool IsEmpty { get; }

    public abstract StickyNoteType Type { get; }

    public FrameworkElement InnerControl => _innerControl;


    public abstract void Save(XmlNode node);

    public abstract void Load(XmlNode node);

    public abstract void Clear();


    protected void SetInnerControl(FrameworkElement innerControl)
    {
        _innerControl = innerControl;
    }
}

internal static class StickyNoteContentControlFactory
{
    public static StickyNoteContentControl CreateContentControl(StickyNoteType type, UIElement content)
    {
        StickyNoteContentControl contentControl = null;

        switch (type)
        {
            case StickyNoteType.Text:
            {
                if (content is not RichTextBox rtb)
                    throw new InvalidOperationException(SR.Format(SR.InvalidStickyNoteTemplate, type,
                        typeof(RichTextBox), SNBConstants.c_ContentControlId));

                contentControl = new StickyNoteRichTextBox(rtb);
                break;
            }
            case StickyNoteType.Ink:
            {
                if (content is not InkCanvas canvas)
                    throw new InvalidOperationException(SR.Format(SR.InvalidStickyNoteTemplate, type, typeof(InkCanvas),
                        SNBConstants.c_ContentControlId));

                contentControl = new StickyNoteInkCanvas(canvas);
                break;
            }
        }

        return contentControl;
    }


    private class StickyNoteRichTextBox : StickyNoteContentControl
    {
        public StickyNoteRichTextBox(RichTextBox rtb)
            : base(rtb)
        {
            // Used to restrict enforce certain data format during pasting
            DataObject.AddPastingHandler(rtb, OnPastingDataObject);
        }


        public override bool IsEmpty
        {
            get
            {
                var richTextBox = (RichTextBox)InnerControl;

                TextRange textRange = new(richTextBox.Document.ContentStart, richTextBox.Document.ContentEnd);
                return textRange.IsEmpty;
            }
        }

        public override StickyNoteType Type => StickyNoteType.Text;


        public override void Clear()
        {
            ((RichTextBox)InnerControl).Document = new FlowDocument(new Paragraph(new Run()));
        }

        public override void Save(XmlNode node)
        {
            // make constant
            Debug.Assert(node != null && !IsEmpty);
            var richTextBox = (RichTextBox)InnerControl;

            TextRange rtbRange = new(richTextBox.Document.ContentStart, richTextBox.Document.ContentEnd);
            if (!rtbRange.IsEmpty)
            {
                using MemoryStream buffer = new();
                rtbRange.Save(buffer, DataFormats.Xaml);

                if (buffer.Length.CompareTo(MaxBufferSize) > 0)
                    throw new InvalidOperationException(SR.MaximumNoteSizeExceeded);

                // Using GetBuffer avoids making a copy of the buffer which isn't necessary
                // Safe cast because the array's length can never be greater than Int.MaxValue
                node.InnerText = Convert.ToBase64String(buffer.GetBuffer(), 0, (int)buffer.Length);
            }
        }


        public override void Load(XmlNode node)
        {
            Debug.Assert(node != null);
            var richTextBox = (RichTextBox)InnerControl;

            FlowDocument document = new();
            TextRange rtbRange = new(document.ContentStart, document.ContentEnd, true);
            using (MemoryStream buffer = new(Convert.FromBase64String(node.InnerText)))
            {
                rtbRange.Load(buffer, DataFormats.Xaml);
            }

            richTextBox.Document = document;
        }


        private void OnPastingDataObject(object sender, DataObjectPastingEventArgs e)
        {
            if (e.FormatToApply == DataFormats.Rtf)
            {
                UTF8Encoding encoding = new();

                // Convert the RTF to Avalon content
                var rtfString = e.DataObject.GetData(DataFormats.Rtf) as string;
                MemoryStream data = new(encoding.GetBytes(rtfString));
                FlowDocument document = new();
                TextRange range = new(document.ContentStart, document.ContentEnd);
                range.Load(data, DataFormats.Rtf);

                // Serialize the content without UIElements and make it the preferred content for the paste
                MemoryStream buffer = new();
                range.Save(buffer, DataFormats.Xaml);
                DataObject dataObject = new();
                dataObject.SetData(DataFormats.Xaml, encoding.GetString(buffer.GetBuffer()));
                e.DataObject = dataObject;
                e.FormatToApply = DataFormats.Xaml;
            }
            else if (e.FormatToApply == DataFormats.Bitmap ||
                     e.FormatToApply == DataFormats.EnhancedMetafile ||
                     e.FormatToApply == DataFormats.MetafilePicture ||
                     e.FormatToApply == DataFormats.Tiff)
            {
                // Cancel all paste operations of stand-alone images
                e.CancelCommand();
            }
            else if (e.FormatToApply == DataFormats.XamlPackage)
            {
                // Choose Xaml without UIElements over a XamlPackage
                e.FormatToApply = DataFormats.Xaml;
            }
        }
    }

    private class StickyNoteInkCanvas : StickyNoteContentControl
    {
        public StickyNoteInkCanvas(InkCanvas canvas)
            : base(canvas)
        {
        }


        public override bool IsEmpty => ((InkCanvas)InnerControl).Strokes.Count == 0;

        public override StickyNoteType Type => StickyNoteType.Ink;


        public override void Clear()
        {
            ((InkCanvas)InnerControl).Strokes.Clear();
        }

        public override void Save(XmlNode node)
        {
            Debug.Assert(node != null && !IsEmpty);

            var strokes = ((InkCanvas)InnerControl).Strokes;
            using MemoryStream buffer = new();
            strokes.Save(buffer);

            if (buffer.Length.CompareTo(MaxBufferSize) > 0)
                throw new InvalidOperationException(SR.MaximumNoteSizeExceeded);

            // Using GetBuffer avoids making a copy of the buffer which isn't necessary
            // Safe cast because the array's length can never be greater than Int.MaxValue                    
            node.InnerText = Convert.ToBase64String(buffer.GetBuffer(), 0, (int)buffer.Length);
        }

        public override void Load(XmlNode node)
        {
            Debug.Assert(node != null, "Try to load data from an invalid node");

            StrokeCollection strokes = null;

            if (string.IsNullOrEmpty(node.InnerText))
            {
                // Create an empty StrokeCollection
                strokes = new StrokeCollection();
            }
            else
            {
                using MemoryStream stream = new(Convert.FromBase64String(node.InnerText));
                strokes = new StrokeCollection(stream);
            }

            ((InkCanvas)InnerControl).Strokes = strokes;
        }
    }
}