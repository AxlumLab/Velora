// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Text;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using MS.Internal.Documents;
// for XmlLanguage

//
// Description:
//      FixedElement represents a flow element/object in the Fixed Document.
//

namespace System.Windows.Documents;

// suggestion: derive from TextElement to get text properties like FontSize
// will we also need TableCell.ColumnSpan?  Would we want to make this derive from TableCell?  Probably not.
internal sealed class FixedElement : DependencyObject
{
    // apply to everything
    public static readonly DependencyProperty LanguageProperty =
        FrameworkElement.LanguageProperty.AddOwner(
            typeof(FixedElement));

    // only apply to ElementType.Run
    public static readonly DependencyProperty FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner(
            typeof(FixedElement));

    public static readonly DependencyProperty FontStyleProperty =
        TextElement.FontStyleProperty.AddOwner(
            typeof(FixedElement));

    public static readonly DependencyProperty FontWeightProperty =
        TextElement.FontWeightProperty.AddOwner(
            typeof(FixedElement));

    public static readonly DependencyProperty FontStretchProperty =
        TextElement.FontStretchProperty.AddOwner(
            typeof(FixedElement));

    public static readonly DependencyProperty FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner(
            typeof(FixedElement));

    public static readonly DependencyProperty ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner(
            typeof(FixedElement));

    public static readonly DependencyProperty FlowDirectionProperty =
        FrameworkElement.FlowDirectionProperty.AddOwner(
            typeof(FixedElement));


    //Applies only to Table
    public static readonly DependencyProperty CellSpacingProperty =
        Table.CellSpacingProperty.AddOwner(
            typeof(FixedElement));


    //Applies only to TableCell
    public static readonly DependencyProperty BorderThicknessProperty =
        Block.BorderThicknessProperty.AddOwner(typeof(FixedElement));

    public static readonly DependencyProperty BorderBrushProperty =
        Block.BorderBrushProperty.AddOwner(typeof(FixedElement));

    public static readonly DependencyProperty ColumnSpanProperty =
        TableCell.ColumnSpanProperty.AddOwner(typeof(FixedElement));

    //Applies only to Hyperlink
    public static readonly DependencyProperty NavigateUriProperty =
        Hyperlink.NavigateUriProperty.AddOwner(
            typeof(FixedElement));

    //Applies only to images
    public static readonly DependencyProperty NameProperty =
        AutomationProperties.NameProperty.AddOwner(
            typeof(FixedElement));

    public static readonly DependencyProperty HelpTextProperty =
        AutomationProperties.HelpTextProperty.AddOwner(
            typeof(FixedElement));

#if DEBUG
    private readonly List<FixedElement> _children;
#endif
    private readonly ElementType _type; // logical type that this element represents
    private object _object; // embedded object

    // Ctor always set mutable flag to false
    internal FixedElement(ElementType type, FixedTextPointer start, FixedTextPointer end, int pageIndex)
    {
        _type = type;
#if DEBUG
        if (_type == ElementType.Object) // is EmbeddedObject
            Debug.Assert(Start == End);
        _children = new List<FixedElement>();
#endif
        Start = start;
        End = end;
        PageIndex = pageIndex;
    }

    internal bool IsTextElement =>
        _type is not (ElementType.Object
            or ElementType.Container);

    internal Type Type
    {
        get
        {
            return _type switch
            {
                ElementType.Paragraph => typeof(Paragraph),
                ElementType.Inline => typeof(Inline),
                ElementType.Run => typeof(Run),
                ElementType.Span => typeof(Span),
                ElementType.Bold => typeof(Bold),
                ElementType.Italic => typeof(Italic),
                ElementType.Underline => typeof(Underline),
                ElementType.Object => typeof(object),
                ElementType.Table => typeof(Table),
                ElementType.TableRowGroup => typeof(TableRowGroup),
                ElementType.TableRow => typeof(TableRow),
                ElementType.TableCell => typeof(TableCell),
                ElementType.List => typeof(List),
                ElementType.ListItem => typeof(ListItem),
                ElementType.Section => typeof(Section),
                ElementType.Figure => typeof(Figure),
                ElementType.Hyperlink => typeof(Hyperlink),
                ElementType.InlineUIContainer => typeof(InlineUIContainer),
                _ => typeof(object)
            };
        }
    }

    internal FixedTextPointer Start { get; }


    internal FixedTextPointer End { get; }

    internal int PageIndex { get; }

    internal object Object
    {
        set => _object = value;
    }


#if DEBUG
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{{S@{Start}---E@{End}}} {Enum.GetName(_type)}");
    }
