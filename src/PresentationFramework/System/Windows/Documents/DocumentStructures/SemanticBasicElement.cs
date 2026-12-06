// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Windows.Markup;

[assembly: XmlnsDefinition(
    "http://schemas.microsoft.com/xps/2005/06/documentstructure",
    "System.Windows.Documents.DocumentStructures")]

namespace System.Windows.Documents.DocumentStructures;

public class SemanticBasicElement : BlockElement
{
    internal List<BlockElement> _elementList;

    internal SemanticBasicElement()
    {
        _elementList = new List<BlockElement>();
    }

    internal List<BlockElement> BlockElementList => _elementList;
}

public class SectionStructure : SemanticBasicElement, IAddChild, IEnumerable<BlockElement>, IEnumerable
{
    public SectionStructure()
    {
        _elementType = FixedElement.ElementType.Section;
    }

    void IAddChild.AddChild(object value)
    {
        if (value is ParagraphStructure or FigureStructure
            or ListStructure or TableStructure)
        {
            _elementList.Add((BlockElement)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.DocumentStructureUnexpectedParameterType4, value.GetType(),
                typeof(ParagraphStructure), typeof(FigureStructure), typeof(ListStructure), typeof(TableStructure)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<BlockElement> IEnumerable<BlockElement>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<BlockElement>)this).GetEnumerator();
    }

    public void Add(BlockElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((IAddChild)this).AddChild(element);
    }
}

public class ParagraphStructure : SemanticBasicElement, IAddChild, IEnumerable<NamedElement>, IEnumerable
{
    public ParagraphStructure()
    {
        _elementType = FixedElement.ElementType.Paragraph;
    }

    void IAddChild.AddChild(object value)
    {
        if (value is NamedElement)
        {
            _elementList.Add((BlockElement)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.DocumentStructureUnexpectedParameterType1, value.GetType(),
                typeof(NamedElement)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<NamedElement> IEnumerable<NamedElement>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<NamedElement>)this).GetEnumerator();
    }

    public void Add(NamedElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((IAddChild)this).AddChild(element);
    }
}

public class FigureStructure : SemanticBasicElement, IAddChild, IEnumerable<NamedElement>, IEnumerable
{
    public FigureStructure()
    {
        _elementType = FixedElement.ElementType.Figure;
    }

    void IAddChild.AddChild(object value)
    {
        if (value is NamedElement)
        {
            _elementList.Add((BlockElement)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(NamedElement)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<NamedElement> IEnumerable<NamedElement>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<NamedElement>)this).GetEnumerator();
    }

    public void Add(NamedElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((IAddChild)this).AddChild(element);
    }
}

public class ListStructure : SemanticBasicElement, IAddChild, IEnumerable<ListItemStructure>, IEnumerable
{
    public ListStructure()
    {
        _elementType = FixedElement.ElementType.List;
    }

    void IAddChild.AddChild(object value)
    {
        if (value is ListItemStructure)
        {
            _elementList.Add((ListItemStructure)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(ListItemStructure)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<ListItemStructure> IEnumerable<ListItemStructure>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<ListItemStructure>)this).GetEnumerator();
    }

    public void Add(ListItemStructure listItem)
    {
        ArgumentNullException.ThrowIfNull(listItem);
        ((IAddChild)this).AddChild(listItem);
    }
}

public class ListItemStructure : SemanticBasicElement, IAddChild, IEnumerable<BlockElement>, IEnumerable
{
    public ListItemStructure()
    {
        _elementType = FixedElement.ElementType.ListItem;
    }

    public string Marker { get; set; }

    void IAddChild.AddChild(object value)
    {
        if (value is ParagraphStructure or TableStructure or ListStructure or FigureStructure)
        {
            _elementList.Add((BlockElement)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.DocumentStructureUnexpectedParameterType4, value.GetType(),
                typeof(ParagraphStructure), typeof(TableStructure), typeof(ListStructure), typeof(FigureStructure)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<BlockElement> IEnumerable<BlockElement>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<BlockElement>)this).GetEnumerator();
    }

    public void Add(BlockElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((IAddChild)this).AddChild(element);
    }
}

public class TableStructure : SemanticBasicElement, IAddChild, IEnumerable<TableRowGroupStructure>, IEnumerable
{
    public TableStructure()
    {
        _elementType = FixedElement.ElementType.Table;
    }

    void IAddChild.AddChild(object value)
    {
        if (value is TableRowGroupStructure)
        {
            _elementList.Add((TableRowGroupStructure)value);
            return;
        }

        throw new ArgumentException(
            SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(TableRowGroupStructure)), nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<TableRowGroupStructure> IEnumerable<TableRowGroupStructure>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<TableRowGroupStructure>)this).GetEnumerator();
    }

    public void Add(TableRowGroupStructure tableRowGroup)
    {
        ArgumentNullException.ThrowIfNull(tableRowGroup);
        ((IAddChild)this).AddChild(tableRowGroup);
    }
}

public class TableRowGroupStructure : SemanticBasicElement, IAddChild, IEnumerable<TableRowStructure>, IEnumerable
{
    public TableRowGroupStructure()
    {
        _elementType = FixedElement.ElementType.TableRowGroup;
    }

    void IAddChild.AddChild(object value)
    {
        if (value is TableRowStructure)
        {
            _elementList.Add((TableRowStructure)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(TableRowStructure)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }


    IEnumerator<TableRowStructure> IEnumerable<TableRowStructure>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<TableRowStructure>)this).GetEnumerator();
    }

    public void Add(TableRowStructure tableRow)
    {
        ArgumentNullException.ThrowIfNull(tableRow);
        ((IAddChild)this).AddChild(tableRow);
    }
}

public class TableRowStructure : SemanticBasicElement, IAddChild, IEnumerable<TableCellStructure>, IEnumerable
{
    public TableRowStructure()
    {
        _elementType = FixedElement.ElementType.TableRow;
    }

    void IAddChild.AddChild(object value)
    {
        if (value is TableCellStructure)
        {
            _elementList.Add((TableCellStructure)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(TableCellStructure)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<TableCellStructure> IEnumerable<TableCellStructure>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<TableCellStructure>)this).GetEnumerator();
    }

    public void Add(TableCellStructure tableCell)
    {
        ArgumentNullException.ThrowIfNull(tableCell);
        ((IAddChild)this).AddChild(tableCell);
    }
}

public class TableCellStructure : SemanticBasicElement, IAddChild, IEnumerable<BlockElement>, IEnumerable
{
    public TableCellStructure()
    {
        _elementType = FixedElement.ElementType.TableCell;
        RowSpan = 1;
        ColumnSpan = 1;
    }

    public int RowSpan { get; set; }

    public int ColumnSpan { get; set; }

    void IAddChild.AddChild(object value)
    {
        if (value is ParagraphStructure or TableStructure or ListStructure or FigureStructure)
        {
            _elementList.Add((BlockElement)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.DocumentStructureUnexpectedParameterType4, value.GetType(),
                typeof(ParagraphStructure), typeof(TableStructure), typeof(ListStructure), typeof(FigureStructure)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<BlockElement> IEnumerable<BlockElement>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<BlockElement>)this).GetEnumerator();
    }

    public void Add(BlockElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((IAddChild)this).AddChild(element);
    }
}