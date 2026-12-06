// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implementation of table cell
//
//              See spec at WPP TableOM.doc
//
//
//  Future:
//  1)  OnPropertyInvalidated is expensive and requires investigation:
//      a)  Cell calls to base class implementation which fires back tree 
//          change event - Cell.OnTextContainerChange. As a result Cell.Invalidate
//          format is called twice. 
//      b)  base.OnPropertyInvalidated *always* creates DTR for the whole cell.
//          Why even AffectsRender causes it? 

using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
// TypeConverter

namespace System.Windows.Documents;

[ContentProperty("Blocks")]
public class TableCell : TextElement, IIndexedChild<TableRow>
{
    //.....................................................................
    //
    // Block Properties
    //
    //.....................................................................


    public static readonly DependencyProperty PaddingProperty =
        Block.PaddingProperty.AddOwner(
            typeof(TableCell),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty BorderThicknessProperty =
        Block.BorderThicknessProperty.AddOwner(
            typeof(TableCell),
            new FrameworkPropertyMetadata(
                new Thickness(),
                FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty BorderBrushProperty =
        Block.BorderBrushProperty.AddOwner(
            typeof(TableCell),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TextAlignmentProperty =
        Block.TextAlignmentProperty.AddOwner(typeof(TableCell));

    public static readonly DependencyProperty FlowDirectionProperty =
        Block.FlowDirectionProperty.AddOwner(typeof(TableCell));

    public static readonly DependencyProperty LineHeightProperty =
        Block.LineHeightProperty.AddOwner(typeof(TableCell));

    public static readonly DependencyProperty LineStackingStrategyProperty =
        Block.LineStackingStrategyProperty.AddOwner(typeof(TableCell));


    public static readonly DependencyProperty ColumnSpanProperty =
        DependencyProperty.Register(
            "ColumnSpan",
            typeof(int),
            typeof(TableCell),
            new FrameworkPropertyMetadata(
                1,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnColumnSpanChanged),
            IsValidColumnSpan);

    public static readonly DependencyProperty RowSpanProperty =
        DependencyProperty.Register(
            "RowSpan",
            typeof(int),
            typeof(TableCell),
            new FrameworkPropertyMetadata(
                1,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnRowSpanChanged),
            IsValidRowSpan);


    private int _parentIndex; //  cell's index in parent's children collection


    public TableCell()
    {
        PrivateInitialize();
    }

    public TableCell(Block blockItem)
    {
        PrivateInitialize();

        ArgumentNullException.ThrowIfNull(blockItem);

        Blocks.Add(blockItem);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => new(this, /*isOwnerParent*/true);

    public int ColumnSpan
    {
        get => (int)GetValue(ColumnSpanProperty);
        set => SetValue(ColumnSpanProperty, value);
    }

    public int RowSpan
    {
        get => (int)GetValue(RowSpanProperty);
        set => SetValue(RowSpanProperty, value);
    }

    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    public FlowDirection FlowDirection
    {
        get => (FlowDirection)GetValue(FlowDirectionProperty);
        set => SetValue(FlowDirectionProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    public LineStackingStrategy LineStackingStrategy
    {
        get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }


    internal TableRow Row => Parent as TableRow;

    internal Table Table => Row?.Table;

    internal int Index
    {
        get => _parentIndex;
        set
        {
            Debug.Assert(value >= -1 && _parentIndex != value);
            _parentIndex = value;
        }
    }

    internal int RowIndex => Row.Index;

    internal int RowGroupIndex => Row.RowGroup.Index;

    internal int ColumnIndex { get; set; }

    internal override bool IsIMEStructuralElement => true;


    void IIndexedChild<TableRow>.OnEnterParentTree()
    {
        OnEnterParentTree();
    }

    void IIndexedChild<TableRow>.OnExitParentTree()
    {
        OnExitParentTree();
    }

    void IIndexedChild<TableRow>.OnAfterExitParentTree(TableRow parent)
    {
        OnAfterExitParentTree(parent);
    }

    int IIndexedChild<TableRow>.Index
    {
        get => Index;
        set => Index = value;
    }


    internal override void OnNewParent(DependencyObject newParent)
    {
        var oldParent = Parent;
        var newParentTR = newParent as TableRow;

        if (newParent != null && newParentTR == null)
            throw new InvalidOperationException(
                SR.Format(SR.TableInvalidParentNodeType, newParent.GetType().ToString()));

        if (oldParent != null) ((TableRow)oldParent).Cells.InternalRemove(this);

        base.OnNewParent(newParent);

        if (newParentTR != null && newParentTR.Cells != null) // keep PreSharp happy
            newParentTR.Cells.InternalAdd(this);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TableCellAutomationPeer(this);
    }

    internal void OnEnterParentTree()
    {
        Table?.OnStructureChanged();
    }

    internal void OnExitParentTree()
    {
    }

    internal void OnAfterExitParentTree(TableRow row)
    {
        row.Table?.OnStructureChanged();
    }


    internal void ValidateStructure(int columnIndex)
    {
        Invariant.Assert(columnIndex >= 0);

        ColumnIndex = columnIndex;
    }


    private void PrivateInitialize()
    {
        _parentIndex = -1;
        ColumnIndex = -1;
    }


    private static bool IsValidRowSpan(object value)
    {
        // Maximum row span is limited to 1000000. We do not have any limits from PTS or other formatting restrictions for this value.
        var span = (int)value;
        return span is >= 1 and <= 1000000;
    }

    private static bool IsValidColumnSpan(object value)
    {
        var span = (int)value;
        const int maxSpan = PTS.Restrictions.tscTableColumnsRestriction;
        return span is >= 1 and <= maxSpan;
    }

    private static void OnColumnSpanChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cell = (TableCell)d;

        cell.Table?.OnStructureChanged();

        // Update AutomaitonPeer.
        var peer = ContentElementAutomationPeer.FromElement(cell) as TableCellAutomationPeer;
        peer?.OnColumnSpanChanged((int)e.OldValue, (int)e.NewValue);
    }

    private static void OnRowSpanChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var cell = (TableCell)d;

        cell.Table?.OnStructureChanged();

        // Update AutomaitonPeer.
        var peer = ContentElementAutomationPeer.FromElement(cell) as TableCellAutomationPeer;
        peer?.OnRowSpanChanged((int)e.OldValue, (int)e.NewValue);
    }
}