#endif


    // Method to allow append of element
    // Note element order doesn't imply Z-order in this implementation!
    internal void Append(FixedElement e)
    {
#if DEBUG
        _children.Add(e);
#endif
        if (_type == ElementType.InlineUIContainer)
        {
            Debug.Assert(_object == null && e._type == ElementType.Object);
            _object = e._object; // To generate InlineUIContainer with child with object;
        }
    }

    internal object GetObject()
    {
        if (_type is ElementType.Hyperlink or ElementType.Paragraph or
            >= ElementType.Table and <= ElementType.TableCell)
        {
            _object ??= BuildObjectTree();
            return _object;
        }

        if (_type is not (ElementType.Object or ElementType.InlineUIContainer))
            // This is currently not implemented for any other type
            return null;

        var im = GetImage();
        object o = im;
        if (_type == ElementType.InlineUIContainer)
        {
            InlineUIContainer c = new()
            {
                Child = im
            };
            o = c;
        }

        return o;
    }

    internal object BuildObjectTree()
    {
        IAddChild root;
        switch (_type)
        {
            case ElementType.Table:
                root = new Table();
                break;
            case ElementType.TableRowGroup:
                root = new TableRowGroup();
                break;
            case ElementType.TableRow:
                root = new TableRow();
                break;
            case ElementType.TableCell:
                root = new TableCell();
                break;
            case ElementType.Paragraph:
                root = new Paragraph();
                break;
            case ElementType.Hyperlink:
                Hyperlink link = new()
                {
                    NavigateUri = GetValue(NavigateUriProperty) as Uri
                };
                link.RequestNavigate += ClickHyperlink;
                AutomationProperties.SetHelpText(link, (string)GetValue(HelpTextProperty));
                AutomationProperties.SetName(link, (string)GetValue(NameProperty));
                root = link;
                break;
            default:
                Debug.Assert(false);
                root = null;
                break;
        }

        var pos = ((ITextPointer)Start).CreatePointer();

        while (pos.CompareTo(End) < 0)
        {
            var tpc = pos.GetPointerContext(LogicalDirection.Forward);
            if (tpc == TextPointerContext.Text)
            {
                root.AddText(pos.GetTextInRun(LogicalDirection.Forward));
            }
            else if (tpc == TextPointerContext.EmbeddedElement)
            {
                root.AddChild(pos.GetAdjacentElement(LogicalDirection.Forward));
            }
            else if (tpc == TextPointerContext.ElementStart)
            {
                var obj = pos.GetAdjacentElement(LogicalDirection.Forward);
                if (obj != null)
                {
                    root.AddChild(obj);
                    pos.MoveToNextContextPosition(LogicalDirection.Forward);
                    pos.MoveToElementEdge(ElementEdge.BeforeEnd);
                }
            }

            pos.MoveToNextContextPosition(LogicalDirection.Forward);
        }

        return root;
    }

    private Image GetImage()
    {
        Image image = null; // return value
        var source = _object as Uri;
        if (source != null)
        {
            image = new Image
            {
                Source = new BitmapImage(source)
            };
            image.Width = image.Source.Width;
            image.Height = image.Source.Height;

            AutomationProperties.SetName(image, (string)GetValue(NameProperty));
            AutomationProperties.SetHelpText(image, (string)GetValue(HelpTextProperty));
        }

        return image;
    }

    private void ClickHyperlink(object sender, RequestNavigateEventArgs args)
    {
        var doc = Start.FixedTextContainer.FixedDocument;
        var pageno = doc.GetPageNumber(Start);
        var page = doc.SyncGetPage(pageno, false);

        //have page raise click event
        Hyperlink.RaiseNavigate(page, args.Uri, null);
    }

    internal enum ElementType
    {
        Paragraph,
        Inline,
        Run,
        Span,
        Bold,
        Italic,
        Underline,
        Object,
        Container,
        Section,
        Figure,
        Table,
        TableRowGroup,
        TableRow,
        TableCell,
        List,
        ListItem,
        Header,
        Footer,
        Hyperlink,
        InlineUIContainer
    }


#if DEBUG
    internal void Dump()
    {
        DumpTree(0);
    }

    internal void DumpTree(int indent)
    {
        if (DocumentsTrace.FixedTextOM.Map.IsEnabled)
        {
            StringBuilder dp = new();

            dp.Append("\r\n");
            for (var kk = 0; kk < indent; kk++) dp.Append("    ");
            dp.Append(ToString());
            for (int i = 0, n = _children.Count; i < n; i++) _children[i].DumpTree(indent + 1);

            DocumentsTrace.FixedTextOM.Map.Trace(dp.ToString());
        }
    }
#endif
}